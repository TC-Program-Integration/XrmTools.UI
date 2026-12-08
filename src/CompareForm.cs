using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using XrmTools.UI.Diff;

namespace XrmTools.UI
{
    /// <summary>One comparison shown in a tab of <see cref="CompareForm"/></summary>
    internal class Comparison
    {
        public Comparison(string title, string legend, string oldText, string newText)
        {
            Title = title;
            Legend = legend;
            OldText = oldText;
            NewText = newText;
        }

        /// <summary>Tab title, for example the column or flow name</summary>
        public string Title { get; }

        /// <summary>One line that says what the minus and plus signs mean</summary>
        public string Legend { get; }

        /// <summary>Text on the minus side (the older or organization side)</summary>
        public string OldText { get; }

        /// <summary>Text on the plus side (the newer or local side)</summary>
        public string NewText { get; }
    }

    /// <summary>Formats two texts the same way before they are diffed, for example pretty-printed JSON or XML</summary>
    /// <param name="oldText">Minus side as given.</param>
    /// <param name="newText">Plus side as given.</param>
    /// <param name="oldFormatted">Minus side formatted.</param>
    /// <param name="newFormatted">Plus side formatted.</param>
    internal delegate void PairFormatter(string oldText, string newText, out string oldFormatted, out string newFormatted);

    /// <summary>An external compare tool (WinMerge, Beyond Compare, VS Code) that the plugin opens itself</summary>
    internal class ExternalCompareTool
    {
        /// <summary>Creates the tool hook.</summary>
        /// <param name="caption">Button text, for example "Open in compare tool".</param>
        /// <param name="isEnabled">Returns whether the button is enabled; null means always enabled.</param>
        /// <param name="open">Opens the given comparison in the tool. Exceptions are shown to the user.</param>
        public ExternalCompareTool(string caption, Func<bool> isEnabled, Action<Comparison> open)
        {
            Caption = caption;
            IsEnabled = isEnabled;
            Open = open;
        }

        /// <summary>Button text</summary>
        public string Caption { get; }

        /// <summary>Returns whether the button is enabled; null means always enabled</summary>
        public Func<bool> IsEnabled { get; }

        /// <summary>Opens the comparison in the tool</summary>
        public Action<Comparison> Open { get; }
    }

    /// <summary>Optional hooks for <see cref="CompareForm"/>. A null hook keeps the default behaviour.</summary>
    internal class CompareOptions
    {
        /// <summary>Returns true when the two texts differ only in layout, so no diff is shown. Null compares the raw text.</summary>
        public Func<string, string, bool> AreSame { get; set; }

        /// <summary>Message shown instead of the diff when the texts are the same. Null shows "No differences."</summary>
        public string SameText { get; set; }

        /// <summary>Formats both sides before the diff. Null diffs the raw text.</summary>
        public PairFormatter Format { get; set; }

        /// <summary>Adds an "open in compare tool" button. Null hides it.</summary>
        public ExternalCompareTool ExternalTool { get; set; }
    }

    /// <summary>Line by line differences of two texts, one tab per comparison, with +/- colouring</summary>
    internal class CompareForm : Form
    {
        /// <summary>Creates the form with the raw texts diffed as they are.</summary>
        /// <param name="name">Name of the item compared, shown in the title.</param>
        /// <param name="comparisons">One tab per comparison.</param>
        public CompareForm(string name, IList<Comparison> comparisons)
            : this(name, comparisons, null)
        {
        }

        /// <summary>Creates the form with optional hooks.</summary>
        /// <param name="name">Name of the item compared, shown in the title.</param>
        /// <param name="comparisons">One tab per comparison.</param>
        /// <param name="options">Optional hooks: formatting, same-check, external compare tool. Null for defaults.</param>
        public CompareForm(string name, IList<Comparison> comparisons, CompareOptions options)
        {
            options = options ?? new CompareOptions();
            var list = comparisons == null ? new List<Comparison>() : new List<Comparison>(comparisons);

            Text = "Compare - " + name;
            Font = Theme.Font;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1000, 700);
            MinimumSize = new Size(500, 300);
            ShowIcon = false;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.Font;

            var lblSummary = new Label { Dock = DockStyle.Fill, Font = Theme.Font, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            var btnClose = new Button { Text = "Close", DialogResult = DialogResult.Cancel, AutoSize = true, MinimumSize = new Size(90, 0) };
            var tabs = new TabControl { Dock = DockStyle.Fill };

            var bottom = new TableLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, ColumnCount = 3, Padding = new Padding(Theme.Gap) };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.Controls.Add(lblSummary, 0, 0);

            if (options.ExternalTool != null)
            {
                var tool = options.ExternalTool;
                var btnTool = new Button
                {
                    Text = tool.Caption,
                    AutoSize = true,
                    MinimumSize = new Size(90, 0),
                    Enabled = tool.IsEnabled == null || tool.IsEnabled()
                };
                btnTool.Click += (s, e) => OpenInTool(tool, list, tabs);
                bottom.Controls.Add(btnTool, 1, 0);
            }

