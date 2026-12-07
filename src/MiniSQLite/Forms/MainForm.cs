using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using MiniSQLite.Helpers;
using MiniSQLite.Services;

namespace MiniSQLite.Forms
{
    public class MainForm : Form
    {
        private readonly ImageList _toolbarImages = new ImageList
        {
            ImageSize = new Size(16, 16),
            ColorDepth = ColorDepth.Depth32Bit
        };

        private readonly DatabaseService _databaseService = new DatabaseService();
        private bool _isBusy;

        private ToolStrip _toolStrip;
        private ToolStripButton _openButton;
        private ToolStripButton _refreshButton;
        private ToolStripButton _closeButton;
        private SplitContainer _splitContainer;
        private TreeView _databaseTree;
        private TabControl _contentTabs;
        private TextBox _searchBox;
        private Button _searchButton;
        private Button _clearSearchButton;
        private DataGridView _dataGrid;
        private DataGridView _structureGrid;
        private Button _firstPageButton;
        private Button _previousPageButton;
        private Button _nextPageButton;
        private Button _lastPageButton;
        private Label _pageLabel;
        private ComboBox _pageSizeCombo;
        private Label _recordCountLabel;
        private ToolStripStatusLabel _statusLabel;
        private ToolStripStatusLabel _databasePathLabel;

        public MainForm()
        {
            InitializeComponent();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyInitialLayout();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_isBusy)
            {
                e.Cancel = true;
                _statusLabel.Text = "Please wait for the current database operation to finish.";
                return;
            }

            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _databaseService.Dispose();
                _toolbarImages.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            SuspendLayout();

            Text = "MiniSQLite";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1180, 720);
            MinimumSize = new Size(900, 560);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            KeyPreview = true;

            _toolStrip = CreateToolStrip();
            _splitContainer = CreateSplitContainer();
            StatusStrip statusStrip = CreateStatusStrip();

            Controls.Add(_splitContainer);
            Controls.Add(statusStrip);
            Controls.Add(_toolStrip);

