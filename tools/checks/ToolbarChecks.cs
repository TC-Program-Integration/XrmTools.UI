using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using XrmTools.UI;

namespace UiKitChecks
{
    /// <summary>Checks for the toolbar builder, list view helpers and start page.</summary>
    internal static class ToolbarChecks
    {
        /// <summary>Runs every check. Throws on the first failure.</summary>
        public static void Run()
        {
            EmptyTooltipThrows();
            ShortcutShowsInTooltip();
            TryHandleShortcutRespectsEnabled();
            GroupHeadingIsBold();
            FitColumnsSharesSpareWidth();
            FitColumnsFollowsFormWidth();
            FitColumnsKeepsUserDragWidth();
            SortingTogglesArrow();
            StartPageNumbersSteps();
            StartPageHidesEmptyRecent();
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("ToolbarChecks: " + message);
            }
        }

        private static void EmptyTooltipThrows()
        {
            var builder = new ToolbarBuilder(new ToolStrip());
            bool threw = false;
            try
            {
                builder.Button("Go", string.Empty, () => { });
            }
            catch (ArgumentException)
            {
                threw = true;
            }

            Check(threw, "empty tooltip should throw ArgumentException");
        }

        private static void ShortcutShowsInTooltip()
        {
            var builder = new ToolbarBuilder(new ToolStrip());
            var run = builder.Button("Run", "Do it", () => { }, Keys.F5);
            Check(run.ToolTipText == "Do it (F5)", "F5 should be appended to the tooltip, got: " + run.ToolTipText);

            var save = builder.Button("Save", "Save file", () => { }, Keys.Control | Keys.S);
            Check(save.ToolTipText == "Save file (Ctrl+S)", "Ctrl+S should be readable, got: " + save.ToolTipText);

            var help = builder.Help(() => { });
            Check(help.ToolTipText == "How this tool works (F1)", "Help tooltip should show F1 once, got: " + help.ToolTipText);
            Check(help.Alignment == ToolStripItemAlignment.Right, "Help should be right-aligned");
        }

        private static void TryHandleShortcutRespectsEnabled()
        {
            int runs = 0;
            var builder = new ToolbarBuilder(new ToolStrip());
            var run = builder.Button("Run", "Do it", () => { runs++; }, Keys.F5);

            Check(builder.TryHandleShortcut(Keys.F5), "F5 should be handled while enabled");
            Check(runs == 1, "F5 should run the action once");

            run.Enabled = false;
            Check(!builder.TryHandleShortcut(Keys.F5), "F5 should not be handled while disabled");
            Check(runs == 1, "disabled button action should not run");
        }

        private static void GroupHeadingIsBold()
        {
            var strip = new ToolStrip();
            new ToolbarBuilder(strip).Group("1  Get the plan").Group("2  Check");

            ToolStripLabel heading = null;
            int separators = 0;
            foreach (ToolStripItem item in strip.Items)
            {
                var label = item as ToolStripLabel;
                if (label != null && label.Text == "1  Get the plan")
                {
                    heading = label;
                }

                if (item is ToolStripSeparator)
                {
                    separators++;
                }
            }

            Check(heading != null, "group heading should be added");
            Check(heading.Font.Bold, "group heading should be bold");
            Check(separators == 1, "second group should add one separator, found " + separators);
        }

        private static void FitColumnsSharesSpareWidth()
        {
            var form = new Form { AutoScaleMode = AutoScaleMode.None, ClientSize = new Size(1000, 300) };
            var lv = new ListView { View = View.Details, Dock = DockStyle.Fill };
            form.Controls.Add(lv);

            ListViewHelpers.FitColumns(lv, new ColumnSpec("A", 100, 1), new ColumnSpec("B", 100, 3), new ColumnSpec("C", 100, 0));
            form.Show();
            Application.DoEvents();

            int a = lv.Columns[0].Width;
            int b = lv.Columns[1].Width;
            int c = lv.Columns[2].Width;
            Check(c == 100, "weight 0 column should stay at MinWidth, got " + c);
            Check(a + b + c <= lv.ClientSize.Width + 2, "columns should fit the client width");
            Check(b > a && a > 100, "weighted columns should grow in order, got " + a + "/" + b);
            double ratio = (b - 100) / (double)(a - 100);
            Check(Math.Abs(ratio - 3.0) < 0.2, "spare width should split 1:3, got ratio " + ratio);
            Check(Math.Abs(a - 275) <= 25 && Math.Abs(b - 625) <= 25, "widths should be roughly 275/625, got " + a + "/" + b);

            form.Dispose();
        }

