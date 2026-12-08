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
        private const int WmPrintClient = 0x0318;
        private const int WmCtlColorListBox = 0x0132;
        private const int WmCtlColorEdit = 0x0133;
        private const int GwlStyle = -16;
        private const int GwlExStyle = -20;
        private const int WsBorder = 0x00800000;
        private const int WsExClientEdge = 0x00000200;
        private const int WsExStaticEdge = 0x00020000;
        private const int WsExWindowEdge = 0x00000100;
        private const uint SwpNosize = 0x0001;
        private const uint SwpNomove = 0x0002;
        private const uint SwpNozorder = 0x0004;
        private const uint SwpFramechanged = 0x0020;

        private IntPtr _listBackgroundBrush;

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
            int borderExStyles = WsExClientEdge | WsExStaticEdge | WsExWindowEdge;
            if ((exStyle & borderExStyles) != 0)
            {
                SetWindowLong(Handle, GwlExStyle, exStyle & ~borderExStyles);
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

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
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
                // Nothing to erase: the whole client area is painted in WM_PAINT.
                m.Result = (IntPtr)1;
                return;
            }

            if (m.Msg == WmPaint)
            {
                // Paint entirely on our own. Calling the native handler first would
                // let the themed control flash its white "hot" background before we
                // overdraw it, which is what made the control flicker on hover.
                PaintClientArea();
                m.Result = IntPtr.Zero;
                return;
            }

            if (m.Msg == WmCtlColorListBox || m.Msg == WmCtlColorEdit)
            {
                // The native drop-down list asks its parent for a background brush
                // before painting. Without this it uses COLOR_WINDOW, which shows up
                // as a white band below the last item while the list opens.
                IntPtr brush = GetListBackgroundBrush();
                if (brush != IntPtr.Zero)
                {
                    SetBkColor(m.WParam, ToColorRef(Theme.SurfaceAlt));
                    SetTextColor(
                        m.WParam,
                        ToColorRef(Enabled ? Theme.Text : Theme.TextDisabled));
                    m.Result = brush;
                    return;
                }
            }

            if (m.Msg == WmPrintClient && m.WParam != IntPtr.Zero)
            {
                using (Graphics graphics = Graphics.FromHdc(m.WParam))
                {
                    DrawControl(graphics);
                }

                m.Result = IntPtr.Zero;
                return;
            }

            base.WndProc(ref m);
        }

        private IntPtr GetListBackgroundBrush()
        {
            if (_listBackgroundBrush == IntPtr.Zero)
            {
                _listBackgroundBrush = CreateSolidBrush(ToColorRef(Theme.SurfaceAlt));
            }

            return _listBackgroundBrush;
        }

        private static uint ToColorRef(Color color)
        {
            return (uint)(color.R | (color.G << 8) | (color.B << 16));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (_listBackgroundBrush != IntPtr.Zero)
            {
                DeleteObject(_listBackgroundBrush);
                _listBackgroundBrush = IntPtr.Zero;
            }
        }

        private void PaintClientArea()
        {
            var paintStruct = new PaintStruct { Reserved = new byte[32] };
            IntPtr hdc = BeginPaint(Handle, ref paintStruct);
            try
            {
                if (hdc == IntPtr.Zero)
                {
                    return;
                }

                using (Graphics graphics = Graphics.FromHdc(hdc))
                {
                    DrawControl(graphics);
                }
            }
            finally
            {
                EndPaint(Handle, ref paintStruct);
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
            if (buttonWidth < ClientSize.Width)
            {
                var button = new Rectangle(
                    ClientSize.Width - buttonWidth,
                    0,
                    buttonWidth,
                    ClientSize.Height - 1);

                using (var brush = new SolidBrush(Enabled ? Theme.SurfaceAlt : Theme.WindowBack))
                {
                    graphics.FillRectangle(brush, button);
                }

                using (var separator = new Pen(Theme.Border))
                {
                    graphics.DrawLine(
                        separator,
                        button.Left,
                        button.Top,
                        button.Left,
                        button.Bottom);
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

            using (var border = new Pen(Theme.Border))
            {
                graphics.DrawRectangle(
                    border,
                    0,
                    0,
                    Math.Max(0, ClientSize.Width - 1),
                    Math.Max(0, ClientSize.Height - 1));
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

        [StructLayout(LayoutKind.Sequential)]
        private struct PaintStruct
        {
            public IntPtr Hdc;
            public bool Erase;
            public Rect Paint;
            public bool Restore;
            public bool IncUpdate;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr BeginPaint(IntPtr hWnd, ref PaintStruct paintStruct);

        [DllImport("user32.dll")]
        private static extern bool EndPaint(IntPtr hWnd, ref PaintStruct paintStruct);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateSolidBrush(uint colorRef);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr handle);

        [DllImport("gdi32.dll")]
        private static extern uint SetBkColor(IntPtr hdc, uint colorRef);

        [DllImport("gdi32.dll")]
        private static extern uint SetTextColor(IntPtr hdc, uint colorRef);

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
