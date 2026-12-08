using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>Which browse dialog an input offers next to its field</summary>
    internal enum InputBrowse { None, Folder, File }

    /// <summary>Asks for one line of text, with a hint, inline validation and an optional Browse button</summary>
    internal class InputDialog : Form
    {
        private readonly string prompt;
        private readonly Func<string, string> validate;
        private readonly InputBrowse browse;
        private readonly Label lblLabel;
        private readonly TextBox txtValue;
        private readonly Button btnBrowse;
        private readonly Label lblHint;
        private readonly Label lblError;
        private readonly Button btnOk;
        private readonly Button btnCancel;

        /// <summary>Shows the dialog modally and returns the typed text, or null when the user cancels</summary>
        /// <param name="owner">Owner window, may be null.</param>
        /// <param name="title">Window title.</param>
        /// <param name="label">Text above the field.</param>
        /// <param name="hint">Muted text under the field. Null or empty for none.</param>
        /// <param name="initial">Text in the field when the dialog opens.</param>
        /// <param name="validate">Returns an error message, or null when the text is valid. OK stays blocked while it returns an error.</param>
        /// <param name="browse">Adds a Browse button for a folder or a file.</param>
        public static string Ask(IWin32Window owner, string title, string label, string hint, string initial, Func<string, string> validate = null, InputBrowse browse = InputBrowse.None)
        {
            using (var dialog = new InputDialog(title, label, hint, initial, validate, browse))
            {
                var result = dialog.ShowDialog(owner);
                return result == DialogResult.OK ? dialog.txtValue.Text : null;
            }
        }

        /// <summary>Builds the dialog without showing it. Ask uses this too.</summary>
        internal InputDialog(string title, string label, string hint, string initial, Func<string, string> validate, InputBrowse browse)
        {
            this.validate = validate;
            this.browse = browse;
            prompt = label ?? string.Empty;

            Text = title;
            Font = Theme.Font;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            Size = new Size(520, 260);

            lblLabel = new Label
            {
                Name = "lblLabel",
                Dock = DockStyle.Top,
                Font = Theme.Font,
                Padding = new Padding(Theme.Gap, Theme.Gap, Theme.Gap, 0),
                Text = prompt
            };

            txtValue = new TextBox
            {
                Name = "txtValue",
                Dock = DockStyle.Fill,
                Font = Theme.Font,
                Text = initial ?? string.Empty
            };

            var field = new Panel
            {
                Dock = DockStyle.Top,
                Padding = new Padding(Theme.Gap, 0, Theme.Gap, 0)
            };
            field.Height = TextRenderer.MeasureText("Wg", Theme.Font).Height + 10;
            field.Controls.Add(txtValue);

            if (browse != InputBrowse.None)
            {
                btnBrowse = new Button
                {
                    Name = "btnBrowse",
                    Text = "Browse...",
                    Dock = DockStyle.Right,
                    Width = 96
                };
                btnBrowse.Click += (s, e) => Browse();
                field.Controls.Add(btnBrowse);
            }

            lblHint = new Label
            {
                Name = "lblHint",
                Tag = "muted",
                Dock = DockStyle.Top,
                Font = Theme.Font,
                ForeColor = Theme.Muted,
                Padding = new Padding(Theme.Gap, Theme.Gap, Theme.Gap, 0),
                Text = hint ?? string.Empty,
                Visible = !string.IsNullOrEmpty(hint)
            };

            lblError = new Label
            {
                Name = "lblError",
                Tag = "keep-fore",
                Dock = DockStyle.Top,
                Font = Theme.Font,
                ForeColor = Theme.RowConflict,
                Padding = new Padding(Theme.Gap, Theme.Gap, Theme.Gap, 0),
                Visible = false
            };

            btnOk = new Button
            {
                Name = "btnOk",
                Text = "OK",
                DialogResult = DialogResult.OK,
                AutoSize = true,
                MinimumSize = new Size(90, 0)
            };
            btnCancel = new Button
            {
                Name = "btnCancel",
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                AutoSize = true,
                MinimumSize = new Size(90, 0)
            };

            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(Theme.Gap)
            };
            bottom.Controls.Add(btnCancel);
            bottom.Controls.Add(btnOk);

            // Last added docks first: the label is the top row, the buttons sit at the bottom
            Controls.Add(bottom);
            Controls.Add(lblError);
            Controls.Add(lblHint);
            Controls.Add(field);
            Controls.Add(lblLabel);

            AcceptButton = btnOk;
            CancelButton = btnCancel;

            Theme.StyleDialog(this);
            Theme.StyleButton(btnOk, true);

            ValidateInput();
            txtValue.TextChanged += (s, e) => ValidateInput();

            Resize += (s, e) => FitLabels();
            Shown += (s, e) =>
            {
                FitLabels();
                txtValue.Focus();
                txtValue.SelectAll();
            };

            FitLabels();
        }

        /// <summary>Shows the validation result inline and enables OK only when the text is valid</summary>
        private void ValidateInput()
        {
            var error = validate == null ? null : validate(txtValue.Text ?? string.Empty);
            var hasError = !string.IsNullOrEmpty(error);

            lblError.Text = hasError ? error : string.Empty;
            lblError.Visible = hasError;
            btnOk.Enabled = !hasError;
            FitLabels();
        }

        /// <summary>Opens the folder or file dialog and puts the chosen path in the field</summary>
        private void Browse()
        {
            if (browse == InputBrowse.Folder)
            {
                using (var dialog = new FolderBrowserDialog
                {
                    Description = prompt,
                    SelectedPath = Directory.Exists(txtValue.Text) ? txtValue.Text : string.Empty
                })
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        txtValue.Text = dialog.SelectedPath;
                    }
                }
            }
            else if (browse == InputBrowse.File)
            {
                using (var dialog = new OpenFileDialog
                {
                    Title = prompt,
                    Filter = "All files (*.*)|*.*",
                    FileName = File.Exists(txtValue.Text) ? txtValue.Text : string.Empty
                })
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        txtValue.Text = dialog.FileName;
                    }
                }
            }
        }

        /// <summary>Sets the heights of the wrapping labels for the current window width</summary>
        private void FitLabels()
        {
            FitLabel(lblLabel);
            FitLabel(lblHint);
            FitLabel(lblError);
        }

        private void FitLabel(Label label)
        {
            if (!label.Visible)
            {
                return;
            }

            var width = Math.Max(1, ClientSize.Width - label.Padding.Horizontal);
            var measured = string.IsNullOrEmpty(label.Text)
                ? 0
                : TextRenderer.MeasureText(label.Text, label.Font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak).Height;
            label.Height = measured + label.Padding.Vertical;
        }
    }
}
