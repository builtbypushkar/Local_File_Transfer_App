using System.Reflection;
using System.Text;
using LanShareApp.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace LanShareApp.Server;

/// <summary>
/// Maps HTTP endpoints for serving the mobile web UI, PWA manifest/icon, file listing, uploading, and downloading.
/// </summary>
public static class FileTransferRoutes
{
    private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new();

    private const string AppIconSvg = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512">
          <rect width="512" height="512" rx="112" fill="#0B0B0C"/>
          <rect x="24" y="24" width="464" height="464" rx="92" fill="none" stroke="#27272B" stroke-width="10"/>
          <path d="M168 196h154l-46-46 28-28 94 94-94 94-28-28 46-46H168v-40z" fill="#F5EFE6"/>
          <path d="M344 316H190l46 46-28 28-94-94 94-94 28 28-46 46h154v40z" fill="#D6C7B2"/>
        </svg>
        """;

    private const string WebManifestJson = """
        {
          "name": "LAN Share",
          "short_name": "LAN Share",
          "description": "Offline two-way local file sharing",
          "start_url": "/",
          "display": "standalone",
          "background_color": "#0B0B0C",
          "theme_color": "#0B0B0C",
          "icons": [
            {
              "src": "/icon.svg",
              "sizes": "any",
              "type": "image/svg+xml",
              "purpose": "any maskable"
            }
          ]
        }
        """;

    public static IEndpointRouteBuilder MapFileTransferRoutes(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/", ServeMobileUi);
        endpoints.MapGet("/manifest.webmanifest", ServeManifest);
        endpoints.MapGet("/icon.svg", ServeIcon);
        endpoints.MapGet("/api/files", ListFiles);
        endpoints.MapPost("/api/upload", UploadFilesAsync);
        endpoints.MapPost("/api/upload-chunk", UploadChunkAsync);
        endpoints.MapGet("/api/download/{fileName}", DownloadFile);

        return endpoints;
    }

    private static IResult ServeMobileUi(HttpContext httpContext)
    {
        httpContext.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        httpContext.Response.Headers.Pragma = "no-cache";

        string uiPath = Path.Combine(AppContext.BaseDirectory, "WebClient", "mobile-ui.html");
        if (File.Exists(uiPath))
        {
            return Results.File(uiPath, "text/html; charset=utf-8");
        }

        // Fallback to embedded resource so a standalone single-file executable works anywhere.
        Assembly assembly = typeof(FileTransferRoutes).Assembly;
        using Stream? stream = assembly.GetManifestResourceStream("LanShareApp.WebClient.mobile-ui.html");
        if (stream is null)
        {
            return Results.NotFound("Mobile UI resource was not found.");
        }

        using var reader = new StreamReader(stream, Encoding.UTF8);
        return Results.Content(reader.ReadToEnd(), "text/html; charset=utf-8");
    }

    private static IResult ServeManifest()
    {
        return Results.Content(WebManifestJson, "application/manifest+json; charset=utf-8");
    }

    private static IResult ServeIcon()
    {
        return Results.Content(AppIconSvg, "image/svg+xml; charset=utf-8");
    }

    private static IResult ListFiles(HttpContext httpContext, SharedFolderService sharedFolderService)
    {
        httpContext.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        httpContext.Response.Headers.Pragma = "no-cache";
        IReadOnlyList<SharedFileInfo> files = sharedFolderService.ListFiles();
        return Results.Ok(files);
    }

    private static async Task<IResult> UploadFilesAsync(
        HttpRequest request,
        SharedFolderService sharedFolderService,
        CancellationToken cancellationToken)
    {
        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out MediaTypeHeaderValue? mediaType) ||
            !mediaType.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest(new { error = "Expected multipart/form-data request." });
        }

        string? boundary = HeaderUtilities.RemoveQuotes(mediaType.Boundary).Value;
        if (string.IsNullOrWhiteSpace(boundary))
        {
            return Results.BadRequest(new { error = "Missing multipart boundary." });
        }

        var reader = new MultipartReader(boundary, request.Body)
        {
            HeadersLengthLimit = int.MaxValue
        };

        var uploadedFiles = new List<SharedFileInfo>();

        while (await reader.ReadNextSectionAsync(cancellationToken) is { } section)
        {
            if (!ContentDispositionHeaderValue.TryParse(
                    section.ContentDisposition,
                    out ContentDispositionHeaderValue? contentDisposition))
            {
                continue;
            }

            if (!contentDisposition.DispositionType.Equals("form-data", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? fieldName = HeaderUtilities.RemoveQuotes(contentDisposition.Name).Value;
            string? rawFileName = contentDisposition.FileNameStar.HasValue
                ? HeaderUtilities.RemoveQuotes(contentDisposition.FileNameStar).Value
                : HeaderUtilities.RemoveQuotes(contentDisposition.FileName).Value;

            if (string.IsNullOrWhiteSpace(rawFileName))
            {
                continue;
            }

            // Accept standard 'files' field name as well as single-file 'file' fallback.
            if (!string.IsNullOrEmpty(fieldName) &&
                !fieldName.Equals("files", StringComparison.OrdinalIgnoreCase) &&
                !fieldName.Equals("file", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            SharedFileInfo saved = await sharedFolderService.SaveUploadedFileAsync(
                rawFileName,
                section.Body,
                cancellationToken);

            uploadedFiles.Add(saved);
        }

        if (uploadedFiles.Count == 0)
        {
            return Results.BadRequest(new { error = "No files were found in the upload request." });
        }

        return Results.Ok(new
        {
            uploadedCount = uploadedFiles.Count,
            files = uploadedFiles
        });
    }

    private static async Task<IResult> UploadChunkAsync(
        HttpRequest request,
        SharedFolderService sharedFolderService,
        CancellationToken cancellationToken)
    {
        string? uploadId = request.Headers["X-Upload-Id"].FirstOrDefault();
        string? encodedFileName = request.Headers["X-File-Name"].FirstOrDefault();
        string? offsetHeader = request.Headers["X-Chunk-Offset"].FirstOrDefault();
        string? totalSizeHeader = request.Headers["X-Total-Size"].FirstOrDefault();
        bool isLast = string.Equals(request.Headers["X-Is-Last"].FirstOrDefault(), "1", StringComparison.Ordinal);

        if (string.IsNullOrWhiteSpace(uploadId) ||
            !long.TryParse(offsetHeader, out long offset) ||
            !long.TryParse(totalSizeHeader, out long totalSize))
        {
            return Results.BadRequest(new { error = "Missing or invalid chunk upload headers." });
        }

        string fileName = string.IsNullOrWhiteSpace(encodedFileName)
            ? "upload.bin"
            : Uri.UnescapeDataString(encodedFileName);

        ChunkUploadResult result = await sharedFolderService.SaveChunkAsync(
            uploadId,
            fileName,
            offset,
            totalSize,
            request.Body,
            isLast,
            cancellationToken);

        return Results.Ok(new
        {
            completed = result.Completed,
            bytesWritten = result.BytesWritten,
            file = result.File
        });
    }

    private static IResult DownloadFile(string fileName, HttpRequest request, SharedFolderService sharedFolderService)
    {
        if (!sharedFolderService.TryResolveSafePath(fileName, out string fullPath) || !File.Exists(fullPath))
        {
            return Results.NotFound(new { error = "Requested file was not found." });
        }

        if (!ContentTypeProvider.TryGetContentType(fullPath, out string? contentType))
        {
            contentType = "application/octet-stream";
        }

        var fileInfo = new FileInfo(fullPath);
        var lastModified = new DateTimeOffset(fileInfo.LastWriteTimeUtc, TimeSpan.Zero);
        var entityTag = new EntityTagHeaderValue($"\"{fileInfo.Length:x}-{fileInfo.LastWriteTimeUtc.Ticks:x}\"");

        string safeDownloadName = Path.GetFileName(fullPath);
        bool inlineView = string.Equals(request.Query["view"], "1", StringComparison.Ordinal);

        if (!request.Headers.ContainsKey("Range"))
        {
            sharedFolderService.NotifyFileDownloaded(safeDownloadName);
        }

        return Results.File(
            fullPath,
            contentType: contentType,
            fileDownloadName: inlineView ? null : safeDownloadName,
            lastModified: lastModified,
            entityTag: entityTag,
            enableRangeProcessing: true);
    }
}
