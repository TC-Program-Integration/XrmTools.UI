using System;
using System.Drawing;
using System.Windows.Forms;
using XrmTools.UI;

namespace UiKitChecks
{
    /// <summary>Console checks for StartPage scroll reset. Pumps messages instead of sleeping, so the result does not depend on timing.</summary>
    internal static class StartPageChecks
    {
        /// <summary>Runs every start page check. Throws on the first failure.</summary>
        public static void Run()
        {
            ContentChangeScrollsToTop();
            UserScrollIsKept();
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        private static void ContentChangeScrollsToTop()
        {
            var page = new StartPage { Title = "Web Resources Manager", Intro = "Intro text." };
            using (var form = Host(page))
            {
                AddSteps(page, 30);
                page.PerformLayout();
                page.AutoScrollPosition = new Point(0, 200);
                Assert(page.AutoScrollPosition.Y != 0, "test setup: the page should scroll");

                page.AddStep("One more step after a content change.");
                Pump();
                Assert(page.AutoScrollPosition.Y == 0, "content change should scroll to top, was " + page.AutoScrollPosition.Y);
            }
        }

        private static void UserScrollIsKept()
        {
            var page = new ScrollingPage { Title = "Web Resources Manager" };
            using (var form = Host(page))
            {
                AddSteps(page, 30);
                page.PerformLayout();
                page.SimulateUserScroll();
                page.AutoScrollPosition = new Point(0, 200);
                Pump();
                Assert(page.AutoScrollPosition.Y != 0, "a scroll by the user should not be reset to top");
            }
        }

        private static Form Host(StartPage page)
        {
            var form = new Form
            {
                StartPosition = FormStartPosition.Manual,
                Width = 320,
                Height = 240
            };
            page.Dock = DockStyle.Fill;
            form.Controls.Add(page);
            form.CreateControl();
            form.PerformLayout();
            return form;
        }

        private static void AddSteps(StartPage page, int count)
        {
            for (var i = 1; i <= count; i++)
            {
                page.AddStep("Step " + i + " of the start page, long enough to wrap in a narrow window.");
            }
        }

        private static void Pump()
        {
            for (var i = 0; i < 5; i++)
            {
                Application.DoEvents();
            }
        }

        /// <summary>Start page that reports a scroll by the user, as a scrollbar drag would.</summary>
        private sealed class ScrollingPage : StartPage
        {
            public void SimulateUserScroll()
            {
                OnScroll(new ScrollEventArgs(ScrollEventType.SmallIncrement, 0, 1, ScrollOrientation.VerticalScroll));
            }
        }
    }
}
