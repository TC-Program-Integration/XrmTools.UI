using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>Asks to confirm an action by listing every item it will act on, with an optional warning</summary>
    internal class ConfirmListDialog : Form
    {
        private readonly Label lblMessage;
        private readonly Panel pnlWarning;
        private readonly Label lblWarning;
        private readonly ListBox lbItems;
        private readonly Label lblCount;
        private readonly Button btnConfirm;
        private readonly Button btnCancel;

        /// <summary>Shows the dialog modally and returns true when the user confirms</summary>
        /// <param name="owner">Owner window, may be null.</param>
        /// <param name="title">Window title.</param>
        /// <param name="message">Wrapping message above the list.</param>
        /// <param name="items">Every item the action acts on. All are listed.</param>
        /// <param name="confirmText">Confirm button text, for example "Push 12 components".</param>
        /// <param name="warning">Optional warning shown in a strip under the message. Null for none.</param>
        public static bool Confirm(IWin32Window owner, string title, string message, IEnumerable<string> items, string confirmText, string warning = null)
        {
            using (var dialog = new ConfirmListDialog(title, message, items, confirmText, warning))
            {
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }

        /// <summary>Builds the dialog without showing it. Confirm uses this too.</summary>
        internal ConfirmListDialog(string title, string message, IEnumerable<string> items, string confirmText, string warning)
        {
            var list = items == null ? new List<string>() : new List<string>(items);

            Text = title;
            Font = Theme.Font;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(620, 460);
            MinimumSize = new Size(420, 300);
            ShowIcon = false;
            ShowInTaskbar = false;

            lbItems = new ListBox
            {
                Name = "lbItems",
                Dock = DockStyle.Fill,
                Font = Theme.Font,
                IntegralHeight = false,
                SelectionMode = SelectionMode.None,
                HorizontalScrollbar = true,
                BorderStyle = BorderStyle.FixedSingle
            };
            lbItems.Items.AddRange(list.ToArray());

            lblCount = new Label
            {
                Name = "lblCount",
                Dock = DockStyle.Fill,
                Font = Theme.Font,
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = list.Count == 1 ? "1 item" : list.Count + " items"
            };

            btnConfirm = new Button
            {
                Name = "btnConfirm",
                Text = string.IsNullOrEmpty(confirmText) ? "OK" : confirmText,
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

            var bottom = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                ColumnCount = 3,
                Padding = new Padding(Theme.Gap)
            };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.Controls.Add(lblCount, 0, 0);
            bottom.Controls.Add(btnConfirm, 1, 0);
            bottom.Controls.Add(btnCancel, 2, 0);

            lblWarning = new Label
            {
                Name = "lblWarning",
                Dock = DockStyle.Top,
                Font = Theme.Font,
                ForeColor = Theme.Fore(Severity.Warn),
                Padding = new Padding(Theme.Gap),
                Text = Theme.Glyph(Severity.Warn) + "  " + (warning ?? string.Empty)
            };
            pnlWarning = new Panel
            {
                Name = "pnlWarning",
                Tag = "severity-warn",
                Dock = DockStyle.Top,
                BackColor = Theme.Back(Severity.Warn),
                Visible = !string.IsNullOrEmpty(warning)
            };
            lblWarning.Tag = "keep-fore";
            pnlWarning.Controls.Add(lblWarning);

            lblMessage = new Label
            {
                Name = "lblMessage",
                Dock = DockStyle.Top,
                Font = Theme.Font,
                Padding = new Padding(Theme.Gap),
                Text = message ?? string.Empty
            };

            // Last added docks first: the list fills what is left
            Controls.Add(lbItems);
            Controls.Add(bottom);
            Controls.Add(pnlWarning);
            Controls.Add(lblMessage);

            AcceptButton = btnCancel;
            CancelButton = btnCancel;

            Theme.StyleDialog(this);
            Theme.StyleButton(btnConfirm, true);

            Resize += (s, e) => FitWrapped();
            Shown += (s, e) =>
            {
                FitWrapped();
                btnCancel.Focus();
            };

            FitWrapped();
        }

        /// <summary>Sets the heights of the wrapping labels for the current window width</summary>
        private void FitWrapped()
        {
            lblMessage.Height = WrappedHeight(lblMessage.Text, lblMessage.Font, ClientSize.Width - lblMessage.Padding.Horizontal) + lblMessage.Padding.Vertical;

            if (pnlWarning.Visible)
            {
                lblWarning.Height = WrappedHeight(lblWarning.Text, lblWarning.Font, ClientSize.Width - lblWarning.Padding.Horizontal) + lblWarning.Padding.Vertical;
                pnlWarning.Height = lblWarning.Height;
            }
        }

        /// <summary>Height of the text when word-wrapped to the width</summary>
        private static int WrappedHeight(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            return TextRenderer.MeasureText(text, font, new Size(Math.Max(1, width), int.MaxValue), TextFormatFlags.WordBreak).Height;
        }
    }
}
