using System;
using System.Drawing;
using System.Windows.Forms;
using MiniSQLite.Helpers;

namespace MiniSQLite.Theming
{
    public static class Theme
    {
        private static readonly Color DefaultWindowBack = Color.FromArgb(30, 30, 30);
        private static readonly Color DefaultText = Color.FromArgb(221, 221, 221);

        public static readonly Color WindowBack =
            AppSettings.GetColor("BackgroundColor", DefaultWindowBack);
        public static readonly Color Text =
            AppSettings.GetColor("TextColor", DefaultText);

        private static readonly bool HasCustomColors =
            WindowBack != DefaultWindowBack || Text != DefaultText;

        public static readonly Color Surface = HasCustomColors
            ? Blend(WindowBack, Color.White, 0.028)
            : Color.FromArgb(37, 37, 38);
        public static readonly Color SurfaceAlt = HasCustomColors
            ? Blend(WindowBack, Color.White, 0.051)
            : Color.FromArgb(43, 43, 44);
        public static readonly Color SurfaceHover = HasCustomColors
            ? Blend(WindowBack, Color.White, 0.078)
            : Color.FromArgb(50, 50, 52);
        public static readonly Color Border = HasCustomColors
            ? Blend(WindowBack, Color.White, 0.11)
            : Color.FromArgb(58, 58, 60);
        public static readonly Color TextMuted = HasCustomColors
            ? Blend(Text, WindowBack, 0.30)
            : Color.FromArgb(126, 126, 126);
        public static readonly Color TextDisabled = HasCustomColors
            ? Blend(Text, WindowBack, 0.55)
            : Color.FromArgb(92, 92, 92);
        public static readonly Color SelectionBack = HasCustomColors
            ? Blend(WindowBack, Color.FromArgb(74, 111, 148), 0.40)
            : Color.FromArgb(46, 62, 80);
        public static readonly Color SelectionText = HasCustomColors
            ? Blend(Text, Color.White, 0.35)
            : Color.FromArgb(198, 198, 198);
        public static readonly Color Accent = Color.FromArgb(74, 111, 148);
        public static readonly Color GridLine = HasCustomColors
            ? Blend(WindowBack, Color.White, 0.07)
            : Color.FromArgb(48, 48, 50);
        public static readonly Color HeaderBack = HasCustomColors
            ? Blend(WindowBack, Color.White, 0.04)
            : Color.FromArgb(40, 40, 42);

        /// <summary>
        /// 进程级共享 UI 字体。避免每个窗体/控件各自 new Font 造成 GDI 句柄堆积，
        /// 由静态字段持有，进程退出时随 AppDomain 一起回收。
        /// </summary>
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

        /// <summary>
        /// 进程级共享表头/标题字体。
        /// </summary>
        public static readonly Font HeaderFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold, GraphicsUnit.Point);

        private static Color Blend(Color from, Color to, double weight)
        {
            return Color.FromArgb(
                Clamp(from.R + ((to.R - from.R) * weight)),
                Clamp(from.G + ((to.G - from.G) * weight)),
                Clamp(from.B + ((to.B - from.B) * weight)));
        }

        private static int Clamp(double value)
        {
            int component = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            return Math.Max(0, Math.Min(255, component));
        }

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
