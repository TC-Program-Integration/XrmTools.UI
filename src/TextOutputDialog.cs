using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>Shows a long read-only text under a wrapping intro, with Copy, Save as... and Close.</summary>
    internal class TextOutputDialog : Form
    {
        private readonly string text;
        private readonly Label lblIntro;
        private readonly TextBox txt;
        private readonly Button btnCopy;
        private readonly Button btnSave;
        private readonly Button btnClose;

        /// <summary>Creates the dialog, scrolled to the end of the text (errors are usually at the end).</summary>
        /// <param name="title">Window title.</param>
        /// <param name="intro">Wrapping text shown above the output.</param>
        /// <param name="text">Output to show, copy and save.</param>
        public TextOutputDialog(string title, string intro, string text)
            : this(title, intro, text, true)
        {
        }

        /// <summary>Creates the dialog.</summary>
        /// <param name="title">Window title.</param>
        /// <param name="intro">Wrapping text shown above the output.</param>
        /// <param name="text">Output to show, copy and save.</param>
        /// <param name="scrollToEnd">True to start at the end (errors); false to start at the top (help, reports).</param>
        public TextOutputDialog(string title, string intro, string text, bool scrollToEnd)
        {
            this.text = text ?? string.Empty;

            Text = title;
            Font = Theme.Font;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(900, 560);
            MinimumSize = new Size(520, 320);
            ShowIcon = false;
            ShowInTaskbar = false;

            lblIntro = new Label
            {
                Dock = DockStyle.Top,
                Font = Theme.Font,
                Padding = new Padding(Theme.Gap, Theme.Gap, Theme.Gap, 0),
                Text = intro ?? string.Empty,
                Visible = !string.IsNullOrEmpty(intro)
            };

            txt = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                Font = Theme.Mono,
                BackColor = Theme.Surface,
                ForeColor = Theme.Ink,
                Text = this.text
            };

            btnCopy = new Button { Text = "Copy", AutoSize = true, MinimumSize = new Size(90, 0) };
            btnCopy.Click += (s, e) => CopyText();

            btnSave = new Button { Text = "Save as...", AutoSize = true, MinimumSize = new Size(90, 0) };
            btnSave.Click += (s, e) => SaveText();

            btnClose = new Button { Text = "Close", DialogResult = DialogResult.Cancel, AutoSize = true, MinimumSize = new Size(90, 0) };

            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(Theme.Gap)
            };
            bottom.Controls.Add(btnClose);
            bottom.Controls.Add(btnSave);
            bottom.Controls.Add(btnCopy);

            Controls.Add(txt);
            Controls.Add(lblIntro);
            Controls.Add(bottom);
            CancelButton = btnClose;
            Theme.StyleDialog(this);

            Resize += (s, e) => FitIntro();
            Shown += (s, e) =>
            {
                txt.SelectionStart = scrollToEnd ? txt.TextLength : 0;
                txt.SelectionLength = 0;
                txt.ScrollToCaret();
                FitIntro();
            };

            FitIntro();
        }

        /// <summary>Sets the intro label height so that its text wraps within the window width.</summary>
        private void FitIntro()
        {
            if (lblIntro == null || !lblIntro.Visible)
            {
                return;
            }

            var width = Math.Max(1, ClientSize.Width - lblIntro.Padding.Horizontal);
            var measured = TextRenderer.MeasureText(lblIntro.Text, lblIntro.Font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak);
            lblIntro.Height = measured.Height + lblIntro.Padding.Vertical;
        }

        /// <summary>Copies the whole text to the clipboard.</summary>
        private void CopyText()
        {
            if (text.Length == 0)
            {
                return;
            }

            try
            {
                Clipboard.SetText(text);
                btnCopy.Text = "Copied";
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "The clipboard is busy: " + error.Message, "Copy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Saves the whole text to a file chosen by the user.</summary>
        private void SaveText()
        {
            using (var dialog = new SaveFileDialog
            {
                Title = "Save as",
                Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                DefaultExt = "txt",
                AddExtension = true,
                FileName = "output.txt"
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    File.WriteAllText(dialog.FileName, text, Encoding.UTF8);
                }
                catch (Exception error)
                {
                    MessageBox.Show(this, "The file could not be saved: " + error.Message, "Save as", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
