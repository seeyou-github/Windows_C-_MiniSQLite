using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace MiniSQLite.Forms
{
    public class AboutForm : Form
    {
        public AboutForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            SuspendLayout();

            Text = "About MiniSQLite";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(430, 250);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = SystemColors.Window;

            var titleLabel = new Label
            {
                Text = "MiniSQLite",
                Font = new Font(Font.FontFamily, 16F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(24, 20)
            };

            var subtitleLabel = new Label
            {
                Text = "Read-only SQLite database viewer",
                ForeColor = SystemColors.GrayText,
                AutoSize = true,
                Location = new Point(26, 56)
            };

            var versionLabel = new Label
            {
                Text = "Version " + GetVersionText(),
                AutoSize = true,
                Location = new Point(26, 82)
            };

            var descriptionLabel = new Label
            {
                Text = "A lightweight, portable Windows tool for browsing SQLite databases safely in read-only mode.",
                AutoSize = true,
                MaximumSize = new Size(378, 0),
                Location = new Point(26, 112)
            };

            var copyrightLabel = new Label
            {
                Text = "Copyright (c) 2026 MiniSQLite",
                ForeColor = SystemColors.GrayText,
                AutoSize = true,
                Location = new Point(26, 162)
            };

            var okButton = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Size = new Size(88, 28),
                Location = new Point(ClientSize.Width - 112, ClientSize.Height - 48),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };

            AcceptButton = okButton;
            CancelButton = okButton;

            Controls.Add(titleLabel);
            Controls.Add(subtitleLabel);
            Controls.Add(versionLabel);
            Controls.Add(descriptionLabel);
            Controls.Add(copyrightLabel);
            Controls.Add(okButton);

            ResumeLayout(false);
            PerformLayout();
        }

        private static string GetVersionText()
        {
            Version version = Assembly.GetExecutingAssembly().GetName().Version;
            return version == null ? "0.1.0" : version.ToString(3);
        }
    }
}
