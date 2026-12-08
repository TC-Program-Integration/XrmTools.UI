using System;
using System.Windows.Forms;
using XrmTools.UI;

namespace UiKitChecks
{
    /// <summary>Console checks for NextStepBanner, NoticeBar and StatusStripEx.</summary>
    internal static class BannerChecks
    {
        private const string LongText =
            "Choose the repo folder that holds the org chart export so the sync can match people by name. " +
            "Choose the repo folder that holds the org chart export so the sync can match people by name. " +
            "Choose the repo folder that holds the org chart export so the sync can match people by name.";

        /// <summary>Runs every banner, notice bar and status strip check. Throws on the first failure.</summary>
        public static void Run()
        {
            BannerShowAndClear();
            BannerTextAndSeverity();
            BannerGrowsWhenNarrow();
            NoticeBarShowAndDismiss();
            NoticeBarShowError();
            NoticeBarShowWithDetails();
            StatusStripProgressHides();
        }

        private static void BannerTextAndSeverity()
        {
            using (var banner = new NextStepBanner())
            {
                Assert(banner.Text == string.Empty, "Banner Text should be empty before ShowStep");

                banner.ShowStep(Severity.Warn, "Choose the repo folder", "Choose folder", () => { });
                Assert(banner.Text == "Choose the repo folder", "Banner Text should match ShowStep, was '" + banner.Text + "'");
                Assert(banner.Severity == Severity.Warn, "Banner Severity should match ShowStep");

                banner.Clear();
                Assert(banner.Text == string.Empty, "Banner Text should be empty after Clear");
                Assert(banner.Severity == Severity.Info, "Banner Severity should be Info after Clear");
            }
        }

        private static void NoticeBarShowWithDetails()
        {
            using (var bar = new NoticeBar())
            {
                bar.ShowWithDetails(Severity.Danger, "Push finished with 2 errors.", "Push report", "Line 1\r\nLine 2");
                Assert(bar.Visible, "NoticeBar should be visible after ShowWithDetails");
                Assert(bar.CurrentText == "Push finished with 2 errors.", "ShowWithDetails text was '" + bar.CurrentText + "'");

                var link = FindButton(bar, "Details...");
                Assert(link != null, "ShowWithDetails should show a 'Details...' action");
            }
        }

        private static System.Windows.Forms.Button FindButton(System.Windows.Forms.Control root, string text)
        {
            foreach (System.Windows.Forms.Control child in root.Controls)
            {
                var button = child as System.Windows.Forms.Button;
                if (button != null && button.Visible && button.Text == text)
                {
                    return button;
                }
            }

            return null;
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        private static void BannerShowAndClear()
        {
            using (var banner = new NextStepBanner())
            {
                banner.ShowStep(Severity.Info, "Pick a file");
                Assert(banner.Visible, "Banner should be visible after ShowStep");

                banner.Clear();
                Assert(!banner.Visible, "Banner should be hidden after Clear");
            }
        }

        private static void BannerGrowsWhenNarrow()
        {
            using (var form = new Form())
            using (var banner = new NextStepBanner())
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Width = 800;
                form.Controls.Add(banner);
                banner.ShowStep(Severity.Warn, LongText, "Choose repo folder", () => { });

                form.CreateControl();
                form.PerformLayout();
                int wideHeight = banner.Height;

                form.Width = 200;
                form.PerformLayout();
                int narrowHeight = banner.Height;

                Assert(narrowHeight > wideHeight,
                    "Banner should grow when narrower: wide=" + wideHeight + " narrow=" + narrowHeight);
                Assert(banner.Width <= form.ClientSize.Width, "Banner should fit the form width");
            }
        }

        private static void NoticeBarShowAndDismiss()
        {
            using (var bar = new NoticeBar())
            {
                int raised = 0;
                bar.Dismissed += (s, e) => raised++;

                bar.Show(Severity.Info, "Saved");
                Assert(bar.Visible, "NoticeBar should be visible after Show");
                Assert(bar.CurrentText == "Saved", "NoticeBar CurrentText should match Show text");

                bar.Dismiss();
                Assert(!bar.Visible, "NoticeBar should be hidden after Dismiss");
                Assert(bar.CurrentText == null, "NoticeBar CurrentText should be null when hidden");
                Assert(raised == 1, "Dismissed should be raised once, was " + raised);

                bar.Dismiss();
                Assert(raised == 1, "Dismissed should not be raised for an already hidden bar");
            }
        }

        private static void NoticeBarShowError()
        {
            using (var bar = new NoticeBar())
            {
                bar.ShowError("Save", new InvalidOperationException("boom"));
                Assert(bar.Visible, "NoticeBar should be visible after ShowError");
                Assert(bar.CurrentText == "Save failed: boom",
                    "ShowError text was '" + bar.CurrentText + "'");
            }
        }

        private static void StatusStripProgressHides()
        {
            using (var strip = new StatusStripEx())
            {
                strip.SetStatus("Ready");
                Assert(strip.StatusText == "Ready", "StatusText should match SetStatus");

                var bar = FindProgress(strip);
                Assert(bar != null, "StatusStripEx should contain a ToolStripProgressBar");
                Assert(!bar.Available, "Progress bar should be hidden by default");

                strip.SetProgress(40);
                Assert(bar.Available, "SetProgress(40) should show the bar");
                Assert(bar.Value == 40, "SetProgress(40) should set Value to 40");

                strip.SetProgress(-1);
                Assert(bar.Available, "SetProgress(-1) should show the bar");
                Assert(bar.Style == ProgressBarStyle.Marquee, "SetProgress(-1) should use Marquee");

                strip.SetProgress(null);
                Assert(!bar.Available, "SetProgress(null) should hide the bar");
            }
        }

        private static ToolStripProgressBar FindProgress(StatusStripEx strip)
        {
            foreach (ToolStripItem item in strip.Items)
            {
                var bar = item as ToolStripProgressBar;
                if (bar != null)
                {
                    return bar;
                }
            }

            return null;
        }
    }
}
