using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>
    /// Start page shown while a tool has nothing loaded: title, numbered steps, recent items and a colour legend.
    /// </summary>
    internal class StartPage : Panel
    {
        private const int SwatchSize = 14;

        private readonly FlowLayoutPanel content;
        private readonly Label title;
        private readonly Label intro;
        private readonly FlowLayoutPanel steps;
        private readonly FlowLayoutPanel recent;
        private readonly FlowLayoutPanel legend;
        private readonly List<Wrapped> wrapped = new List<Wrapped>();
        private int stepCount;
        private bool userScrolled;
        private bool scrollResetQueued;
        private bool resettingScroll;

        /// <summary>Creates an empty start page that fills its parent.</summary>
        public StartPage()
        {
            Dock = DockStyle.Fill;
            AutoScroll = true;
            BackColor = Theme.Surface;
            ForeColor = Theme.Ink;
            Font = Theme.Font;
            Padding = new Padding(Theme.Gap * 4);
            Resize += (s, e) => Reflow();

            content = Column();
            content.Dock = DockStyle.Top;

            title = new Label { AutoSize = true, Font = Theme.Title, Margin = new Padding(0, 0, 0, Theme.Gap * 2), Visible = false };
            intro = new Label { AutoSize = true, Margin = new Padding(0, 0, 0, Theme.Gap * 3), Visible = false };
            steps = Column();
            recent = Column();
            recent.Name = "recentSection";
            recent.Visible = false;
            legend = Column();
            legend.Name = "legendSection";
            legend.Visible = false;

            content.Controls.Add(title);
            content.Controls.Add(intro);
            content.Controls.Add(steps);
            content.Controls.Add(recent);
            content.Controls.Add(legend);
            Controls.Add(content);

            Track(title, content);
            Track(intro, content);
        }

        /// <summary>Big heading at the top of the page. Empty hides it.</summary>
        public string Title
        {
            get { return title.Text; }
            set
            {
                title.Text = value ?? string.Empty;
                title.Visible = title.Text.Length > 0;
                ContentChanged();
            }
        }

        /// <summary>Wrapping text under the title. Empty hides it.</summary>
        public string Intro
        {
            get { return intro.Text; }
            set
            {
                intro.Text = value ?? string.Empty;
                intro.Visible = intro.Text.Length > 0;
                ContentChanged();
            }
        }

        /// <summary>Appends a numbered step, starting at 1. The link is shown only when linkText and onClick are both set.</summary>
        /// <param name="text">Step text. Wraps to the page width.</param>
        /// <param name="linkText">Optional link text after the step.</param>
        /// <param name="onClick">Action run when the link is clicked.</param>
        public void AddStep(string text, string linkText = null, Action onClick = null)
        {
            stepCount++;

            var number = new Label
            {
                Name = "stepNumber",
                AutoSize = true,
                Text = stepCount.ToString(CultureInfo.InvariantCulture),
                Font = Theme.Heading,
                ForeColor = Theme.HeadingColor,
                Margin = new Padding(0, 0, Theme.Gap * 2, 0)
            };

            Func<int> leadWidth = () => number.PreferredSize.Width + number.Margin.Horizontal;

            var body = Column();
            var label = new Label { Text = text ?? string.Empty, AutoSize = true, Margin = Padding.Empty };
            body.Controls.Add(label);
            Track(label, steps, leadWidth);

            if (!string.IsNullOrEmpty(linkText) && onClick != null)
            {
                var link = new LinkLabel { Text = linkText, AutoSize = true, Margin = new Padding(0, 2, 0, 0) };
                link.LinkClicked += (s, e) => onClick();
                body.Controls.Add(link);
                Track(link, steps, leadWidth);
            }

            var row = Row(new Padding(0, 0, 0, Theme.Gap * 2));
            row.Controls.Add(number);
            row.Controls.Add(body);
            steps.Controls.Add(row);
            Reflow();
            ContentChanged();
        }

        /// <summary>Removes all steps and restarts numbering at 1.</summary>
        public void ClearSteps()
        {
            Clear(steps);
            stepCount = 0;
            Reflow();
            ContentChanged();
        }

        /// <summary>Replaces the recent list with links. An empty or null list hides the section.</summary>
        /// <param name="heading">Section heading.</param>
        /// <param name="items">Link text and click action per item.</param>
        public void SetRecent(string heading, IEnumerable<(string Text, Action OnClick)> items)
        {
            Clear(recent);
            var list = items == null ? new List<(string Text, Action OnClick)>() : items.ToList();
            recent.Visible = list.Count > 0;
            if (list.Count == 0)
            {
                return;
            }

            recent.Controls.Add(SectionHeading(heading, recent));
            foreach (var item in list)
            {
                var action = item.OnClick;
                var link = new LinkLabel { Text = item.Text ?? string.Empty, AutoSize = true, Margin = new Padding(Theme.Gap * 2, 2, 0, 2) };
                link.LinkClicked += (s, e) =>
                {
                    if (action != null)
                    {
                        action();
                    }
                };

                Track(link, recent);
                recent.Controls.Add(link);
            }

            Reflow();
            ContentChanged();
        }

        /// <summary>Replaces the colour legend. Each entry shows a colour swatch and its meaning. An empty or null list hides the section.</summary>
        /// <param name="heading">Section heading.</param>
        /// <param name="items">Colour and meaning per entry.</param>
        public void SetLegend(string heading, IEnumerable<(Color Color, string Meaning)> items)
        {
            Clear(legend);
            var list = items == null ? new List<(Color Color, string Meaning)>() : items.ToList();
            legend.Visible = list.Count > 0;
            if (list.Count == 0)
            {
                return;
            }

            legend.Controls.Add(SectionHeading(heading, legend));
            foreach (var item in list)
            {
                var swatch = new Panel
                {
                    Size = new Size(SwatchSize, SwatchSize),
                    BackColor = item.Color,
                    Margin = new Padding(0, 3, Theme.Gap, 0)
                };

                var meaning = new Label { Text = item.Meaning ?? string.Empty, AutoSize = true, Margin = Padding.Empty };
                var row = Row(new Padding(0, 0, 0, Theme.Gap));
                row.Controls.Add(swatch);
                row.Controls.Add(meaning);
                legend.Controls.Add(row);
                Track(meaning, legend, () => swatch.Width + swatch.Margin.Horizontal);
            }

            Reflow();
            ContentChanged();
        }

        /// <summary>Wraps labels to the page width. Runs on resize and on layout, so scrollbar changes are covered.</summary>
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            Reflow();
            ScrollToTopIfUnscrolled();
        }

        /// <summary>Marks that the user has scrolled, so the page is not scrolled back to the top.</summary>
        /// <param name="se">Scroll event data.</param>
        protected override void OnScroll(ScrollEventArgs se)
        {
            base.OnScroll(se);
            if (!resettingScroll)
            {
                userScrolled = true;
            }
        }

        /// <summary>Marks that the user has scrolled with the mouse wheel.</summary>
        /// <param name="e">Mouse event data.</param>
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            userScrolled = true;
            base.OnMouseWheel(e);
        }

        /// <summary>Scrolls to the top once the window exists, for a page that opens inside a hidden or new dock window.</summary>
        /// <param name="e">Event data.</param>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ScrollToTopIfUnscrolled();
        }

        /// <summary>Scrolls to the top when the page is shown again, for example after its dock window was hidden.</summary>
        /// <param name="e">Event data.</param>
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible)
            {
                ScrollToTopIfUnscrolled();
            }
        }

        /// <summary>Content changed: the user's scroll position no longer counts, so the page may return to the top.</summary>
        private void ContentChanged()
        {
            userScrolled = false;
            Reflow();
            ScrollToTopIfUnscrolled();
        }

        /// <summary>Queues a scroll to the top, deferred until the layout is done. Skipped when the user has scrolled.</summary>
        private void ScrollToTopIfUnscrolled()
        {
            if (userScrolled || scrollResetQueued || !IsHandleCreated || AutoScrollPosition.Y == 0)
            {
                return;
            }

            scrollResetQueued = true;
            BeginInvoke(new Action(ResetScroll));
        }

        private void ResetScroll()
        {
            scrollResetQueued = false;
            if (userScrolled || IsDisposed || AutoScrollPosition.Y == 0)
            {
                return;
            }

            resettingScroll = true;
            try
            {
                AutoScrollPosition = new Point(0, 0);
            }
            finally
            {
                resettingScroll = false;
            }
        }

        private void Reflow()
        {
            int width = ClientSize.Width - Padding.Horizontal;
            foreach (var item in wrapped)
            {
                int lead = item.Lead == null ? 0 : item.Lead();
                int max = Math.Max(40, width - lead - item.Control.Margin.Horizontal);
                if (item.Control.MaximumSize.Width != max)
                {
                    item.Control.MaximumSize = new Size(max, 0);
                }
            }
        }

        private void Track(Control control, Control owner, Func<int> lead = null)
        {
            wrapped.Add(new Wrapped { Control = control, Owner = owner, Lead = lead });
        }

        private void Clear(FlowLayoutPanel panel)
        {
            wrapped.RemoveAll(w => w.Owner == panel);
            var old = panel.Controls.Cast<Control>().ToList();
            panel.Controls.Clear();
            foreach (var control in old)
            {
                control.Dispose();
            }
        }

        private Label SectionHeading(string text, Control owner)
        {
            var label = new Label
            {
                Text = text ?? string.Empty,
                AutoSize = true,
                Font = Theme.Heading,
                ForeColor = Theme.HeadingColor,
                Margin = new Padding(0, Theme.Gap * 2, 0, Theme.Gap)
            };

            Track(label, owner);
            return label;
        }

        private static FlowLayoutPanel Column()
        {
            return new FlowLayoutPanel
            {
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = Padding.Empty,
                BackColor = Theme.Surface,
                ForeColor = Theme.Ink
            };
        }

        private static FlowLayoutPanel Row(Padding margin)
        {
            return new FlowLayoutPanel
            {
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = margin,
                BackColor = Theme.Surface,
                ForeColor = Theme.Ink
            };
        }

        private sealed class Wrapped
        {
            public Control Control;
            public Control Owner;
            public Func<int> Lead;
        }
    }
}
