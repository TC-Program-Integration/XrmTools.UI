using System;
using System.Windows.Forms;
using XrmTools.UI;

namespace UiKitChecks
{
    /// <summary>Console checks for Theme colours, glyphs, fonts and Apply.</summary>
    internal static class ThemeChecks
    {
        /// <summary>Runs every Theme check. Throws on the first failure.</summary>
        public static void Run()
        {
            CheckColours();
            CheckSeverity();
            CheckFonts();
            CheckApply();
            CheckDarkOverride();
            CheckAllThemesAndReactivity();
        }

        private static void CheckDarkOverride()
        {
            bool systemDark = System.Drawing.SystemColors.Window.GetBrightness() < 0.5f;
            try
            {
                Theme.DarkOverride = true;
                Assert(Theme.IsDark, "DarkOverride true should make IsDark true");

                Theme.DarkOverride = false;
                Assert(!Theme.IsDark, "DarkOverride false should make IsDark false");

                Theme.DarkOverride = null;
                Assert(Theme.IsDark == systemDark, "DarkOverride null should follow the system");
            }
            finally
            {
                Theme.DarkOverride = null;
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        private static void CheckColours()
        {
            var colours = new[]
            {
                Theme.HeadingColor, Theme.Muted, Theme.RowReady, Theme.RowDone,
                Theme.RowConflict, Theme.RowMuted
            };
            foreach (var c in colours)
            {
                Assert(!c.IsEmpty, "theme colour is empty");
            }

            Assert(!Theme.IsDark, "IsDark should be false on default system colours");
        }

        private static void CheckSeverity()
        {
            var all = new[] { Severity.Info, Severity.Good, Severity.Warn, Severity.Danger };
            foreach (var s in all)
            {
                Assert(!Theme.Fore(s).IsEmpty, "Fore is empty for " + s);
                Assert(!Theme.Back(s).IsEmpty, "Back is empty for " + s);
                Assert(!string.IsNullOrEmpty(Theme.Glyph(s)), "Glyph is empty for " + s);
            }

            Assert(Theme.Glyph(Severity.Info) == "ℹ", "Info glyph mapping");
            Assert(Theme.Glyph(Severity.Good) == "✔", "Good glyph mapping");
            Assert(Theme.Glyph(Severity.Warn) == "⚠", "Warn glyph mapping");
            Assert(Theme.Glyph(Severity.Danger) == "⛔", "Danger glyph mapping");

            Assert(Theme.Back(Severity.Good).ToArgb() != Theme.Back(Severity.Danger).ToArgb(), "Good and Danger backs must differ");
            Assert(Theme.Back(Severity.Warn).ToArgb() != Theme.Back(Severity.Info).ToArgb(), "Warn and Info backs must differ");
        }

        private static void CheckFonts()
        {
            Assert(Theme.Font.Name == "Segoe UI" && Theme.Font.Size == 9f, "Font should be Segoe UI 9pt");
            Assert(Theme.Bold.Bold, "Bold font should be bold");
            Assert(Theme.Heading.Size == 12f && Theme.Heading.Bold, "Heading should be Segoe UI 12pt bold");
            Assert(Theme.Title.Size == 16f, "Title should be 16pt");
            Assert(Theme.Mono.Name == "Consolas", "Mono should be Consolas");
            Assert(Theme.Gap == 6, "Gap should be 6");
        }

        private static void CheckApply()
        {
            var panel = new Panel();
            var inherits = new Label();
            var own = new Label { Font = new System.Drawing.Font("Consolas", 20f) };
            panel.Controls.Add(inherits);
            panel.Controls.Add(own);
            panel.Font = new System.Drawing.Font("Arial", 8f);

            Theme.Apply(panel);

            Assert(panel.Font.Name == "Segoe UI", "Apply should set root font");
            Assert(inherits.Font.Name == "Segoe UI", "Apply should set inheriting child font");
            Assert(own.Font.Name == "Consolas" && own.Font.Size == 20f, "Apply should leave child with own font");
        }

        private static void CheckAllThemesAndReactivity()
        {
            Theme.KeepInMemory = true;
            var oldKind = Theme.Current;
            var oldOverride = Theme.DarkOverride;
            try
            {
                Assert(Theme.ExplicitThemes.Length == 5, "Five explicit themes expected (Light, Dark, Midnight, Forest, Sand)");
                var pages = new System.Collections.Generic.HashSet<int>();
                foreach (var kind in Theme.ExplicitThemes)
                {
                    Theme.SetTheme(kind, false);
                    Assert(Theme.ResolvedKind == kind, "ResolvedKind should match " + kind);
                    pages.Add(Theme.Page.ToArgb());
                    Assert(!Theme.Accent.IsEmpty && !Theme.Surface.IsEmpty && !Theme.Ink.IsEmpty, "Palette colours missing for " + kind);
                }

                Assert(pages.Count == 5, "Each of the 5 themes must have a distinct Page background");
                Assert(Theme.ForKind(ThemeKind.Midnight).IsDark, "Midnight should be a dark theme");
                Assert(Theme.ForKind(ThemeKind.Forest).IsDark, "Forest should be a dark theme");
                Assert(!Theme.ForKind(ThemeKind.Sand).IsDark, "Sand should be a light theme");

                var events = 0;
                EventHandler onChanged = (s, e) => events++;
                Theme.Changed += onChanged;
                try
                {
                    Theme.SetTheme(ThemeKind.Light, false);
                    var next = Theme.CycleTheme(false);
                    Assert(next == ThemeKind.Dark, "Cycle after Light should be Dark");
                    Assert(events >= 1, "Changed event should fire when theme changes");

                    using (var dlg = new Form())
                    {
                        var lbl = new Label { Text = "Hi" };
                        var btn = new Button { Text = "OK", Width = 100, Height = 36 };
                        dlg.Controls.Add(lbl);
                        dlg.Controls.Add(btn);
                        dlg.AcceptButton = btn;
                        Theme.StyleDialog(dlg);
                        Theme.SetTheme(ThemeKind.Midnight, false);
                        Assert(dlg.BackColor == Theme.ForKind(ThemeKind.Midnight).Page, "Dialog BackColor should react to Midnight theme");
                        Assert(lbl.ForeColor == Theme.ForKind(ThemeKind.Midnight).Ink, "Child ForeColor should react to Midnight theme");
                        Assert(btn.BackColor == Theme.ForKind(ThemeKind.Midnight).Accent, "Primary button BackColor should react to Midnight theme");
                        using (var bmp = new System.Drawing.Bitmap(100, 36))
                        {
                            btn.DrawToBitmap(bmp, new System.Drawing.Rectangle(0, 0, 100, 36));
                            var corner = bmp.GetPixel(0, 0);
                            Assert(corner.ToArgb() == dlg.BackColor.ToArgb(), "Rounded button outer corner must match dialog background, got " + corner);
                        }
                    }
                }
                finally
                {
                    Theme.Changed -= onChanged;
                }
            }
            finally
            {
                Theme.SetTheme(oldKind, false);
                Theme.DarkOverride = oldOverride;
                Theme.KeepInMemory = false;
            }
        }
    }
}
