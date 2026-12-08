using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>Severity of a notice or banner.</summary>
    internal enum Severity { Info, Good, Warn, Danger }

    /// <summary>Available visual themes shared across XrmTools plugins.</summary>
    internal enum ThemeKind
    {
        System,
        Light,
        Dark,
        Midnight,
        Forest,
        Sand
    }

    /// <summary>Cohesive colour palette for one theme.</summary>
    internal sealed class ThemePalette
    {
        public ThemeKind Kind { get; set; }
        public string Name { get; set; }
        public bool IsDark { get; set; }
        public Color Page { get; set; }
        public Color Surface { get; set; }
        public Color Line { get; set; }
        public Color Ink { get; set; }
        public Color Muted { get; set; }
        public Color Accent { get; set; }
        public Color AccentHover { get; set; }
        public Color AccentPressed { get; set; }
        public Color OnAccent { get; set; }
        public Color AccentWash { get; set; }
        public Color Disabled { get; set; }
        public Color DisabledInk { get; set; }
        public Color Danger { get; set; }
        public Color AddedInk { get; set; }
        public Color AddedBack { get; set; }
        public Color RemovedInk { get; set; }
        public Color RemovedBack { get; set; }
        public Color RowReady { get; set; }
        public Color RowDone { get; set; }
        public Color RowConflict { get; set; }
        public Color InfoFore { get; set; }
        public Color InfoBack { get; set; }
        public Color GoodFore { get; set; }
        public Color GoodBack { get; set; }
        public Color WarnFore { get; set; }
        public Color WarnBack { get; set; }
        public Color DangerFore { get; set; }
        public Color DangerBack { get; set; }
    }

    /// <summary>Shared fonts, colours, themes and styling helpers for XrmTools plugins.</summary>
    internal static class Theme
    {
        private static readonly ThemePalette LightPalette = new ThemePalette
        {
            Kind = ThemeKind.Light,
            Name = "Light",
            IsDark = false,
            Page = Color.FromArgb(246, 247, 249),
            Surface = Color.White,
            Line = Color.FromArgb(216, 220, 227),
            Ink = Color.FromArgb(28, 32, 38),
            Muted = Color.FromArgb(86, 94, 106),
            Accent = Color.FromArgb(0, 84, 166),
            AccentHover = Color.FromArgb(0, 104, 204),
            AccentPressed = Color.FromArgb(0, 66, 134),
            OnAccent = Color.White,
            AccentWash = Color.FromArgb(232, 241, 252),
            Disabled = Color.FromArgb(226, 229, 234),
            DisabledInk = Color.FromArgb(120, 127, 138),
            Danger = Color.Firebrick,
            AddedInk = Color.FromArgb(0, 110, 52),
            AddedBack = Color.FromArgb(224, 245, 229),
            RemovedInk = Color.FromArgb(168, 28, 28),
            RemovedBack = Color.FromArgb(252, 224, 224),
            RowReady = Color.FromArgb(0, 90, 190),
            RowDone = Color.FromArgb(0, 120, 60),
            RowConflict = Color.Firebrick,
            InfoFore = Color.FromArgb(0, 50, 110),
            InfoBack = Color.FromArgb(222, 236, 252),
            GoodFore = Color.FromArgb(0, 80, 40),
            GoodBack = Color.FromArgb(220, 242, 226),
            WarnFore = Color.FromArgb(120, 80, 0),
            WarnBack = Color.FromArgb(255, 238, 196),
            DangerFore = Color.FromArgb(120, 20, 20),
            DangerBack = Color.FromArgb(252, 218, 218)
        };

        private static readonly ThemePalette DarkPalette = new ThemePalette
        {
            Kind = ThemeKind.Dark,
            Name = "Dark",
            IsDark = true,
            Page = Color.FromArgb(30, 31, 34),
            Surface = Color.FromArgb(42, 44, 48),
            Line = Color.FromArgb(72, 75, 82),
            Ink = Color.FromArgb(236, 238, 242),
            Muted = Color.FromArgb(171, 177, 187),
            Accent = Color.FromArgb(122, 178, 255),
            AccentHover = Color.FromArgb(150, 196, 255),
            AccentPressed = Color.FromArgb(98, 158, 238),
            OnAccent = Color.FromArgb(12, 22, 38),
            AccentWash = Color.FromArgb(36, 52, 76),
            Disabled = Color.FromArgb(58, 60, 66),
            DisabledInk = Color.FromArgb(140, 146, 156),
            Danger = Color.FromArgb(245, 148, 148),
            AddedInk = Color.FromArgb(146, 222, 162),
            AddedBack = Color.FromArgb(28, 56, 36),
            RemovedInk = Color.FromArgb(245, 148, 148),
            RemovedBack = Color.FromArgb(62, 30, 32),
            RowReady = Color.FromArgb(110, 170, 255),
            RowDone = Color.FromArgb(110, 200, 140),
            RowConflict = Color.FromArgb(255, 120, 120),
            InfoFore = Color.FromArgb(200, 220, 255),
            InfoBack = Color.FromArgb(34, 52, 78),
            GoodFore = Color.FromArgb(190, 240, 205),
            GoodBack = Color.FromArgb(30, 62, 44),
            WarnFore = Color.FromArgb(255, 230, 170),
            WarnBack = Color.FromArgb(80, 66, 24),
            DangerFore = Color.FromArgb(255, 200, 200),
            DangerBack = Color.FromArgb(84, 40, 40)
        };

        private static readonly ThemePalette MidnightPalette = new ThemePalette
        {
            Kind = ThemeKind.Midnight,
            Name = "Midnight",
            IsDark = true,
            Page = Color.FromArgb(15, 23, 42),
            Surface = Color.FromArgb(30, 41, 59),
            Line = Color.FromArgb(51, 65, 85),
            Ink = Color.FromArgb(226, 232, 240),
            Muted = Color.FromArgb(148, 163, 184),
            Accent = Color.FromArgb(56, 189, 248),
            AccentHover = Color.FromArgb(125, 211, 252),
            AccentPressed = Color.FromArgb(14, 165, 233),
            OnAccent = Color.FromArgb(8, 30, 48),
            AccentWash = Color.FromArgb(23, 46, 74),
            Disabled = Color.FromArgb(38, 52, 73),
            DisabledInk = Color.FromArgb(124, 143, 166),
            Danger = Color.FromArgb(253, 164, 175),
            AddedInk = Color.FromArgb(110, 231, 183),
            AddedBack = Color.FromArgb(17, 56, 48),
            RemovedInk = Color.FromArgb(253, 164, 175),
            RemovedBack = Color.FromArgb(71, 29, 42),
            RowReady = Color.FromArgb(103, 212, 255),
            RowDone = Color.FromArgb(110, 231, 183),
            RowConflict = Color.FromArgb(253, 164, 175),
            InfoFore = Color.FromArgb(186, 230, 253),
            InfoBack = Color.FromArgb(23, 50, 79),
            GoodFore = Color.FromArgb(167, 243, 208),
            GoodBack = Color.FromArgb(18, 58, 48),
            WarnFore = Color.FromArgb(254, 240, 138),
            WarnBack = Color.FromArgb(63, 52, 22),
            DangerFore = Color.FromArgb(254, 205, 211),
            DangerBack = Color.FromArgb(74, 30, 40)
        };

        private static readonly ThemePalette ForestPalette = new ThemePalette
        {
            Kind = ThemeKind.Forest,
            Name = "Forest",
            IsDark = true,
            Page = Color.FromArgb(16, 25, 21),
            Surface = Color.FromArgb(24, 38, 32),
            Line = Color.FromArgb(46, 68, 57),
            Ink = Color.FromArgb(230, 240, 235),
            Muted = Color.FromArgb(156, 179, 166),
            Accent = Color.FromArgb(52, 211, 153),
            AccentHover = Color.FromArgb(110, 231, 183),
            AccentPressed = Color.FromArgb(16, 185, 129),
            OnAccent = Color.FromArgb(6, 40, 28),
            AccentWash = Color.FromArgb(24, 54, 41),
            Disabled = Color.FromArgb(35, 53, 44),
            DisabledInk = Color.FromArgb(123, 150, 136),
            Danger = Color.FromArgb(252, 165, 165),
            AddedInk = Color.FromArgb(134, 239, 172),
            AddedBack = Color.FromArgb(20, 59, 41),
            RemovedInk = Color.FromArgb(252, 165, 165),
            RemovedBack = Color.FromArgb(69, 34, 34),
            RowReady = Color.FromArgb(94, 234, 212),
            RowDone = Color.FromArgb(134, 239, 172),
            RowConflict = Color.FromArgb(252, 165, 165),
            InfoFore = Color.FromArgb(167, 243, 208),
            InfoBack = Color.FromArgb(23, 53, 45),
            GoodFore = Color.FromArgb(187, 247, 208),
            GoodBack = Color.FromArgb(22, 61, 43),
            WarnFore = Color.FromArgb(253, 230, 138),
            WarnBack = Color.FromArgb(64, 54, 22),
            DangerFore = Color.FromArgb(254, 202, 202),
            DangerBack = Color.FromArgb(74, 33, 34)
        };

        private static readonly ThemePalette SandPalette = new ThemePalette
        {
            Kind = ThemeKind.Sand,
            Name = "Sand",
            IsDark = false,
            Page = Color.FromArgb(244, 239, 230),
            Surface = Color.FromArgb(252, 249, 242),
            Line = Color.FromArgb(214, 204, 188),
            Ink = Color.FromArgb(43, 37, 29),
            Muted = Color.FromArgb(105, 93, 79),
            Accent = Color.FromArgb(15, 118, 110),
            AccentHover = Color.FromArgb(17, 94, 89),
            AccentPressed = Color.FromArgb(13, 74, 69),
            OnAccent = Color.White,
            AccentWash = Color.FromArgb(223, 242, 239),
            Disabled = Color.FromArgb(230, 223, 209),
            DisabledInk = Color.FromArgb(130, 118, 104),
            Danger = Color.FromArgb(158, 33, 33),
            AddedInk = Color.FromArgb(18, 92, 56),
            AddedBack = Color.FromArgb(217, 239, 224),
            RemovedInk = Color.FromArgb(158, 33, 33),
            RemovedBack = Color.FromArgb(248, 215, 212),
            RowReady = Color.FromArgb(15, 118, 110),
            RowDone = Color.FromArgb(21, 112, 60),
            RowConflict = Color.FromArgb(158, 33, 33),
            InfoFore = Color.FromArgb(15, 82, 77),
            InfoBack = Color.FromArgb(217, 238, 236),
            GoodFore = Color.FromArgb(12, 82, 48),
            GoodBack = Color.FromArgb(215, 238, 223),
            WarnFore = Color.FromArgb(120, 74, 6),
            WarnBack = Color.FromArgb(250, 236, 208),
            DangerFore = Color.FromArgb(142, 27, 27),
            DangerBack = Color.FromArgb(248, 212, 212)
        };

        /// <summary>The five explicit named themes (plus System).</summary>
        public static readonly ThemeKind[] ExplicitThemes = new[]
        {
            ThemeKind.Light,
            ThemeKind.Dark,
            ThemeKind.Midnight,
            ThemeKind.Forest,
            ThemeKind.Sand
        };

        private static ThemeKind current = ThemeKind.System;
        private static bool? darkOverride;
        private static bool savedLoaded;

        /// <summary>Raised whenever the active theme or dark override changes.</summary>
        public static event EventHandler Changed;

        /// <summary>When true, SetTheme does not write to disk (for tests).</summary>
        public static bool KeepInMemory { get; set; }

        /// <summary>Standard UI font (Segoe UI 9pt).</summary>
        public static readonly Font Font = new Font("Segoe UI", 9f);

        /// <summary>Bold UI font (Segoe UI 9pt bold).</summary>
        public static readonly Font Bold = new Font("Segoe UI", 9f, FontStyle.Bold);

        /// <summary>Section heading font (Segoe UI 12pt bold).</summary>
        public static readonly Font Heading = new Font("Segoe UI", 12f, FontStyle.Bold);

        /// <summary>Start page title font (Segoe UI 16pt).</summary>
        public static readonly Font Title = new Font("Segoe UI", 16f);

        /// <summary>Monospace font for ids, paths and SQL (Consolas 9pt).</summary>
        public static readonly Font Mono = new Font("Consolas", 9f);

        /// <summary>Standard padding in pixels.</summary>
        public const int Gap = 6;

        /// <summary>Currently configured theme selection (including System).</summary>
        public static ThemeKind Current
        {
            get { return current; }
            set { SetTheme(value, false); }
        }

        /// <summary>Forces dark (true) or light (false) colours, for example to follow XrmToolBox. Null follows Current / system.</summary>
        public static bool? DarkOverride
        {
            get { return darkOverride; }
            set
            {
                if (darkOverride == value)
                {
                    return;
                }

                darkOverride = value;
                NotifyChanged();
            }
        }

        /// <summary>Resolves the effective concrete theme palette.</summary>
        public static ThemePalette Palette
        {
            get { return ForKind(ResolvedKind); }
        }

        /// <summary>Resolved non-System theme kind currently active.</summary>
        public static ThemeKind ResolvedKind
        {
            get
            {
                if (darkOverride.HasValue)
                {
                    if (darkOverride.Value)
                    {
                        return current == ThemeKind.Midnight || current == ThemeKind.Forest ? current : ThemeKind.Dark;
                    }

                    return current == ThemeKind.Sand ? ThemeKind.Sand : ThemeKind.Light;
                }

                if (current == ThemeKind.System)
                {
                    return SystemColors.Window.GetBrightness() < 0.5f ? ThemeKind.Dark : ThemeKind.Light;
                }

                return current;
            }
        }

        /// <summary>True when the active palette is a dark theme.</summary>
        public static bool IsDark
        {
            get
            {
                if (darkOverride.HasValue)
                {
                    return darkOverride.Value;
                }

                return Palette.IsDark;
            }
        }

        /// <summary>Selects a theme, optionally persists it, and notifies open screens.</summary>
        public static void SetTheme(ThemeKind kind, bool save = true)
        {
            var changed = current != kind || darkOverride != null;
            current = kind;
            if (kind != ThemeKind.System)
            {
                darkOverride = null;
            }

            if (save && !KeepInMemory)
            {
                SavePreference(kind);
            }

            if (changed)
            {
                NotifyChanged();
            }
        }

        /// <summary>Loads any saved theme preference once when not already overridden.</summary>
        public static void LoadSaved()
        {
            if (savedLoaded || KeepInMemory || IsAutomatedHost())
            {
                return;
            }

            savedLoaded = true;
            try
            {
                var path = PreferencePath();
                if (!File.Exists(path))
                {
                    return;
                }

                var raw = File.ReadAllText(path).Trim();
                ThemeKind parsed;
                if (Enum.TryParse(raw, true, out parsed) && Enum.IsDefined(typeof(ThemeKind), parsed))
                {
                    current = parsed;
                    if (parsed != ThemeKind.System)
                    {
                        darkOverride = null;
                    }
                }
            }
            catch (Exception)
            {
                // Keep current theme when preference cannot be read
            }
        }

        private static bool IsAutomatedHost()
        {
            var host = AppDomain.CurrentDomain.FriendlyName ?? string.Empty;
            return host.IndexOf("Check", StringComparison.OrdinalIgnoreCase) >= 0
                || host.IndexOf("Test", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Advances to the next explicit theme (Light -> Dark -> Midnight -> Forest -> Sand -> Light).</summary>
        public static ThemeKind CycleTheme(bool save = true)
        {
            var resolved = ResolvedKind;
            var idx = Array.IndexOf(ExplicitThemes, resolved);
            var next = ExplicitThemes[(idx + 1) % ExplicitThemes.Length];
            SetTheme(next, save);
            return next;
        }

        /// <summary>Returns the human-readable display name of a theme.</summary>
        public static string DisplayName(ThemeKind kind)
        {
            switch (kind)
            {
                case ThemeKind.System: return "Follow Windows";
                case ThemeKind.Light: return "Light";
                case ThemeKind.Dark: return "Dark";
                case ThemeKind.Midnight: return "Midnight";
                case ThemeKind.Forest: return "Forest";
                case ThemeKind.Sand: return "Sand";
                default: return kind.ToString();
            }
        }

        /// <summary>Returns the palette for a specific concrete theme kind.</summary>
        public static ThemePalette ForKind(ThemeKind kind)
        {
            switch (kind)
            {
                case ThemeKind.Dark: return DarkPalette;
                case ThemeKind.Midnight: return MidnightPalette;
                case ThemeKind.Forest: return ForestPalette;
                case ThemeKind.Sand: return SandPalette;
                case ThemeKind.Light: return LightPalette;
                default: return SystemColors.Window.GetBrightness() < 0.5f ? DarkPalette : LightPalette;
            }
        }

        public static Color Page => Palette.Page;
        public static Color Surface => Palette.Surface;
        public static Color Line => Palette.Line;
        public static Color Ink => Palette.Ink;
        public static Color Disabled => Palette.Disabled;
        public static Color DisabledInk => Palette.DisabledInk;
        public static Color Accent => Palette.Accent;
        public static Color AccentHover => Palette.AccentHover;
        public static Color AccentPressed => Palette.AccentPressed;
        public static Color OnAccent => Palette.OnAccent;
        public static Color AccentWash => Palette.AccentWash;
        public static Color Danger => Palette.Danger;
        public static Color AddedInk => Palette.AddedInk;
        public static Color AddedBack => Palette.AddedBack;
        public static Color RemovedInk => Palette.RemovedInk;
        public static Color RemovedBack => Palette.RemovedBack;

        /// <summary>Colour for headings.</summary>
        public static Color HeadingColor => Palette.Accent;

        /// <summary>Colour for secondary text.</summary>
        public static Color Muted => Palette.Muted;

        /// <summary>Background colour for a context or metadata strip under the toolbar.</summary>
        public static Color ContextStripBack => Palette.Surface;

        /// <summary>Subtle border colour dividing header strips from content.</summary>
        public static Color HeaderBorder => Palette.Line;

        /// <summary>Row text colour for an item ready to push or new.</summary>
        public static Color RowReady => Palette.RowReady;

        /// <summary>Row text colour for an item in sync or succeeded.</summary>
        public static Color RowDone => Palette.RowDone;

        /// <summary>Row text colour for a conflict, invalid item or error.</summary>
        public static Color RowConflict => Palette.RowConflict;

        /// <summary>Row text colour for an item that is not actionable.</summary>
        public static Color RowMuted => Palette.Muted;

        /// <summary>Text colour for a notice of the given severity.</summary>
        public static Color Fore(Severity s)
        {
            var p = Palette;
            switch (s)
            {
                case Severity.Good: return p.GoodFore;
                case Severity.Warn: return p.WarnFore;
                case Severity.Danger: return p.DangerFore;
                default: return p.InfoFore;
            }
        }

        /// <summary>Background colour for a notice of the given severity.</summary>
        public static Color Back(Severity s)
        {
            var p = Palette;
            switch (s)
            {
                case Severity.Good: return p.GoodBack;
                case Severity.Warn: return p.WarnBack;
                case Severity.Danger: return p.DangerBack;
                default: return p.InfoBack;
            }
        }

        /// <summary>Glyph for a severity, drawn in Segoe UI.</summary>
        public static string Glyph(Severity s)
        {
            switch (s)
            {
                case Severity.Good: return "✔";
                case Severity.Warn: return "⚠";
                case Severity.Danger: return "⛔";
                default: return "ℹ";
            }
        }

        /// <summary>Applies the standard font to a control tree. Children with their own font are left alone.</summary>
        public static void Apply(Control root)
        {
            if (root == null)
            {
                return;
            }

            var inherited = root.Font;
            root.Font = Font;
            ApplyChildren(root, inherited);
        }

        private static void ApplyChildren(Control parent, Font inherited)
        {
            foreach (Control child in parent.Controls)
            {
                if (!Equals(child.Font, inherited))
                {
                    continue;
                }

                child.Font = Font;
                ApplyChildren(child, inherited);
            }
        }

        /// <summary>Applies the current theme palette and dark titlebar styling to a standard dialog and its children.</summary>
        public static void StyleDialog(Form form)
        {
            if (form == null)
            {
                return;
            }

            void Sync()
            {
                if (form.IsDisposed)
                {
                    return;
                }

                form.BackColor = Page;
                form.ForeColor = Ink;
                ApplyTitleBar(form);
                StyleControls(form);
            }

            Sync();
            EventHandler onChanged = (s, e) => Sync();
            Changed += onChanged;
            form.HandleCreated += (s, e) => ApplyTitleBar(form);
            form.Disposed += (s, e) => Changed -= onChanged;
        }

        /// <summary>Styles standard WinForms controls recursively using the current theme palette.</summary>
        public static void StyleControls(Control root)
        {
            if (root == null || root.IsDisposed)
            {
                return;
            }

            foreach (Control c in root.Controls)
            {
                if (c is Panel || c is FlowLayoutPanel || c is TableLayoutPanel)
                {
                    if (!(c.Tag is string tag && tag.StartsWith("severity-", StringComparison.Ordinal)) && c.BackColor != Back(Severity.Warn) && c.BackColor != Back(Severity.Danger) && c.BackColor != Back(Severity.Info) && c.BackColor != Back(Severity.Good))
                    {
                        if (c.Dock == DockStyle.Bottom)
                        {
                            c.BackColor = Surface;
                        }
                        else if (c.BackColor != Color.Transparent)
                        {
                            c.BackColor = Page;
                        }
                    }
                    c.ForeColor = Ink;
                }
                else if (c is TextBox tb)
                {
                    tb.BackColor = tb.ReadOnly && tb.BorderStyle == BorderStyle.None ? Page : Surface;
                    tb.ForeColor = tb.Enabled ? Ink : Muted;
                    tb.BorderStyle = BorderStyle.FixedSingle;
                    ApplyExplorerTheme(tb, IsDark);
                }
                else if (c is RichTextBox rtb)
                {
                    rtb.BackColor = Surface;
                    rtb.ForeColor = Ink;
                    ApplyExplorerTheme(rtb, IsDark);
                }
                else if (c is ListBox lb)
                {
                    lb.BackColor = Surface;
                    lb.ForeColor = Ink;
                    ApplyExplorerTheme(lb, IsDark);
                }
                else if (c is Button btn)
                {
                    var isAccept = root.FindForm()?.AcceptButton == btn;
                    StyleButton(btn, isAccept);
                }
                else if (c is TabControl tabs)
                {
                    StyleTabs(tabs);
                }
                else if (c is SplitContainer split)
                {
                    split.BackColor = Line;
                    split.Panel1.BackColor = Page;
                    split.Panel2.BackColor = Surface;
                }
                else if (c is Label lbl)
                {
                    if (Equals(lbl.Tag, "muted") || lbl.ForeColor == Muted || lbl.ForeColor == SystemColors.GrayText)
                    {
                        lbl.Tag = "muted";
                        lbl.ForeColor = Muted;
                    }
                    else if (Equals(lbl.Tag, "accent") || lbl.ForeColor == HeadingColor || lbl.ForeColor == Accent)
                    {
                        lbl.Tag = "accent";
                        lbl.ForeColor = HeadingColor;
                    }
                    else if (Equals(lbl.Tag, "danger") || lbl.ForeColor == RowConflict || lbl.ForeColor == Danger)
                    {
                        lbl.Tag = "danger";
                        lbl.ForeColor = Danger;
                    }
                    else if (!Equals(lbl.Tag, "keep-fore"))
                    {
                        lbl.ForeColor = Ink;
                    }
                }
                else if (c is CheckBox || c is RadioButton)
                {
                    c.ForeColor = Ink;
                }

                if (c.HasChildren)
                {
                    StyleControls(c);
                }
            }
        }

        private sealed class ButtonRoundState
        {
            public bool Primary;
            public bool Hot;
            public bool Pressed;
            public bool Attached;
        }

        private static readonly ConditionalWeakTable<Button, ButtonRoundState> RoundedButtons = new ConditionalWeakTable<Button, ButtonRoundState>();

        /// <summary>Builds a rounded-rectangle graphics path for crisp antialiased controls and buttons.</summary>
        internal static GraphicsPath RoundRect(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            var d = Math.Max(2, radius * 2);
            if (d > bounds.Width) d = Math.Max(2, bounds.Width);
            if (d > bounds.Height) d = Math.Max(2, bounds.Height);
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>Styles a standard WinForms button with rounded corners using the active theme.</summary>
        public static void StyleButton(Button btn, bool primary = false)
        {
            if (btn == null || btn.IsDisposed || string.Equals(btn.GetType().Name, "FlatButton", StringComparison.Ordinal))
            {
                return;
            }

            btn.FlatStyle = FlatStyle.Flat;
            btn.UseVisualStyleBackColor = false;
            btn.Cursor = btn.Enabled ? Cursors.Hand : Cursors.Default;
            btn.FlatAppearance.BorderSize = 0;
            if (primary)
            {
                btn.BackColor = Accent;
                btn.ForeColor = OnAccent;
                btn.FlatAppearance.BorderColor = Accent;
                btn.FlatAppearance.MouseOverBackColor = AccentHover;
                btn.FlatAppearance.MouseDownBackColor = AccentPressed;
            }
            else
            {
                btn.BackColor = Surface;
                btn.ForeColor = Ink;
                btn.FlatAppearance.BorderColor = Line;
                btn.FlatAppearance.MouseOverBackColor = AccentWash;
                btn.FlatAppearance.MouseDownBackColor = Line;
            }

            var state = RoundedButtons.GetOrCreateValue(btn);
            state.Primary = primary;
            if (!state.Attached)
            {
                state.Attached = true;
                btn.MouseEnter += (s, e) => { state.Hot = true; btn.Invalidate(); };
                btn.MouseLeave += (s, e) => { state.Hot = false; state.Pressed = false; btn.Invalidate(); };
                btn.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { state.Pressed = true; btn.Invalidate(); } };
                btn.MouseUp += (s, e) => { state.Pressed = false; btn.Invalidate(); };
                btn.GotFocus += (s, e) => btn.Invalidate();
                btn.LostFocus += (s, e) => btn.Invalidate();
                btn.EnabledChanged += (s, e) => { btn.Cursor = btn.Enabled ? Cursors.Hand : Cursors.Default; btn.Invalidate(); };
                btn.Paint += (s, e) => PaintRoundedButton(btn, state, e);
            }

            btn.Invalidate();
        }

        private static Color BehindColor(Control c)
        {
            for (var p = c?.Parent; p != null; p = p.Parent)
            {
                if (p.BackColor != Color.Transparent && p.BackColor != Color.Empty)
                {
                    return p.BackColor;
                }
            }

            return Page;
        }

        private static void PaintRoundedButton(Button btn, ButtonRoundState state, PaintEventArgs e)
        {
            var behind = BehindColor(btn);
            if (btn.Width < 4 || btn.Height < 4)
            {
                e.Graphics.Clear(behind);
                return;
            }

            using (var buffer = BufferedGraphicsManager.Current.Allocate(e.Graphics, btn.ClientRectangle))
            {
                var g = buffer.Graphics;
                g.Clear(behind);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new Rectangle(0, 0, btn.Width - 1, btn.Height - 1);
                var radius = Math.Min(8, Math.Max(3, Math.Min(btn.Width, btn.Height) / 3));

                Color fill, border, fore;
                if (!btn.Enabled)
                {
                    fill = Disabled;
                    border = Disabled;
                    fore = DisabledInk;
                }
                else if (state.Primary)
                {
                    fill = state.Pressed ? AccentPressed : state.Hot ? AccentHover : Accent;
                    border = btn.Focused ? Ink : fill;
                    fore = OnAccent;
                }
                else
                {
                    fill = state.Pressed ? Line : state.Hot ? AccentWash : Surface;
                    border = btn.Focused || state.Hot ? Accent : Line;
                    fore = Ink;
                }

                using (var path = RoundRect(rect, radius))
                using (var brush = new SolidBrush(fill))
                using (var pen = new Pen(border, btn.Focused && btn.Enabled ? 1.5f : 1f))
                {
                    g.FillPath(brush, path);
                    g.DrawPath(pen, path);
                }

                if (btn.Focused && btn.Enabled && rect.Width > 8 && rect.Height > 8)
                {
                    var focusRect = Rectangle.Inflate(rect, -3, -3);
                    using (var focusPath = RoundRect(focusRect, Math.Max(2, radius - 2)))
                    using (var focusPen = new Pen(state.Primary ? OnAccent : Accent, 1f) { DashStyle = DashStyle.Dot })
                    {
                        g.DrawPath(focusPen, focusPath);
                    }
                }

                var noPrefix = btn.UseMnemonic ? TextFormatFlags.Default : TextFormatFlags.NoPrefix;
                if (btn.Image != null)
                {
                    var imgX = string.IsNullOrEmpty(btn.Text) ? (btn.Width - btn.Image.Width) / 2 : 8;
                    var imgY = (btn.Height - btn.Image.Height) / 2;
                    if (btn.Enabled)
                    {
                        g.DrawImage(btn.Image, imgX, imgY, btn.Image.Width, btn.Image.Height);
                    }
                    else
                    {
                        ControlPaint.DrawImageDisabled(g, btn.Image, imgX, imgY, fill);
                    }

                    if (!string.IsNullOrEmpty(btn.Text))
                    {
                        var textRect = new Rectangle(imgX + btn.Image.Width + 4, 0, Math.Max(0, btn.Width - imgX - btn.Image.Width - 8), btn.Height);
                        TextRenderer.DrawText(g, btn.Text, btn.Font, textRect, fore,
                            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | noPrefix);
                    }
                }
                else if (!string.IsNullOrEmpty(btn.Text))
                {
                    TextRenderer.DrawText(g, btn.Text, btn.Font, new Rectangle(0, 0, btn.Width, btn.Height), fore,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | noPrefix);
                }

                buffer.Render(e.Graphics);
            }
        }

        /// <summary>Styles a TabControl cleanly across light and dark themes via owner-draw + strip paint.</summary>
        public static void StyleTabs(TabControl tabs)
        {
            if (tabs == null)
            {
                return;
            }

            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            if (!Equals(tabs.Tag, "styled-tabs"))
            {
                tabs.Tag = "styled-tabs";
                tabs.Padding = new Point(14, 6);
                tabs.SizeMode = TabSizeMode.Normal;
                tabs.DrawItem += (s, e) =>
                {
                    if (e.Index < 0 || e.Index >= tabs.TabPages.Count)
                    {
                        return;
                    }

                    var selected = tabs.SelectedIndex == e.Index;
                    var bounds = e.Bounds;
                    using (var fill = new SolidBrush(selected ? Surface : Page))
                    {
                        e.Graphics.FillRectangle(fill, bounds);
                    }

                    if (selected)
                    {
                        using (var bar = new SolidBrush(Accent))
                        {
                            e.Graphics.FillRectangle(bar, bounds.X, bounds.Bottom - 3, bounds.Width, 3);
                        }
                    }

                    using (var border = new Pen(Line))
                    {
                        e.Graphics.DrawLine(border, bounds.Right - 1, bounds.Y + 4, bounds.Right - 1, bounds.Bottom - 4);
                    }

                    TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, Font, bounds,
                        selected ? Ink : Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                };
            }

            foreach (TabPage page in tabs.TabPages)
            {
                page.BackColor = Surface;
                page.ForeColor = Ink;
            }

            tabs.Invalidate();
        }

        /// <summary>Tells Windows 10/11 to use dark window chrome for the form titlebar when dark theme is active.</summary>
        public static void ApplyTitleBar(Form form)
        {
            if (form == null || !form.IsHandleCreated)
            {
                return;
            }

            try
            {
                var useDark = IsDark ? 1 : 0;
                if (DwmSetWindowAttribute(form.Handle, 20, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(form.Handle, 19, ref useDark, sizeof(int));
                }
            }
            catch (Exception)
            {
                // Ignored outside supported Windows versions
            }
        }

        /// <summary>Applies the Windows Explorer dark or default theme to native scrollbars and views.</summary>
        public static void ApplyExplorerTheme(Control control, bool dark)
        {
            if (control == null || control.IsDisposed)
            {
                return;
            }

            void Apply()
            {
                if (!control.IsHandleCreated || control.IsDisposed)
                {
                    return;
                }

                try
                {
                    SetWindowTheme(control.Handle, dark ? "DarkMode_Explorer" : "Explorer", null);
                }
                catch (Exception)
                {
                    // Ignored where uxtheme DarkMode_Explorer is unavailable
                }
            }

            if (control.IsHandleCreated)
            {
                Apply();
            }
            else if (!Equals(control.Tag, "explorer-hooked"))
            {
                control.HandleCreated += (s, e) => Apply();
            }
        }

        private static void NotifyChanged()
        {
            var handler = Changed;
            if (handler != null)
            {
                handler(null, EventArgs.Empty);
            }
        }

        private static string PreferencePath()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "MscrmTools", "XrmToolBox", "Settings", "XrmTools.Theme.txt");
        }

        private static void SavePreference(ThemeKind kind)
        {
            try
            {
                var path = PreferencePath();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, kind.ToString());
            }
            catch (Exception)
            {
                // Never break the UI if preferences cannot be written
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);
    }
}
