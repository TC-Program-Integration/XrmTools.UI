using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>Column for FitColumns: header text, minimum width and share of the spare width.</summary>
    internal struct ColumnSpec
    {
        /// <summary>Header text.</summary>
        public readonly string Text;

        /// <summary>Width never goes below this, in pixels.</summary>
        public readonly int MinWidth;

        /// <summary>Share of the spare width. Zero keeps the column at MinWidth.</summary>
        public readonly int Weight;

        /// <summary>Creates a column spec.</summary>
        /// <param name="text">Header text.</param>
        /// <param name="minWidth">Minimum width in pixels.</param>
        /// <param name="weight">Share of the spare width.</param>
        public ColumnSpec(string text, int minWidth, int weight)
        {
            Text = text;
            MinWidth = minWidth;
            Weight = weight;
        }
    }

    /// <summary>Column fitting, header sorting and double buffering for ListView.</summary>
    internal static class ListViewHelpers
    {
        private const string ArrowUp = "▲";
        private const string ArrowDown = "▼";
        private const int LvmScroll = 0x1014;

        /// <summary>Adds the columns and shares the client width beyond their minimums by weight.</summary>
        /// <param name="lv">List view in Details view.</param>
        /// <param name="columns">Columns in display order.</param>
        public static void FitColumns(ListView lv, params ColumnSpec[] columns)
        {
            if (lv == null)
            {
                throw new ArgumentNullException("lv");
            }

            if (columns == null)
            {
                throw new ArgumentNullException("columns");
            }

            foreach (var spec in columns)
            {
                lv.Columns.Add(new ColumnHeader { Text = spec.Text ?? string.Empty, Width = spec.MinWidth });
            }

            var fitter = new ColumnFitter(lv, columns);
            lv.HandleCreated += (s, e) => fitter.Refit();
            lv.Resize += (s, e) => fitter.Refit();
            lv.ClientSizeChanged += (s, e) => fitter.Refit();
            lv.ColumnWidthChanged += (s, e) => fitter.UserResized(e.ColumnIndex);
            fitter.Refit();
        }

        /// <summary>Sorts on a clicked header. A second click reverses the order. The arrow shows the order.</summary>
        /// <param name="lv">List view to sort.</param>
        /// <param name="key">Sort value per item and column. Default: the subitem text, numbers compared as numbers.</param>
        public static void EnableSorting(ListView lv, Func<ListViewItem, int, IComparable> key = null)
        {
            if (lv == null)
            {
                throw new ArgumentNullException("lv");
            }

            var sorter = new ColumnSorter(key ?? DefaultKey);
            lv.ListViewItemSorter = sorter;
            lv.ColumnClick += (s, e) => sorter.Click(lv, e.Column);
        }

        /// <summary>Turns on double buffering for a ListView through the protected Control.DoubleBuffered property.</summary>
        /// <param name="lv">List view to buffer.</param>
        public static void EnableDoubleBuffer(ListView lv)
        {
            if (lv == null)
            {
                throw new ArgumentNullException("lv");
            }

            var property = typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            if (property != null)
            {
                property.SetValue(lv, true, null);
            }
        }

        /// <summary>Native calls used by the column fitter.</summary>
        private static class NativeMethods
        {
            [DllImport("user32.dll", CharSet = CharSet.Auto)]
            public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        }

        private static IComparable DefaultKey(ListViewItem item, int column)
        {
            if (column < 0 || column >= item.SubItems.Count)
            {
                return string.Empty;
            }

            return item.SubItems[column].Text;
        }

        private static string StripArrow(string text)
        {
            return (text ?? string.Empty).TrimEnd(' ', '▲', '▼');
        }

        internal static int CompareValues(IComparable a, IComparable b)
        {
            if (a == null || b == null)
            {
                return a == null ? (b == null ? 0 : -1) : 1;
            }

            var textA = a as string;
            var textB = b as string;
            if (textA != null && textB != null)
            {
                double numberA;
                double numberB;
                if (double.TryParse(textA, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out numberA)
                    && double.TryParse(textB, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out numberB))
                {
                    return numberA.CompareTo(numberB);
                }

                return string.Compare(textA, textB, StringComparison.CurrentCultureIgnoreCase);
            }

            return a.CompareTo(b);
        }

        /// <summary>Keeps the widths of the columns in step with the list view width.</summary>
        private sealed class ColumnFitter
        {
            private readonly ListView list;
            private readonly ColumnSpec[] specs;
            private readonly int[] shares;
            private readonly bool[] manual;
            private readonly int[] dragged;
            private readonly int[] applied;
            private bool busy;

            public ColumnFitter(ListView list, ColumnSpec[] specs)
            {
                this.list = list;
                this.specs = specs;
                shares = new int[specs.Length];
                manual = new bool[specs.Length];
                dragged = new int[specs.Length];
                applied = new int[specs.Length];
                for (int i = 0; i < specs.Length; i++)
                {
                    shares[i] = Math.Max(0, specs[i].Weight);
                    applied[i] = specs[i].MinWidth;
                }
            }

            /// <summary>Sets the auto-fitted widths for the current client width. Dragged columns keep their width unless the list is too narrow for them.</summary>
            public void Refit()
            {
                if (busy || list.Columns.Count != specs.Length)
                {
                    return;
                }

                busy = true;
                try
                {
                    int count = specs.Length;
                    int available = list.ClientSize.Width;
                    var widths = new int[count];
                    int total = 0;
                    int totalShares = 0;
                    int lastWeighted = -1;
                    for (int i = 0; i < count; i++)
                    {
                        if (manual[i])
                        {
                            widths[i] = Math.Max(specs[i].MinWidth, dragged[i]);
                        }
                        else
                        {
                            widths[i] = specs[i].MinWidth;
                            if (shares[i] > 0)
                            {
                                totalShares += shares[i];
                                lastWeighted = i;
                            }
                        }

                        total += widths[i];
                    }

                    // Too narrow for the minimums plus the dragged widths: take width back from dragged columns, last first.
                    for (int i = count - 1; i >= 0 && total > available; i--)
                    {
                        if (manual[i])
                        {
                            int cut = Math.Min(total - available, widths[i] - specs[i].MinWidth);
                            widths[i] -= cut;
                            total -= cut;
                        }
                    }

                    int spare = Math.Max(0, available - total);
                    int assigned = 0;
                    for (int i = 0; i < count; i++)
                    {
                        if (manual[i] || shares[i] <= 0)
                        {
                            continue;
                        }

                        int extra = i == lastWeighted ? spare - assigned : spare * shares[i] / totalShares;
                        assigned += extra;
                        widths[i] += extra;
                    }

                    bool changed = false;
                    for (int i = 0; i < count; i++)
                    {
                        applied[i] = widths[i];
                        if (list.Columns[i].Width != widths[i])
                        {
                            list.Columns[i].Width = widths[i];
                            changed = true;
                        }
                    }

                    if (changed)
                    {
                        RecalculateScrollRange();
                    }
                }
                finally
                {
                    busy = false;
                }
            }

            /// <summary>A column width change does not refresh the list view's horizontal scroll range. A zero scroll does.</summary>
            private void RecalculateScrollRange()
            {
                if (!list.IsHandleCreated)
                {
                    return;
                }

                // Posted, so it runs after the list view has finished handling the resize that triggered this fit.
                list.BeginInvoke((MethodInvoker)ShowScrollRange);
            }

            private void ShowScrollRange()
            {
                if (list.IsHandleCreated && !list.IsDisposed)
                {
                    NativeMethods.SendMessage(list.Handle, LvmScroll, IntPtr.Zero, IntPtr.Zero);
                }
            }

            /// <summary>Freezes a column the user dragged. A notification for the width the fit just set is not a drag.</summary>
            /// <param name="index">Column whose width changed.</param>
            public void UserResized(int index)
            {
                if (busy || index < 0 || index >= specs.Length)
                {
                    return;
                }

                int width = list.Columns[index].Width;
                if (width == applied[index])
                {
                    return;
                }

                manual[index] = true;
                dragged[index] = width;
                Refit();
            }
        }

        /// <summary>Sorts list view items on the clicked column and keeps the header arrow in step.</summary>
        private sealed class ColumnSorter : IComparer
        {
            private readonly Func<ListViewItem, int, IComparable> key;
            private int column = -1;
            private bool descending;

            public ColumnSorter(Func<ListViewItem, int, IComparable> key)
            {
                this.key = key;
            }

            /// <summary>Handles a header click: a new column sorts ascending, the same column flips the order.</summary>
            /// <param name="lv">List view to sort.</param>
            /// <param name="clicked">Clicked column index.</param>
            public void Click(ListView lv, int clicked)
            {
                if (clicked < 0 || clicked >= lv.Columns.Count)
                {
                    return;
                }

                if (clicked == column)
                {
                    descending = !descending;
                }
                else
                {
                    column = clicked;
                    descending = false;
                }

                for (int i = 0; i < lv.Columns.Count; i++)
                {
                    var text = StripArrow(lv.Columns[i].Text);
                    lv.Columns[i].Text = i == column ? text + " " + (descending ? ArrowDown : ArrowUp) : text;
                }

                lv.Sort();
            }

            public int Compare(object x, object y)
            {
                var result = CompareValues(key((ListViewItem)x, column), key((ListViewItem)y, column));
                return descending ? -result : result;
            }
        }
    }
}
