using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>
    /// Help window: searchable topics on the left, the selected one on the right.
    /// Topic bodies use "## " headings, "- " bullets, "1. " steps, "&gt; " tips, **bold** and [text](https://link).
    /// </summary>
    internal class HelpForm : Form
    {
        private static readonly Font ItalicFont = new Font(Theme.Font, FontStyle.Italic);
        private static readonly Font LinkFont = new Font(Theme.Font, FontStyle.Underline);
        private static readonly Regex InlinePattern = new Regex(@"\*\*(.+?)\*\*|\[([^\]]+)\]\(([^)\s]+)\)");
        private static readonly Regex NumberedPattern = new Regex(@"^\d+\. ");

        private readonly List<Topic> allTopics = new List<Topic>();
        private readonly List<LinkSpan> links = new List<LinkSpan>();
        private readonly ListBox lbTopics;
        private readonly RichTextBox rtb;
        private readonly TextBox txtSearch;
        private readonly SplitContainer split;

        /// <summary>Creates the help window.</summary>
        /// <param name="formTitle">Window title, for example "Solution Delta - Help".</param>
        /// <param name="topics">Topics in order: key is the topic title, value is the body text.</param>
        public HelpForm(string formTitle, IEnumerable<KeyValuePair<string, string>> topics)
        {
            if (topics != null)
            {
                foreach (var pair in topics)
                {
                    allTopics.Add(new Topic(pair.Key ?? string.Empty, pair.Value ?? string.Empty));
                }
            }

            Text = formTitle;
            Font = Theme.Font;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(980, 640);
            MinimumSize = new Size(640, 400);
            ShowInTaskbar = false;
            ShowIcon = false;

            txtSearch = new TextBox { Dock = DockStyle.Top, Font = Theme.Font };
            SetCueBanner(txtSearch, "Search the help");
            txtSearch.TextChanged += (s, e) => FilterTopics();

            lbTopics = new ListBox { Dock = DockStyle.Fill, Font = Theme.Font, IntegralHeight = false, BorderStyle = BorderStyle.None };
            lbTopics.SelectedIndexChanged += (s, e) => ShowTopic(lbTopics.SelectedItem as Topic);

            var left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Theme.Gap) };
            left.Controls.Add(lbTopics);
            left.Controls.Add(new Panel { Dock = DockStyle.Top, Height = Theme.Gap });
            left.Controls.Add(txtSearch);

            rtb = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Surface,
                ForeColor = Theme.Ink,
                DetectUrls = false,
                Font = Theme.Font
            };
            rtb.MouseMove += (s, e) => rtb.Cursor = LinkAt(e.Location) != null ? Cursors.Hand : Cursors.IBeam;
            rtb.MouseClick += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                var link = LinkAt(e.Location);
                if (link != null) OpenLink(link.Url);
            };

            var right = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Theme.Gap * 2, Theme.Gap, Theme.Gap, Theme.Gap),
                BackColor = Theme.Surface
            };
            right.Controls.Add(rtb);

            split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1, BackColor = Theme.Line };
            split.Panel1.Controls.Add(left);
            split.Panel2.Controls.Add(right);
            Controls.Add(split);

            Load += (s, e) => split.SplitterDistance = 240;

            // Formatting set before the text box has a window is lost: draw the topic again then
            rtb.HandleCreated += (s, e) => ShowTopic(lbTopics.SelectedItem as Topic);

            Theme.StyleDialog(this);
            right.BackColor = Theme.Surface;
            EventHandler onChanged = (s, e) =>
            {
                if (!IsDisposed)
                {
                    right.BackColor = Theme.Surface;
                    ShowTopic(lbTopics.SelectedItem as Topic);
                }
            };
            Theme.Changed += onChanged;
            Disposed += (s, e) => Theme.Changed -= onChanged;

            FilterTopics();
        }

        /// <summary>Clears the search and shows the topic with this title, or the first one</summary>
        /// <param name="title">Topic title to show.</param>
        public void SelectTopic(string title)
        {
            txtSearch.Text = string.Empty;
            var topic = allTopics.FirstOrDefault(t => t.Title == title) ?? allTopics.FirstOrDefault();
            if (topic == null) return;

            lbTopics.SelectedItem = topic;
            ShowTopic(topic);
        }

        /// <summary>Shows a grey placeholder in an empty search box (Windows only)</summary>
        private static void SetCueBanner(TextBox textBox, string text)
        {
            // Placeholder text: EM_SETCUEBANNER, ignored where unsupported
            textBox.HandleCreated += (s, e) =>
            {
                try
                {
                    SendMessage(textBox.Handle, 0x1501, (IntPtr)1, text);
                }
                catch (Exception)
                {
                    // No placeholder outside Windows
                }
            };
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        /// <summary>Lists the topics containing every word typed, those matching in the title first</summary>
        private void FilterTopics()
        {
            var words = txtSearch.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var selected = lbTopics.SelectedItem as Topic;

            lbTopics.BeginUpdate();
            lbTopics.Items.Clear();
            foreach (var topic in allTopics
                         .Where(t => words.All(w => InTitle(t, w) || InBody(t, w)))
                         .OrderByDescending(t => words.Count(w => InTitle(t, w))))
            {
                lbTopics.Items.Add(topic);
            }
            lbTopics.EndUpdate();

            if (lbTopics.Items.Count == 0)
            {
                ShowTopic(null);
                return;
            }

            lbTopics.SelectedItem = selected != null && lbTopics.Items.Contains(selected) ? selected : lbTopics.Items[0];
        }

        private static bool InTitle(Topic topic, string word)
        {
            return topic.Title.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool InBody(Topic topic, string word)
        {
            return topic.Body.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Renders a topic: title, headings, bullets, numbered steps, tips, bold words and links</summary>
        private void ShowTopic(Topic topic)
        {
            rtb.Clear();
            links.Clear();

            if (topic == null)
            {
                Append("No topic matches your search.", Theme.Font, Theme.Muted);
                return;
            }

            Append(topic.Title, Theme.Title, Theme.HeadingColor);
            Append(Environment.NewLine, Theme.Font, Theme.Ink);

            foreach (var raw in topic.Body.Trim().Replace("\r\n", "\n").Split('\n'))
            {
                var line = raw.TrimEnd();
                if (line.StartsWith("## ", StringComparison.Ordinal))
                {
                    Append(Environment.NewLine + line.Substring(3) + Environment.NewLine, Theme.Heading, Theme.HeadingColor);
                }
                else if (line.StartsWith("> ", StringComparison.Ordinal))
                {
                    AppendInline("    " + line.Substring(2), ItalicFont, Theme.Muted);
                }
                else if (line.StartsWith("- ", StringComparison.Ordinal))
                {
                    AppendInline("   •  " + line.Substring(2), Theme.Font, Theme.Ink);
                }
                else if (NumberedPattern.IsMatch(line))
                {
                    AppendInline("   " + line, Theme.Font, Theme.Ink);
                }
                else if (line.Length == 0)
                {
                    Append(Environment.NewLine, Theme.Font, Theme.Ink);
                }
                else
                {
                    AppendInline(line, Theme.Font, Theme.Ink);
                }
            }

            rtb.SelectionStart = 0;
            rtb.ScrollToCaret();
        }

        /// <summary>Appends a line where **text** is bold and [text](url) is a link</summary>
        private void AppendInline(string line, Font font, Color color)
        {
            var last = 0;
            foreach (Match match in InlinePattern.Matches(line))
            {
                if (match.Index > last)
                {
                    Append(line.Substring(last, match.Index - last), font, color);
                }

                if (match.Groups[1].Success)
                {
                    Append(match.Groups[1].Value, Theme.Bold, color);
                }
                else
                {
                    AppendLink(match.Groups[2].Value, match.Groups[3].Value);
                }

                last = match.Index + match.Length;
            }

            if (last < line.Length)
            {
                Append(line.Substring(last), font, color);
            }

            Append(Environment.NewLine, font, color);
        }

        /// <summary>Appends link text and remembers where it is so that a click can open the address</summary>
        private void AppendLink(string text, string url)
        {
            var start = rtb.TextLength;
            Append(text, LinkFont, Theme.HeadingColor);
            links.Add(new LinkSpan(start, text.Length, url));
        }

        /// <summary>Returns the link under a point of the text box, or null</summary>
        private LinkSpan LinkAt(Point point)
        {
            if (links.Count == 0) return null;

            var index = rtb.GetCharIndexFromPosition(point);
            return links.FirstOrDefault(l => index >= l.Start && index < l.Start + l.Length);
        }

        /// <summary>Opens a web link in the default browser. Other schemes are ignored.</summary>
        private void OpenLink(string url)
        {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return;
            }

            try
            {
                Process.Start(uri.AbsoluteUri);
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "The link could not be opened: " + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Adds text at the end with the given font and colour</summary>
        private void Append(string value, Font font, Color color)
        {
            rtb.SelectionStart = rtb.TextLength;
            rtb.SelectionLength = 0;
            rtb.SelectionFont = font;
            rtb.SelectionColor = color;
            rtb.AppendText(value);
        }

        /// <summary>One help topic: a title and its body text</summary>
        private sealed class Topic
        {
            public Topic(string title, string body)
            {
                Title = title;
                Body = body;
            }

            public string Title { get; }

            public string Body { get; }

            public override string ToString()
            {
                return Title;
            }
        }

        /// <summary>Where a link sits in the text box and what it opens</summary>
        private sealed class LinkSpan
        {
            public LinkSpan(int start, int length, string url)
            {
                Start = start;
                Length = length;
                Url = url;
            }

            public int Start { get; }

            public int Length { get; }

            public string Url { get; }
        }
    }
}
