using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace XrmTools.UI
{
    internal sealed class DebouncedAction : IDisposable
    {
        private readonly Timer timer = new Timer();
        private readonly Action apply;
        private readonly Control owner;

        public DebouncedAction(Control owner, Action apply)
        {
            this.owner = owner;
            this.apply = apply;
            owner.Disposed += Release;
            timer.Tick += Run;
        }

        public void Schedule(bool immediate, int delay = 200)
        {
            timer.Stop();
            if (owner.IsDisposed || owner.Disposing) return;
            if (immediate || !owner.IsHandleCreated)
            {
                apply();
                return;
            }

            timer.Interval = delay;
            timer.Start();
        }

        public void Cancel() => timer.Stop();
        private void Run(object sender, EventArgs args) => Schedule(true);
        private void Release(object sender, EventArgs args) => Dispose();

        public void Dispose()
        {
            owner.Disposed -= Release;
            timer.Dispose();
        }
    }

    // Keep the native rows when a refresh only changes values or check marks.
    internal sealed class RowUpdate : IDisposable
    {
        private readonly ListView list;
        private readonly List<ListViewItem> rows = new List<ListViewItem>();
        private readonly List<ListViewGroup> groups = new List<ListViewGroup>();
        private readonly Dictionary<object, Queue<ListViewItem>> previous = new Dictionary<object, Queue<ListViewItem>>();
        private readonly HashSet<object> selected = new HashSet<object>();
        private readonly Func<object, object> identity;
        private readonly object first;
        private readonly object focused;

        public RowUpdate(ListView list, Func<object, object> identity)
        {
            this.list = list;
            this.identity = identity;
            if (list.IsHandleCreated && list.TopItem != null) first = identity(list.TopItem.Tag);
            if (list.FocusedItem != null) focused = identity(list.FocusedItem.Tag);
            foreach (ListViewItem item in list.Items)
            {
                var key = identity(item.Tag);
                if (!previous.TryGetValue(key, out var queue)) previous[key] = queue = new Queue<ListViewItem>();
                queue.Enqueue(item);
                if (item.Selected) selected.Add(key);
            }
            list.BeginUpdate();
        }

        public ListViewGroup Group(string name, string title)
        {
            var index = groups.Count;
            var group = index < list.Groups.Count && list.Groups[index].Name == name
                ? list.Groups[index] : new ListViewGroup(name, title);
            if (group.Header != title) group.Header = title;
            groups.Add(group);
            return group;
        }

        public ListViewItem Row(object model, ListViewGroup group, params string[] cells)
        {
            var item = previous.TryGetValue(identity(model), out var queue) && queue.Count > 0
                ? queue.Dequeue() : null;
            if (item == null || item.Group != group || item.SubItems.Count != cells.Length)
                item = new ListViewItem(cells) { Group = group };
            else
                for (var i = 0; i < cells.Length; i++)
                    if (item.SubItems[i].Text != (cells[i] ?? string.Empty)) item.SubItems[i].Text = cells[i];
            item.Tag = model;
            rows.Add(item);
            return item;
        }

        public void Dispose()
        {
            bool rebuild = list.Items.Count != rows.Count || list.Groups.Count != groups.Count;
            for (var i = 0; !rebuild && i < rows.Count; i++) rebuild = list.Items[i] != rows[i];
            for (var i = 0; !rebuild && i < groups.Count; i++) rebuild = list.Groups[i] != groups[i];
            try
            {
                if (!rebuild) return;
                // WinForms keeps detached items in their groups after Items.Clear.
                var membership = new ListViewGroup[rows.Count];
                for (var i = 0; i < rows.Count; i++) membership[i] = rows[i].Group;
                list.Items.Clear();
                foreach (ListViewGroup group in list.Groups) group.Items.Clear();
                list.Groups.Clear();
                foreach (var group in groups) list.Groups.Add(group);
                for (var i = 0; i < rows.Count; i++) rows[i].Group = membership[i];
                list.Items.AddRange(rows.ToArray());
            }
            finally { list.EndUpdate(); }

            foreach (var row in rows)
            {
                var key = identity(row.Tag);
                if (selected.Contains(key)) row.Selected = true;
                if (Equals(key, focused)) row.Focused = true;
                if (Equals(key, first)) list.TopItem = row;
            }
        }
    }

    // A virtual ListView does not persist check marks. Dispatch the same two
    // events as the native view and obtain each checked value from the model.
    internal class ModelListView : ListView
    {
        public const int Threshold = 2000;
        private readonly Dictionary<int, ListViewItem> cache = new Dictionary<int, ListViewItem>();
        private Func<int, ListViewItem> makeRow;
        private Func<int, string> nameAt;

        public void SetRows(int count, Func<int, ListViewItem> factory, Func<int, string> label)
        {
            if (!VirtualMode)
            {
                Items.Clear();
                VirtualMode = true;
            }
            SelectedIndices.Clear();
            VirtualListSize = 0;
            cache.Clear();
            makeRow = factory;
            nameAt = label;
            VirtualListSize = count;
            Invalidate();
        }

        public void UseNativeRows()
        {
            if (!VirtualMode) return;
            VirtualListSize = 0;
            VirtualMode = false;
            cache.Clear();
            makeRow = null;
            nameAt = null;
        }

        public void ResetCache()
        {
            cache.Clear();
            Invalidate();
        }

        protected override void OnRetrieveVirtualItem(RetrieveVirtualItemEventArgs e)
        {
            if (!cache.TryGetValue(e.ItemIndex, out var item))
            {
                if (cache.Count >= 256) cache.Clear();
                cache[e.ItemIndex] = item = makeRow(e.ItemIndex);
            }
            e.Item = item;
        }

        protected override void OnSearchForVirtualItem(SearchForVirtualItemEventArgs e)
        {
            if (!e.IsTextSearch || VirtualListSize == 0) return;
            for (var i = 0; i < VirtualListSize; i++)
            {
                var index = (Math.Max(0, e.StartIndex) + i) % VirtualListSize;
                var text = nameAt(index) ?? string.Empty;
                if (e.IsPrefixSearch ? text.StartsWith(e.Text, StringComparison.CurrentCultureIgnoreCase)
                    : string.Equals(text, e.Text, StringComparison.CurrentCultureIgnoreCase))
                {
                    e.Index = index;
                    return;
                }
            }
        }

        private void SetCheck(int index, bool value)
        {
            var item = makeRow(index);
            if (item.Checked == value) return;
            var args = new ItemCheckEventArgs(index, value ? CheckState.Checked : CheckState.Unchecked,
                item.Checked ? CheckState.Checked : CheckState.Unchecked);
            OnItemCheck(args);
            if (args.NewValue == args.CurrentValue) return;
            item.Checked = args.NewValue == CheckState.Checked;
            cache.Remove(index);
            OnItemChecked(new ItemCheckedEventArgs(item));
            RedrawItems(index, index, true);
        }

        protected override void WndProc(ref Message message)
        {
            const int LeftDown = 0x201, LeftDoubleClick = 0x203, KeyDownMessage = 0x100;
            if (VirtualMode && CheckBoxes && (message.Msg == LeftDown || message.Msg == LeftDoubleClick))
            {
                var point = (int)message.LParam;
                var hit = HitTest((short)point, (short)(point >> 16));
                if (hit.Item != null && hit.Location == ListViewHitTestLocations.StateImage)
                {
                    Focus();
                    hit.Item.Focused = true;
                    SetCheck(hit.Item.Index, !hit.Item.Checked);
                    return;
                }
            }
            if (VirtualMode && CheckBoxes && message.Msg == KeyDownMessage &&
                (Keys)message.WParam.ToInt32() == Keys.Space && FocusedItem != null)
            {
                var value = !FocusedItem.Checked;
                if (!FocusedItem.Selected) SetCheck(FocusedItem.Index, value);
                else foreach (int index in SelectedIndices) SetCheck(index, value);
                return;
            }
            base.WndProc(ref message);
        }
    }

    internal interface IDeferredPage
    {
        bool DeferFit { get; set; }
        void Fit();
    }

    internal static class RenderUpdates
    {
        public static void DockOrder(Control owner, params Control[] order)
        {
            var controls = owner.Controls;
            var start = controls.Count - order.Length;
            for (var i = 0; i < order.Length; i++)
            {
                if (controls.GetChildIndex(order[i], false) == start + i) continue;
                owner.SuspendLayout();
                try
                {
                    foreach (var control in order) controls.SetChildIndex(control, controls.Count - 1);
                }
                finally { owner.ResumeLayout(true); }
                return;
            }
        }

        public static void Transition(Control parent, Control[] pages, int target, Action refresh)
        {
#if DEBUG
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
#endif
            var page = pages[target] as IDeferredPage;
            var defer = page != null && !page.DeferFit;
            if (defer) page.DeferFit = true;
            parent.SuspendLayout();
            try
            {
                for (var i = 0; i < pages.Length; i++)
                    if (i != target && pages[i] != null) pages[i].Visible = false;
                pages[target].Visible = true;
                refresh();
            }
            finally
            {
                try { parent.ResumeLayout(true); }
                finally
                {
                    if (defer)
                    {
                        page.DeferFit = false;
                        page.Fit();
                    }
                }
            }
#if DEBUG
            System.Diagnostics.Debug.WriteLine($"Page {target} layout took {elapsed.Elapsed.TotalMilliseconds:F2} ms");
#endif
        }

        public static void ClearOwned(Control parent)
        {
            parent.SuspendLayout();
            try
            {
                while (parent.Controls.Count > 0)
                    parent.Controls[parent.Controls.Count - 1].Dispose();
            }
            finally { parent.ResumeLayout(true); }
        }
    }
}
