using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace MiniSQLite.Helpers
{
    internal static class IconFactory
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

        public static Image CreateDatabaseIcon()
        {
            return CreateIcon(DrawDatabase);
        }

        public static Image CreateFolderIcon()
        {
            return CreateIcon(DrawFolder);
        }

        public static Image CreateTableIcon()
        {
            return CreateIcon(DrawTable);
        }

        public static Image CreateViewIcon()
        {
            return CreateIcon(DrawView);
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

        private static void DrawDatabase(Graphics graphics)
        {
            using (var pen = new Pen(SystemColors.ControlText, 1.2f))
            using (var brush = new SolidBrush(SystemColors.Window))
            {
                var body = new RectangleF(2.5f, 3.5f, 11f, 9f);
                graphics.FillRectangle(brush, body);
                graphics.DrawEllipse(pen, 2.5f, 2f, 11f, 3f);
                graphics.DrawArc(pen, 2.5f, 10f, 11f, 3f, 0f, 180f);
                graphics.DrawLine(pen, 2.5f, 3.5f, 2.5f, 11.5f);
                graphics.DrawLine(pen, 13.5f, 3.5f, 13.5f, 11.5f);
                graphics.DrawArc(pen, 2.5f, 5.5f, 11f, 3f, 0f, 180f);
            }
        }

        private static void DrawFolder(Graphics graphics)
        {
            using (var pen = new Pen(SystemColors.ControlText, 1.2f))
            using (var brush = new SolidBrush(Color.FromArgb(255, 226, 174)))
            {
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
                    graphics.FillPath(brush, path);
                    graphics.DrawPath(pen, path);
                }
            }
        }

        private static void DrawTable(Graphics graphics)
        {
            using (var pen = new Pen(SystemColors.ControlText, 1.2f))
            using (var headerBrush = new SolidBrush(Color.FromArgb(205, 226, 245)))
            using (var header = new RectangleF(2.5f, 3.5f, 11f, 2.5f))
            {
                graphics.FillRectangle(headerBrush, header);
                graphics.DrawRectangle(pen, 2.5f, 3.5f, 11f, 9f);
                graphics.DrawLine(pen, 2.5f, 6f, 13.5f, 6f);
                graphics.DrawLine(pen, 2.5f, 9f, 13.5f, 9f);
                graphics.DrawLine(pen, 6f, 3.5f, 6f, 12.5f);
                graphics.DrawLine(pen, 10f, 3.5f, 10f, 12.5f);
            }
        }

        private static void DrawView(Graphics graphics)
        {
            using (var pen = new Pen(SystemColors.ControlText, 1.2f))
            using (var brush = new SolidBrush(SystemColors.Window))
            using (var path = new GraphicsPath())
            {
                path.AddBezier(2f, 8f, 4.5f, 3.5f, 11.5f, 3.5f, 14f, 8f);
                path.AddBezier(14f, 8f, 11.5f, 12.5f, 4.5f, 12.5f, 2f, 8f);
                path.CloseFigure();
                graphics.FillPath(brush, path);
                graphics.DrawPath(pen, path);
                graphics.FillEllipse(brush, 6.25f, 6.25f, 3.5f, 3.5f);
                graphics.DrawEllipse(pen, 6.25f, 6.25f, 3.5f, 3.5f);
            }
        }
    }
}
