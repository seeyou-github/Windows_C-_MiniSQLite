using System;
using System.Drawing;
using System.Windows.Forms;
using MiniSQLite.Theming;

namespace MiniSQLite.Controls
{
    public class DarkButton : Button
    {
        private bool _hovered;
        private bool _pressed;

        public DarkButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = Theme.SurfaceAlt;
            ForeColor = Theme.Text;
            AutoSize = true;
            Padding = new Padding(10, 3, 10, 3);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            _pressed = true;
            Invalidate();
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Color background = Theme.SurfaceAlt;
            if (!Enabled)
            {
                background = Theme.Surface;
            }
            else if (_pressed)
            {
                background = Theme.SelectionBack;
            }
            else if (_hovered)
            {
                background = Theme.SurfaceHover;
            }

            using (var brush = new SolidBrush(background))
            {
                pevent.Graphics.FillRectangle(brush, ClientRectangle);
            }

            Color borderColor = Focused && Enabled ? Theme.Accent : Theme.Border;
            using (var pen = new Pen(borderColor))
            {
                pevent.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }

            Color textColor = Enabled ? Theme.Text : Theme.TextDisabled;
            TextRenderer.DrawText(
                pevent.Graphics,
                Text,
                Font,
                ClientRectangle,
                textColor,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis);
        }
    }
}
