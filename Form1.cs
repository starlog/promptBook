using PromptBook.Models;
using PromptBook.Services;

namespace PromptBook;

public partial class Form1 : Form
{
    private readonly DatabaseService _dbService;
    private readonly MetadataExtractorService _metadataService;
    private PromptRecord? _currentRecord;
    private bool _isEditing = false;

    public Form1()
    {
        InitializeComponent();
        _dbService = new DatabaseService();
        _metadataService = new MetadataExtractorService();
        SetupUI();
        LoadRecords();
    }

    private void SetupUI()
    {
        this.Text = "PromptBook - ComfyUI Prompt Manager";
        this.Size = new Size(1500, 800);
        this.MinimumSize = new Size(900, 600);
        this.AllowDrop = true;
        this.DragEnter += Form1_DragEnter;
        this.DragDrop += Form1_DragDrop;

        // Set form icon
        var iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
        if (File.Exists(iconPath))
        {
            this.Icon = new Icon(iconPath);
        }

        // Main layout
        mainSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            Panel1MinSize = 300
        };
        this.Load += (s, e) => mainSplit.SplitterDistance = 400;

        // Left panel - List and Search
        var leftPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

        var searchPanel = new Panel { Dock = DockStyle.Top, Height = 40 };
        txtSearch = new TextBox
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Search title or prompt...",
            Font = new Font("Segoe UI", 10)
        };
        txtSearch.TextChanged += TxtSearch_TextChanged;
        searchPanel.Controls.Add(txtSearch);

        var lblDropHint = new Label
        {
            Dock = DockStyle.Top,
            Height = 50,
            Text = "Drop image here to add",
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(240, 240, 245),
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 9),
            BorderStyle = BorderStyle.FixedSingle
        };

        lstRecords = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10),
            IntegralHeight = false
        };
        lstRecords.SelectedIndexChanged += LstRecords_SelectedIndexChanged;

        leftPanel.Controls.Add(lstRecords);
        leftPanel.Controls.Add(lblDropHint);
        leftPanel.Controls.Add(searchPanel);
        mainSplit.Panel1.Controls.Add(leftPanel);

        // Right panel - Details
        var rightPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

        // Toolbar
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 40 };
        btnEdit = new Button { Text = "Edit", AutoSize = true, MinimumSize = new Size(75, 28), Location = new Point(0, 5) };
        btnSave = new Button { Text = "Save", AutoSize = true, MinimumSize = new Size(75, 28), Location = new Point(85, 5), Enabled = false };
        btnDelete = new Button { Text = "Delete", AutoSize = true, MinimumSize = new Size(75, 28), Location = new Point(170, 5) };
        btnCopyPrompt = new Button { Text = "Copy Prompt", AutoSize = true, MinimumSize = new Size(100, 28), Location = new Point(260, 5) };
        btnTogglePreview = new Button { Text = "Hide Preview", AutoSize = true, MinimumSize = new Size(100, 28), Location = new Point(380, 5) };

        btnEdit.Click += BtnEdit_Click;
        btnSave.Click += BtnSave_Click;
        btnDelete.Click += BtnDelete_Click;
        btnCopyPrompt.Click += BtnCopyPrompt_Click;
        btnTogglePreview.Click += BtnTogglePreview_Click;

        toolbar.Controls.AddRange(new Control[] { btnEdit, btnSave, btnDelete, btnCopyPrompt, btnTogglePreview });

        // Title
        var titlePanel = new Panel { Dock = DockStyle.Top, Height = 35 };
        var lblTitle = new Label { Text = "Title:", Width = 50, Location = new Point(0, 8) };
        txtTitle = new TextBox
        {
            Location = new Point(55, 5),
            Width = 800,
            Font = new Font("Segoe UI", 10),
            ReadOnly = true
        };
        titlePanel.Controls.Add(lblTitle);
        titlePanel.Controls.Add(txtTitle);

        // Info panel
        var infoPanel = new Panel { Dock = DockStyle.Top, Height = 80 };
        var lblModel = new Label { Text = "Model:", Location = new Point(0, 5), Width = 50 };
        txtModel = new TextBox { Location = new Point(55, 2), Width = 480, ReadOnly = true };
        var lblSeed = new Label { Text = "Seed:", Location = new Point(0, 30), Width = 50 };
        txtSeed = new TextBox { Location = new Point(55, 27), Width = 200, ReadOnly = true };
        var lblSampler = new Label { Text = "Sampler:", Location = new Point(0, 55), Width = 55 };
        txtSampler = new TextBox { Location = new Point(55, 52), Width = 150, ReadOnly = true };
        var lblScheduler = new Label { Text = "Scheduler:", Location = new Point(210, 55), Width = 65 };
        txtScheduler = new TextBox { Location = new Point(280, 52), Width = 150, ReadOnly = true };

        infoPanel.Controls.AddRange(new Control[] { lblModel, txtModel, lblSeed, txtSeed, lblSampler, txtSampler, lblScheduler, txtScheduler });

        // Tabs
        tabControl = new TabControl { Dock = DockStyle.Fill };

        // Prompt tab
        var promptTab = new TabPage("Prompt");
        txtPrompt = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Both,
            Font = new Font("Consolas", 10),
            ReadOnly = true
        };
        promptTab.Controls.Add(txtPrompt);

        // Raw JSON tab
        var jsonTab = new TabPage("Raw JSON");
        txtRawJson = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Both,
            Font = new Font("Consolas", 9),
            ReadOnly = true
        };
        jsonTab.Controls.Add(txtRawJson);

        // Workflow tab
        var workflowTab = new TabPage("Workflow");
        txtWorkflow = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Both,
            Font = new Font("Consolas", 9),
            ReadOnly = true
        };
        workflowTab.Controls.Add(txtWorkflow);

        tabControl.TabPages.AddRange(new TabPage[] { promptTab, jsonTab, workflowTab });

        // Thumbnail panel
        thumbPanel = new Panel { Dock = DockStyle.Right, Width = 480, Padding = new Padding(5) };
        picThumbnail = new PictureBox
        {
            Dock = DockStyle.Top,
            Height = 450,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle
        };
        lblFileName = new Label
        {
            Dock = DockStyle.Top,
            Height = 40,
            TextAlign = ContentAlignment.TopCenter,
            Font = new Font("Segoe UI", 8)
        };
        thumbPanel.Controls.Add(lblFileName);
        thumbPanel.Controls.Add(picThumbnail);

        rightPanel.Controls.Add(tabControl);
        rightPanel.Controls.Add(thumbPanel);
        rightPanel.Controls.Add(infoPanel);
        rightPanel.Controls.Add(titlePanel);
        rightPanel.Controls.Add(toolbar);
        mainSplit.Panel2.Controls.Add(rightPanel);

        this.Controls.Add(mainSplit);
    }

    private void LoadRecords(string? searchKeyword = null)
    {
        var records = string.IsNullOrWhiteSpace(searchKeyword)
            ? _dbService.GetAll()
            : _dbService.Search(searchKeyword);

        lstRecords.DataSource = null;
        lstRecords.DataSource = records;
        lstRecords.DisplayMember = nameof(PromptRecord.Title);

        if (records.Count > 0)
            lstRecords.SelectedIndex = 0;
        else
            ClearDetails();
    }

    private void Form1_DragEnter(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
        {
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0)
            {
                var ext = Path.GetExtension(files[0]).ToLower();
                if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".webp")
                {
                    e.Effect = DragDropEffects.Copy;
                    return;
                }
            }
        }
        e.Effect = DragDropEffects.None;
    }

    private void Form1_DragDrop(object? sender, DragEventArgs e)
    {
        var files = e.Data?.GetData(DataFormats.FileDrop) as string[];
        if (files != null && files.Length > 0)
        {
            ProcessDroppedFile(files[0]);
        }
    }

    private void ProcessDroppedFile(string filePath)
    {
        try
        {
            var record = _metadataService.ExtractFromImage(filePath);
            record.Title = Path.GetFileNameWithoutExtension(filePath);
            record.Id = _dbService.Insert(record);

            LoadRecords();

            // Select the new record
            for (int i = 0; i < lstRecords.Items.Count; i++)
            {
                if (lstRecords.Items[i] is PromptRecord r && r.Id == record.Id)
                {
                    lstRecords.SelectedIndex = i;
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error processing image: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LstRecords_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (lstRecords.SelectedItem is PromptRecord record)
        {
            DisplayRecord(record);
        }
    }

    private void DisplayRecord(PromptRecord record)
    {
        _currentRecord = record;
        txtTitle.Text = record.Title;
        txtPrompt.Text = record.Prompt;
        txtModel.Text = record.ModelName;
        txtSeed.Text = record.Seed;
        txtSampler.Text = record.Sampler;
        txtScheduler.Text = record.Scheduler;
        txtRawJson.Text = record.RawPromptJson;
        txtWorkflow.Text = record.WorkflowJson;
        lblFileName.Text = record.OriginalFileName;

        if (record.Thumbnail != null && record.Thumbnail.Length > 0)
        {
            using var ms = new MemoryStream(record.Thumbnail);
            picThumbnail.Image?.Dispose();
            picThumbnail.Image = Image.FromStream(ms);
        }
        else
        {
            picThumbnail.Image = null;
        }

        SetEditMode(false);
    }

    private void ClearDetails()
    {
        _currentRecord = null;
        txtTitle.Text = "";
        txtPrompt.Text = "";
        txtModel.Text = "";
        txtSeed.Text = "";
        txtSampler.Text = "";
        txtScheduler.Text = "";
        txtRawJson.Text = "";
        txtWorkflow.Text = "";
        lblFileName.Text = "";
        picThumbnail.Image = null;
    }

    private void TxtSearch_TextChanged(object? sender, EventArgs e)
    {
        LoadRecords(txtSearch.Text);
    }

    private void BtnEdit_Click(object? sender, EventArgs e)
    {
        if (_currentRecord != null)
        {
            SetEditMode(true);
        }
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (_currentRecord != null)
        {
            _currentRecord.Title = txtTitle.Text;
            _currentRecord.Prompt = txtPrompt.Text;
            _currentRecord.ModelName = txtModel.Text;
            _currentRecord.Seed = txtSeed.Text;
            _currentRecord.Sampler = txtSampler.Text;
            _currentRecord.Scheduler = txtScheduler.Text;

            _dbService.Update(_currentRecord);
            LoadRecords(txtSearch.Text);
            SetEditMode(false);
            MessageBox.Show("Saved!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_currentRecord != null)
        {
            var result = MessageBox.Show($"Delete '{_currentRecord.Title}'?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                _dbService.Delete(_currentRecord.Id);
                LoadRecords(txtSearch.Text);
            }
        }
    }

    private void BtnCopyPrompt_Click(object? sender, EventArgs e)
    {
        if (!string.IsNullOrEmpty(txtPrompt.Text))
        {
            Clipboard.SetText(txtPrompt.Text.Replace("\r\n", "\n"));
            var originalColor = btnCopyPrompt.BackColor;
            btnCopyPrompt.BackColor = Color.LightGreen;
            Task.Delay(1500).ContinueWith(_ =>
            {
                if (!this.IsDisposed)
                {
                    this.BeginInvoke(() => btnCopyPrompt.BackColor = originalColor);
                }
            });
        }
    }

    private void SetEditMode(bool editing)
    {
        _isEditing = editing;
        txtTitle.ReadOnly = !editing;
        txtPrompt.ReadOnly = !editing;
        txtModel.ReadOnly = !editing;
        txtSeed.ReadOnly = !editing;
        txtSampler.ReadOnly = !editing;
        txtScheduler.ReadOnly = !editing;
        btnSave.Enabled = editing;
        btnEdit.Enabled = !editing;

        if (editing)
        {
            txtTitle.BackColor = Color.LightYellow;
            txtPrompt.BackColor = Color.LightYellow;
        }
        else
        {
            txtTitle.BackColor = SystemColors.Window;
            txtPrompt.BackColor = SystemColors.Window;
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _dbService.Dispose();
        base.OnFormClosed(e);
    }

    private void BtnTogglePreview_Click(object? sender, EventArgs e)
    {
        thumbPanel.Visible = !thumbPanel.Visible;
        btnTogglePreview.Text = thumbPanel.Visible ? "Hide Preview" : "Show Preview";
    }

    // UI Controls
    private TextBox txtSearch = null!;
    private ListBox lstRecords = null!;
    private TextBox txtTitle = null!;
    private TextBox txtPrompt = null!;
    private TextBox txtModel = null!;
    private TextBox txtSeed = null!;
    private TextBox txtSampler = null!;
    private TextBox txtScheduler = null!;
    private TextBox txtRawJson = null!;
    private TextBox txtWorkflow = null!;
    private PictureBox picThumbnail = null!;
    private Label lblFileName = null!;
    private TabControl tabControl = null!;
    private Panel thumbPanel = null!;
    private SplitContainer mainSplit = null!;
    private Button btnEdit = null!;
    private Button btnSave = null!;
    private Button btnDelete = null!;
    private Button btnCopyPrompt = null!;
    private Button btnTogglePreview = null!;
}
