using System;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniSQLite.Controls;
using MiniSQLite.Forms;
using MiniSQLite.Theming;

namespace MiniSQLite.Tests
{
    [TestClass]
    public class ThemeTests
    {
        [TestMethod]
        public void Theme_UsesDarkLowContrastPalette()
        {
            Assert.IsTrue(Theme.WindowBack.GetBrightness() < 0.2F);
            Assert.IsTrue(Theme.Surface.GetBrightness() < 0.3F);
            Assert.IsTrue(Theme.Text.GetBrightness() < 0.8F);
            Assert.IsTrue(Theme.Text.GetBrightness() > Theme.TextMuted.GetBrightness());
        }

        [TestMethod]
        public void AboutForm_IsRemoved()
        {
            Assert.IsNull(typeof(MainForm).Assembly.GetType("MiniSQLite.Forms.AboutForm", false));
        }

        [STATestMethod]
        public void MainForm_UsesDarkContentTabsAndNoAboutButton()
        {
            using (var form = new MainForm())
            {
                DarkTabControl tabs = FindControl<DarkTabControl>(form);
                ToolStrip toolStrip = FindControl<ToolStrip>(form);
                Assert.IsNotNull(tabs);
                Assert.IsNotNull(toolStrip);
                Assert.AreEqual(toolStrip.Height, tabs.ItemSize.Height);
                Assert.IsTrue(tabs.ItemSize.Height > 0);
                Assert.IsFalse(ContainsToolStripItem(form, "About"));

                TextBox searchBox = FindControl<TextBox>(form);
                Assert.IsNotNull(searchBox);
                Assert.AreEqual(BorderStyle.None, searchBox.BorderStyle);
                Assert.IsNotNull(searchBox.Parent);
                Assert.AreEqual(Theme.Border, searchBox.Parent.BackColor);
            }
        }

        [STATestMethod]
        public void DataGridView_UsesBorderlessDarkChrome()
        {
            using (var grid = new DataGridView())
            {
                Theme.ApplyDataGridView(grid);

                Assert.AreEqual(BorderStyle.None, grid.BorderStyle);
                Assert.AreEqual(
                    DataGridViewHeaderBorderStyle.None,
                    grid.ColumnHeadersBorderStyle);
                Assert.AreEqual(
                    DataGridViewHeaderBorderStyle.None,
                    grid.RowHeadersBorderStyle);
                Assert.AreEqual(Theme.HeaderBack, grid.ColumnHeadersDefaultCellStyle.BackColor);
                Assert.AreEqual(Theme.Surface, grid.DefaultCellStyle.BackColor);
            }
        }

        [STATestMethod]
        public void TextBox_UsesBorderlessStyleForCustomHost()
        {
            using (var box = new TextBox())
            {
                Theme.ApplyTextBox(box);

                Assert.AreEqual(BorderStyle.None, box.BorderStyle);
                Assert.AreEqual(Theme.SurfaceAlt, box.BackColor);
            }
        }

        private static T FindControl<T>(Control parent) where T : Control
        {
            foreach (Control child in parent.Controls)
            {
                var match = child as T;
                if (match != null)
                {
                    return match;
                }

                T nested = FindControl<T>(child);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static bool ContainsToolStripItem(Control parent, string text)
        {
            foreach (Control child in parent.Controls)
            {
                var toolStrip = child as ToolStrip;
                if (toolStrip != null)
                {
                    foreach (ToolStripItem item in toolStrip.Items)
                    {
                        if (string.Equals(item.Text, text, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }

                if (ContainsToolStripItem(child, text))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
