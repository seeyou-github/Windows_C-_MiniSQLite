using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniSQLite.Controls;
using MiniSQLite.Forms;
using MiniSQLite.Models;
using MiniSQLite.Theming;

namespace MiniSQLite.Tests
{
    [TestClass]
    public class ThemeTests
    {
        private const int WmEraseBkgnd = 0x0002;

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [TestMethod]
        public void Theme_UsesDarkLowContrastPalette()
        {
            Assert.IsTrue(Theme.WindowBack.GetBrightness() < 0.2F);
            Assert.IsTrue(Theme.Surface.GetBrightness() < 0.3F);
            Assert.IsTrue(Theme.Text.GetBrightness() < 0.9F);
            Assert.IsTrue(Theme.Text.GetBrightness() > Theme.TextMuted.GetBrightness());
        }

        [TestMethod]
        public void AboutForm_IsRemoved()
        {
            Assert.IsNull(typeof(MainForm).Assembly.GetType("MiniSQLite.Forms.AboutForm", false));
        }

        [STATestMethod]
        public void MainForm_UsesDarkContentAndTreeStructureMenu()
        {
            using (var form = new MainForm())
            {
                Assert.IsNull(FindControl<TabControl>(form));
                Assert.IsNull(FindControl<StatusStrip>(form));
                ToolStrip toolStrip = FindControl<ToolStrip>(form);
                Assert.IsNotNull(toolStrip);
                Assert.IsFalse(ContainsToolStripItem(form, "About"));

                TreeView tree = FindControl<TreeView>(form);
                Assert.IsNotNull(tree);
                Assert.IsNotNull(tree.ContextMenuStrip);
                Assert.IsTrue(ContainsContextMenuItem(tree.ContextMenuStrip, "Show Structure"));

                TextBox searchBox = FindControl<TextBox>(form);
                Assert.IsNotNull(searchBox);
                Assert.IsInstanceOfType(searchBox, typeof(DarkTextBox));
                Assert.AreEqual(BorderStyle.None, searchBox.BorderStyle);
            }
        }

        [STATestMethod]
        public void MainForm_UsesApplicationIcon()
        {
            using (var form = new MainForm())
            {
                Assert.IsNotNull(form.Icon);
            }
        }

        [STATestMethod]
        public void DarkForm_EraseBackgroundWithNullHdc_DoesNotThrow()
        {
            // Windows sends WM_ERASEBKGND with a null HDC while a window is being
            // destroyed. That used to raise ArgumentNullException("hdc") and pop an
            // unexpected-error dialog whenever a dialog closed or the app exited.
            using (var form = new CellContentForm("data", 1, "value", false))
            {
                IntPtr handle = form.Handle;
                Assert.AreNotEqual(IntPtr.Zero, handle);

                IntPtr result = SendMessage(handle, WmEraseBkgnd, IntPtr.Zero, IntPtr.Zero);

                Assert.AreEqual((IntPtr)1, result);
            }
        }

        [STATestMethod]
        public void MainForm_DataGridColumnsFillAvailableWidth()
        {
            using (var form = new MainForm())
            {
                DataGridView grid = FindControl<DataGridView>(form);
                Assert.IsNotNull(grid);
                Assert.AreEqual(DataGridViewAutoSizeColumnsMode.Fill, grid.AutoSizeColumnsMode);
            }
        }

        [STATestMethod]
        public void MainForm_WindowSizeRespectsMinimum()
        {
            using (var form = new MainForm())
            {
                Assert.IsTrue(form.ClientSize.Width >= form.MinimumSize.Width);
                Assert.IsTrue(form.ClientSize.Height >= form.MinimumSize.Height);
            }
        }

        [STATestMethod]
        public void MainForm_SearchAndPagerControlsMatchComboBoxHeight()
        {
            using (var form = new MainForm())
            {
                var controls = new List<Control>();
                CollectControls(form, controls);

                List<DarkComboBox> combos = controls.OfType<DarkComboBox>().ToList();
                Assert.AreEqual(2, combos.Count);

                foreach (DarkComboBox combo in combos)
                {
                    foreach (Control sibling in combo.Parent.Controls)
                    {
                        if (sibling is Label || sibling is TextBox ||
                            sibling is Button || sibling is ComboBox)
                        {
                            Assert.AreEqual(
                                combo.Height,
                                sibling.Height,
                                sibling.Text + " height should match " + combo.Text);
                            Assert.IsTrue(
                                sibling.Width > 0,
                                sibling.Text + " width should be positive");
                        }
                    }
                }
            }
        }

        [STATestMethod]
        public void CellContentForm_ShowsFullContentWithScrolling()
        {
            string content = new string('x', 40000);

            using (var form = new CellContentForm("data", 7, content, false))
            {
                Assert.AreEqual("Cell Content - data", form.Text);

                TextBox box = FindControl<TextBox>(form);
                Assert.IsNotNull(box);
                Assert.AreEqual(content, box.Text);
                Assert.IsTrue(box.Multiline);
                Assert.IsTrue(box.ReadOnly);
                Assert.AreEqual(ScrollBars.Both, box.ScrollBars);
                Assert.AreEqual(int.MaxValue, box.MaxLength);
            }

            using (var form = new CellContentForm("note", 1, string.Empty, true))
            {
                TextBox box = FindControl<TextBox>(form);
                Assert.IsNotNull(box);
                Assert.AreEqual("(NULL)", box.Text);
            }
        }

        [STATestMethod]
        public void StructureForm_BindsTableStructure()
        {
            var columns = new List<ColumnInfo>
            {
                new ColumnInfo("id", "INTEGER", true, null, 1),
                new ColumnInfo("name", "TEXT", false, "'unknown'", 0)
            };

            using (var form = new StructureForm(
                new DatabaseObject("users", DatabaseObjectType.Table),
                columns))
            {
                Assert.AreEqual("Structure - users", form.Text);

                DataGridView grid = FindControl<DataGridView>(form);
                Assert.IsNotNull(grid);
                Assert.AreEqual(2, grid.Rows.Count);
                Assert.AreEqual("id", grid.Rows[0].Cells[0].Value);
                Assert.AreEqual("INTEGER", grid.Rows[0].Cells[1].Value);
                Assert.AreEqual("Yes", grid.Rows[0].Cells[2].Value);
                Assert.AreEqual("Yes", grid.Rows[0].Cells[4].Value);
                Assert.AreEqual("name", grid.Rows[1].Cells[0].Value);
                Assert.AreEqual("'unknown'", grid.Rows[1].Cells[3].Value);
                Assert.AreEqual("No", grid.Rows[1].Cells[4].Value);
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
        public void DarkTextBox_UsesBorderlessDarkChrome()
        {
            using (var box = new DarkTextBox())
            {
                Theme.ApplyTextBox(box);

                Assert.AreEqual(BorderStyle.None, box.BorderStyle);
                Assert.AreEqual(Theme.SurfaceAlt, box.BackColor);
            }
        }

        private static void CollectControls(Control parent, ICollection<Control> controls)
        {
            foreach (Control child in parent.Controls)
            {
                controls.Add(child);
                CollectControls(child, controls);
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

        private static bool ContainsContextMenuItem(ContextMenuStrip menu, string text)
        {
            if (menu == null)
            {
                return false;
            }

            foreach (ToolStripItem item in menu.Items)
            {
                if (string.Equals(item.Text, text, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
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
