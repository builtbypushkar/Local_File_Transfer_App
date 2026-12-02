using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Net.NetworkInformation;
using System.Reflection;
using LanShareApp.Server;
using LanShareApp.Services;

namespace LanShareApp.Forms;

public partial class MainForm : Form
{
    private const string DefaultFooterText = "Scan QR or open address on phone • Double-click a received file to open";

    private readonly SharedFolderService _sharedFolderService;
    private readonly LanServerHost _serverHost;
    private readonly System.Windows.Forms.Timer _refreshDebounceTimer;

    private int _pendingGridRefresh;
    private bool _suppressAutoRefresh;
    private bool _isDragActive;
    private bool _isShuttingDown;
    private bool _shutdownCompleted;

    public MainForm(SharedFolderService sharedFolderService, LanServerHost serverHost)
    {
        _sharedFolderService = sharedFolderService ?? throw new ArgumentNullException(nameof(sharedFolderService));
        _serverHost = serverHost ?? throw new ArgumentNullException(nameof(serverHost));

        InitializeComponent();
        Icon = CreateAppIcon();
        ConfigureFileGridAppearance();

        _refreshDebounceTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _refreshDebounceTimer.Tick += RefreshDebounceTimer_Tick;

        RefreshConnectionUrl();
        RefreshSharedFilesGrid();
        UpdateServerStatusUi(_serverHost.IsRunning);

        _serverHost.StatusChanged += OnServerStatusChanged;
        _serverHost.LogMessage += OnServerLogMessage;
        _sharedFolderService.SharedFolderChanged += OnSharedFolderChanged;
        _sharedFolderService.FileUploaded += OnFileUploaded;
        _sharedFolderService.FileSharedFromPc += OnFileSharedFromPc;
        _sharedFolderService.FileDownloaded += OnFileDownloaded;
        _sharedFolderService.FilesChanged += OnFilesChanged;
        NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;
    }

    private void ConfigureFileGridAppearance()
    {
        typeof(DataGridView)
            .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(dgvFiles, true);

        dgvFiles.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(14, 14, 16),
            ForeColor = Color.FromArgb(156, 150, 141),
            Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
            SelectionBackColor = Color.FromArgb(14, 14, 16),
            SelectionForeColor = Color.FromArgb(156, 150, 141),
            Padding = new Padding(8, 0, 8, 0)
        };

