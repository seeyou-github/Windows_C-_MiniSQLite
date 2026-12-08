using System;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MiniSQLite.Controls;
using MiniSQLite.Helpers;
using MiniSQLite.Theming;

namespace MiniSQLite.Forms
{
    public class CellContentForm : DarkForm
    {
        private readonly DarkTextBox _contentBox;
        private readonly string _content;

        public CellContentForm(string columnName, long rowNumber, string content, bool isNull)
        {
            Text = "Cell Content - " + (columnName ?? "Column");
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(720, 480);
            MinimumSize = new Size(420, 300);
            ShowInTaskbar = false;
            BackColor = Theme.WindowBack;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            _content = isNull ? string.Empty : (content ?? string.Empty);

            var header = new Label
            {
                Dock = DockStyle.Top,
                Text = "Row " + rowNumber.ToString("N0", CultureInfo.CurrentCulture) +
                       "  •  " + (columnName ?? "Column") +
                       (isNull
                           ? string.Empty
                           : "  (" + _content.Length.ToString("N0", CultureInfo.CurrentCulture) +
                             " characters)"),
                AutoSize = true,
                ForeColor = Theme.TextMuted,
                BackColor = Theme.WindowBack,
                Padding = new Padding(12, 8, 12, 8)
            };

            _contentBox = new DarkTextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                WordWrap = true,
                ScrollBars = ScrollBars.Both,
                Text = isNull ? "(NULL)" : _content,
                ForeColor = isNull ? Theme.TextMuted : Theme.Text
            };
            Theme.ApplyTextBox(_contentBox);
            _contentBox.ForeColor = isNull ? Theme.TextMuted : Theme.Text;

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 6, 12, 6),
                BackColor = Theme.WindowBack
            };

            var closeButton = new DarkButton
            {
                Text = "Close",
                DialogResult = DialogResult.Cancel,
                Margin = new Padding(6, 0, 0, 0)
            };

            var copyButton = new DarkButton
            {
                Text = "Copy",
                Enabled = !isNull,
                Margin = Padding.Empty
            };
            copyButton.Click += CopyButton_Click;

            footer.Controls.Add(closeButton);
            footer.Controls.Add(copyButton);

            Controls.Add(_contentBox);
            Controls.Add(footer);
            Controls.Add(header);
            CancelButton = closeButton;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            DarkModeHelper.EnableDarkTitleBar(this);
            DarkModeHelper.ApplyExplorerTheme(_contentBox);
        }

        private void CopyButton_Click(object sender, EventArgs e)
        {
            if (_content.Length == 0)
            {
                return;
            }

            try
            {
                Clipboard.SetText(_content);
            }
            catch (ExternalException)
            {
                MessageBox.Show(
                    this,
                    "Could not access the clipboard.",
                    "Copy failed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }
    }
}
