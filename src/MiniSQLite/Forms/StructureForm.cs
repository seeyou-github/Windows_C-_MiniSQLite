using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using MiniSQLite.Controls;
using MiniSQLite.Helpers;
using MiniSQLite.Models;
using MiniSQLite.Theming;

namespace MiniSQLite.Forms
{
    public class StructureForm : DarkForm
    {
        private readonly DataGridView _structureGrid;

        public StructureForm(DatabaseObject databaseObject, IList<ColumnInfo> columns)
        {
            if (databaseObject == null)
            {
                throw new ArgumentNullException(nameof(databaseObject));
            }

            Text = "Structure - " + databaseObject.Name;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(680, 430);
            MinimumSize = new Size(500, 320);
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            KeyPreview = true;
            BackColor = Theme.WindowBack;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(10),
                Margin = Padding.Empty,
                BackColor = Theme.WindowBack
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var header = new Label
            {
                Text = databaseObject.TypeDisplayName + ": " + databaseObject.Name,
                AutoSize = true,
                ForeColor = Theme.TextMuted,
                BackColor = Theme.WindowBack,
                Margin = new Padding(0, 0, 0, 8)
            };

            _structureGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BorderStyle = BorderStyle.None,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText,
                EnableHeadersVisualStyles = false
            };
            Theme.ApplyDataGridView(_structureGrid);
            _structureGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            _structureGrid.Columns.Add(CreateColumn("ColumnName", "Name", 28));
            _structureGrid.Columns.Add(CreateColumn("ColumnType", "Type", 22));
            _structureGrid.Columns.Add(CreateColumn("NotNull", "Not Null", 12));
            _structureGrid.Columns.Add(CreateColumn("DefaultValue", "Default", 24));
            _structureGrid.Columns.Add(CreateColumn("PrimaryKey", "Primary Key", 14));
            BindColumns(columns, databaseObject.ObjectType);

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.RightToLeft,
                Margin = new Padding(0, 8, 0, 0),
                BackColor = Theme.WindowBack
            };

            var closeButton = new DarkButton
            {
                Text = "Close",
                DialogResult = DialogResult.Cancel,
                Margin = Padding.Empty
            };
            footer.Controls.Add(closeButton);

            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(_structureGrid, 0, 1);
            layout.Controls.Add(footer, 0, 2);

            Controls.Add(layout);
            CancelButton = closeButton;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            DarkModeHelper.EnableDarkTitleBar(this);
            DarkModeHelper.ApplyExplorerTheme(_structureGrid);
        }

        private void BindColumns(IList<ColumnInfo> columns, DatabaseObjectType objectType)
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

        private static DataGridViewTextBoxColumn CreateColumn(
            string name,
            string headerText,
            int fillWeight)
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
    }
}