        dgvFiles.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(11, 11, 12),
            ForeColor = Color.FromArgb(245, 239, 230),
            Font = new Font("Segoe UI", 9.25F, FontStyle.Regular),
            SelectionBackColor = Color.FromArgb(44, 39, 33),
            SelectionForeColor = Color.FromArgb(245, 239, 230),
            Padding = new Padding(8, 0, 8, 0)
        };
    }

    private async void MainForm_Shown(object? sender, EventArgs e)
    {
        await StartServerSafeAsync();
    }

    private async void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_shutdownCompleted)
        {
            return;
        }

        e.Cancel = true;

        if (_isShuttingDown)
        {
            return;
        }

        _isShuttingDown = true;
        btnToggleServer.Enabled = false;
        lblStatus.Text = "● Stopping";
        lblStatus.ForeColor = Color.FromArgb(214, 199, 178);

        _refreshDebounceTimer.Stop();
        _refreshDebounceTimer.Dispose();
        UnsubscribeEvents();

        try
        {
            await _serverHost.StopAsync();
        }
        catch
        {
            // Ensure the window still closes cleanly if shutdown encounters an error.
        }

        picQrPreview.Image?.Dispose();
        _shutdownCompleted = true;
        Close();
    }

    private async void btnToggleServer_Click(object? sender, EventArgs e)
    {
        if (_serverHost.IsRunning)
        {
            await StopServerSafeAsync();
        }
        else
        {
            await StartServerSafeAsync();
        }
    }

    private async void btnCopyUrl_Click(object? sender, EventArgs e)
    {
        string url = txtConnectionUrl.Text;
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        try
        {
            Clipboard.SetText(url);
            btnCopyUrl.Text = "Copied!";
            await Task.Delay(1400);
            if (!IsDisposed)
            {
                btnCopyUrl.Text = "Copy";
            }
        }
        catch (Exception ex)
        {
            SetFooterStatus($"Clipboard error: {ex.Message}");
        }
    }

    private void btnShowQr_Click(object? sender, EventArgs e)
    {
        string url = txtConnectionUrl.Text;
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        using var modal = new Form
        {
            Text = "Scan QR to Connect",
            BackColor = Color.FromArgb(11, 11, 12),
            ForeColor = Color.FromArgb(245, 239, 230),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(320, 368)
        };

        var qrBox = new PictureBox
        {
            Size = new Size(244, 244),
            Location = new Point(38, 22),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.FromArgb(245, 239, 230),
            Image = OfflineQrCodeGenerator.RenderBitmap(
                url,
                244,
                Color.FromArgb(11, 11, 12),
                Color.FromArgb(245, 239, 230))
        };

        var lblUrl = new Label
        {
            Text = url,
            Location = new Point(20, 278),
            Size = new Size(280, 24),
            Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(245, 239, 230),
            TextAlign = ContentAlignment.MiddleCenter
        };

        var lblHint = new Label
        {
            Text = "Point your phone camera at this code (same Wi-Fi / hotspot)",
            Location = new Point(20, 304),
            Size = new Size(280, 36),
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = Color.FromArgb(156, 150, 141),
            TextAlign = ContentAlignment.TopCenter
        };

        modal.Controls.Add(qrBox);
        modal.Controls.Add(lblUrl);
        modal.Controls.Add(lblHint);
        modal.FormClosed += (_, _) => qrBox.Image?.Dispose();
        modal.ShowDialog(this);
    }

    private void btnRefreshAll_Click(object? sender, EventArgs e)
    {
        RefreshConnectionUrl();
        RefreshSharedFilesGrid();
        SetFooterStatus($"Refreshed • {txtConnectionUrl.Text}");
    }

    private void lnkChangeFolder_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select the shared folder for LAN transfers",
            UseDescriptionForTitle = true,
            InitialDirectory = _sharedFolderService.SharedFolderPath,
            ShowNewFolderButton = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _sharedFolderService.SetSharedFolderPath(dialog.SelectedPath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Unable to use the selected folder:\n{ex.Message}",
                "Invalid Folder",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void lnkOpenFolder_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
    {
        string folder = _sharedFolderService.SharedFolderPath;
        try
        {
            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo
            {
                FileName = folder,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Unable to open File Explorer:\n{ex.Message}",
                "Open Folder Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private async void pnlDropArea_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select files to share with mobile",
            Multiselect = true,
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.FileNames.Length == 0)
        {
            return;
        }

        await ShareLocalFilesAsync(dialog.FileNames);
    }

    private void pnlDropArea_Paint(object? sender, PaintEventArgs e)
    {
        Color borderColor = _isDragActive
            ? Color.FromArgb(245, 239, 230)
            : Color.FromArgb(63, 63, 70);

        using var pen = new Pen(borderColor, 1.5f)
        {
            DashStyle = DashStyle.Dash
        };

        var rect = new Rectangle(1, 1, pnlDropArea.Width - 3, pnlDropArea.Height - 3);
        e.Graphics.DrawRectangle(pen, rect);
    }

    private void pnlDropArea_DragEnter(object? sender, DragEventArgs e)
    {
        if (e.Data is not null && e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effect = DragDropEffects.Copy;
            SetDragHighlight(true);
        }
        else
        {
            e.Effect = DragDropEffects.None;
        }
    }

    private void pnlDropArea_DragLeave(object? sender, EventArgs e)
    {
        Point localCursor = pnlDropArea.PointToClient(Cursor.Position);
        if (!pnlDropArea.ClientRectangle.Contains(localCursor))
        {
            SetDragHighlight(false);
        }
    }

    private void btnOpenSelected_Click(object? sender, EventArgs e)
    {
        OpenSelectedFile();
    }

    private void btnRemoveSelected_Click(object? sender, EventArgs e)
    {
        string? fileName = GetSelectedFileName();
        if (fileName is null)
        {
            return;
        }

        bool isLinked = _sharedFolderService.IsLinkedLocalFile(fileName);
        string prompt = isLinked
            ? $"Unshare \"{fileName}\"?\n\nYour original file on this laptop will not be deleted."
            : $"Remove \"{fileName}\" from the shared folder?";

        DialogResult confirm = MessageBox.Show(
            this,
            prompt,
            isLinked ? "Unshare File" : "Remove File",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            if (_sharedFolderService.RemoveSharedFile(fileName))
            {
                SetFooterStatus($"Removed {fileName}");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Unable to remove file:\n{ex.Message}",
                "Remove Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void dgvFiles_SelectionChanged(object? sender, EventArgs e)
    {
        UpdateFileActionButtons();
    }

    private void dgvFiles_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0)
        {
            OpenSelectedFile();
        }
    }

    private void MainForm_DragEnter(object? sender, DragEventArgs e)
    {
        e.Effect = e.Data is not null && e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private async void MainForm_DragDrop(object? sender, DragEventArgs e)
    {
        SetDragHighlight(false);

        if (e.Data?.GetData(DataFormats.FileDrop) is not string[] droppedPaths || droppedPaths.Length == 0)
        {
            return;
        }

        string[] filesOnly = droppedPaths.Where(File.Exists).ToArray();
        if (filesOnly.Length == 0)
        {
            SetFooterStatus("Only files can be dropped to share.");
            return;
        }

        await ShareLocalFilesAsync(filesOnly);
    }

    private void SetDragHighlight(bool active)
    {
        if (_isDragActive == active)
        {
            return;
        }

        _isDragActive = active;
        pnlDropArea.BackColor = active
            ? Color.FromArgb(38, 35, 31)
            : Color.FromArgb(27, 27, 30);
        pnlDropArea.Invalidate();
    }

    private async Task ShareLocalFilesAsync(IReadOnlyList<string> filePaths)
    {
        pnlDropArea.Enabled = false;
        _suppressAutoRefresh = true;
        lblDropTitle.Text = $"Sharing {filePaths.Count} file(s)...";
        SetFooterStatus($"Sharing {filePaths.Count} file(s)...");

        int sharedCount = 0;
        try
        {
            sharedCount = await Task.Run(async () =>
            {
                int count = 0;
                foreach (string path in filePaths)
                {
                    await _sharedFolderService.ShareLocalFileAsync(path);
                    count++;
                }
                return count;
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Error while sharing file(s):\n{ex.Message}",
                "Share Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            _suppressAutoRefresh = false;
            if (!IsDisposed && !_isShuttingDown)
            {
                pnlDropArea.Enabled = true;
                lblDropTitle.Text = "Drag & drop files here";
                RefreshSharedFilesGrid();
                SetFooterStatus(sharedCount > 0
                    ? $"Shared {sharedCount} file(s) • Available on mobile"
                    : DefaultFooterText);
            }
        }
    }

    private void OpenSelectedFile()
    {
        string? fileName = GetSelectedFileName();
        if (fileName is null || !_sharedFolderService.TryResolveSafePath(fileName, out string fullPath) || !File.Exists(fullPath))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = fullPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Unable to open \"{fileName}\":\n{ex.Message}",
                "Open File Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private string? GetSelectedFileName()
    {
        if (dgvFiles.SelectedRows.Count == 0)
        {
            return null;
        }

        return dgvFiles.SelectedRows[0].Cells[colName.Index].Value as string;
    }

    private void RefreshSharedFilesGrid()
    {
        string? previouslySelected = GetSelectedFileName();
        IReadOnlyList<SharedFileInfo> files = _sharedFolderService.ListFiles();

        dgvFiles.SuspendLayout();
        dgvFiles.Rows.Clear();

        foreach (SharedFileInfo file in files)
        {
            bool isFromMobile = string.Equals(file.Source, "mobile", StringComparison.OrdinalIgnoreCase);
            string originLabel = isFromMobile ? "Mobile" : "Laptop";

            int rowIndex = dgvFiles.Rows.Add(
                file.Name,
                originLabel,
                FormatBytes(file.SizeBytes),
                file.LastModifiedUtc.ToLocalTime().ToString("MMM d, HH:mm"));

            DataGridViewRow row = dgvFiles.Rows[rowIndex];
            row.Cells[colOrigin.Index].Style.ForeColor = isFromMobile
                ? Color.FromArgb(245, 239, 230)
                : Color.FromArgb(156, 150, 141);

            if (previouslySelected is not null &&
                string.Equals(file.Name, previouslySelected, StringComparison.OrdinalIgnoreCase))
            {
                row.Selected = true;
            }
        }

        dgvFiles.ResumeLayout();

        lblFilesHeader.Text = $"FILES ({files.Count})";
        UpdateFileActionButtons();
    }

    private void UpdateFileActionButtons()
    {
        bool hasSelection = GetSelectedFileName() is not null;
        btnOpenSelected.Enabled = hasSelection;
        btnRemoveSelected.Enabled = hasSelection;
    }

    private async Task StartServerSafeAsync()
    {
        btnToggleServer.Enabled = false;
        lblStatus.Text = "● Starting";
        lblStatus.ForeColor = Color.FromArgb(214, 199, 178);

        try
        {
            await _serverHost.StartAsync();
            RefreshConnectionUrl();
        }
        catch (Exception ex)
        {
            UpdateServerStatusUi(false);
            SetFooterStatus($"Start failed: {ex.Message}");
            MessageBox.Show(
                this,
                $"Could not start the local server on port {_serverHost.Port}.\n\n{ex.Message}",
                "Server Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed && !_isShuttingDown)
            {
                btnToggleServer.Enabled = true;
            }
        }
    }

    private async Task StopServerSafeAsync()
    {
        btnToggleServer.Enabled = false;
        lblStatus.Text = "● Stopping";
        lblStatus.ForeColor = Color.FromArgb(214, 199, 178);

        try
        {
            await _serverHost.StopAsync();
        }
        catch (Exception ex)
        {
            SetFooterStatus($"Stop error: {ex.Message}");
        }
        finally
        {
            if (!IsDisposed && !_isShuttingDown)
            {
                btnToggleServer.Enabled = true;
            }
        }
    }

    private void RefreshConnectionUrl()
    {
        string ip = NetworkHelper.GetLocalIPv4Address();
        string url = $"http://{ip}:{_serverHost.Port}";
        txtConnectionUrl.Text = url;

        Image? previousQr = picQrPreview.Image;
        picQrPreview.Image = OfflineQrCodeGenerator.RenderBitmap(
            url,
            140,
            Color.FromArgb(11, 11, 12),
            Color.FromArgb(245, 239, 230));
        previousQr?.Dispose();

        if (ip == "127.0.0.1")
        {
            SetFooterStatus("No Wi-Fi or hotspot IP detected. Connect and click Refresh.");
        }
    }

    private void UpdateServerStatusUi(bool isRunning)
    {
        if (isRunning)
        {
            lblStatus.Text = $"● Live (:{_serverHost.Port})";
            lblStatus.ForeColor = Color.FromArgb(74, 222, 128);
            btnToggleServer.Text = "Stop";
        }
        else
        {
            lblStatus.Text = "● Stopped";
            lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
            btnToggleServer.Text = "Start";
        }
    }

    private void RefreshDebounceTimer_Tick(object? sender, EventArgs e)
    {
        _refreshDebounceTimer.Stop();
        Interlocked.Exchange(ref _pendingGridRefresh, 0);
        if (!_suppressAutoRefresh)
        {
            RefreshSharedFilesGrid();
        }
    }

    private void OnFilesChanged()
    {
        if (_suppressAutoRefresh)
        {
            return;
        }

        if (Interlocked.Exchange(ref _pendingGridRefresh, 1) == 1)
        {
            return;
        }

        RunOnUiThread(() =>
        {
            _refreshDebounceTimer.Stop();
            _refreshDebounceTimer.Start();
        });
    }

    private void OnNetworkAddressChanged(object? sender, EventArgs e)
    {
        RunOnUiThread(RefreshConnectionUrl);
    }

    private void OnServerStatusChanged(bool isRunning)
    {
        RunOnUiThread(() => UpdateServerStatusUi(isRunning));
    }

    private void OnServerLogMessage(string message)
    {
        RunOnUiThread(() => SetFooterStatus(message));
    }

    private void OnSharedFolderChanged(string newPath)
    {
        RunOnUiThread(() =>
        {
            RefreshSharedFilesGrid();
            SetFooterStatus($"Folder updated • {newPath}");
        });
    }

    private void OnFileUploaded(string fileName)
    {
        RunOnUiThread(() => SetFooterStatus($"Received from mobile • {fileName}"));
    }

    private void OnFileSharedFromPc(string fileName)
    {
        RunOnUiThread(() => SetFooterStatus($"Shared from laptop • {fileName}"));
    }

    private void OnFileDownloaded(string fileName)
    {
        RunOnUiThread(() => SetFooterStatus($"Sent to mobile • {fileName}"));
    }

    private void SetFooterStatus(string text)
    {
        lblFooterStatus.Text = text;
    }

    private void RunOnUiThread(Action action)
    {
        if (IsDisposed || Disposing)
        {
            return;
        }

        try
        {
            if (InvokeRequired)
            {
                BeginInvoke(action);
            }
            else
            {
                action();
            }
        }
        catch (ObjectDisposedException)
        {
            // Form closed while background callback was in flight.
        }
        catch (InvalidOperationException)
        {
            // Window handle not yet created or already destroyed.
        }
    }

    private void UnsubscribeEvents()
    {
        _serverHost.StatusChanged -= OnServerStatusChanged;
        _serverHost.LogMessage -= OnServerLogMessage;
        _sharedFolderService.SharedFolderChanged -= OnSharedFolderChanged;
        _sharedFolderService.FileUploaded -= OnFileUploaded;
        _sharedFolderService.FileSharedFromPc -= OnFileSharedFromPc;
        _sharedFolderService.FileDownloaded -= OnFileDownloaded;
        _sharedFolderService.FilesChanged -= OnFilesChanged;
        NetworkChange.NetworkAddressChanged -= OnNetworkAddressChanged;
    }

    private static Icon CreateAppIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using Graphics g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(11, 11, 12));

        using var borderPen = new Pen(Color.FromArgb(63, 63, 70), 2f);
        g.DrawRectangle(borderPen, 1, 1, 29, 29);

        using var creamPen = new Pen(Color.FromArgb(245, 239, 230), 2.5f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        using var sandPen = new Pen(Color.FromArgb(214, 199, 178), 2.5f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        // Right arrow (top)
        g.DrawLine(creamPen, 7, 11, 23, 11);
        g.DrawLine(creamPen, 19, 7, 24, 11);
        g.DrawLine(creamPen, 19, 15, 24, 11);

        // Left arrow (bottom)
        g.DrawLine(sandPen, 25, 21, 9, 21);
        g.DrawLine(sandPen, 13, 17, 8, 21);
        g.DrawLine(sandPen, 13, 25, 8, 21);

        return Icon.FromHandle(bmp.GetHicon());
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes <= 0)
        {
            return "0 B";
        }

        string[] units = ["B", "KB", "MB", "GB", "TB"];
        int order = (int)Math.Min(Math.Floor(Math.Log(bytes, 1024)), units.Length - 1);
        double value = bytes / Math.Pow(1024, order);
        return order == 0
            ? $"{value:0} {units[order]}"
            : $"{value:0.#} {units[order]}";
    }
}
