using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace MiniSQLite.Helpers
{
    internal static class ToolbarIcons
    {
        private const int IconSize = 16;
        private const int RenderScale = 4;

        public static Image CreateOpenIcon()
        {
            return CreateIcon(DrawOpen);
        }

        public static Image CreateRefreshIcon()
        {
            return CreateIcon(DrawRefresh);
        }

        public static Image CreateCloseIcon()
        {
            return CreateIcon(DrawClose);
        }

        public static Image CreateAboutIcon()
        {
            return CreateIcon(DrawAbout);
        }

        private static Image CreateIcon(Action<Graphics> draw)
        {
            using (var large = new Bitmap(IconSize * RenderScale, IconSize * RenderScale, PixelFormat.Format32bppArgb))
            {
                using (var graphics = Graphics.FromImage(large))
                {
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    graphics.ScaleTransform(RenderScale, RenderScale);
                    draw(graphics);
                }

                var icon = new Bitmap(IconSize, IconSize, PixelFormat.Format32bppArgb);
                using (var graphics = Graphics.FromImage(icon))
                {
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    graphics.DrawImage(large, new Rectangle(0, 0, IconSize, IconSize));
                }

                return icon;
            }
        }

        private static void DrawOpen(Graphics graphics)
        {
            using (var pen = new Pen(SystemColors.ControlText, 1.2f))
            {
                pen.LineJoin = LineJoin.Round;
                using (var path = new GraphicsPath())
                {
                    path.AddLines(new[]
                    {
                        new PointF(2.5f, 12.5f),
                        new PointF(2.5f, 4.5f),
                        new PointF(6.5f, 4.5f),
                        new PointF(8f, 6.5f),
                        new PointF(13.5f, 6.5f),
                        new PointF(13.5f, 12.5f)
                    });
                    path.CloseFigure();
                    graphics.DrawPath(pen, path);
                }
            }
        }

        private static void DrawRefresh(Graphics graphics)
        {
            using (var pen = new Pen(SystemColors.ControlText, 1.4f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                graphics.DrawArc(pen, 3f, 3f, 10f, 10f, 45f, 270f);
                graphics.DrawLine(pen, 12.5f, 2.5f, 12.5f, 5.5f);
                graphics.DrawLine(pen, 12.5f, 5.5f, 9.5f, 5.5f);
            }
        }

        private static void DrawClose(Graphics graphics)
        {
            using (var pen = new Pen(SystemColors.ControlText, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                graphics.DrawLine(pen, 4f, 4f, 12f, 12f);
                graphics.DrawLine(pen, 12f, 4f, 4f, 12f);
            }
        }

        private static void DrawAbout(Graphics graphics)
        {
            using (var pen = new Pen(SystemColors.ControlText, 1.2f))
            using (var brush = new SolidBrush(SystemColors.ControlText))
            {
                graphics.DrawEllipse(pen, 3f, 3f, 10f, 10f);
                graphics.FillEllipse(brush, 7.4f, 5.2f, 1.2f, 1.2f);
                graphics.DrawLine(pen, 8f, 7.5f, 8f, 11.5f);
            }
        }
    }
}
