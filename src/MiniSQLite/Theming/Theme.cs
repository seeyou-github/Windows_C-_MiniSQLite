using System.Drawing;
using System.Windows.Forms;

namespace MiniSQLite.Theming
{
    public static class Theme
    {
        public static readonly Color WindowBack = Color.FromArgb(30, 30, 30);
        public static readonly Color Surface = Color.FromArgb(37, 37, 38);
        public static readonly Color SurfaceAlt = Color.FromArgb(43, 43, 44);
        public static readonly Color SurfaceHover = Color.FromArgb(50, 50, 52);
        public static readonly Color Border = Color.FromArgb(58, 58, 60);
        public static readonly Color Text = Color.FromArgb(168, 168, 168);
        public static readonly Color TextMuted = Color.FromArgb(126, 126, 126);
        public static readonly Color TextDisabled = Color.FromArgb(92, 92, 92);
        public static readonly Color SelectionBack = Color.FromArgb(46, 62, 80);
        public static readonly Color SelectionText = Color.FromArgb(198, 198, 198);
        public static readonly Color Accent = Color.FromArgb(74, 111, 148);
        public static readonly Color GridLine = Color.FromArgb(48, 48, 50);
        public static readonly Color HeaderBack = Color.FromArgb(40, 40, 42);

        public static ToolStripRenderer CreateToolStripRenderer()
        {
            return new DarkToolStripRenderer();
        }

        public static void ApplyToolStrip(ToolStrip strip)
        {
            if (strip == null)
            {
                return;
            }

            strip.BackColor = Surface;
            strip.ForeColor = Text;
            strip.Renderer = CreateToolStripRenderer();
        }

        public static void ApplyStatusStrip(StatusStrip strip)
        {
            if (strip == null)
            {
                return;
            }

            strip.BackColor = Surface;
            strip.ForeColor = TextMuted;
            strip.Renderer = CreateToolStripRenderer();
            strip.SizingGrip = false;
        }

        public static void ApplyDataGridView(DataGridView grid)
        {
            if (grid == null)
            {
                return;
            }

            grid.BackgroundColor = WindowBack;
            grid.GridColor = GridLine;
            grid.BorderStyle = BorderStyle.None;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.EnableHeadersVisualStyles = false;

            grid.ColumnHeadersDefaultCellStyle.BackColor = HeaderBack;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = TextMuted;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = HeaderBack;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextMuted;

            grid.RowHeadersDefaultCellStyle.BackColor = HeaderBack;
            grid.RowHeadersDefaultCellStyle.ForeColor = TextMuted;
            grid.RowHeadersDefaultCellStyle.SelectionBackColor = HeaderBack;
            grid.RowHeadersDefaultCellStyle.SelectionForeColor = TextMuted;

            if (grid.TopLeftHeaderCell != null)
            {
                grid.TopLeftHeaderCell.Style.BackColor = HeaderBack;
                grid.TopLeftHeaderCell.Style.ForeColor = TextMuted;
                grid.TopLeftHeaderCell.Style.SelectionBackColor = HeaderBack;
                grid.TopLeftHeaderCell.Style.SelectionForeColor = TextMuted;
            }

            grid.DefaultCellStyle.BackColor = Surface;
            grid.DefaultCellStyle.ForeColor = Text;
            grid.DefaultCellStyle.SelectionBackColor = SelectionBack;
            grid.DefaultCellStyle.SelectionForeColor = SelectionText;

            grid.AlternatingRowsDefaultCellStyle.BackColor = SurfaceAlt;
            grid.AlternatingRowsDefaultCellStyle.ForeColor = Text;
            grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = SelectionBack;
            grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = SelectionText;
        }

        public static void ApplyTextBox(TextBox box)
        {
            if (box == null)
            {
                return;
            }

            box.BackColor = SurfaceAlt;
            box.ForeColor = Text;
            box.BorderStyle = BorderStyle.None;
        }

        public static void ApplyComboBox(ComboBox combo)
        {
            if (combo == null)
            {
                return;
            }

            combo.BackColor = SurfaceAlt;
            combo.ForeColor = Text;
            combo.FlatStyle = FlatStyle.Flat;
        }
    }
}
