using System;
using System.Drawing;
using System.Windows.Forms;
using MiniSQLite.Helpers;
using MiniSQLite.Theming;

namespace MiniSQLite.Controls
{
    public class DarkComboBox : ComboBox
    {
        private const int WmPaint = 0x000F;

        public DarkComboBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            BackColor = Theme.SurfaceAlt;
            ForeColor = Theme.Text;
            ItemHeight = 20;
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            ItemHeight = Math.Max(20, Font.Height + 4);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnDropDown(EventArgs e)
        {
            base.OnDropDown(e);
            DarkModeHelper.ApplyComboBoxDropDown(this);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == WmPaint)
            {
                using (Graphics graphics = Graphics.FromHwnd(Handle))
                {
                    DrawButton(graphics);
                }
            }
        }

        private void DrawButton(Graphics graphics)
        {
            int buttonWidth = SystemInformation.VerticalScrollBarWidth + 2;
            if (buttonWidth >= ClientSize.Width)
            {
                return;
            }

            var button = new Rectangle(
                ClientSize.Width - buttonWidth,
                0,
                buttonWidth,
                ClientSize.Height - 1);

            using (var brush = new SolidBrush(Enabled ? Theme.SurfaceAlt : Theme.WindowBack))
            {
                graphics.FillRectangle(brush, button);
            }

            using (var border = new Pen(Theme.Border))
            {
                graphics.DrawLine(
                    border,
                    button.Left,
                    button.Top,
                    button.Left,
                    button.Bottom);
                graphics.DrawRectangle(
                    border,
                    0,
                    0,
                    ClientSize.Width - 1,
                    ClientSize.Height - 1);
            }

            int centerX = button.Left + (button.Width / 2);
            int centerY = button.Top + (button.Height / 2);
            Color arrowColor = Enabled ? Theme.TextMuted : Theme.TextDisabled;

            using (var arrow = new Pen(arrowColor, 1.4F))
            {
                graphics.DrawLine(arrow, centerX - 3, centerY - 1, centerX, centerY + 2);
                graphics.DrawLine(arrow, centerX, centerY + 2, centerX + 3, centerY - 1);
            }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0)
            {
                using (var brush = new SolidBrush(BackColor))
                {
                    e.Graphics.FillRectangle(brush, e.Bounds);
                }

                return;
            }

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color background = selected ? Theme.SelectionBack : BackColor;
            Color foreground = selected ? Theme.SelectionText : ForeColor;

            using (var brush = new SolidBrush(background))
            {
                e.Graphics.FillRectangle(brush, e.Bounds);
            }

            int rightPadding =
                (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit ? 22 : 0;
            var textBounds = new Rectangle(
                e.Bounds.X + 4,
                e.Bounds.Y,
                Math.Max(0, e.Bounds.Width - 4 - rightPadding),
                e.Bounds.Height);

            TextRenderer.DrawText(
                e.Graphics,
                GetItemText(Items[e.Index]),
                Font,
                textBounds,
                foreground,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis);
        }
    }
}
