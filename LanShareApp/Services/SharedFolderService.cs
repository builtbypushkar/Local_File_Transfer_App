using System.Collections.Concurrent;
using System.Text.Json.Serialization;

namespace LanShareApp.Services;

public sealed record SharedFileInfo(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("sizeBytes")] long SizeBytes,
    [property: JsonPropertyName("lastModifiedUtc")] DateTime LastModifiedUtc,
    [property: JsonPropertyName("source")] string Source = "pc");

public sealed record ChunkUploadResult(
    bool Completed,
    long BytesWritten,
    SharedFileInfo? File);

/// <summary>
/// Manages the local shared directory, zero-copy linked laptop files, safe path resolution, and high-throughput streaming disk I/O.
/// </summary>
public sealed class SharedFolderService : IDisposable
{
    private const int StreamBufferSize = 1024 * 1024; // 1 MB buffer for high-speed multi-GB LAN transfers
    private const string TempSubfolderName = ".lanshare_tmp";

    private static readonly HashSet<string> ReservedWindowsNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    private readonly object _syncLock = new();
    private readonly ConcurrentDictionary<string, string> _fileOrigins = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _linkedLocalFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly FileSystemWatcher _watcher;

    private string _sharedFolderPath;
    private bool _disposed;

    public event Action<string>? SharedFolderChanged;
    public event Action<string>? FileUploaded;
    public event Action<string>? FileSharedFromPc;
    public event Action<string>? FileDownloaded;
    public event Action? FilesChanged;

    public SharedFolderService(string? initialPath = null)
    {
        string defaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads",
            "LanShare");

        string targetPath = string.IsNullOrWhiteSpace(initialPath) ? defaultPath : initialPath;
        _sharedFolderPath = NormalizeAndEnsureDirectory(targetPath);