        private static void FitColumnsFollowsFormWidth()
        {
            ListView lv;
            var form = HostFitted(out lv, 1200);
            try
            {
                CheckFits(lv, "at 1200 px");
                int wideComponent = lv.Columns[0].Width;

                ResizeAndCheck(form, lv, 1000);
                ResizeAndCheck(form, lv, 900);

                int narrowComponent = lv.Columns[0].Width;
                Check(narrowComponent < wideComponent, "Component should shrink with the list, got " + narrowComponent + " px at 900 and " + wideComponent + " px at 1200");
            }
            finally
            {
                form.Dispose();
            }
        }

        private static void FitColumnsKeepsUserDragWidth()
        {
            ListView lv;
            var form = HostFitted(out lv, 1000);
            try
            {
                const int dragged = 300;
                Check(lv.Columns[0].Width != dragged, "test needs the fitted Component width to differ from the drag width");

                // Simulated header drag: the user sets the width, then the list reports ColumnWidthChanged.
                lv.Columns[0].Width = dragged;
                RaiseColumnWidthChanged(lv, 0);
                Settle(form);
                Check(lv.Columns[0].Width == dragged, "dragged column should keep " + dragged + " px, got " + lv.Columns[0].Width);

                int tableAt1000 = lv.Columns[2].Width;
                ResizeAndCheck(form, lv, 900);
                Check(lv.Columns[0].Width == dragged, "frozen column should stay at " + dragged + " px at 900 px, got " + lv.Columns[0].Width);
                Check(lv.Columns[2].Width < tableAt1000, "other columns should keep fitting after a drag, Table " + tableAt1000 + " px at 1000 and " + lv.Columns[2].Width + " px at 900");

                ResizeAndCheck(form, lv, 1200);
                Check(lv.Columns[0].Width == dragged, "frozen column should stay at " + dragged + " px at 1200 px, got " + lv.Columns[0].Width);
            }
            finally
            {
                form.Dispose();
            }
        }

        private static ColumnSpec[] SolutionDeltaSpecs()
        {
            return new[]
            {
                new ColumnSpec("Component", 220, 3),
                new ColumnSpec("Type", 80, 0),
                new ColumnSpec("Table", 140, 1),
                new ColumnSpec("State", 160, 1),
                new ColumnSpec("Note", 200, 3)
            };
        }

        private static Form HostFitted(out ListView lv, int width)
        {
            var form = new Form { AutoScaleMode = AutoScaleMode.None, ClientSize = new Size(width, 400), StartPosition = FormStartPosition.Manual, Location = new Point(0, 0) };
            lv = new ListView { View = View.Details, Dock = DockStyle.Fill };
            form.Controls.Add(lv);
            ListViewHelpers.FitColumns(lv, SolutionDeltaSpecs());
            form.Show();
            Settle(form);
            return form;
        }

        private static void Settle(Form form)
        {
            Application.DoEvents();
            form.PerformLayout();
            Application.DoEvents();
        }

