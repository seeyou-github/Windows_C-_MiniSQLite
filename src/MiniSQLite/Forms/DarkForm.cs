using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MiniSQLite.Helpers;
using MiniSQLite.Theming;

namespace MiniSQLite.Forms
{
    public class DarkForm : Form
    {
        private const int WmEraseBkgnd = 0x0002;
        private const int GwlExStyle = -20;
        private const int WsExLayered = 0x00080000;
        private const uint LwaAlpha = 0x00000002;
        private const uint SwpNosize = 0x0001;
        private const uint SwpNomove = 0x0002;
        private const uint SwpNozorder = 0x0004;
        private const uint SwpNoactivate = 0x0010;
        private const uint SwpFramechanged = 0x0020;

        private int _originalExStyle;
        private bool _flickerFreeShowPending = true;

        protected DarkForm()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true);
            BackColor = Theme.WindowBack;

            Icon applicationIcon = IconFactory.CreateApplicationIcon();
            if (applicationIcon != null)
            {
                Icon = applicationIcon;
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams createParams = base.CreateParams;
                if (_flickerFreeShowPending)
                {
                    createParams.ExStyle |= WsExLayered;
                }

                return createParams;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            if (!_flickerFreeShowPending)
            {
                return;
            }

            _originalExStyle = GetWindowLong(Handle, GwlExStyle) & ~WsExLayered;
            SetWindowLong(Handle, GwlExStyle, _originalExStyle | WsExLayered);
            SetLayeredWindowAttributes(Handle, 0, 0, LwaAlpha);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (!_flickerFreeShowPending)
            {
                return;
            }

            _flickerFreeShowPending = false;

            Invalidate(true);
            Update();

            SetLayeredWindowAttributes(Handle, 0, 255, LwaAlpha);
            SetWindowLong(Handle, GwlExStyle, _originalExStyle);
            SetWindowPos(
                Handle,
                IntPtr.Zero,
                0,
                0,
                0,
                0,
                SwpNosize | SwpNomove | SwpNozorder | SwpNoactivate | SwpFramechanged);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var brush = new SolidBrush(Theme.WindowBack))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmEraseBkgnd)
            {
                using (Graphics graphics = Graphics.FromHdc(m.WParam))
                using (var brush = new SolidBrush(Theme.WindowBack))
                {
                    graphics.FillRectangle(brush, ClientRectangle);
                }

                m.Result = (IntPtr)1;
                return;
            }

            base.WndProc(ref m);
        }

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool SetLayeredWindowAttributes(
            IntPtr hWnd,
            uint crKey,
            byte bAlpha,
            uint dwFlags);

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
