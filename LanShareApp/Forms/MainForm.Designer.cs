#nullable enable

namespace LanShareApp.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer? components = null;

    private Panel pnlHeader = null!;
    private Label lblTitle = null!;
    private Label lblStatus = null!;
    private Button btnRefreshAll = null!;
    private Button btnToggleServer = null!;

    private Panel pnlConnection = null!;
    private Label lblUrlHeader = null!;
    private TextBox txtConnectionUrl = null!;
    private Button btnCopyUrl = null!;
    private Button btnShowQr = null!;
    private PictureBox picQrPreview = null!;

    private Panel pnlDropZone = null!;
    private Label lblDropHeader = null!;
    private LinkLabel lnkOpenFolder = null!;
    private LinkLabel lnkChangeFolder = null!;
    private Panel pnlDropArea = null!;
    private Label lblDropTitle = null!;
    private Label lblDropSub = null!;

    private Panel pnlSharedFiles = null!;
    private Label lblFilesHeader = null!;
    private Button btnOpenSelected = null!;
    private Button btnRemoveSelected = null!;
    private DataGridView dgvFiles = null!;
    private DataGridViewTextBoxColumn colName = null!;
    private DataGridViewTextBoxColumn colOrigin = null!;
    private DataGridViewTextBoxColumn colSize = null!;
    private DataGridViewTextBoxColumn colModified = null!;

    private Label lblFooterStatus = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblStatus = new Label();
        btnRefreshAll = new Button();
        btnToggleServer = new Button();

        pnlConnection = new Panel();
        lblUrlHeader = new Label();
        txtConnectionUrl = new TextBox();
        btnCopyUrl = new Button();
        btnShowQr = new Button();
        picQrPreview = new PictureBox();

        pnlDropZone = new Panel();
        lblDropHeader = new Label();
        lnkOpenFolder = new LinkLabel();
        lnkChangeFolder = new LinkLabel();
        pnlDropArea = new Panel();
        lblDropTitle = new Label();
        lblDropSub = new Label();

        pnlSharedFiles = new Panel();
        lblFilesHeader = new Label();
        btnOpenSelected = new Button();
        btnRemoveSelected = new Button();
        dgvFiles = new DataGridView();
        colName = new DataGridViewTextBoxColumn();
        colOrigin = new DataGridViewTextBoxColumn();
        colSize = new DataGridViewTextBoxColumn();
        colModified = new DataGridViewTextBoxColumn();

        lblFooterStatus = new Label();

        pnlHeader.SuspendLayout();
        pnlConnection.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)picQrPreview).BeginInit();
        pnlDropZone.SuspendLayout();
        pnlDropArea.SuspendLayout();
        pnlSharedFiles.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvFiles).BeginInit();
        SuspendLayout();

        // 
        // pnlHeader
        // 
        pnlHeader.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        pnlHeader.BackColor = Color.FromArgb(11, 11, 12);
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblStatus);
        pnlHeader.Controls.Add(btnRefreshAll);
        pnlHeader.Controls.Add(btnToggleServer);
        pnlHeader.Location = new Point(24, 18);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(652, 42);
        pnlHeader.TabIndex = 0;

        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI Semibold", 16.5F, FontStyle.Bold, GraphicsUnit.Point);
        lblTitle.ForeColor = Color.FromArgb(245, 239, 230);
        lblTitle.Location = new Point(0, 4);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(116, 30);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "LAN Share";

        // 
        // lblStatus
        // 
        lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblStatus.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
        lblStatus.ForeColor = Color.FromArgb(214, 199, 178);
        lblStatus.Location = new Point(320, 9);
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(156, 24);
        lblStatus.TabIndex = 1;
        lblStatus.Text = "● Starting";
        lblStatus.TextAlign = ContentAlignment.MiddleRight;

        // 
        // btnRefreshAll
        // 
        btnRefreshAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRefreshAll.BackColor = Color.FromArgb(27, 27, 30);
        btnRefreshAll.Cursor = Cursors.Hand;
        btnRefreshAll.FlatAppearance.BorderColor = Color.FromArgb(46, 46, 51);
        btnRefreshAll.FlatAppearance.MouseOverBackColor = Color.FromArgb(38, 38, 42);
        btnRefreshAll.FlatStyle = FlatStyle.Flat;
        btnRefreshAll.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        btnRefreshAll.ForeColor = Color.FromArgb(245, 239, 230);
        btnRefreshAll.Location = new Point(486, 5);
        btnRefreshAll.Name = "btnRefreshAll";
        btnRefreshAll.Size = new Size(78, 32);
        btnRefreshAll.TabIndex = 2;
        btnRefreshAll.Text = "Refresh";
        btnRefreshAll.UseVisualStyleBackColor = false;
        btnRefreshAll.Click += btnRefreshAll_Click;

        // 
        // btnToggleServer
        // 
        btnToggleServer.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnToggleServer.BackColor = Color.FromArgb(27, 27, 30);
        btnToggleServer.Cursor = Cursors.Hand;
        btnToggleServer.FlatAppearance.BorderColor = Color.FromArgb(46, 46, 51);
        btnToggleServer.FlatAppearance.MouseOverBackColor = Color.FromArgb(38, 38, 42);
        btnToggleServer.FlatStyle = FlatStyle.Flat;
        btnToggleServer.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
        btnToggleServer.ForeColor = Color.FromArgb(245, 239, 230);
        btnToggleServer.Location = new Point(572, 5);
        btnToggleServer.Name = "btnToggleServer";
        btnToggleServer.Size = new Size(80, 32);
        btnToggleServer.TabIndex = 3;
        btnToggleServer.Text = "Stop";
        btnToggleServer.UseVisualStyleBackColor = false;
        btnToggleServer.Click += btnToggleServer_Click;

        // 
        // pnlConnection
        // 
        pnlConnection.AllowDrop = true;
        pnlConnection.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        pnlConnection.BackColor = Color.FromArgb(20, 20, 22);
        pnlConnection.Controls.Add(lblUrlHeader);
        pnlConnection.Controls.Add(txtConnectionUrl);
        pnlConnection.Controls.Add(btnCopyUrl);
        pnlConnection.Controls.Add(btnShowQr);
        pnlConnection.Controls.Add(picQrPreview);
        pnlConnection.Location = new Point(24, 70);
        pnlConnection.Name = "pnlConnection";
        pnlConnection.Size = new Size(652, 92);
        pnlConnection.TabIndex = 1;
        pnlConnection.DragEnter += MainForm_DragEnter;
        pnlConnection.DragDrop += MainForm_DragDrop;

        // 
        // lblUrlHeader
        // 
        lblUrlHeader.AutoSize = true;
        lblUrlHeader.Font = new Font("Segoe UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
        lblUrlHeader.ForeColor = Color.FromArgb(156, 150, 141);
        lblUrlHeader.Location = new Point(16, 13);
        lblUrlHeader.Name = "lblUrlHeader";
        lblUrlHeader.Size = new Size(106, 13);
        lblUrlHeader.TabIndex = 0;
        lblUrlHeader.Text = "CONNECT MOBILE";

        // 
        // txtConnectionUrl
        // 
        txtConnectionUrl.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtConnectionUrl.BackColor = Color.FromArgb(27, 27, 30);
        txtConnectionUrl.BorderStyle = BorderStyle.FixedSingle;
        txtConnectionUrl.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold, GraphicsUnit.Point);
        txtConnectionUrl.ForeColor = Color.FromArgb(245, 239, 230);
        txtConnectionUrl.Location = new Point(16, 36);
        txtConnectionUrl.Name = "txtConnectionUrl";
        txtConnectionUrl.ReadOnly = true;
        txtConnectionUrl.Size = new Size(388, 29);
        txtConnectionUrl.TabIndex = 1;
        txtConnectionUrl.Text = "http://127.0.0.1:5050";

        // 
        // btnCopyUrl
        // 
        btnCopyUrl.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnCopyUrl.BackColor = Color.FromArgb(245, 239, 230);
        btnCopyUrl.Cursor = Cursors.Hand;
        btnCopyUrl.FlatAppearance.BorderSize = 0;
        btnCopyUrl.FlatAppearance.MouseOverBackColor = Color.FromArgb(229, 219, 204);
        btnCopyUrl.FlatStyle = FlatStyle.Flat;
        btnCopyUrl.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
        btnCopyUrl.ForeColor = Color.FromArgb(11, 11, 12);
        btnCopyUrl.Location = new Point(412, 35);
        btnCopyUrl.Name = "btnCopyUrl";
        btnCopyUrl.Size = new Size(68, 31);
        btnCopyUrl.TabIndex = 2;
        btnCopyUrl.Text = "Copy";
        btnCopyUrl.UseVisualStyleBackColor = false;
        btnCopyUrl.Click += btnCopyUrl_Click;

        // 
        // btnShowQr
        // 
        btnShowQr.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnShowQr.BackColor = Color.FromArgb(27, 27, 30);
        btnShowQr.Cursor = Cursors.Hand;
        btnShowQr.FlatAppearance.BorderColor = Color.FromArgb(46, 46, 51);
        btnShowQr.FlatAppearance.MouseOverBackColor = Color.FromArgb(38, 38, 42);
        btnShowQr.FlatStyle = FlatStyle.Flat;
        btnShowQr.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
        btnShowQr.ForeColor = Color.FromArgb(245, 239, 230);
        btnShowQr.Location = new Point(486, 35);
        btnShowQr.Name = "btnShowQr";
        btnShowQr.Size = new Size(68, 31);
        btnShowQr.TabIndex = 3;
        btnShowQr.Text = "QR";
        btnShowQr.UseVisualStyleBackColor = false;
        btnShowQr.Click += btnShowQr_Click;

        // 
        // picQrPreview
        // 
        picQrPreview.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        picQrPreview.BackColor = Color.FromArgb(245, 239, 230);
        picQrPreview.Cursor = Cursors.Hand;
        picQrPreview.Location = new Point(566, 11);
        picQrPreview.Name = "picQrPreview";
        picQrPreview.Size = new Size(70, 70);
        picQrPreview.SizeMode = PictureBoxSizeMode.Zoom;
        picQrPreview.TabIndex = 4;
        picQrPreview.TabStop = false;
        picQrPreview.Click += btnShowQr_Click;

        // 
        // pnlDropZone
        // 
        pnlDropZone.AllowDrop = true;
        pnlDropZone.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        pnlDropZone.BackColor = Color.FromArgb(20, 20, 22);
        pnlDropZone.Controls.Add(lblDropHeader);
        pnlDropZone.Controls.Add(lnkOpenFolder);
        pnlDropZone.Controls.Add(lnkChangeFolder);
        pnlDropZone.Controls.Add(pnlDropArea);
        pnlDropZone.Location = new Point(24, 172);
        pnlDropZone.Name = "pnlDropZone";
        pnlDropZone.Size = new Size(652, 110);
        pnlDropZone.TabIndex = 2;
        pnlDropZone.DragEnter += pnlDropArea_DragEnter;
        pnlDropZone.DragLeave += pnlDropArea_DragLeave;
        pnlDropZone.DragDrop += MainForm_DragDrop;

        // 
        // lblDropHeader
        // 
        lblDropHeader.AutoSize = true;
        lblDropHeader.Font = new Font("Segoe UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
        lblDropHeader.ForeColor = Color.FromArgb(156, 150, 141);
        lblDropHeader.Location = new Point(16, 10);
        lblDropHeader.Name = "lblDropHeader";
        lblDropHeader.Size = new Size(106, 13);
        lblDropHeader.TabIndex = 0;
        lblDropHeader.Text = "SHARE TO MOBILE";

        // 
        // lnkOpenFolder
        // 
        lnkOpenFolder.ActiveLinkColor = Color.FromArgb(245, 239, 230);
        lnkOpenFolder.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lnkOpenFolder.AutoSize = true;
        lnkOpenFolder.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
        lnkOpenFolder.LinkBehavior = LinkBehavior.HoverUnderline;
        lnkOpenFolder.LinkColor = Color.FromArgb(156, 150, 141);
        lnkOpenFolder.Location = new Point(468, 9);
        lnkOpenFolder.Name = "lnkOpenFolder";
        lnkOpenFolder.Size = new Size(72, 13);
        lnkOpenFolder.TabIndex = 1;
        lnkOpenFolder.TabStop = true;
        lnkOpenFolder.Text = "Open Folder";
        lnkOpenFolder.VisitedLinkColor = Color.FromArgb(156, 150, 141);
        lnkOpenFolder.LinkClicked += lnkOpenFolder_LinkClicked;

        // 
        // lnkChangeFolder
        // 
        lnkChangeFolder.ActiveLinkColor = Color.FromArgb(245, 239, 230);
        lnkChangeFolder.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lnkChangeFolder.AutoSize = true;
        lnkChangeFolder.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
        lnkChangeFolder.LinkBehavior = LinkBehavior.HoverUnderline;
        lnkChangeFolder.LinkColor = Color.FromArgb(156, 150, 141);
        lnkChangeFolder.Location = new Point(550, 9);
        lnkChangeFolder.Name = "lnkChangeFolder";
        lnkChangeFolder.Size = new Size(86, 13);
        lnkChangeFolder.TabIndex = 2;
        lnkChangeFolder.TabStop = true;
        lnkChangeFolder.Text = "Change Folder";
        lnkChangeFolder.VisitedLinkColor = Color.FromArgb(156, 150, 141);
        lnkChangeFolder.LinkClicked += lnkChangeFolder_LinkClicked;

        // 
        // pnlDropArea
        // 
        pnlDropArea.AllowDrop = true;
        pnlDropArea.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        pnlDropArea.BackColor = Color.FromArgb(27, 27, 30);
        pnlDropArea.Controls.Add(lblDropTitle);
        pnlDropArea.Controls.Add(lblDropSub);
        pnlDropArea.Cursor = Cursors.Hand;
        pnlDropArea.Location = new Point(16, 32);
        pnlDropArea.Name = "pnlDropArea";
        pnlDropArea.Size = new Size(620, 64);
        pnlDropArea.TabIndex = 3;
        pnlDropArea.Paint += pnlDropArea_Paint;
        pnlDropArea.Click += pnlDropArea_Click;
        pnlDropArea.DragEnter += pnlDropArea_DragEnter;
        pnlDropArea.DragLeave += pnlDropArea_DragLeave;
        pnlDropArea.DragDrop += MainForm_DragDrop;

        // 
        // lblDropTitle
        // 
        lblDropTitle.AllowDrop = true;
        lblDropTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblDropTitle.BackColor = Color.Transparent;
        lblDropTitle.Cursor = Cursors.Hand;
        lblDropTitle.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
        lblDropTitle.ForeColor = Color.FromArgb(245, 239, 230);
        lblDropTitle.Location = new Point(12, 11);
        lblDropTitle.Name = "lblDropTitle";
        lblDropTitle.Size = new Size(596, 22);
        lblDropTitle.TabIndex = 0;
        lblDropTitle.Text = "Drag & drop files here";
        lblDropTitle.TextAlign = ContentAlignment.MiddleCenter;
        lblDropTitle.Click += pnlDropArea_Click;
        lblDropTitle.DragEnter += pnlDropArea_DragEnter;
        lblDropTitle.DragLeave += pnlDropArea_DragLeave;
        lblDropTitle.DragDrop += MainForm_DragDrop;

        // 
        // lblDropSub
        // 
        lblDropSub.AllowDrop = true;
        lblDropSub.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblDropSub.BackColor = Color.Transparent;
        lblDropSub.Cursor = Cursors.Hand;
        lblDropSub.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        lblDropSub.ForeColor = Color.FromArgb(156, 150, 141);
        lblDropSub.Location = new Point(12, 34);
        lblDropSub.Name = "lblDropSub";
        lblDropSub.Size = new Size(596, 18);
        lblDropSub.TabIndex = 1;
        lblDropSub.Text = "or click here to browse files from your laptop";
        lblDropSub.TextAlign = ContentAlignment.MiddleCenter;
        lblDropSub.Click += pnlDropArea_Click;
        lblDropSub.DragEnter += pnlDropArea_DragEnter;
        lblDropSub.DragLeave += pnlDropArea_DragLeave;
        lblDropSub.DragDrop += MainForm_DragDrop;

        // 
        // pnlSharedFiles
        // 
        pnlSharedFiles.AllowDrop = true;
        pnlSharedFiles.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        pnlSharedFiles.BackColor = Color.FromArgb(20, 20, 22);
        pnlSharedFiles.Controls.Add(lblFilesHeader);
        pnlSharedFiles.Controls.Add(btnOpenSelected);
        pnlSharedFiles.Controls.Add(btnRemoveSelected);
        pnlSharedFiles.Controls.Add(dgvFiles);
        pnlSharedFiles.Location = new Point(24, 292);
        pnlSharedFiles.Name = "pnlSharedFiles";
        pnlSharedFiles.Size = new Size(652, 274);
        pnlSharedFiles.TabIndex = 3;
        pnlSharedFiles.DragEnter += MainForm_DragEnter;
        pnlSharedFiles.DragDrop += MainForm_DragDrop;

        // 
        // lblFilesHeader
        // 
        lblFilesHeader.AutoSize = true;
        lblFilesHeader.Font = new Font("Segoe UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
        lblFilesHeader.ForeColor = Color.FromArgb(156, 150, 141);
        lblFilesHeader.Location = new Point(16, 16);
        lblFilesHeader.Name = "lblFilesHeader";
        lblFilesHeader.Size = new Size(56, 13);
        lblFilesHeader.TabIndex = 0;
        lblFilesHeader.Text = "FILES (0)";

        // 
        // btnOpenSelected
        // 
        btnOpenSelected.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnOpenSelected.BackColor = Color.FromArgb(27, 27, 30);
        btnOpenSelected.Cursor = Cursors.Hand;
        btnOpenSelected.Enabled = false;
        btnOpenSelected.FlatAppearance.BorderColor = Color.FromArgb(46, 46, 51);
        btnOpenSelected.FlatAppearance.MouseOverBackColor = Color.FromArgb(38, 38, 42);
        btnOpenSelected.FlatStyle = FlatStyle.Flat;
        btnOpenSelected.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        btnOpenSelected.ForeColor = Color.FromArgb(245, 239, 230);
        btnOpenSelected.Location = new Point(476, 10);
        btnOpenSelected.Name = "btnOpenSelected";
        btnOpenSelected.Size = new Size(74, 30);
        btnOpenSelected.TabIndex = 1;
        btnOpenSelected.Text = "Open";
        btnOpenSelected.UseVisualStyleBackColor = false;
        btnOpenSelected.Click += btnOpenSelected_Click;

        // 
        // btnRemoveSelected
        // 
        btnRemoveSelected.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRemoveSelected.BackColor = Color.FromArgb(27, 27, 30);
        btnRemoveSelected.Cursor = Cursors.Hand;
        btnRemoveSelected.Enabled = false;
        btnRemoveSelected.FlatAppearance.BorderColor = Color.FromArgb(46, 46, 51);
        btnRemoveSelected.FlatAppearance.MouseOverBackColor = Color.FromArgb(48, 28, 28);
        btnRemoveSelected.FlatStyle = FlatStyle.Flat;
        btnRemoveSelected.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        btnRemoveSelected.ForeColor = Color.FromArgb(248, 113, 113);
        btnRemoveSelected.Location = new Point(558, 10);
        btnRemoveSelected.Name = "btnRemoveSelected";
        btnRemoveSelected.Size = new Size(78, 30);
        btnRemoveSelected.TabIndex = 2;
        btnRemoveSelected.Text = "Remove";
        btnRemoveSelected.UseVisualStyleBackColor = false;
        btnRemoveSelected.Click += btnRemoveSelected_Click;

        // 
        // dgvFiles
        // 
        dgvFiles.AllowDrop = true;
        dgvFiles.AllowUserToAddRows = false;
        dgvFiles.AllowUserToDeleteRows = false;
        dgvFiles.AllowUserToResizeRows = false;
        dgvFiles.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        dgvFiles.BackgroundColor = Color.FromArgb(11, 11, 12);
        dgvFiles.BorderStyle = BorderStyle.None;
        dgvFiles.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        dgvFiles.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        dgvFiles.ColumnHeadersHeight = 32;
        dgvFiles.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        dgvFiles.Columns.AddRange(colName, colOrigin, colSize, colModified);
        dgvFiles.EnableHeadersVisualStyles = false;
        dgvFiles.GridColor = Color.FromArgb(30, 30, 34);
        dgvFiles.Location = new Point(16, 50);
        dgvFiles.MultiSelect = false;
        dgvFiles.Name = "dgvFiles";
        dgvFiles.ReadOnly = true;
        dgvFiles.RowHeadersVisible = false;
        dgvFiles.RowTemplate.Height = 32;
        dgvFiles.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvFiles.Size = new Size(620, 208);
        dgvFiles.TabIndex = 3;
        dgvFiles.SelectionChanged += dgvFiles_SelectionChanged;
        dgvFiles.CellDoubleClick += dgvFiles_CellDoubleClick;
        dgvFiles.DragEnter += MainForm_DragEnter;
        dgvFiles.DragDrop += MainForm_DragDrop;

        // 
        // colName
        // 
        colName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        colName.HeaderText = "File";
        colName.MinimumWidth = 160;
        colName.Name = "colName";
        colName.ReadOnly = true;

        // 
        // colOrigin
        // 
        colOrigin.HeaderText = "From";
        colOrigin.Name = "colOrigin";
        colOrigin.ReadOnly = true;
        colOrigin.Width = 96;

        // 
        // colSize
        // 
        colSize.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        colSize.HeaderText = "Size";
        colSize.Name = "colSize";
        colSize.ReadOnly = true;
        colSize.Width = 86;

        // 
        // colModified
        // 
        colModified.HeaderText = "Time";
        colModified.Name = "colModified";
        colModified.ReadOnly = true;
        colModified.Width = 122;

        // 
        // lblFooterStatus
        // 
        lblFooterStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lblFooterStatus.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        lblFooterStatus.ForeColor = Color.FromArgb(156, 150, 141);
        lblFooterStatus.Location = new Point(24, 574);
        lblFooterStatus.Name = "lblFooterStatus";
        lblFooterStatus.Size = new Size(652, 20);
        lblFooterStatus.TabIndex = 4;
        lblFooterStatus.Text = "Scan QR or open address on phone • Double-click a received file to open";

        // 
        // MainForm
        // 
        AllowDrop = true;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(11, 11, 12);
        ClientSize = new Size(700, 608);
        Controls.Add(lblFooterStatus);
        Controls.Add(pnlSharedFiles);
        Controls.Add(pnlDropZone);
        Controls.Add(pnlConnection);
        Controls.Add(pnlHeader);
        ForeColor = Color.FromArgb(245, 239, 230);
        MinimumSize = new Size(600, 520);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "LAN Share";
        Shown += MainForm_Shown;
        FormClosing += MainForm_FormClosing;
        DragEnter += MainForm_DragEnter;
        DragDrop += MainForm_DragDrop;

        pnlHeader.ResumeLayout(false);
        pnlHeader.PerformLayout();
        pnlConnection.ResumeLayout(false);
        pnlConnection.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)picQrPreview).EndInit();
        pnlDropZone.ResumeLayout(false);
        pnlDropZone.PerformLayout();
        pnlDropArea.ResumeLayout(false);
        pnlSharedFiles.ResumeLayout(false);
        pnlSharedFiles.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)dgvFiles).EndInit();
        ResumeLayout(false);
    }
}
