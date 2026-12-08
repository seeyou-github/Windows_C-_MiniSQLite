using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MiniSQLite.Helpers;
using MiniSQLite.Theming;

namespace MiniSQLite.Controls
{
    public class DarkComboBox : ComboBox
    {
        private const int WmPaint = 0x000F;
        private const int WmEraseBkgnd = 0x0002;
        private const int GwlStyle = -16;
        private const int GwlExStyle = -20;
        private const int WsBorder = 0x00800000;
        private const int WsExClientEdge = 0x00000200;
        private const uint SwpNosize = 0x0001;
        private const uint SwpNomove = 0x0002;
        private const uint SwpNozorder = 0x0004;
        private const uint SwpFramechanged = 0x0020;

        public DarkComboBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            BackColor = Theme.SurfaceAlt;
            ForeColor = Theme.Text;
            ItemHeight = 20;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            int style = GetWindowLong(Handle, GwlStyle);
            if ((style & WsBorder) != 0)
            {
                SetWindowLong(Handle, GwlStyle, style & ~WsBorder);
            }

            int exStyle = GetWindowLong(Handle, GwlExStyle);
            if ((exStyle & WsExClientEdge) != 0)
            {
                SetWindowLong(Handle, GwlExStyle, exStyle & ~WsExClientEdge);
            }

            SetWindowPos(
                Handle,
                IntPtr.Zero,
                0,
                0,
                0,
                0,
                SwpNosize | SwpNomove | SwpNozorder | SwpFramechanged);
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Invalidate();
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

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnDropDown(EventArgs e)
        {
            base.OnDropDown(e);
            DarkModeHelper.ApplyComboBoxDropDown(this);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmEraseBkgnd)
            {
                m.Result = (IntPtr)1;
                return;
            }

            base.WndProc(ref m);

            if (m.Msg == WmPaint)
            {
                using (Graphics graphics = Graphics.FromHwnd(Handle))
                {
                    DrawControl(graphics);
                }
            }
        }

        private void DrawControl(Graphics graphics)
        {
            using (var brush = new SolidBrush(Enabled ? Theme.SurfaceAlt : Theme.WindowBack))
            {
                graphics.FillRectangle(brush, ClientRectangle);
            }

            int buttonWidth = GetButtonWidth();
            if (buttonWidth < ClientSize.Width)
            {
                var textBounds = new Rectangle(
                    4,
                    0,
                    Math.Max(0, ClientSize.Width - buttonWidth - 8),
                    ClientSize.Height);

                TextRenderer.DrawText(
                    graphics,
                    Text ?? string.Empty,
                    Font,
                    textBounds,
                    Enabled ? Theme.Text : Theme.TextDisabled,
                    TextFormatFlags.Left |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPrefix);
            }

            DrawButton(graphics);
        }

        private static int GetButtonWidth()
        {
            return SystemInformation.VerticalScrollBarWidth + 2;
        }

        private void DrawButton(Graphics graphics)
        {
            int buttonWidth = GetButtonWidth();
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

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int x,
            int y,
            int cx,
            int cy,
            uint uFlags);
    }
}
