using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>The user's answer to "is this a development or test environment?"</summary>
    internal enum EnvironmentAnswer
    {
        /// <summary>No answer was given, or the user cancelled.</summary>
        Cancel,

        /// <summary>A development or test environment.</summary>
        DevOrTest,

        /// <summary>A production environment.</summary>
        Production
    }

    /// <summary>
    /// Dialogs for the environment-safety rule: ask, refuse, warn about an unknown address, and forget
    /// answers. The kit only shows the dialogs and returns the choice; the plugin decides and stores it.
    /// </summary>
    internal static class EnvironmentPrompt
    {
        private const int MessageWidth = 480;

        private const string RememberNote = "Your answer is remembered for this environment. Settings › Forget environment answers asks again.";

        /// <summary>Asks whether the environment is development or test. Cancel is the default and Esc button.</summary>
        /// <param name="owner">Window that owns the dialog.</param>
        /// <param name="environmentName">Friendly name of the environment.</param>
        /// <param name="url">Address of the environment, shown in monospace.</param>
        /// <param name="action">Verb being guarded, for example "Push". Used as the dialog title.</param>
        /// <param name="explanation">The plugin's policy sentence.</param>
        /// <param name="rememberNote">Note under the explanation. Null shows the default note; an empty string hides it.</param>
        /// <returns>The user's answer. Closing the dialog any other way counts as Cancel.</returns>
        public static EnvironmentAnswer Ask(IWin32Window owner, string environmentName, string url, string action, string explanation, string rememberNote = null)
        {
            using (var form = CreateAskForm(environmentName, url, action, explanation, rememberNote))
            {
                var result = form.ShowDialog(owner);
                if (result == DialogResult.Yes)
                {
                    return EnvironmentAnswer.DevOrTest;
                }

                if (result == DialogResult.No)
                {
                    return EnvironmentAnswer.Production;
                }

                return EnvironmentAnswer.Cancel;
            }
        }

        /// <summary>Builds the ask dialog without showing it. Used by Ask and by the checks.</summary>
        /// <param name="environmentName">Friendly name of the environment.</param>
        /// <param name="url">Address of the environment.</param>
        /// <param name="action">Verb being guarded. Used as the dialog title.</param>
        /// <param name="explanation">The plugin's policy sentence.</param>
        /// <param name="rememberNote">Note under the explanation. Null shows the default note; an empty string hides it.</param>
        internal static Form CreateAskForm(string environmentName, string url, string action, string explanation, string rememberNote = null)
        {
            var name = string.IsNullOrWhiteSpace(environmentName) ? "this environment" : environmentName;
            var note = rememberNote ?? RememberNote;
            var form = NewDialog(action);

            var body = NewBody(note.Length > 0 ? 5 : 4);
            body.Controls.Add(NewText("Is " + name + " a development or test environment?", Theme.Heading, Theme.HeadingColor), 0, 0);
            body.Controls.Add(NewText(url, Theme.Mono, null), 0, 1);
            body.Controls.Add(NewText(explanation, Theme.Font, null), 0, 2);

            var buttonRow = 3;
            if (note.Length > 0)
            {
                body.Controls.Add(NewText(note, Theme.Font, Theme.Muted), 0, 3);
                buttonRow = 4;
            }

            var yes = NewButton("Yes, development or test", DialogResult.Yes);
            var no = NewButton("No, it's production", DialogResult.No);
            var cancel = NewButton("Cancel", DialogResult.Cancel);
            body.Controls.Add(NewButtonRow(yes, no, cancel), 0, buttonRow);

            form.Controls.Add(body);
            form.CancelButton = cancel;
            form.AcceptButton = cancel;

            Theme.Apply(form);
            Theme.StyleDialog(form);
            Theme.StyleButton(yes, true);
            return form;
        }

        /// <summary>Stops a write to a production environment. Modal, so the user must acknowledge it.</summary>
        /// <param name="owner">Window that owns the dialog.</param>
        /// <param name="environmentName">Friendly name of the environment, used when no reason is given.</param>
        /// <param name="reason">Text shown to the user, usually the plugin's own refusal sentence.</param>
        public static void ShowRefusal(IWin32Window owner, string environmentName, string reason)
        {
            var name = string.IsNullOrWhiteSpace(environmentName) ? "this environment" : environmentName;
            var text = string.IsNullOrWhiteSpace(reason)
                ? name + " is not a development or test environment: nothing is written there."
                : reason;

            using (var form = NewNoticeForm("Environment blocked", Severity.Danger, text))
            {
                form.ShowDialog(owner);
            }
        }

        /// <summary>Warns that the address of an environment is unknown, so it cannot be checked.</summary>
        /// <param name="owner">Window that owns the dialog.</param>
        /// <param name="environmentName">Friendly name of the environment.</param>
        /// <param name="action">Verb being guarded. Used as the dialog title.</param>
        public static void ShowUnknownAddress(IWin32Window owner, string environmentName, string action)
        {
            var name = string.IsNullOrWhiteSpace(environmentName) ? "this environment" : environmentName;
            var text = "The address of " + name + " is unknown, so it can't be checked as a development or test environment.";

            using (var form = NewNoticeForm(action, Severity.Warn, text))
            {
                form.ShowDialog(owner);
            }
        }

        /// <summary>
        /// Lists the remembered answers and asks whether to forget them. With no answers and no note it only says so.
        /// With no answers but a note, it still asks, so the note can say what else will be cleared.
        /// </summary>
        /// <param name="owner">Window that owns the dialog.</param>
        /// <param name="remembered">One line per remembered answer.</param>
        /// <param name="note">Optional muted line above the buttons, for example what happens next. Null or empty hides it.</param>
        /// <returns>True when the user chose "Forget" or "Forget all".</returns>
        public static bool ConfirmForget(IWin32Window owner, IEnumerable<string> remembered, string note = null)
        {
            var lines = (remembered ?? Enumerable.Empty<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
            if (!ShowsForgetDialog(lines, note))
            {
                using (var info = NewNoticeForm("Environments", Severity.Info, "No answers are remembered yet."))
                {
                    info.ShowDialog(owner);
                }

                return false;
            }

            using (var form = CreateForgetForm(lines, note))
            {
                return form.ShowDialog(owner) == DialogResult.Yes;
            }
        }

        /// <summary>Whether ConfirmForget shows its dialog: when answers are remembered, or when a note is given. Used by ConfirmForget and by the checks.</summary>
        /// <param name="lines">One line per remembered answer. Null or empty means none.</param>
        /// <param name="note">Optional muted line. Null, empty or whitespace means none.</param>
        internal static bool ShowsForgetDialog(string[] lines, string note)
        {
            return (lines != null && lines.Length > 0) || !string.IsNullOrWhiteSpace(note);
        }

        /// <summary>Builds the forget dialog without showing it. Used by ConfirmForget and by the checks.</summary>
        /// <param name="lines">One line per remembered answer. Null or empty shows "No environment answers are remembered." in place of the list.</param>
        /// <param name="note">Optional muted line above the buttons. Null or empty hides it.</param>
        internal static Form CreateForgetForm(string[] lines, string note)
        {
            lines = lines ?? new string[0];
            var hasLines = lines.Length > 0;
            var hasNote = !string.IsNullOrWhiteSpace(note);
            var form = NewDialog("Environments");

            var body = NewBody(hasNote ? 5 : 4);
            body.Controls.Add(NewText("Forget these answers?", Theme.Heading, Theme.HeadingColor), 0, 0);
            body.Controls.Add(NewText("You will be asked again the next time you act on one of these environments.", Theme.Font, Theme.Muted), 0, 1);

            if (hasLines)
            {
                body.RowStyles[2] = new RowStyle(SizeType.Absolute, 170f);
                var list = new ListBox
                {
                    Dock = DockStyle.Fill,
                    IntegralHeight = false,
                    Font = Theme.Font,
                    TabStop = false
                };
                list.Items.AddRange(lines);
                body.Controls.Add(list, 0, 2);
            }
            else
            {
                body.RowStyles[2] = new RowStyle(SizeType.AutoSize);
                body.Controls.Add(NewText("No environment answers are remembered.", Theme.Font, null), 0, 2);
            }

            var buttonRow = 3;
            if (hasNote)
            {
                body.Controls.Add(NewText(note, Theme.Font, Theme.Muted), 0, 3);
                buttonRow = 4;
            }

            var forget = NewButton(hasLines ? "Forget all" : "Forget", DialogResult.Yes);
            var cancel = NewButton("Cancel", DialogResult.Cancel);
            body.Controls.Add(NewButtonRow(forget, cancel), 0, buttonRow);

            form.Controls.Add(body);
            form.CancelButton = cancel;
            Theme.Apply(form);
            Theme.StyleDialog(form);
            Theme.StyleButton(forget, true);
            return form;
        }

        private static Form NewDialog(string title)
        {
            return new Form
            {
                Text = title ?? string.Empty,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                ShowIcon = false,
                AutoScaleMode = AutoScaleMode.Dpi,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
        }

        private static Form NewNoticeForm(string title, Severity severity, string message)
        {
            var form = NewDialog(title);

            var banner = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 1,
                Tag = "severity-" + severity.ToString().ToLowerInvariant(),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                Padding = new Padding(Theme.Gap * 2),
                BackColor = Theme.Back(severity)
            };
            banner.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            banner.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, MessageWidth - 40f));
            banner.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var glyph = new Label
            {
                Tag = "keep-fore",
                Text = Theme.Glyph(severity),
                Font = Theme.Title,
                ForeColor = Theme.Fore(severity),
                AutoSize = true,
                Margin = new Padding(0, 0, Theme.Gap * 2, 0)
            };
            var text = NewText(message, Theme.Font, Theme.Fore(severity));
            text.Tag = "keep-fore";
            text.MaximumSize = new Size(MessageWidth - 40, 0);
            text.Margin = new Padding(0);
            banner.Controls.Add(glyph, 0, 0);
            banner.Controls.Add(text, 1, 0);

            var body = NewBody(2);
            body.Controls.Add(banner, 0, 0);

            var ok = NewButton("OK", DialogResult.OK);
            body.Controls.Add(NewButtonRow(ok), 0, 1);

            form.Controls.Add(body);
            form.AcceptButton = ok;
            form.CancelButton = ok;

            Theme.Apply(form);
            Theme.StyleDialog(form);
            Theme.StyleButton(ok, true);
            return form;
        }

        private static TableLayoutPanel NewBody(int rows)
        {
            var table = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = rows,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                Padding = new Padding(Theme.Gap * 2)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, MessageWidth));
            for (var i = 0; i < rows; i++)
            {
                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            return table;
        }

        private static Label NewText(string text, Font font, Color? color)
        {
            var label = new Label
            {
                Text = text ?? string.Empty,
                Font = font,
                AutoSize = true,
                MaximumSize = new Size(MessageWidth, 0),
                Margin = new Padding(0, 0, 0, Theme.Gap)
            };
            if (color.HasValue)
            {
                label.ForeColor = color.Value;
            }

            return label;
        }

        private static Button NewButton(string text, DialogResult result)
        {
            return new Button
            {
                Text = text,
                DialogResult = result,
                AutoSize = true,
                Margin = new Padding(0, 0, Theme.Gap, 0),
                Padding = new Padding(Theme.Gap, 0, Theme.Gap, 0)
            };
        }

        private static FlowLayoutPanel NewButtonRow(params Button[] buttons)
        {
            var row = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, Theme.Gap, 0, 0)
            };
            row.Controls.AddRange(buttons);
            return row;
        }
    }
}
