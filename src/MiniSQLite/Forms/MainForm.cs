using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using MiniSQLite.Controls;
using MiniSQLite.Helpers;
using MiniSQLite.Models;
using MiniSQLite.Services;
using MiniSQLite.Theming;

namespace MiniSQLite.Forms
{
    public class MainForm : Form
    {
        private const string AllColumnsSearchText = "All columns";

        private readonly ImageList _toolbarImages = new ImageList
        {
            ImageSize = new Size(16, 16),
            ColorDepth = ColorDepth.Depth32Bit
        };

        private readonly ImageList _treeImages = new ImageList
        {
            ImageSize = new Size(16, 16),
            ColorDepth = ColorDepth.Depth32Bit
        };

        private readonly DatabaseService _databaseService = new DatabaseService();
        private readonly SchemaService _schemaService;
        private readonly DataQueryService _dataQueryService;
        private DatabaseObject _selectedObject;
        private long _currentPage;
        private long _totalRows;
        private bool _isBusy;

        private ToolStrip _toolStrip;
        private ToolStripButton _openButton;
        private ToolStripButton _refreshButton;
        private ToolStripButton _closeButton;
        private SplitContainer _splitContainer;
        private TreeView _databaseTree;
        private DarkTabControl _contentTabs;
        private ComboBox _searchColumnCombo;
        private TextBox _searchBox;
        private Button _searchButton;
        private Button _clearSearchButton;
        private SearchCriteria _searchCriteria;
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
        private ContextMenuStrip _dataGridMenu;

        public MainForm()
        {
            _schemaService = new SchemaService(_databaseService);
            _dataQueryService = new DataQueryService(_databaseService);
            InitializeComponent();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            DarkModeHelper.EnableDarkTitleBar(this);
            DarkModeHelper.ApplyExplorerTheme(_databaseTree);
            DarkModeHelper.ApplyExplorerTheme(_dataGrid);
            DarkModeHelper.ApplyExplorerTheme(_structureGrid);
            DarkModeHelper.ApplyExplorerTheme(_searchBox);
            DarkModeHelper.ApplyExplorerTheme(_searchColumnCombo);
            DarkModeHelper.ApplyExplorerTheme(_pageSizeCombo);

            ApplyThemeMetrics();
            ApplyInitialLayout();
        }

        private void ApplyThemeMetrics()
        {
            double scale = DeviceDpi / 96.0;
            _toolStrip.PerformLayout();
            int headerHeight = Math.Max(1, _toolStrip.Height);
            _contentTabs.ItemSize = new Size(
                (int)Math.Round(110.0 * scale),
                headerHeight);
            _databaseTree.ItemHeight = (int)Math.Round(24.0 * scale);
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
                ReleaseDataGridDataSource();
                _databaseService.Dispose();
                _toolbarImages.Dispose();
                _treeImages.Dispose();

                if (_dataGridMenu != null)
                {
                    _dataGridMenu.Dispose();
                }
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
            BackColor = Theme.WindowBack;
            ForeColor = Theme.Text;

            _splitContainer = CreateSplitContainer();
            StatusStrip statusStrip = CreateStatusStrip();

            Controls.Add(_splitContainer);
            Controls.Add(statusStrip);

            ResumeLayout(false);
            PerformLayout();
            ApplyThemeMetrics();
            UpdateDatabaseState();
        }

        private void ApplyInitialLayout()
        {
            double scale = DeviceDpi / 96.0;
            int minLeft = (int)Math.Round(240.0 * scale);
            int minRight = (int)Math.Round(420.0 * scale);
            int maxDistance = _splitContainer.Width - minRight - _splitContainer.SplitterWidth;
            if (maxDistance < minLeft)
            {
                return;
            }

            int desiredMax = (int)Math.Round(320.0 * scale);
            int desired = Math.Max(minLeft, Math.Min(desiredMax, _splitContainer.Width / 4));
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
                CanOverflow = false,
                ImageScalingSize = new Size(16, 16),
                Padding = new Padding(8, 4, 8, 4),
                Font = Font,
                BackColor = Theme.Surface,
                ForeColor = Theme.Text,
                Renderer = Theme.CreateToolStripRenderer()
            };

