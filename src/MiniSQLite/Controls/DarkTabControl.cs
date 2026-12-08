using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MiniSQLite.Theming;

namespace MiniSQLite.Controls
{
    public class DarkTabControl : Panel
    {
        private readonly DarkTabStrip _header;
        private readonly Panel _contentBorder;
        private readonly Panel _contentHost;
        private readonly List<Panel> _pages = new List<Panel>();
        private Size _itemSize = new Size(110, 34);
        private int _selectedIndex = -1;

        public DarkTabControl()
        {
            BackColor = Theme.WindowBack;

            _header = new DarkTabStrip(this)
            {
                Dock = DockStyle.Top,
                Height = _itemSize.Height
            };

            _contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.WindowBack
            };

            _contentBorder = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Border,
                Padding = new Padding(1)
            };
            _contentBorder.Controls.Add(_contentHost);

            TabPages = new DarkTabPageCollection(this);

            Controls.Add(_contentBorder);
            Controls.Add(_header);
        }

        public DarkTabPageCollection TabPages { get; private set; }

        public Size ItemSize
        {
            get { return _itemSize; }
            set
            {
                if (value.Width <= 0 || value.Height <= 0)
                {
                    throw new ArgumentOutOfRangeException("value");
                }

                _itemSize = value;
                if (_header != null)
                {
                    _header.Height = value.Height;
                    _header.Invalidate();
                }
            }
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value < -1 || value >= _pages.Count)
                {
                    throw new ArgumentOutOfRangeException("value");
                }

                if (_selectedIndex == value)
                {
                    return;
                }

                if (_selectedIndex >= 0 && _selectedIndex < _pages.Count)
                {
                    _pages[_selectedIndex].Visible = false;
                }

                _selectedIndex = value;

                if (_selectedIndex >= 0 && _selectedIndex < _pages.Count)
                {
                    _pages[_selectedIndex].Visible = true;
                    _pages[_selectedIndex].BringToFront();
                }

                _header.Invalidate();
            }
        }

        public Panel SelectedTab
        {
            get
            {
                return _selectedIndex >= 0 && _selectedIndex < _pages.Count
                    ? _pages[_selectedIndex]
                    : null;
            }
        }

        internal IList<Panel> Pages
        {
            get { return _pages; }
        }

        internal void AddPage(Panel page)
        {
            if (page == null)
            {
                throw new ArgumentNullException("page");
            }

            page.Dock = DockStyle.Fill;
            page.Visible = false;
            page.BackColor = Theme.WindowBack;
            page.ForeColor = Theme.Text;

            _contentHost.Controls.Add(page);
            _pages.Add(page);

            if (_selectedIndex < 0)
            {
                SelectedIndex = 0;
            }
            else
            {
                _pages[_selectedIndex].Visible = true;
            }

            _header.Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (_header != null)
            {
                _header.Invalidate();
            }
        }

        private sealed class DarkTabStrip : Control
        {
            private readonly DarkTabControl _owner;

            public DarkTabStrip(DarkTabControl owner)
            {
                _owner = owner;
                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true);

                BackColor = Theme.Surface;
                Cursor = Cursors.Hand;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                using (var background = new SolidBrush(Theme.Surface))
                {
                    e.Graphics.FillRectangle(background, ClientRectangle);
                }

                using (var border = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(
                        border,
                        0,
                        ClientSize.Height - 1,
                        ClientSize.Width,
                        ClientSize.Height - 1);
                }

                for (int i = 0; i < _owner.Pages.Count; i++)
                {
                    Rectangle tab = GetTabRectangle(i);
                    bool selected = i == _owner.SelectedIndex;
                    Color background = selected ? Theme.SurfaceAlt : Theme.Surface;

                    using (var brush = new SolidBrush(background))
                    {
                        e.Graphics.FillRectangle(brush, tab);
                    }

                    if (selected)
                    {
                        using (var accent = new Pen(Theme.Accent, 2F))
                        {
                            e.Graphics.DrawLine(
                                accent,
                                tab.Left + 8,
                                tab.Bottom - 1,
                                tab.Right - 8,
                                tab.Bottom - 1);
                        }
                    }

                    TextRenderer.DrawText(
                        e.Graphics,
                        _owner.Pages[i].Text,
                        Font,
                        tab,
                        selected ? Theme.Text : Theme.TextMuted,
                        TextFormatFlags.HorizontalCenter |
                        TextFormatFlags.VerticalCenter |
                        TextFormatFlags.EndEllipsis);
                }
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                for (int i = 0; i < _owner.Pages.Count; i++)
                {
                    if (GetTabRectangle(i).Contains(e.Location))
                    {
                        _owner.SelectedIndex = i;
                        break;
                    }
                }

                base.OnMouseDown(e);
            }

            private Rectangle GetTabRectangle(int index)
            {
                Size itemSize = _owner.ItemSize;
                return new Rectangle(
                    index * (itemSize.Width + 2),
                    0,
                    itemSize.Width,
                    itemSize.Height);
            }
        }
    }

    public sealed class DarkTabPageCollection : IEnumerable<Panel>
    {
        private readonly DarkTabControl _owner;

        internal DarkTabPageCollection(DarkTabControl owner)
        {
            _owner = owner;
        }

        public int Count
        {
            get { return _owner.Pages.Count; }
        }

        public Panel this[int index]
        {
            get { return _owner.Pages[index]; }
        }

        public void Add(Panel page)
        {
            _owner.AddPage(page);
        }

        public IEnumerator<Panel> GetEnumerator()
        {
            return _owner.Pages.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}

