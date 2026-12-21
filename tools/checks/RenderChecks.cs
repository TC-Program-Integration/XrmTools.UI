using System;
using System.Windows.Forms;
using System.Diagnostics;
using XrmTools.UI;

namespace UiKitChecks
{
    internal static class RenderChecks
    {
        // Optional Release benchmark. Timings are advisory and never gate correctness checks.
        private static void Measure(string operation, Action action, int passes)
        {
            action();
            var samples = new double[passes];
            var clock = new Stopwatch();
            for (var i = 0; i < passes; i++)
            {
                clock.Restart();
                action();
                clock.Stop();
                samples[i] = clock.Elapsed.TotalMilliseconds;
            }
            Array.Sort(samples);
            Console.WriteLine($"{operation}: median {samples[passes / 2]:F3} ms, p95 {samples[(int)Math.Ceiling(.95 * passes) - 1]:F3} ms");
        }

        private static void Benchmark()
        {
            using (var host = new Panel())
            {
                var bars = new Control[] { new Panel(), new Panel(), new Panel(), new Panel(), new Panel() };
                host.Controls.AddRange(bars);
                _ = host.Handle;
                Measure("Always reorder", () =>
                {
                    foreach (var bar in bars) host.Controls.SetChildIndex(bar, host.Controls.Count - 1);
                }, 100);
                Measure("Check docking", () => RenderUpdates.DockOrder(host, bars), 100);
            }
            foreach (var count in new[] { 100, 1000, 5000, 10000, 25000 })
            using (var list = new ListView { View = View.Details, CheckBoxes = true })
            {
                list.Columns.Add("Name");
                _ = list.Handle;
                Measure("Rebuild " + count, () =>
                {
                    list.BeginUpdate();
                    list.Items.Clear();
                    for (var i = 0; i < count; i++)
                        list.Items.Add(new ListViewItem(i.ToString()) { Tag = i });
                    list.EndUpdate();
                }, 20);
                Measure("Reuse " + count, () =>
                {
                    using (var update = new RowUpdate(list, key => key))
                        for (var i = 0; i < count; i++) update.Row(i, null, i.ToString());
                }, 20);
            }
        }

        private sealed class TestList : ModelListView
        {
            public void ClickCheck(int index)
            {
                var bounds = Items[index].Bounds;
                var y = bounds.Top + bounds.Height / 2;
                for (var x = 1; x < 60; x++)
                {
                    if (HitTest(x, y).Location != ListViewHitTestLocations.StateImage) continue;
                    var message = Message.Create(Handle, 0x201, (IntPtr)1, (IntPtr)((y << 16) | x));
                    WndProc(ref message);
                    return;
                }
                throw new Exception("No clickable virtual check box");
            }

            public void Space()
            {
                var message = Message.Create(Handle, 0x100, (IntPtr)Keys.Space, IntPtr.Zero);
                WndProc(ref message);
            }
        }

        private static void CheckVirtualRows()
        {
            using (var view = new TestList { View = View.Details, CheckBoxes = true })
            {
                view.Columns.Add("Name");
                _ = view.Handle;
                var checks = new bool[25000];
                view.ItemChecked += (s, e) => checks[(int)e.Item.Tag] = e.Item.Checked;
                view.ItemCheck += (s, e) => { if (e.Index == 2) e.NewValue = e.CurrentValue; };
                view.SetRows(checks.Length, i => new ListViewItem(i.ToString()) { Tag = i, Checked = checks[i] }, i => i.ToString());
                view.Items[1].Focused = true;
                view.Items[1].Selected = true;
                view.Items[2].Selected = true;
                view.Space();
                view.ResetCache();
                if (!view.Items[1].Checked || view.Items[2].Checked) throw new Exception("Virtual checkbox state lost");
                view.ClickCheck(1);
                if (view.Items[1].Checked) throw new Exception("Virtual click failed to uncheck");
                if (view.Items[24999].Text != "24999") throw new Exception("Virtual retrieval failed");
                view.UseNativeRows();
                if (view.VirtualMode || view.Items.Count != 0) throw new Exception("Virtual reset failed");
            }
        }

        public static void Run()
        {
            CheckVirtualRows();
            if (Environment.GetEnvironmentVariable("XRMTOOLS_RENDER_BENCH") == "1") Benchmark();
            using (var parent = new Panel())
            using (var list = new ListView { View = View.Details, CheckBoxes = true })
            {
                var pages = new Control[] { new Panel(), new Panel() };
                parent.Controls.AddRange(pages);
                for (var i = 0; i < 100; i++)
                {
                    RenderUpdates.Transition(parent, pages, i % 2, () => { });
                    if (!pages[i % 2].Visible || pages[1 - i % 2].Visible) throw new Exception("Wrong page");
                }

                list.Columns.Add("Name");
                _ = list.Handle;
                ListViewItem first = null;
                for (var i = 0; i < 10; i++)
                {
                    using (var update = new RowUpdate(list, key => key))
                    {
                        var group = update.Group("group", "Test");
                        update.Row(1, group, "First").Checked = true;
                        if (i % 2 == 0) update.Row(2, group, "Second");
                    }
                    if (first != null && list.Items[0] != first) throw new Exception("Lost row identity");
                    first = list.Items[0];
                    if (!first.Checked || first.Group != list.Groups[0] || first.Group.Items.Count != list.Items.Count)
                        throw new Exception($"Refresh {i}: checked={first.Checked}, group={first.Group?.Name}, size={first.Group?.Items.Count}, rows={list.Items.Count}");
                }

                var count = 0;
                _ = parent.Handle;
                using (var action = new DebouncedAction(parent, () => count++))
                {
                    action.Schedule(false);
                    action.Schedule(true);
                    if (count != 1) throw new Exception("Unexpected refresh count");
                }
            }
        }
    }
}
