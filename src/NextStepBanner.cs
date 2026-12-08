using System;
using System.Drawing;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>Strip at the top of a plugin screen that says what to do next, with an optional action link.</summary>
    internal class NextStepBanner : Panel
    {
        private const int MinTextWidth = 40;
        private const int LineSlack = 4;

        private readonly Label glyph = new Label { AutoSize = true, UseMnemonic = false, Font = Theme.Bold };
        private readonly Label message = new Label { AutoSize = false, UseMnemonic = false, Font = Theme.Font };
        private readonly LinkLabel action = new LinkLabel { AutoSize = true, Visible = false, Font = Theme.Font };
        private Action currentAction;
        private Severity currentSeverity;

        /// <summary>Creates a hidden banner docked to the top.</summary>
        public NextStepBanner()
        {
            Dock = DockStyle.Top;
            Font = Theme.Font;
            Padding = new Padding(Theme.Gap * 2, 3, Theme.Gap * 2, 3);
            Visible = false;

            action.LinkClicked += OnActionLinkClicked;
            Controls.Add(glyph);
            Controls.Add(message);
            Controls.Add(action);
        }

        /// <summary>Message currently shown. Empty when the banner is cleared.</summary>
        public new string Text
        {
            get { return message.Text; }
        }

        /// <summary>Severity of the message currently shown. Info after Clear.</summary>
        public Severity Severity
        {
            get { return currentSeverity; }
        }

        /// <summary>Shows the banner with a message and an optional action link.</summary>
        /// <param name="severity">Colour and glyph of the banner.</param>
        /// <param name="text">What to do next.</param>
        /// <param name="actionText">Link text, or null for no link.</param>
        /// <param name="action">Runs when the link is clicked.</param>
        public void ShowStep(Severity severity, string text, string actionText = null, Action action = null)
        {
            currentSeverity = severity;
            ApplyColours(severity);
            glyph.Text = Theme.Glyph(severity);
            message.Text = text ?? string.Empty;

            bool hasLink = !string.IsNullOrEmpty(actionText);
            this.action.Text = hasLink ? actionText : string.Empty;
            this.action.Visible = hasLink;
            currentAction = hasLink ? action : null;

            Visible = true;
            Relayout();
        }

        /// <summary>Hides the banner.</summary>
        public void Clear()
        {
            currentAction = null;
            currentSeverity = Severity.Info;
            message.Text = string.Empty;
            action.Visible = false;
            Visible = false;
        }

        /// <summary>Recalculates the height when the width changes, so wrapped text is never clipped.</summary>
        /// <param name="eventargs">Event data.</param>
        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            Relayout();
        }

        private void OnActionLinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            var handler = currentAction;
            if (handler != null)
            {
                handler();
            }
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
            action.BackColor = back;
            action.LinkColor = fore;
            action.ActiveLinkColor = fore;
            action.VisitedLinkColor = fore;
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
            Size linkSize = action.Visible ? action.PreferredSize : Size.Empty;
            int linkRight = Width - p.Right;
            int linkLeft = linkRight - linkSize.Width;
            int textLeft = p.Left + glyphSize.Width + Theme.Gap;
            int textRight = action.Visible ? linkLeft - Theme.Gap : linkRight;
            int textWidth = Math.Max(MinTextWidth, textRight - textLeft);
            int textHeight = MeasureTextHeight(message.Text, textWidth);
            int contentHeight = Math.Max(glyphSize.Height, Math.Max(textHeight, linkSize.Height));

            glyph.Location = new Point(p.Left, p.Top + (contentHeight - glyphSize.Height) / 2);
            message.SetBounds(textLeft, p.Top + (contentHeight - textHeight) / 2, textWidth, textHeight);
            if (action.Visible)
            {
                action.Location = new Point(linkLeft, p.Top + (contentHeight - linkSize.Height) / 2);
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