        _watcher = new FileSystemWatcher(_sharedFolderPath)
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.CreationTime,
            EnableRaisingEvents = true
        };

        _watcher.Created += OnWatcherChanged;
        _watcher.Deleted += OnWatcherChanged;
        _watcher.Renamed += OnWatcherRenamed;
    }

    public string SharedFolderPath
    {
        get
        {
            lock (_syncLock)
            {
                return _sharedFolderPath;
            }
        }
    }

    /// <summary>
    /// Validates, creates (if needed), and updates the active shared folder path safely.
    /// </summary>
    public string SetSharedFolderPath(string newPath)
    {
        string normalized = NormalizeAndEnsureDirectory(newPath);

        lock (_syncLock)
        {
            if (string.Equals(_sharedFolderPath, normalized, StringComparison.OrdinalIgnoreCase))
            {
                return _sharedFolderPath;
            }

            _sharedFolderPath = normalized;
            _fileOrigins.Clear();

            _watcher.EnableRaisingEvents = false;
            _watcher.Path = normalized;
            _watcher.EnableRaisingEvents = true;
        }

        SharedFolderChanged?.Invoke(normalized);
        FilesChanged?.Invoke();
        return normalized;
    }

    /// <summary>
    /// Lists files received into the shared folder plus zero-copy linked files shared from the laptop.
    /// </summary>
    public IReadOnlyList<SharedFileInfo> ListFiles()
    {
        string folder = SharedFolderPath;
        if (!Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }

        var files = new List<SharedFileInfo>();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (KeyValuePair<string, string> entry in _linkedLocalFiles)
        {
            if (!File.Exists(entry.Value))
            {
                _linkedLocalFiles.TryRemove(entry.Key, out _);
                continue;
            }

            var info = new FileInfo(entry.Value);
            files.Add(new SharedFileInfo(
                entry.Key,
                info.Length,
                info.LastWriteTimeUtc,
                "pc"));
            seenNames.Add(entry.Key);
        }

        var directoryInfo = new DirectoryInfo(folder);
        foreach (FileInfo file in directoryInfo.EnumerateFiles("*", SearchOption.TopDirectoryOnly))
        {
            if ((file.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0)
            {
                continue;
            }

            if (seenNames.Contains(file.Name))
            {
                continue;
            }

            string source = _fileOrigins.TryGetValue(file.Name, out string? trackedSource)
                ? trackedSource
                : "pc";

            files.Add(new SharedFileInfo(
                file.Name,
                file.Length,
                file.LastWriteTimeUtc,
                source));
        }

        files.Sort((a, b) => b.LastModifiedUtc.CompareTo(a.LastModifiedUtc));
        return files;
    }

    /// <summary>
    /// Resolves a filename to either a linked laptop file or a file strictly inside the active shared folder.
    /// </summary>
    public bool TryResolveSafePath(string? fileName, out string fullPath)
    {
        fullPath = string.Empty;

        if (!IsValidSingleFileName(fileName))
        {
            return false;
        }

        if (_linkedLocalFiles.TryGetValue(fileName!, out string? linkedPath) && File.Exists(linkedPath))
        {
            fullPath = linkedPath;
            return true;
        }

        string root = SharedFolderPath;
        string rootWithSeparator = EnsureTrailingSeparator(Path.GetFullPath(root));
        string candidate = Path.GetFullPath(Path.Combine(rootWithSeparator, fileName!));

        if (!candidate.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.Equals(candidate, rootWithSeparator.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        fullPath = candidate;
        return true;
    }

    public bool IsLinkedLocalFile(string? fileName)
    {
        return !string.IsNullOrWhiteSpace(fileName) && _linkedLocalFiles.ContainsKey(fileName);
    }

    /// <summary>
    /// Streams a standard multipart uploaded file directly to disk without buffering in memory.
    /// </summary>
    public async Task<SharedFileInfo> SaveUploadedFileAsync(
        string? rawFileName,
        Stream contentStream,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contentStream);

        string safeFileName = SanitizeUploadedFileName(rawFileName);
        string targetPath = ReserveUniqueFilePath(safeFileName, out string finalFileName);

        try
        {
            await using (var fileStream = new FileStream(
                targetPath,
                FileMode.Open,
                FileAccess.Write,
                FileShare.None,
                StreamBufferSize,
                FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                await contentStream.CopyToAsync(fileStream, StreamBufferSize, cancellationToken);
                await fileStream.FlushAsync(cancellationToken);
            }

            _fileOrigins[finalFileName] = "mobile";

            var savedInfo = new FileInfo(targetPath);
            var result = new SharedFileInfo(
                finalFileName,
                savedInfo.Length,
                savedInfo.LastWriteTimeUtc,
                "mobile");

            FileUploaded?.Invoke(finalFileName);
            FilesChanged?.Invoke();
            return result;
        }
        catch
        {
            TryDeletePartialFile(targetPath);
            throw;
        }
    }

    /// <summary>
    /// Appends or writes a resumable file chunk at the specified offset and atomically finalizes on the last chunk.
    /// </summary>
    public async Task<ChunkUploadResult> SaveChunkAsync(
        string uploadId,
        string? rawFileName,
        long offset,
        long totalSize,
        Stream chunkStream,
        bool isLastChunk,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(chunkStream);

        if (!IsValidUploadId(uploadId))
        {
            throw new ArgumentException("Invalid upload identifier.", nameof(uploadId));
        }

        if (offset < 0 || totalSize < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "Offset and size must be non-negative.");
        }

        string tempFolder = Path.Combine(SharedFolderPath, TempSubfolderName);
        DirectoryInfo tempDirInfo = Directory.CreateDirectory(tempFolder);
        tempDirInfo.Attributes |= FileAttributes.Hidden;

        string partPath = Path.Combine(tempFolder, $"{uploadId}.part");
        long currentLength;

        await using (var partStream = new FileStream(
            partPath,
            FileMode.OpenOrCreate,
            FileAccess.Write,
            FileShare.None,
            StreamBufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            partStream.Seek(offset, SeekOrigin.Begin);
            await chunkStream.CopyToAsync(partStream, StreamBufferSize, cancellationToken);
            await partStream.FlushAsync(cancellationToken);
            currentLength = partStream.Length;
        }

        if (!isLastChunk)
        {
            return new ChunkUploadResult(false, currentLength, null);
        }

        if (totalSize > 0 && currentLength != totalSize)
        {
            throw new IOException($"Incomplete upload: expected {totalSize} bytes but received {currentLength} bytes.");
        }

        string safeFileName = SanitizeUploadedFileName(rawFileName);
        string finalPath = ReserveUniqueFilePath(safeFileName, out string finalFileName);

        try
        {
            // Instant O(1) rename inside the same volume without re-copying multi-GB data.
            File.Move(partPath, finalPath, overwrite: true);
        }
        catch
        {
            TryDeletePartialFile(finalPath);
            throw;
        }

        _fileOrigins[finalFileName] = "mobile";

        var savedInfo = new FileInfo(finalPath);
        var fileInfo = new SharedFileInfo(
            finalFileName,
            savedInfo.Length,
            savedInfo.LastWriteTimeUtc,
            "mobile");

        FileUploaded?.Invoke(finalFileName);
        FilesChanged?.Invoke();
        return new ChunkUploadResult(true, savedInfo.Length, fileInfo);
    }

    /// <summary>
    /// Shares a local laptop file instantaneously without copying or duplicating it on disk.
    /// </summary>
    public Task<SharedFileInfo> ShareLocalFileAsync(
        string sourceFilePath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(sourceFilePath))
        {
            throw new ArgumentException("Source file path cannot be empty.", nameof(sourceFilePath));
        }

        string fullSourcePath = Path.GetFullPath(sourceFilePath);
        if (!File.Exists(fullSourcePath))
        {
            throw new FileNotFoundException("Selected file does not exist.", fullSourcePath);
        }

        var sourceInfo = new FileInfo(fullSourcePath);
        string currentFolder = EnsureTrailingSeparator(Path.GetFullPath(SharedFolderPath));
        string? sourceDir = Path.GetDirectoryName(fullSourcePath);

        if (sourceDir is not null &&
            string.Equals(EnsureTrailingSeparator(sourceDir), currentFolder, StringComparison.OrdinalIgnoreCase))
        {
            _fileOrigins[sourceInfo.Name] = "pc";
            FileSharedFromPc?.Invoke(sourceInfo.Name);
            FilesChanged?.Invoke();
            return Task.FromResult(new SharedFileInfo(sourceInfo.Name, sourceInfo.Length, sourceInfo.LastWriteTimeUtc, "pc"));
        }

        string shareName;
        lock (_syncLock)
        {
            KeyValuePair<string, string>? existing = _linkedLocalFiles.FirstOrDefault(
                kv => string.Equals(kv.Value, fullSourcePath, StringComparison.OrdinalIgnoreCase));

            if (existing is { Key: { Length: > 0 } existingName })
            {
                shareName = existingName;
            }
            else
            {
                string baseSafeName = SanitizeUploadedFileName(sourceInfo.Name);
                shareName = AllocateUniqueShareName(baseSafeName);
                _linkedLocalFiles[shareName] = fullSourcePath;
            }
        }

        FileSharedFromPc?.Invoke(shareName);
        FilesChanged?.Invoke();
        return Task.FromResult(new SharedFileInfo(shareName, sourceInfo.Length, sourceInfo.LastWriteTimeUtc, "pc"));
    }

    /// <summary>
    /// Unshares a linked laptop file (keeping the original untouched) or deletes a received file from the shared folder.
    /// </summary>
    public bool RemoveSharedFile(string fileName)
    {
        if (!IsValidSingleFileName(fileName))
        {
            return false;
        }

        if (_linkedLocalFiles.TryRemove(fileName, out _))
        {
            FilesChanged?.Invoke();
            return true;
        }

        if (!TryResolveSafePath(fileName, out string fullPath) || !File.Exists(fullPath))
        {
            return false;
        }

        File.Delete(fullPath);
        _fileOrigins.TryRemove(fileName, out _);
        FilesChanged?.Invoke();
        return true;
    }

    public void NotifyFileDownloaded(string fileName)
    {
        FileDownloaded?.Invoke(fileName);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _watcher.EnableRaisingEvents = false;
        _watcher.Created -= OnWatcherChanged;
        _watcher.Deleted -= OnWatcherChanged;
        _watcher.Renamed -= OnWatcherRenamed;
        _watcher.Dispose();
    }

    private static bool IsValidUploadId(string? uploadId)
    {
        if (string.IsNullOrWhiteSpace(uploadId) || uploadId.Length is < 8 or > 64)
        {
            return false;
        }

        foreach (char ch in uploadId)
        {
            if (!char.IsLetterOrDigit(ch) && ch is not ('-' or '_'))
            {
                return false;
            }
        }

        return true;
    }

    private string AllocateUniqueShareName(string baseSafeName)
    {
        string baseName = Path.GetFileNameWithoutExtension(baseSafeName);
        string extension = Path.GetExtension(baseSafeName);

        for (int attempt = 0; attempt < 10_000; attempt++)
        {
            string candidate = attempt == 0
                ? baseSafeName
                : $"{baseName} ({attempt}){extension}";

            if (_linkedLocalFiles.ContainsKey(candidate))
            {
                continue;
            }

            if (TryResolveSafePathUnsafe(_sharedFolderPath, candidate, out string folderPath) && File.Exists(folderPath))
            {
                continue;
            }

            return candidate;
        }

        throw new IOException("Unable to allocate a unique share name.");
    }

    private void OnWatcherChanged(object sender, FileSystemEventArgs e)
    {
        if (e.ChangeType == WatcherChangeTypes.Deleted && !string.IsNullOrEmpty(e.Name))
        {
            _fileOrigins.TryRemove(e.Name, out _);
        }

        FilesChanged?.Invoke();
    }

    private void OnWatcherRenamed(object sender, RenamedEventArgs e)
    {
        if (!string.IsNullOrEmpty(e.OldName) &&
            !string.IsNullOrEmpty(e.Name) &&
            _fileOrigins.TryRemove(e.OldName, out string? origin))
        {
            _fileOrigins[e.Name] = origin;
        }

        FilesChanged?.Invoke();
    }

    private string ReserveUniqueFilePath(string safeFileName, out string finalFileName)
    {
        string baseName = Path.GetFileNameWithoutExtension(safeFileName);
        string extension = Path.GetExtension(safeFileName);

        lock (_syncLock)
        {
            string root = _sharedFolderPath;
            Directory.CreateDirectory(root);

            for (int attempt = 0; attempt < 10_000; attempt++)
            {
                string candidateName = attempt == 0
                    ? safeFileName
                    : $"{baseName} ({attempt}){extension}";

                if (_linkedLocalFiles.ContainsKey(candidateName))
                {
                    continue;
                }

                if (!TryResolveSafePathUnsafe(root, candidateName, out string candidatePath))
                {
                    throw new InvalidOperationException("Resolved upload path failed safety validation.");
                }

                try
                {
                    using var placeholder = new FileStream(
                        candidatePath,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None);

                    finalFileName = candidateName;
                    return candidatePath;
                }
                catch (IOException) when (File.Exists(candidatePath))
                {
                    // Try next numeric suffix.
                }
            }
        }

        throw new IOException("Unable to allocate a unique file name in the shared folder.");
    }

    private static string NormalizeAndEnsureDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Shared folder path cannot be empty.", nameof(path));
        }

        string fullPath = Path.GetFullPath(path.Trim());
        Directory.CreateDirectory(fullPath);
        return fullPath;
    }

    private static bool IsValidSingleFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        if (fileName is "." or "..")
        {
            return false;
        }

        if (fileName.Contains('/') || fileName.Contains('\\'))
        {
            return false;
        }

        if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return false;
        }

        string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName).TrimEnd(' ', '.');
        if (ReservedWindowsNames.Contains(nameWithoutExt))
        {
            return false;
        }

        return true;
    }

    private static string SanitizeUploadedFileName(string? rawFileName)
    {
        if (string.IsNullOrWhiteSpace(rawFileName))
        {
            return $"upload_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
        }

        string leafName = rawFileName.Trim();
        int lastSlash = Math.Max(leafName.LastIndexOf('/'), leafName.LastIndexOf('\\'));
        if (lastSlash >= 0)
        {
            leafName = leafName[(lastSlash + 1)..];
        }

        char[] invalidChars = Path.GetInvalidFileNameChars();
        char[] sanitizedChars = leafName
            .Select(ch => Array.IndexOf(invalidChars, ch) >= 0 ? '_' : ch)
            .ToArray();

        string cleaned = new string(sanitizedChars).Trim();
        if (string.IsNullOrWhiteSpace(cleaned) || cleaned is "." or "..")
        {
            cleaned = $"upload_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
        }

        string nameWithoutExt = Path.GetFileNameWithoutExtension(cleaned).TrimEnd(' ', '.');
        if (ReservedWindowsNames.Contains(nameWithoutExt))
        {
            cleaned = "_" + cleaned;
        }

        return cleaned;
    }

    private static bool TryResolveSafePathUnsafe(string root, string fileName, out string fullPath)
    {
        fullPath = string.Empty;
        if (!IsValidSingleFileName(fileName))
        {
            return false;
        }

        string rootWithSeparator = EnsureTrailingSeparator(Path.GetFullPath(root));
        string candidate = Path.GetFullPath(Path.Combine(rootWithSeparator, fileName));
        if (!candidate.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        fullPath = candidate;
        return true;
    }

    private static string EnsureTrailingSeparator(string path)
    {
        return path.EndsWith(Path.DirectorySeparatorChar)
            ? path
            : path + Path.DirectorySeparatorChar;
    }

    private static void TryDeletePartialFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best-effort cleanup only.
        }
    }
}