            bottom.Controls.Add(btnClose, 2, 0);
            CancelButton = btnClose;

            var summaries = new List<string>();
            foreach (var comparison in list)
            {
                var rtb = new RichTextBox
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    WordWrap = false,
                    BackColor = Theme.Surface,
                    ForeColor = Theme.Ink,
                    BorderStyle = BorderStyle.None,
                    DetectUrls = false,
                    Font = Theme.Mono
                };
                var legend = new Label
                {
                    Dock = DockStyle.Top,
                    AutoSize = false,
                    Font = Theme.Font,
                    ForeColor = Theme.Muted,
                    Tag = "muted",
                    Padding = new Padding(Theme.Gap, Theme.Gap, Theme.Gap, 0),
                    Text = comparison.Legend ?? string.Empty
                };
                var legendWidth = Size.Width - legend.Padding.Horizontal;
                legend.Height = TextRenderer.MeasureText(legend.Text, legend.Font, new Size(legendWidth, int.MaxValue), TextFormatFlags.WordBreak).Height + legend.Padding.Vertical;

                var page = new TabPage(comparison.Title) { BackColor = Theme.Surface, ForeColor = Theme.Ink };
                page.Controls.Add(rtb);
                page.Controls.Add(legend);
                summaries.Add(Fill(rtb, comparison, options));
                tabs.TabPages.Add(page);
            }

            tabs.SelectedIndexChanged += (s, e) =>
            {
                if (summaries.Count > 0)
                {
                    lblSummary.Text = summaries[Math.Max(0, tabs.SelectedIndex)];
                }
            };
            lblSummary.Text = summaries.Count > 0 ? summaries[0] : string.Empty;

            Controls.Add(tabs);
            Controls.Add(bottom);
            Theme.StyleDialog(this);
        }

        /// <summary>Opens the selected comparison in the external tool and reports a failure to the user</summary>
        private void OpenInTool(ExternalCompareTool tool, IList<Comparison> comparisons, TabControl tabs)
        {
            var index = Math.Max(0, tabs.SelectedIndex);
            if (index >= comparisons.Count)
            {
                return;
            }

            try
            {
                tool.Open(comparisons[index]);
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "The compare tool could not be started: " + error.Message, "Compare", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>Appends one coloured line to the text box</summary>
        private static void Append(RichTextBox rtb, string text, Color color, Color backColor)
        {
            rtb.SelectionStart = rtb.TextLength;
            rtb.SelectionLength = 0;
            rtb.SelectionColor = color;
            rtb.SelectionBackColor = backColor;
            rtb.AppendText(text + Environment.NewLine);
        }

        /// <summary>Shows the line diff of both texts and returns a one-line summary</summary>
        private static string Fill(RichTextBox rtb, Comparison comparison, CompareOptions options)
        {
            var same = options.AreSame != null
                ? options.AreSame(comparison.OldText ?? string.Empty, comparison.NewText ?? string.Empty)
                : string.Equals(comparison.OldText, comparison.NewText, StringComparison.Ordinal);
            if (same)
            {
                rtb.Text = string.IsNullOrEmpty(options.SameText) ? "No differences." : options.SameText;
                return "No differences.";
            }

            string oldFormatted;
            string newFormatted;
            if (options.Format != null)
            {
                options.Format(comparison.OldText ?? string.Empty, comparison.NewText ?? string.Empty, out oldFormatted, out newFormatted);
            }
            else
            {
                oldFormatted = comparison.OldText ?? string.Empty;
                newFormatted = comparison.NewText ?? string.Empty;
            }

            var diff = LineDiff.Compute(oldFormatted, newFormatted);
            if (diff == null)
            {
                rtb.Text = "The texts are too large and too different to compare here.";
                return "Too large to compare.";
            }

            int added = 0, removed = 0;
            rtb.SuspendLayout();
            foreach (var line in LineDiff.WithContext(diff))
            {
                switch (line.Kind)
                {
                    case DiffKind.Added:
                        added++;
                        Append(rtb, $"{line.NewNumber,5} + {line.Text}", Theme.AddedInk, Theme.AddedBack);
                        break;

                    case DiffKind.Removed:
                        removed++;
                        Append(rtb, $"{line.OldNumber,5} - {line.Text}", Theme.RemovedInk, Theme.RemovedBack);
                        break;

                    case DiffKind.Skipped:
                        Append(rtb, $"        {line.Text}", Theme.Muted, Theme.Surface);
                        break;

                    default:
                        Append(rtb, $"{line.NewNumber,5}   {line.Text}", Theme.Ink, Theme.Surface);
                        break;
                }
            }
            rtb.ResumeLayout();
            rtb.SelectionStart = 0;
            rtb.ScrollToCaret();

            return $"{removed} line(s) removed, {added} line(s) added.";
        }
    }
}