            ResumeLayout(false);
            PerformLayout();
            UpdateDatabaseState();
        }

        private void ApplyInitialLayout()
        {
            const int minLeft = 200;
            const int minRight = 420;
            int maxDistance = _splitContainer.Width - minRight - _splitContainer.SplitterWidth;
            if (maxDistance < minLeft)
            {
                return;
            }

            int desired = Math.Max(minLeft, Math.Min(320, _splitContainer.Width / 4));
            _splitContainer.SplitterDistance = Math.Min(desired, maxDistance);
            _splitContainer.Panel1MinSize = minLeft;
            _splitContainer.Panel2MinSize = minRight;
        }

        private ToolStrip CreateToolStrip()
        {
            var toolStrip = new ToolStrip
            {
                Dock = DockStyle.Top,
                GripStyle = ToolStripGripStyle.Hidden,
                RenderMode = ToolStripRenderMode.System,
                ImageScalingSize = new Size(16, 16),
                Padding = new Padding(8, 4, 8, 4),
                Font = Font
            };

            _toolbarImages.Images.Add("open", ToolbarIcons.CreateOpenIcon());
            _toolbarImages.Images.Add("refresh", ToolbarIcons.CreateRefreshIcon());
            _toolbarImages.Images.Add("close", ToolbarIcons.CreateCloseIcon());
            _toolbarImages.Images.Add("about", ToolbarIcons.CreateAboutIcon());
            toolStrip.ImageList = _toolbarImages;

            _openButton = CreateToolStripButton("Open", "Open a SQLite database", "open", OpenButton_Click);
            _refreshButton = CreateToolStripButton("Refresh", "Refresh the database objects", "refresh", RefreshButton_Click);
            _closeButton = CreateToolStripButton("Close", "Close the current database", "close", CloseButton_Click);
            _refreshButton.Enabled = false;
            _closeButton.Enabled = false;

            ToolStripButton aboutButton = CreateToolStripButton("About", "About MiniSQLite", "about", AboutButton_Click);
            aboutButton.Alignment = ToolStripItemAlignment.Right;

            toolStrip.Items.Add(_openButton);
            toolStrip.Items.Add(_refreshButton);
            toolStrip.Items.Add(_closeButton);
            toolStrip.Items.Add(aboutButton);

            return toolStrip;
        }

        private static ToolStripButton CreateToolStripButton(string text, string toolTip, string imageKey, EventHandler onClick)
        {
            var button = new ToolStripButton
            {
                Text = text,
                ToolTipText = toolTip,
                ImageKey = imageKey,
                DisplayStyle = ToolStripItemDisplayStyle.ImageAndText,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                AutoToolTip = true,
                Padding = new Padding(4, 0, 4, 0)
            };
            button.Click += onClick;
            return button;
        }

        private SplitContainer CreateSplitContainer()
        {
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                FixedPanel = FixedPanel.Panel1,
                SplitterWidth = 1,
                BorderStyle = BorderStyle.None
            };

            splitContainer.Panel1.Controls.Add(CreateDatabasePanel());
            splitContainer.Panel2.Controls.Add(CreateContentTabs());
            return splitContainer;
        }

        private Control CreateDatabasePanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 8, 6, 8),
                BackColor = SystemColors.Control
            };

            var header = new Label
            {
                Text = "Database",
                Dock = DockStyle.Top,
                Height = 26,
                Font = new Font(Font, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _databaseTree = new TreeView
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                HideSelection = false,
                FullRowSelect = true,
                ShowLines = false,
                ShowPlusMinus = true,
                BackColor = SystemColors.Window
            };

            var root = new TreeNode("No database opened") { Name = "database" };
            root.Nodes.Add(new TreeNode("Tables") { Name = "tables" });
            root.Nodes.Add(new TreeNode("Views") { Name = "views" });
            _databaseTree.Nodes.Add(root);
            root.Expand();

            panel.Controls.Add(_databaseTree);
            panel.Controls.Add(header);
            return panel;
        }

        private Control CreateContentTabs()
        {
            _contentTabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(14, 6)
            };

            var dataTab = new TabPage("Data")
            {
                Padding = new Padding(8),
                UseVisualStyleBackColor = true
            };
            dataTab.Controls.Add(CreateDataPage());

            var structureTab = new TabPage("Structure")
            {
                Padding = new Padding(8),
                UseVisualStyleBackColor = true
            };
            structureTab.Controls.Add(CreateStructurePage());

            _contentTabs.TabPages.Add(dataTab);
            _contentTabs.TabPages.Add(structureTab);
            return _contentTabs;
        }

        private Control CreateDataPage()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            layout.Controls.Add(CreateSearchPanel(), 0, 0);
            layout.Controls.Add(CreateDataGrid(), 0, 1);
            layout.Controls.Add(CreatePaginationPanel(), 0, 2);
            return layout;
        }

        private Control CreateSearchPanel()
        {
            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 0, 0, 8),
                Margin = Padding.Empty
            };

            var label = new Label
            {
                Text = "Search:",
                AutoSize = true,
                Margin = new Padding(0, 6, 6, 0)
            };

            _searchBox = new TextBox
            {
                Width = 260,
                Margin = new Padding(0, 3, 6, 0),
                Enabled = false
            };

            _searchButton = new Button
            {
                Text = "Search",
                AutoSize = true,
                Enabled = false,
                Margin = new Padding(0, 0, 6, 0)
            };

            _clearSearchButton = new Button
            {
                Text = "Clear",
                AutoSize = true,
                Enabled = false,
                Margin = Padding.Empty
            };

            panel.Controls.Add(label);
            panel.Controls.Add(_searchBox);
            panel.Controls.Add(_searchButton);
            panel.Controls.Add(_clearSearchButton);
            return panel;
        }

        private Control CreateDataGrid()
        {
            _dataGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToOrderColumns = false,
                AllowUserToResizeColumns = true,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                MultiSelect = true,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
                RowHeadersVisible = true,
                RowHeadersWidth = 52,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                BackgroundColor = SystemColors.Window,
                BorderStyle = BorderStyle.FixedSingle,
                ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText,
                EnableHeadersVisualStyles = true
            };
            _dataGrid.DefaultCellStyle.SelectionBackColor = SystemColors.Highlight;
            _dataGrid.DefaultCellStyle.SelectionForeColor = SystemColors.HighlightText;
            return _dataGrid;
        }

        private Control CreatePaginationPanel()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 8, 0, 0),
                Margin = Padding.Empty
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var left = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty
            };

            _firstPageButton = CreatePagerButton("First");
            _previousPageButton = CreatePagerButton("Previous");
            _nextPageButton = CreatePagerButton("Next");
            _lastPageButton = CreatePagerButton("Last");

            _pageLabel = new Label
            {
                Text = "Page 1 / 1",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleCenter,
                MinimumSize = new Size(90, 0),
                Margin = new Padding(8, 8, 8, 0)
            };

            var pageSizeLabel = new Label
            {
                Text = "Rows per page:",
                AutoSize = true,
                Margin = new Padding(16, 8, 6, 0)
            };

            _pageSizeCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 76,
                Margin = new Padding(0, 4, 0, 0),
                Enabled = false
            };
            _pageSizeCombo.Items.AddRange(new object[] { 100, 200, 500, 1000 });
            _pageSizeCombo.SelectedItem = 200;

            _recordCountLabel = new Label
            {
                Text = "0 records",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Margin = new Padding(0, 8, 0, 0)
            };

            left.Controls.Add(_firstPageButton);
            left.Controls.Add(_previousPageButton);
            left.Controls.Add(_pageLabel);
            left.Controls.Add(_nextPageButton);
            left.Controls.Add(_lastPageButton);
            left.Controls.Add(pageSizeLabel);
            left.Controls.Add(_pageSizeCombo);

            panel.Controls.Add(left, 0, 0);
            panel.Controls.Add(_recordCountLabel, 1, 0);
            return panel;
        }

        private static Button CreatePagerButton(string text)
        {
            return new Button
            {
                Text = text,
                AutoSize = true,
                Enabled = false,
                Margin = new Padding(0, 0, 4, 0)
            };
        }

        private Control CreateStructurePage()
        {
            _structureGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = SystemColors.Window,
                BorderStyle = BorderStyle.FixedSingle,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText,
                EnableHeadersVisualStyles = true
            };
            _structureGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            _structureGrid.Columns.Add(CreateStructureColumn("ColumnName", "Name", 28));
            _structureGrid.Columns.Add(CreateStructureColumn("ColumnType", "Type", 22));
            _structureGrid.Columns.Add(CreateStructureColumn("NotNull", "Not Null", 12));
            _structureGrid.Columns.Add(CreateStructureColumn("DefaultValue", "Default", 24));
            _structureGrid.Columns.Add(CreateStructureColumn("PrimaryKey", "Primary Key", 14));
            return _structureGrid;
        }

        private static DataGridViewTextBoxColumn CreateStructureColumn(string name, string headerText, int fillWeight)
        {
            return new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = headerText,
                FillWeight = fillWeight,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.Automatic
            };
        }

        private StatusStrip CreateStatusStrip()
        {
            var statusStrip = new StatusStrip
            {
                Dock = DockStyle.Bottom,
                SizingGrip = true
            };

            _statusLabel = new ToolStripStatusLabel("Ready");
            _databasePathLabel = new ToolStripStatusLabel("No database opened")
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleRight
            };

            statusStrip.Items.Add(_statusLabel);
            statusStrip.Items.Add(_databasePathLabel);
            return statusStrip;
        }

        private async void OpenButton_Click(object sender, EventArgs e)
        {
            if (_isBusy)
            {
                return;
            }

            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Open SQLite Database";
                dialog.Filter = FileHelper.DatabaseFileFilter;
                dialog.CheckFileExists = true;
                dialog.CheckPathExists = true;
                dialog.Multiselect = false;
                dialog.RestoreDirectory = true;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                string fileName = dialog.FileName;
                await RunDatabaseOperationAsync(
                    () => _databaseService.Open(fileName),
                    "Opening database...",
                    "Database opened.",
                    "Open database failed");
            }
        }

        private async void RefreshButton_Click(object sender, EventArgs e)
        {
            if (_isBusy || !_databaseService.IsOpen)
            {
                return;
            }

            await RunDatabaseOperationAsync(
                () => _databaseService.Reload(),
                "Reloading database...",
                "Database reloaded.",
                "Reload database failed");
        }

        private async void CloseButton_Click(object sender, EventArgs e)
        {
            if (_isBusy || !_databaseService.IsOpen)
            {
                return;
            }

            await RunDatabaseOperationAsync(
                () => _databaseService.Close(),
                "Closing database...",
                "Database closed.",
                "Close database failed");
        }

        private async Task RunDatabaseOperationAsync(Action operation, string busyText, string successText, string errorTitle)
        {
            SetBusy(true, busyText);

            Exception error = null;
            try
            {
                await Task.Run(operation);
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                SetBusy(false, null);
            }

            UpdateDatabaseState();

            if (error == null)
            {
                _statusLabel.Text = successText;
            }
            else
            {
                _statusLabel.Text = "Ready";
                ShowDatabaseError(errorTitle, error);
            }
        }

        private void SetBusy(bool busy, string statusText)
        {
            _isBusy = busy;
            UseWaitCursor = busy;
            _openButton.Enabled = !busy;
            _refreshButton.Enabled = !busy && _databaseService.IsOpen;
            _closeButton.Enabled = !busy && _databaseService.IsOpen;

            if (statusText != null)
            {
                _statusLabel.Text = statusText;
            }
        }

        private void UpdateDatabaseState()
        {
            bool isOpen = _databaseService.IsOpen;
            _openButton.Enabled = !_isBusy;
            _refreshButton.Enabled = !_isBusy && isOpen;
            _closeButton.Enabled = !_isBusy && isOpen;

            if (isOpen)
            {
                string path = _databaseService.DatabasePath;
                string fileName = Path.GetFileName(path);
                Text = "MiniSQLite - " + fileName;
                _databasePathLabel.Text = path;
                _databasePathLabel.ToolTipText = path;
                SetTreeRoot(fileName);
            }
            else
            {
                Text = "MiniSQLite";
                _databasePathLabel.Text = "No database opened";
                _databasePathLabel.ToolTipText = string.Empty;
                SetTreeRoot("No database opened");
            }
        }

        private void SetTreeRoot(string rootText)
        {
            _databaseTree.BeginUpdate();
            try
            {
                _databaseTree.Nodes.Clear();
                var root = new TreeNode(rootText) { Name = "database" };
                root.Nodes.Add(new TreeNode("Tables") { Name = "tables" });
                root.Nodes.Add(new TreeNode("Views") { Name = "views" });
                _databaseTree.Nodes.Add(root);
                root.Expand();
            }
            finally
            {
                _databaseTree.EndUpdate();
            }
        }

        private void ShowDatabaseError(string title, Exception exception)
        {
            MessageBox.Show(
                this,
                DatabaseErrorHelper.GetFriendlyMessage(exception),
                title,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private void AboutButton_Click(object sender, EventArgs e)
        {
            using (var aboutForm = new AboutForm())
            {
                aboutForm.ShowDialog(this);
            }
        }
    }
}
