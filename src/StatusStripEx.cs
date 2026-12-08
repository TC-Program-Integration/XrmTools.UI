using System;
using System.Drawing;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>Status strip with a status text on the left and a hidden-by-default progress bar on the right.</summary>
    internal class StatusStripEx : StatusStrip
    {
        private readonly ToolStripStatusLabel status = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        private readonly ToolStripProgressBar progress = new ToolStripProgressBar { AutoSize = false, Width = 160, Visible = false };

        /// <summary>Creates the strip with no sizing grip.</summary>
        public StatusStripEx()
        {
            SizingGrip = false;
            Font = Theme.Font;
            Items.Add(status);
            Items.Add(progress);
        }

        /// <summary>Current status text.</summary>
        public string StatusText
        {
            get { return status.Text; }
        }

        /// <summary>Sets the status text.</summary>
        /// <param name="text">Text to show; null clears it.</param>
        public void SetStatus(string text)
        {
            status.Text = text ?? string.Empty;
        }

        /// <summary>Shows or hides the progress bar.</summary>
        /// <param name="percent">Null hides the bar; a value below 0 shows marquee; 0-100 shows that percentage.</param>
        public void SetProgress(int? percent)
        {
            if (!percent.HasValue)
            {
                progress.Visible = false;
                return;
            }

            progress.Visible = true;
            if (percent.Value < 0)
            {
                progress.Style = ProgressBarStyle.Marquee;
                progress.MarqueeAnimationSpeed = 30;
                return;
            }

            progress.Style = ProgressBarStyle.Continuous;
            progress.Minimum = 0;
            progress.Maximum = 100;
            progress.Value = Math.Min(100, percent.Value);
        }
    }
}