        private static void ResizeAndCheck(Form form, ListView lv, int width)
        {
            form.ClientSize = new Size(width, form.ClientSize.Height);
            Settle(form);
            Check(lv.ClientSize.Width <= width, "list should narrow to at most " + width + " px, got " + lv.ClientSize.Width);

            // Echo the width notifications the list raises for the widths the fit just set.
            for (int i = 0; i < lv.Columns.Count; i++)
            {
                RaiseColumnWidthChanged(lv, i);
            }

            CheckFits(lv, "at " + width + " px");
            Check(!HorizontalScrollNeeded(lv), "no horizontal scrollbar should show at " + width + " px, " + DescribeScroll(lv));
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ScrollInfo
        {
            public uint Size;
            public uint Mask;
            public int Min;
            public int Max;
            public uint Page;
            public int Pos;
            public int TrackPos;
        }

        [DllImport("user32.dll")]
        private static extern bool GetScrollInfo(IntPtr hwnd, int bar, ref ScrollInfo info);

        private const int SbHorz = 0;
        private const uint SifRange = 0x1;
        private const uint SifPage = 0x2;

        private static ScrollInfo ReadHorizontalScroll(ListView lv)
        {
            var info = new ScrollInfo { Size = (uint)Marshal.SizeOf(typeof(ScrollInfo)), Mask = SifRange | SifPage };
            GetScrollInfo(lv.Handle, SbHorz, ref info);
            return info;
        }

        private static bool HorizontalScrollNeeded(ListView lv)
        {
            var info = ReadHorizontalScroll(lv);
            return info.Max - info.Min + 1 > info.Page;
        }

        private static string DescribeScroll(ListView lv)
        {
            var info = ReadHorizontalScroll(lv);
            return "scroll range " + info.Min + ".." + info.Max + ", page " + info.Page + ", client " + lv.ClientSize.Width;
        }

        private static void CheckFits(ListView lv, string step)
        {
            var specs = SolutionDeltaSpecs();
            int available = lv.ClientSize.Width;
            int total = 0;
            int minTotal = 0;
            for (int i = 0; i < specs.Length; i++)
            {
                total += lv.Columns[i].Width;
                minTotal += specs[i].MinWidth;
            }

            Check(total <= available, step + ": columns total " + total + " px but the list is " + available + " px wide");
            if (minTotal <= available)
            {
                for (int i = 0; i < specs.Length; i++)
                {
                    Check(lv.Columns[i].Width >= specs[i].MinWidth, step + ": " + specs[i].Text + " is " + lv.Columns[i].Width + " px, below its minimum " + specs[i].MinWidth);
                }
            }
        }

        private static void SortingTogglesArrow()
        {
            var form = new Form { AutoScaleMode = AutoScaleMode.None };
            var lv = new ListView { View = View.Details, Dock = DockStyle.Fill };
            lv.Columns.Add(new ColumnHeader { Text = "Name", Width = 200 });
            lv.Items.Add("10");
            lv.Items.Add("9");
            lv.Items.Add("2");
            ListViewHelpers.EnableSorting(lv);
            form.Controls.Add(lv);
            form.Show();

            RaiseColumnClick(lv, 0);
            Check(lv.Columns[0].Text == "Name ▲", "first click should show the up arrow, got: " + lv.Columns[0].Text);
            Check(lv.Items[0].Text == "2" && lv.Items[2].Text == "10", "numbers should sort numerically ascending");

            RaiseColumnClick(lv, 0);
            Check(lv.Columns[0].Text == "Name ▼", "second click should show the down arrow, got: " + lv.Columns[0].Text);
            Check(lv.Items[0].Text == "10", "second click should sort descending");

            form.Dispose();
        }

        private static void StartPageNumbersSteps()
        {
            var page = new StartPage();
            page.AddStep("First");
            page.AddStep("Second", "Open it", () => { });
            page.AddStep("Third");

            var numbers = new List<string>();
            foreach (var control in Find(page, "stepNumber"))
            {
                numbers.Add(control.Text);
            }

            Check(numbers.Count == 3 && numbers[0] == "1" && numbers[1] == "2" && numbers[2] == "3", "steps should number 1, 2, 3");

            page.ClearSteps();
            Check(Find(page, "stepNumber").Count == 0, "ClearSteps should remove the numbered steps");
            page.Dispose();
        }

        private static void StartPageHidesEmptyRecent()
        {
            var page = new StartPage();
            page.SetRecent("Recent solutions", new List<(string Text, Action OnClick)>());
            var section = Find(page, "recentSection");
            Check(section.Count == 1 && !section[0].Visible, "empty recent list should hide the section");

            Action noop = () => { };
            page.SetRecent("Recent solutions", new List<(string Text, Action OnClick)> { ("Solution A", noop) });
            Check(section[0].Visible, "recent list with items should show the section");
            Check(CountLinks(section[0]) == 1, "one recent item should give one link");

            page.SetRecent("Recent solutions", new List<(string Text, Action OnClick)> { ("Solution B", noop), ("Solution C", noop) });
            Check(CountLinks(section[0]) == 2, "SetRecent should replace the previous list");

            page.SetRecent("Recent solutions", null);
            Check(!section[0].Visible, "null recent list should hide the section");
            page.Dispose();
        }

        private static void RaiseColumnClick(ListView lv, int column)
        {
            var method = typeof(ListView).GetMethod("OnColumnClick", BindingFlags.Instance | BindingFlags.NonPublic);
            method.Invoke(lv, new object[] { new ColumnClickEventArgs(column) });
        }

        private static void RaiseColumnWidthChanged(ListView lv, int column)
        {
            var method = typeof(ListView).GetMethod("OnColumnWidthChanged", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Check(method != null, "ListView.OnColumnWidthChanged should exist");
            method.Invoke(lv, new object[] { new ColumnWidthChangedEventArgs(column) });
        }

        private static List<Control> Find(Control root, string name)
        {
            var found = new List<Control>();
            Collect(root, name, found);
            return found;
        }

        private static void Collect(Control parent, string name, List<Control> found)
        {
            foreach (Control child in parent.Controls)
            {
                if (child.Name == name)
                {
                    found.Add(child);
                }

                Collect(child, name, found);
            }
        }

        private static int CountLinks(Control parent)
        {
            int count = 0;
            foreach (Control child in parent.Controls)
            {
                if (child is LinkLabel)
                {
                    count++;
                }

                count += CountLinks(child);
            }

            return count;
        }
    }
}
