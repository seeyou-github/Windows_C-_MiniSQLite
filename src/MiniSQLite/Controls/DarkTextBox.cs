using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MiniSQLite.Theming;

namespace MiniSQLite.Controls
{
    public class DarkTextBox : TextBox
    {
        private const int WmPaint = 0x000F;
        private const int EmSetMargins = 0x00D3;
        private const int EcLeftMargin = 0x0001;
        private const int EcRightMargin = 0x0002;
        private const int TextMargin = 3;

        public DarkTextBox()
        {
            BorderStyle = BorderStyle.None;
            BackColor = Theme.SurfaceAlt;
            ForeColor = Theme.Text;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SendMessage(
                Handle,
                EmSetMargins,
                (IntPtr)(EcLeftMargin | EcRightMargin),
                (IntPtr)((TextMargin << 16) | TextMargin));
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

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg != WmPaint || ClientSize.Width < 2 || ClientSize.Height < 2)
            {
                return;
            }

            using (Graphics graphics = Graphics.FromHwnd(Handle))
            using (var border = new Pen(Focused && Enabled ? Theme.Accent : Theme.Border))
            {
                graphics.DrawRectangle(
                    border,
                    0,
                    0,
                    ClientSize.Width - 1,
                    ClientSize.Height - 1);
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(
            IntPtr hWnd,
            int msg,
            IntPtr wParam,
            IntPtr lParam);
    }
}