            _toolbarImages.Images.Add("open", IconFactory.CreateOpenIcon());
            _toolbarImages.Images.Add("refresh", IconFactory.CreateRefreshIcon());
            _toolbarImages.Images.Add("close", IconFactory.CreateCloseIcon());
            toolStrip.ImageList = _toolbarImages;

            _openButton = CreateToolStripButton("Open", "Open a SQLite database", "open", OpenButton_Click);
            _refreshButton = CreateToolStripButton("Refresh", "Refresh the database objects", "refresh", RefreshButton_Click);
            _closeButton = CreateToolStripButton("Close", "Close the current database", "close", CloseButton_Click);
            _refreshButton.Enabled = false;
            _closeButton.Enabled = false;

            toolStrip.Items.Add(_openButton);
            toolStrip.Items.Add(_refreshButton);
            toolStrip.Items.Add(_closeButton);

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
                Overflow = ToolStripItemOverflow.Never,
                Padding = new Padding(4, 0, 4, 0),
                Margin = new Padding(1, 0, 1, 0),
                ForeColor = Theme.Text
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
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Border
            };

            splitContainer.Panel1.BackColor = Theme.WindowBack;
            splitContainer.Panel2.BackColor = Theme.WindowBack;
            splitContainer.Panel1.Controls.Add(CreateDatabasePanel());
            splitContainer.Panel2.Controls.Add(CreateContentTabs());
            return splitContainer;
        }

        private Control CreateDatabasePanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.WindowBack
            };

            _toolStrip = CreateToolStrip();

            var header = new Label
            {
                Text = "Database",
                Dock = DockStyle.Top,
                Height = 30,
                Padding = new Padding(10, 0, 0, 0),
                Font = new Font(Font, FontStyle.Bold),
                ForeColor = Theme.TextMuted,
                BackColor = Theme.WindowBack,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _treeImages.Images.Add("database", IconFactory.CreateDatabaseIcon());
            _treeImages.Images.Add("folder", IconFactory.CreateFolderIcon());
            _treeImages.Images.Add("table", IconFactory.CreateTableIcon());
            _treeImages.Images.Add("view", IconFactory.CreateViewIcon());

            _databaseTree = new DarkTreeView
            {
                Dock = DockStyle.Fill,
                ImageList = _treeImages
            };
            _databaseTree.AfterSelect += DatabaseTree_AfterSelect;

            panel.Controls.Add(_databaseTree);
            panel.Controls.Add(header);
            panel.Controls.Add(_toolStrip);
            SetTreeRoot("No database opened");
            return panel;
        }

        private Control CreateContentTabs()
        {
            _contentTabs = new DarkTabControl
            {
                Dock = DockStyle.Fill
            };

            var dataTab = new Panel
            {
                Text = "Data",
                Padding = new Padding(8),
                BackColor = Theme.WindowBack,
                ForeColor = Theme.Text
            };
            dataTab.Controls.Add(CreateDataPage());

            var structureTab = new Panel
            {
                Text = "Structure",
                Padding = new Padding(8),
                BackColor = Theme.WindowBack,
                ForeColor = Theme.Text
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
                Padding = Padding.Empty,
                BackColor = Theme.WindowBack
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
                Margin = Padding.Empty,
                BackColor = Theme.WindowBack
            };

            var label = new Label
            {
                Text = "Search:",
                AutoSize = true,
                ForeColor = Theme.TextMuted,
                BackColor = Theme.WindowBack,
                Margin = new Padding(0, 6, 6, 0)
            };

            var searchBoxHost = new Panel
            {
                Margin = new Padding(0, 3, 6, 0),
                BackColor = Theme.Border
            };
            _searchBox = new TextBox
            {
                Width = 218,
                Location = new Point(1, 1),
                ReadOnly = true,
                TabStop = false,
                AccessibleName = "Search keyword"
            };
            Theme.ApplyTextBox(_searchBox);
            _searchBox.ForeColor = Theme.TextMuted;
            _searchBox.BackColor = Theme.Surface;
            _searchBox.KeyDown += SearchBox_KeyDown;
            _searchBox.Enter += delegate { searchBoxHost.BackColor = Theme.Accent; };
            _searchBox.Leave += delegate { searchBoxHost.BackColor = Theme.Border; };
            searchBoxHost.Size = new Size(_searchBox.Width + 2, _searchBox.Height + 2);
            searchBoxHost.Controls.Add(_searchBox);

            var inLabel = new Label
            {
                Text = "in",
                AutoSize = true,
                ForeColor = Theme.TextMuted,
                BackColor = Theme.WindowBack,
                Margin = new Padding(0, 6, 6, 0)
            };

            _searchColumnCombo = new DarkComboBox
            {
                Width = 150,
                Margin = new Padding(0, 3, 6, 0),
                ForeColor = Theme.TextMuted,
                AccessibleName = "Search column"
            };
            _searchColumnCombo.Items.Add(new SearchColumnChoice(null));
            _searchColumnCombo.SelectedIndex = 0;

            _searchButton = new DarkButton
            {
                Text = "Search",
                Enabled = false,
                Margin = new Padding(0, 0, 6, 0)
            };
            _searchButton.Click += SearchButton_Click;

            _clearSearchButton = new DarkButton
            {
                Text = "Clear",
                Enabled = false,
                Margin = Padding.Empty
            };
            _clearSearchButton.Click += ClearSearchButton_Click;

            panel.Controls.Add(label);
            panel.Controls.Add(searchBoxHost);
            panel.Controls.Add(inLabel);
            panel.Controls.Add(_searchColumnCombo);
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
                BorderStyle = BorderStyle.FixedSingle,
                ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText,
                EnableHeadersVisualStyles = false
            };
            Theme.ApplyDataGridView(_dataGrid);
            _dataGrid.RowPostPaint += DataGrid_RowPostPaint;
            _dataGrid.KeyDown += DataGrid_KeyDown;
            _dataGrid.CellMouseDown += DataGrid_CellMouseDown;

            _dataGridMenu = new ContextMenuStrip
            {
                BackColor = Theme.Surface,
                ForeColor = Theme.Text,
                ShowImageMargin = false,
                Renderer = Theme.CreateToolStripRenderer()
            };
            _dataGridMenu.Items.Add("Copy Cell", null, CopyCell_Click);
            _dataGridMenu.Items.Add("Copy Row", null, CopyRow_Click);
            _dataGrid.ContextMenuStrip = _dataGridMenu;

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
                Margin = Padding.Empty,
                BackColor = Theme.WindowBack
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
                Margin = Padding.Empty,
                BackColor = Theme.WindowBack
            };

            _firstPageButton = CreatePagerButton("First");
            _previousPageButton = CreatePagerButton("Previous");
            _nextPageButton = CreatePagerButton("Next");
            _lastPageButton = CreatePagerButton("Last");

            _pageLabel = new Label
            {
                Text = "Page 1 / 1",
                AutoSize = true,
                ForeColor = Theme.TextMuted,
                BackColor = Theme.WindowBack,
                TextAlign = ContentAlignment.MiddleCenter,
                MinimumSize = new Size(90, 0),
                Margin = new Padding(8, 8, 8, 0)
            };

            var pageSizeLabel = new Label
            {
                Text = "Rows per page:",
                AutoSize = true,
                ForeColor = Theme.TextMuted,
                BackColor = Theme.WindowBack,
                Margin = new Padding(16, 8, 6, 0)
            };

            _pageSizeCombo = new DarkComboBox
            {
                Width = 76,
                Margin = new Padding(0, 4, 0, 0),
                ForeColor = Theme.TextMuted
            };
            _pageSizeCombo.Items.AddRange(new object[] { 100, 200, 500, 1000 });
            _pageSizeCombo.SelectedItem = 200;

            _firstPageButton.Click += FirstPageButton_Click;
            _previousPageButton.Click += PreviousPageButton_Click;
            _nextPageButton.Click += NextPageButton_Click;
            _lastPageButton.Click += LastPageButton_Click;
            _pageSizeCombo.SelectedIndexChanged += PageSizeCombo_SelectedIndexChanged;

            _recordCountLabel = new Label
            {
                Text = "0 records",
                Dock = DockStyle.Fill,
                ForeColor = Theme.TextMuted,
                BackColor = Theme.WindowBack,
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
            return new DarkButton
            {
                Text = text,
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
                BorderStyle = BorderStyle.FixedSingle,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText,
                EnableHeadersVisualStyles = false
            };
            Theme.ApplyDataGridView(_structureGrid);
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
                Dock = DockStyle.Bottom
            };
            Theme.ApplyStatusStrip(statusStrip);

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
                bool opened = await RunDatabaseOperationAsync(
                    () => _databaseService.Open(fileName),
                    "Opening database...",
                    "Open database failed");

                if (opened)
                {
                    _selectedObject = null;
                    await RefreshObjectListAsync("Database opened.");
                }
            }
        }

        private async void RefreshButton_Click(object sender, EventArgs e)
        {
            if (_isBusy || !_databaseService.IsOpen)
            {
                return;
            }

            bool reloaded = await RunDatabaseOperationAsync(
                () => _databaseService.Reload(),
                "Refreshing database...",
                "Refresh database failed");

            if (reloaded)
            {
                await RefreshObjectListAsync("Database refreshed.");
            }
        }

        private async void CloseButton_Click(object sender, EventArgs e)
        {
            if (_isBusy || !_databaseService.IsOpen)
            {
                return;
            }

            bool closed = await RunDatabaseOperationAsync(
                () => _databaseService.Close(),
                "Closing database...",
                "Close database failed");

            if (closed)
            {
                _statusLabel.Text = "Database closed.";
            }
        }

        private async Task<bool> RunDatabaseOperationAsync(Action operation, string busyText, string errorTitle)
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

            if (error != null)
            {
                _statusLabel.Text = "Ready";
                ShowDatabaseError(errorTitle, error);
                return false;
            }

            return true;
        }

        private async Task RefreshObjectListAsync(string successText)
        {
            if (!_databaseService.IsOpen)
            {
                return;
            }

            DatabaseObject previousSelection = _selectedObject;
            SetTreeRoot(Path.GetFileName(_databaseService.DatabasePath));
            SetBusy(true, "Loading database objects...");

            IList<DatabaseObject> objects = null;
            Exception error = null;
            try
            {
                objects = await Task.Run(() => _schemaService.GetDatabaseObjects());
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                SetBusy(false, null);
            }

            if (error != null)
            {
                UpdateDatabaseState();
                ShowDatabaseError("Refresh database objects failed", error);
                return;
            }

            PopulateTree(objects, previousSelection);
            _statusLabel.Text = successText;
        }

        private void SetBusy(bool busy, string statusText)
        {
            _isBusy = busy;
            UseWaitCursor = busy;
            _openButton.Enabled = !busy;
            _refreshButton.Enabled = !busy && _databaseService.IsOpen;
            _closeButton.Enabled = !busy && _databaseService.IsOpen;
            _databaseTree.Enabled = !busy;

            if (statusText != null)
            {
                _statusLabel.Text = statusText;
            }

            UpdatePaginationState();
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
            }
            else
            {
                Text = "MiniSQLite";
                _databasePathLabel.Text = "No database opened";
                _databasePathLabel.ToolTipText = string.Empty;
                _selectedObject = null;
                SetTreeRoot("No database opened");
                ClearObjectContent();
            }
        }

        private void PopulateTree(IList<DatabaseObject> objects, DatabaseObject previousSelection)
        {
            _databaseTree.BeginUpdate();
            try
            {
                _databaseTree.Nodes.Clear();

                TreeNode root = CreateRootNode(Path.GetFileName(_databaseService.DatabasePath));
                TreeNode tablesNode = CreateGroupNode("Tables", "tables");
                TreeNode viewsNode = CreateGroupNode("Views", "views");

                foreach (DatabaseObject databaseObject in objects)
                {
                    TreeNode objectNode = CreateObjectNode(databaseObject);
                    if (databaseObject.ObjectType == DatabaseObjectType.Table)
                    {
                        tablesNode.Nodes.Add(objectNode);
                    }
                    else
                    {
                        viewsNode.Nodes.Add(objectNode);
                    }
                }

                root.Nodes.Add(tablesNode);
                root.Nodes.Add(viewsNode);
                _databaseTree.Nodes.Add(root);

                root.Expand();
                tablesNode.Expand();
                viewsNode.Expand();

                TreeNode selectedNode =
                    FindObjectNode(tablesNode, previousSelection) ??
                    FindObjectNode(viewsNode, previousSelection);

                if (selectedNode != null)
                {
                    _databaseTree.SelectedNode = selectedNode;
                }
                else
                {
                    _selectedObject = null;
                    ClearObjectContent();
                }
            }
            finally
            {
                _databaseTree.EndUpdate();
            }
        }

        private void SetTreeRoot(string rootText)
        {
            _databaseTree.BeginUpdate();
            try
            {
                _databaseTree.Nodes.Clear();

                TreeNode root = CreateRootNode(rootText);
                root.Nodes.Add(CreateGroupNode("Tables", "tables"));
                root.Nodes.Add(CreateGroupNode("Views", "views"));
                _databaseTree.Nodes.Add(root);
                root.Expand();
            }
            finally
            {
                _databaseTree.EndUpdate();
            }
        }

        private static TreeNode CreateRootNode(string text)
        {
            return new TreeNode(text)
            {
                Name = "database",
                ImageKey = "database",
                SelectedImageKey = "database"
            };
        }

        private static TreeNode CreateGroupNode(string text, string name)
        {
            return new TreeNode(text)
            {
                Name = name,
                ImageKey = "folder",
                SelectedImageKey = "folder"
            };
        }

        private static TreeNode CreateObjectNode(DatabaseObject databaseObject)
        {
            string imageKey = databaseObject.ObjectType == DatabaseObjectType.View ? "view" : "table";
            return new TreeNode(databaseObject.Name)
            {
                Name = databaseObject.Name,
                Tag = databaseObject,
                ToolTipText = databaseObject.TypeDisplayName + ": " + databaseObject.Name,
                ImageKey = imageKey,
                SelectedImageKey = imageKey
            };
        }

        private static TreeNode FindObjectNode(TreeNode groupNode, DatabaseObject target)
        {
            if (target == null)
            {
                return null;
            }

            foreach (TreeNode node in groupNode.Nodes)
            {
                var databaseObject = node.Tag as DatabaseObject;
                if (databaseObject != null &&
                    databaseObject.ObjectType == target.ObjectType &&
                    string.Equals(databaseObject.Name, target.Name, StringComparison.Ordinal))
                {
                    return node;
                }
            }

            return null;
        }

        private async void DatabaseTree_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (e.Node == null)
            {
                _selectedObject = null;
                ClearObjectContent();
                return;
            }

            var databaseObject = e.Node.Tag as DatabaseObject;
            _selectedObject = databaseObject;
            ClearObjectContent();

            if (databaseObject == null)
            {
                if (e.Node.Name == "tables")
                {
                    _statusLabel.Text = "Select a table to browse.";
                }
                else if (e.Node.Name == "views")
                {
                    _statusLabel.Text = "Select a view to browse.";
                }

                return;
            }

            _statusLabel.Text =
                "Selected " + databaseObject.TypeDisplayName.ToLowerInvariant() + ": " + databaseObject.Name;
            bool dataLoaded = await LoadPageAsync(0);

            if (_selectedObject != databaseObject)
            {
                return;
            }

            bool structureLoaded = await LoadStructureAsync(databaseObject);

            if (_selectedObject != databaseObject)
            {
                return;
            }

            if (dataLoaded && structureLoaded)
            {
                int rowCount = _dataGrid.Rows.Count;
                int columnCount = _structureGrid.Rows.Count;
                _statusLabel.Text = rowCount == 0
                    ? "No rows on this page. Loaded " +
                      columnCount.ToString(CultureInfo.CurrentCulture) + " columns."
                    : "Loaded " + rowCount.ToString(CultureInfo.CurrentCulture) +
                      " rows and " + columnCount.ToString(CultureInfo.CurrentCulture) + " columns.";
            }
        }

        private void ClearObjectContent()
        {
            ResetSearch();
            ReleaseDataGridDataSource();
            _structureGrid.Rows.Clear();
            _currentPage = 0;
            _totalRows = 0;
            UpdatePaginationState();
        }

        private void ReleaseDataGridDataSource()
        {
            if (_dataGrid == null || _dataGrid.IsDisposed)
            {
                return;
            }

            var table = _dataGrid.DataSource as DataTable;
            _dataGrid.DataSource = null;
            _dataGrid.Columns.Clear();

            if (table != null)
            {
                table.Dispose();
            }
        }

        private async Task<bool> LoadPageAsync(long pageIndex)
        {
            DatabaseObject databaseObject = _selectedObject;
            if (databaseObject == null || !_databaseService.IsOpen || _isBusy)
            {
                return false;
            }

            if (pageIndex < 0)
            {
                pageIndex = 0;
            }

            int pageSize = GetPageSize();
            long offset = pageIndex * pageSize;
            SearchCriteria searchCriteria = _searchCriteria;

            SetBusy(true, "Loading data...");

            PageResult page = null;
            Exception error = null;
            try
            {
                page = await Task.Run(
                    () => _dataQueryService.GetPage(databaseObject, offset, pageSize, searchCriteria));
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                SetBusy(false, null);
            }

            if (_selectedObject != databaseObject)
            {
                if (page != null)
                {
                    page.Data.Dispose();
                }

                return false;
            }

            if (error != null)
            {
                ClearObjectContent();
                _statusLabel.Text = "Ready";
                ShowDatabaseError("Load data failed", error);
                return false;
            }

            _currentPage = pageIndex;
            _totalRows = page.TotalRows;
            BindPage(page);
            UpdatePaginationState();

            bool isFiltered = searchCriteria != null && searchCriteria.HasKeyword;
            _statusLabel.Text = page.Data.Rows.Count == 0
                ? (isFiltered ? "No matching rows on this page." : "No rows on this page.")
                : "Loaded " + page.Data.Rows.Count.ToString(CultureInfo.CurrentCulture) +
                  (isFiltered ? " matching rows." : " rows.");
            return true;
        }

        private async Task<bool> LoadStructureAsync(DatabaseObject databaseObject)
        {
            if (databaseObject == null || !_databaseService.IsOpen || _isBusy)
            {
                return false;
            }

            SetBusy(true, "Loading structure...");

            IList<ColumnInfo> columns = null;
            Exception error = null;
            try
            {
                columns = await Task.Run(() => _schemaService.GetColumns(databaseObject));
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                SetBusy(false, null);
            }

            if (_selectedObject != databaseObject)
            {
                return false;
            }

            if (error != null)
            {
                _structureGrid.Rows.Clear();
                _statusLabel.Text = "Structure information is not available.";
                ShowDatabaseError("Load structure failed", error);
                return false;
            }

            BindStructure(columns, databaseObject.ObjectType);
            PopulateSearchColumns(columns);

            if (columns == null || columns.Count == 0)
            {
                _statusLabel.Text =
                    "Structure information is not available for this " +
                    databaseObject.TypeDisplayName.ToLowerInvariant() + ".";
                return false;
            }

            _statusLabel.Text =
                "Loaded structure: " + columns.Count.ToString(CultureInfo.CurrentCulture) + " columns.";
            return true;
        }

        private void BindStructure(IList<ColumnInfo> columns, DatabaseObjectType objectType)
        {
            _structureGrid.Rows.Clear();

            if (columns == null || columns.Count == 0)
            {
                int placeholderIndex = _structureGrid.Rows.Add();
                _structureGrid.Rows[placeholderIndex].Cells[0].Value =
                    "(No structure information available)";
                return;
            }

            bool isView = objectType == DatabaseObjectType.View;
            bool hasCompositePrimaryKey = GetMaxPrimaryKeyOrder(columns) > 1;

            foreach (ColumnInfo column in columns)
            {
                string dataType = string.IsNullOrEmpty(column.DataType) ? "—" : column.DataType;
                string notNull = isView ? "N/A" : (column.IsNotNull ? "Yes" : "No");
                string defaultValue = isView
                    ? "N/A"
                    : (string.IsNullOrEmpty(column.DefaultValue) ? "—" : column.DefaultValue);
                string primaryKey = isView
                    ? "N/A"
                    : (column.IsPrimaryKey
                        ? (hasCompositePrimaryKey
                            ? "Yes (" + column.PrimaryKeyOrder.ToString(CultureInfo.CurrentCulture) + ")"
                            : "Yes")
                        : "No");

                _structureGrid.Rows.Add(column.Name, dataType, notNull, defaultValue, primaryKey);
            }

            _structureGrid.ClearSelection();
        }

        private static int GetMaxPrimaryKeyOrder(IList<ColumnInfo> columns)
        {
            int maxOrder = 0;

            foreach (ColumnInfo column in columns)
            {
                if (column.PrimaryKeyOrder > maxOrder)
                {
                    maxOrder = column.PrimaryKeyOrder;
                }
            }

            return maxOrder;
        }

        private void PopulateSearchColumns(IList<ColumnInfo> columns)
        {
            if (_searchColumnCombo == null)
            {
                return;
            }

            _searchColumnCombo.BeginUpdate();
            try
            {
                _searchColumnCombo.Items.Clear();
                _searchColumnCombo.Items.Add(new SearchColumnChoice(null));

                if (columns != null)
                {
                    foreach (ColumnInfo column in columns)
                    {
                        _searchColumnCombo.Items.Add(new SearchColumnChoice(column.Name));
                    }
                }

                _searchColumnCombo.SelectedIndex = 0;
            }
            finally
            {
                _searchColumnCombo.EndUpdate();
            }
        }

        private void ResetSearch()
        {
            _searchCriteria = null;

            if (_searchBox != null)
            {
                _searchBox.Text = string.Empty;
            }

            PopulateSearchColumns(null);
        }

        private void BindPage(PageResult page)
        {
            ReleaseDataGridDataSource();
            _dataGrid.AutoGenerateColumns = true;
            _dataGrid.DataSource = page.Data;

            foreach (DataGridViewColumn column in _dataGrid.Columns)
            {
                column.SortMode = DataGridViewColumnSortMode.Automatic;
                column.ReadOnly = true;
                column.DefaultCellStyle.NullValue = "(NULL)";
            }

            long lastRowNumber = page.TotalRows > 0 ? page.TotalRows : 1;
            int rowHeaderWidth = TextRenderer.MeasureText(
                lastRowNumber.ToString("N0", CultureInfo.CurrentCulture),
                _dataGrid.Font).Width + 16;
            _dataGrid.RowHeadersWidth = Math.Max(52, Math.Min(140, rowHeaderWidth));
            _dataGrid.ClearSelection();
        }

        private int GetPageSize()
        {
            if (_pageSizeCombo != null && _pageSizeCombo.SelectedItem is int)
            {
                int pageSize = (int)_pageSizeCombo.SelectedItem;
                if (pageSize > 0)
                {
                    return pageSize;
                }
            }

            return 200;
        }

        private long GetPageCount()
        {
            if (_totalRows <= 0)
            {
                return 1;
            }

            int pageSize = GetPageSize();
            return ((_totalRows - 1) / pageSize) + 1;
        }

        private void UpdatePaginationState()
        {
            bool hasSelection = _selectedObject != null && _databaseService.IsOpen;
            bool canNavigate = hasSelection && !_isBusy;
            bool isSearchActive = _searchCriteria != null && _searchCriteria.HasKeyword;
            long pageCount = GetPageCount();

            _firstPageButton.Enabled = canNavigate && _currentPage > 0;
            _previousPageButton.Enabled = canNavigate && _currentPage > 0;
            _nextPageButton.Enabled = canNavigate && _currentPage + 1 < pageCount;
            _lastPageButton.Enabled = canNavigate && _currentPage + 1 < pageCount;

            _pageLabel.Text = hasSelection
                ? "Page " + (_currentPage + 1).ToString(CultureInfo.CurrentCulture) +
                  " / " + pageCount.ToString(CultureInfo.CurrentCulture)
                : "Page 1 / 1";

            _recordCountLabel.Text = hasSelection
                ? _totalRows.ToString("N0", CultureInfo.CurrentCulture) +
                  (isSearchActive ? " matches" : " records")
                : "0 records";

            _searchBox.ReadOnly = !canNavigate;
            _searchBox.TabStop = canNavigate;
            _searchBox.BackColor = canNavigate ? Theme.SurfaceAlt : Theme.Surface;
            _searchBox.ForeColor = canNavigate ? Theme.Text : Theme.TextMuted;

            _searchButton.Enabled = canNavigate;
            _searchColumnCombo.Enabled = true;
            _searchColumnCombo.TabStop = canNavigate;
            _searchColumnCombo.ForeColor = canNavigate ? Theme.Text : Theme.TextMuted;
            _clearSearchButton.Enabled = canNavigate;
            _pageSizeCombo.Enabled = true;
            _pageSizeCombo.TabStop = canNavigate;
            _pageSizeCombo.ForeColor = canNavigate ? Theme.Text : Theme.TextMuted;
        }

        private async void FirstPageButton_Click(object sender, EventArgs e)
        {
            if (_currentPage > 0)
            {
                await LoadPageAsync(0);
            }
        }

        private async void PreviousPageButton_Click(object sender, EventArgs e)
        {
            if (_currentPage > 0)
            {
                await LoadPageAsync(_currentPage - 1);
            }
        }

        private async void NextPageButton_Click(object sender, EventArgs e)
        {
            if (_currentPage + 1 < GetPageCount())
            {
                await LoadPageAsync(_currentPage + 1);
            }
        }

        private async void LastPageButton_Click(object sender, EventArgs e)
        {
            long lastPage = GetPageCount() - 1;
            if (lastPage > _currentPage)
            {
                await LoadPageAsync(lastPage);
            }
        }

        private async void PageSizeCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_selectedObject == null || _isBusy)
            {
                return;
            }

            await LoadPageAsync(0);
        }

        private async void SearchButton_Click(object sender, EventArgs e)
        {
            await ApplySearchAsync();
        }

        private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                await ApplySearchAsync();
            }
        }

        private async void ClearSearchButton_Click(object sender, EventArgs e)
        {
            if (_selectedObject == null || !_databaseService.IsOpen || _isBusy)
            {
                return;
            }

            ResetSearch();
            await LoadPageAsync(0);
        }

        private async Task ApplySearchAsync()
        {
            if (_selectedObject == null || !_databaseService.IsOpen || _isBusy)
            {
                return;
            }

            var choice = _searchColumnCombo.SelectedItem as SearchColumnChoice;
            string columnName = choice == null ? null : choice.Name;
            var criteria = new SearchCriteria(columnName, _searchBox.Text);

            if (!criteria.HasKeyword)
            {
                ResetSearch();
                await LoadPageAsync(0);
                return;
            }

            _searchCriteria = criteria;
            await LoadPageAsync(0);
        }

        private void DataGrid_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            long rowNumber = _currentPage * GetPageSize() + e.RowIndex + 1;
            string text = rowNumber.ToString("N0", CultureInfo.CurrentCulture);
            var bounds = new Rectangle(
                e.RowBounds.Left + 2,
                e.RowBounds.Top,
                Math.Max(0, _dataGrid.RowHeadersWidth - 6),
                e.RowBounds.Height);

            TextRenderer.DrawText(
                e.Graphics,
                text,
                _dataGrid.Font,
                bounds,
                Theme.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void DataGrid_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.Shift && e.KeyCode == Keys.C)
            {
                CopyCurrentRow();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void DataGrid_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                _dataGrid.CurrentCell = _dataGrid.Rows[e.RowIndex].Cells[e.ColumnIndex];
            }
        }

        private void CopyCell_Click(object sender, EventArgs e)
        {
            DataGridViewCell cell = _dataGrid.CurrentCell;
            if (cell == null)
            {
                return;
            }

            CopyTextToClipboard(GetCellText(cell));
        }

        private void CopyRow_Click(object sender, EventArgs e)
        {
            CopyCurrentRow();
        }

        private void CopyCurrentRow()
        {
            DataGridViewRow row = _dataGrid.CurrentRow;
            if (row == null)
            {
                return;
            }

            var values = new List<string>();
            foreach (DataGridViewCell cell in row.Cells)
            {
                values.Add(GetCellText(cell));
            }

            CopyTextToClipboard(string.Join("\t", values));
        }

        private static string GetCellText(DataGridViewCell cell)
        {
            object value = cell.FormattedValue;
            return value == null ? string.Empty : Convert.ToString(value, CultureInfo.CurrentCulture);
        }

        private void CopyTextToClipboard(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            try
            {
                Clipboard.SetText(text);
                _statusLabel.Text = "Copied to clipboard.";
            }
            catch (ExternalException)
            {
                _statusLabel.Text = "Could not access the clipboard.";
            }
        }

        private sealed class SearchColumnChoice
        {
            public SearchColumnChoice(string name)
            {
                Name = name;
            }

            public string Name { get; private set; }

            public override string ToString()
            {
                return string.IsNullOrEmpty(Name) ? AllColumnsSearchText : Name;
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

    }
}
