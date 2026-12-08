using System;
using System.Drawing;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>Inline, dismissible message that replaces non-critical MessageBoxes.</summary>
    internal class NoticeBar : Panel
    {
        private const int MinTextWidth = 40;
        private const int LineSlack = 4;

        private readonly Label glyph = new Label { AutoSize = true, UseMnemonic = false, Font = Theme.Bold };
        private readonly Label message = new Label { AutoSize = false, UseMnemonic = false, Font = Theme.Font };
        private readonly Button actionButton = new Button { AutoSize = true, FlatStyle = FlatStyle.Flat, Visible = false, UseMnemonic = false, Font = Theme.Font };
        private readonly Button closeButton = new Button { AutoSize = true, FlatStyle = FlatStyle.Flat, Text = "✕", UseMnemonic = false, Font = Theme.Bold };
        private readonly ToolTip tooltip = new ToolTip();
        private readonly Timer hideTimer = new Timer();
        private Action currentAction;
        private bool shown;

        /// <summary>Raised when the bar is hidden by Dismiss, the close button or the auto-hide timer.</summary>
        public event EventHandler Dismissed;

        /// <summary>Creates a hidden bar docked to the top.</summary>
        public NoticeBar()
        {
            Dock = DockStyle.Top;
            Font = Theme.Font;
            Padding = new Padding(Theme.Gap * 2, 3, Theme.Gap, 3);
            Visible = false;

            closeButton.FlatAppearance.BorderSize = 0;
            tooltip.SetToolTip(closeButton, "Dismiss");

            actionButton.Click += OnActionClicked;
            closeButton.Click += (s, e) => Dismiss();
            hideTimer.Tick += (s, e) => Dismiss();

            Controls.Add(glyph);
            Controls.Add(message);
            Controls.Add(actionButton);
            Controls.Add(closeButton);
        }

        /// <summary>Text currently shown, or null when the bar is hidden. For tests.</summary>
        public string CurrentText
        {
            get { return shown ? message.Text : null; }
        }

        /// <summary>Shows the bar, replacing any previous message.</summary>
        /// <param name="severity">Colour and glyph of the bar.</param>
        /// <param name="text">Message text.</param>
        /// <param name="actionText">Action button text, or null for no button.</param>
        /// <param name="action">Runs when the action button is clicked.</param>
        /// <param name="autoHideSeconds">Hides the bar after this many seconds; 0 keeps it until dismissed.</param>
        public void Show(Severity severity, string text, string actionText = null, Action action = null, int autoHideSeconds = 0)
        {
            hideTimer.Stop();

            ApplyColours(severity);
            glyph.Text = Theme.Glyph(severity);
            message.Text = text ?? string.Empty;

            bool hasAction = !string.IsNullOrEmpty(actionText);
            actionButton.Text = hasAction ? actionText : string.Empty;
            actionButton.Visible = hasAction;
            currentAction = hasAction ? action : null;

            shown = true;
            Visible = true;
            Relayout();

            if (autoHideSeconds > 0)
            {
                hideTimer.Interval = autoHideSeconds * 1000;
                hideTimer.Start();
            }
        }

        /// <summary>Shows an error with a "Copy details" action that copies the full exception text.</summary>
        /// <param name="what">What failed, for example "Save".</param>
        /// <param name="error">The exception.</param>
        public void ShowError(string what, Exception error)
        {
            string errorMessage = error == null ? "unknown error" : error.Message;
            string details = error == null ? string.Empty : error.ToString();
            string baseText = what + " failed: " + errorMessage;

            Show(Severity.Danger, baseText, "Copy details", () => CopyDetails(baseText, details));
        }

        /// <summary>Shows a message with a "Details..." link that opens the full text in a TextOutputDialog.</summary>
        /// <param name="s">Colour and glyph of the bar.</param>
        /// <param name="text">Short message shown in the bar and above the details.</param>
        /// <param name="detailsTitle">Title of the details window.</param>
        /// <param name="details">Full text shown in the details window.</param>
        public void ShowWithDetails(Severity s, string text, string detailsTitle, string details)
        {
            Show(s, text, "Details...", () => ShowDetails(text, detailsTitle, details));
        }

        /// <summary>Hides the bar and raises Dismissed when it was showing.</summary>
        public void Dismiss()
        {
            hideTimer.Stop();
            if (!shown)
            {
                return;
            }

            shown = false;
            currentAction = null;
            Visible = false;

            var handler = Dismissed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>Releases the timer and tooltip.</summary>
        /// <param name="disposing">True when called from Dispose.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                hideTimer.Stop();
                hideTimer.Dispose();
                tooltip.Dispose();
            }

            base.Dispose(disposing);
        }

        /// <summary>Recalculates the height when the width changes, so wrapped text is never clipped.</summary>
        /// <param name="eventargs">Event data.</param>
        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            Relayout();
        }

        private void OnActionClicked(object sender, EventArgs e)
        {
            var handler = currentAction;
            if (handler != null)
            {
                handler();
            }
        }

        private void ShowDetails(string text, string detailsTitle, string details)
        {
            using (var dialog = new TextOutputDialog(detailsTitle, text, details, false))
            {
                dialog.ShowDialog(this);
            }
        }

        private void CopyDetails(string baseText, string details)
        {
            string text;
            try
            {
                Clipboard.SetText(details);
                text = baseText + " Details copied to the clipboard.";
            }
            catch (Exception)
            {
                text = baseText + " Could not copy the details.";
            }

            Show(Severity.Danger, text);
        }

        private void ApplyColours(Severity severity)
        {
            var back = Theme.Back(severity);
            var fore = Theme.Fore(severity);

            BackColor = back;
            ForeColor = fore;
            glyph.BackColor = back;
            glyph.ForeColor = fore;
            message.BackColor = back;
            message.ForeColor = fore;

            actionButton.BackColor = back;
            actionButton.ForeColor = fore;
            actionButton.FlatAppearance.BorderColor = fore;
            actionButton.FlatAppearance.BorderSize = 1;

            closeButton.BackColor = back;
            closeButton.ForeColor = fore;
        }

        private void Relayout()
        {
            Padding p = Padding;
            if (Width <= 0)
            {
                SetHeight(p.Top + MeasureTextHeight(message.Text, 10000) + p.Bottom);
                return;
            }

            Size glyphSize = glyph.PreferredSize;
            Size closeSize = closeButton.PreferredSize;
            Size actionSize = actionButton.Visible ? actionButton.PreferredSize : Size.Empty;

            int closeLeft = Width - p.Right - closeSize.Width;
            int actionLeft = closeLeft - Theme.Gap - actionSize.Width;
            int textLeft = p.Left + glyphSize.Width + Theme.Gap;
            int textRight = (actionButton.Visible ? actionLeft : closeLeft) - Theme.Gap;
            int textWidth = Math.Max(MinTextWidth, textRight - textLeft);
            int textHeight = MeasureTextHeight(message.Text, textWidth);
            int contentHeight = Math.Max(Math.Max(glyphSize.Height, textHeight), Math.Max(closeSize.Height, actionSize.Height));

            glyph.Location = new Point(p.Left, p.Top + (contentHeight - glyphSize.Height) / 2);
            message.SetBounds(textLeft, p.Top + (contentHeight - textHeight) / 2, textWidth, textHeight);
            closeButton.Location = new Point(closeLeft, p.Top + (contentHeight - closeSize.Height) / 2);
            if (actionButton.Visible)
            {
                actionButton.Location = new Point(actionLeft, p.Top + (contentHeight - actionSize.Height) / 2);
            }

            SetHeight(p.Top + contentHeight + p.Bottom);
        }

        private void SetHeight(int height)
        {
            if (Height == height)
            {
                return;
            }

            Height = height;
            if (Parent != null)
            {
                Parent.PerformLayout();
            }
        }

        private static int MeasureTextHeight(string text, int width)
        {
            Size size = TextRenderer.MeasureText(
                string.IsNullOrEmpty(text) ? " " : text,
                Theme.Font,
                new Size(Math.Max(1, width - LineSlack), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            return size.Height + LineSlack;
        }
    }
}
