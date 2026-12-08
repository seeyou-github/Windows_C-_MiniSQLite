using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MiniSQLite.Theming;

namespace MiniSQLite.Controls
{
    public class DarkTreeView : TreeView
    {
        public DarkTreeView()
        {
            DrawMode = TreeViewDrawMode.OwnerDrawAll;
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            BorderStyle = BorderStyle.None;
            HideSelection = false;
            FullRowSelect = true;
            ShowLines = false;
            ShowPlusMinus = true;
            ShowNodeToolTips = true;
            ItemHeight = 24;
        }

        protected override void OnDrawNode(DrawTreeNodeEventArgs e)
        {
            if (e.Node == null)
            {
                return;
            }

            e.DrawDefault = false;

            bool selected = (e.State & TreeNodeStates.Selected) == TreeNodeStates.Selected;
            var row = new Rectangle(0, e.Bounds.Top, ClientSize.Width, e.Bounds.Height);
            Color background = selected ? Theme.SelectionBack : Theme.Surface;
            using (var brush = new SolidBrush(background))
            {
                e.Graphics.FillRectangle(brush, row);
            }

            int glyphX = 4 + (e.Node.Level * Indent);
            int centerY = row.Top + (row.Height / 2);

            if (e.Node.Nodes.Count > 0)
            {
                using (var pen = new Pen(Theme.TextMuted, 1.4F))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;

                    if (e.Node.IsExpanded)
                    {
                        e.Graphics.DrawLines(
                            pen,
                            new[]
                            {
                                new Point(glyphX - 3, centerY - 2),
                                new Point(glyphX, centerY + 1),
                                new Point(glyphX + 3, centerY - 2)
                            });
                    }
                    else
                    {
                        e.Graphics.DrawLines(
                            pen,
                            new[]
                            {
                                new Point(glyphX - 2, centerY - 3),
                                new Point(glyphX + 1, centerY),
                                new Point(glyphX - 2, centerY + 3)
                            });
                    }
                }
            }

            int imageX = glyphX + 14;
            int imageWidth = ImageList == null ? 0 : ImageList.ImageSize.Width;
            Image image = GetNodeImage(e.Node);
            if (image != null)
            {
                e.Graphics.DrawImage(
                    image,
                    new Rectangle(
                        imageX,
                        centerY - (image.Height / 2),
                        image.Width,
                        image.Height));
            }

            int textX = imageX + imageWidth + 6;
            Color textColor;
            if (!Enabled)
            {
                textColor = Theme.TextDisabled;
            }
            else if (selected)
            {
                textColor = Theme.SelectionText;
            }
            else if (e.Node.Tag == null && e.Node.Name != "database")
            {
                textColor = Theme.TextMuted;
            }
            else
            {
                textColor = Theme.Text;
            }

            TextRenderer.DrawText(
                e.Graphics,
                e.Node.Text,
                e.Node.NodeFont ?? Font,
                new Rectangle(textX, row.Top, System.Math.Max(0, row.Right - textX - 4), row.Height),
                textColor,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis);
        }

        private Image GetNodeImage(TreeNode node)
        {
            if (ImageList == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(node.ImageKey) &&
                ImageList.Images.ContainsKey(node.ImageKey))
            {
                return ImageList.Images[node.ImageKey];
            }

            if (node.ImageIndex >= 0 && node.ImageIndex < ImageList.Images.Count)
            {
                return ImageList.Images[node.ImageIndex];
            }

            return null;
        }
    }
}
