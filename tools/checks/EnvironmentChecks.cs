using System;
using System.Collections.Generic;
using System.Windows.Forms;
using XrmTools.UI;

namespace UiKitChecks
{
    /// <summary>Checks for the environment-safety UI: the prompt form and the toolbar badge. No dialog is shown.</summary>
    internal static class EnvironmentChecks
    {
        private const string Name = "Contoso DEV";

        /// <summary>Runs every environment check. Throws on the first failure.</summary>
        public static void Run()
        {
            CheckPromptButtons();
            CheckPromptHeading();
            CheckPromptRememberNote();
            CheckBadge();
            CheckBadgeVerbAndHint();
            CheckBadgeTypeLabel();
            CheckForgetNote();
            CheckActionPhrase();
            CheckBadgeLiveRefresh();
            CheckForgetEmptyWithNote();
            CheckForgetEmptyNoNote();
        }

        private static void CheckActionPhrase()
        {
            using (var badge = new EnvironmentBadge())
            {
                Expect(badge.ActionPhrase == "pushes and publishes", "ActionPhrase default should be 'pushes and publishes'");

                badge.Set(null, null);
                Expect(badge.ToolTipText.Contains("pushes and publishes"), "default not-connected tooltip should use ActionPhrase");

                badge.Set(Name, null);
                Expect(badge.ToolTipText.Contains("pushes and publishes"), "default unknown-type tooltip should use ActionPhrase");

                badge.Set(Name, true);
                Expect(badge.ToolTipText.Contains("pushes and publishes"), "default dev/test tooltip should use ActionPhrase");

                badge.Set(Name, false);
                Expect(badge.ToolTipText.Contains("pushes and publishes"), "default production tooltip should use ActionPhrase");

                badge.ActionPhrase = "saves and deploys";
                badge.Set(null, null);
                Expect(badge.ToolTipText.Contains("saves and deploys"), "custom ActionPhrase should appear in the not-connected tooltip");
                Expect(!badge.ToolTipText.Contains("pushes and publishes"), "custom ActionPhrase should replace the default in the not-connected tooltip");

                badge.Set(Name, null);
                Expect(badge.ToolTipText.Contains("saves and deploys"), "custom ActionPhrase should appear in the unknown-type tooltip");

                badge.Set(Name, true);
                Expect(badge.ToolTipText.Contains("saves and deploys"), "custom ActionPhrase should appear in the dev/test tooltip");

                badge.Set(Name, false);
                Expect(badge.ToolTipText.Contains("saves and deploys"), "custom ActionPhrase should appear in the production tooltip");
                Expect(badge.Text == "⛔ " + Name + ": production, pushes blocked", "ActionPhrase must not change the production label, was '" + badge.Text + "'");
            }
        }

        private static void CheckBadgeLiveRefresh()
        {
            using (var badge = new EnvironmentBadge())
            {
                badge.Set(Name, false);
                badge.BlockedVerb = "publishes";
                Expect(badge.Text == "⛔ " + Name + ": production, publishes blocked", "BlockedVerb change should refresh the text now, was '" + badge.Text + "'");

                badge.ChangeHint = string.Empty;
                Expect(!badge.ToolTipText.Contains("Settings"), "ChangeHint change should refresh the tooltip now");

                badge.ChangeHint = "Custom hint.";
                Expect(badge.ToolTipText.EndsWith("Custom hint."), "new ChangeHint should end the tooltip now, was '" + badge.ToolTipText + "'");

                badge.ActionPhrase = "publishes";
                Expect(badge.ToolTipText.Contains("Production: publishes are blocked here"), "ActionPhrase change should refresh the tooltip now, was '" + badge.ToolTipText + "'");

                badge.Set(Name, true, "test");
                badge.ChangeHint = "Hint two.";
                Expect(badge.Text == "● " + Name + ": test", "dev/test text after Set was '" + badge.Text + "'");
                Expect(badge.ToolTipText.EndsWith("Hint two."), "ChangeHint change should refresh the dev/test tooltip now");

                badge.Set(Name, null);
                badge.ActionPhrase = "saves";
                Expect(badge.ToolTipText.Contains("Before saves are allowed"), "ActionPhrase change should refresh the unknown-type tooltip now, was '" + badge.ToolTipText + "'");
            }
        }

        private static void CheckForgetEmptyWithNote()
        {
            var note = "Deletes will be blocked again on these environments.";
            var none = new string[0];
            Expect(EnvironmentPrompt.ShowsForgetDialog(none, note), "empty list with a note should show the forget dialog");

            using (var form = EnvironmentPrompt.CreateForgetForm(none, note))
            {
                Expect(FindLabel(form, "No environment answers are remembered.") != null, "empty forget dialog should say nothing is remembered");
                Expect(FindLabel(form, note) != null, "empty forget dialog should show the note");
                Expect(FindListBoxes(form).Count == 0, "empty forget dialog should not show a list");

                var buttons = FindButtons(form);
                Expect(buttons.Count == 2, "empty forget dialog has " + buttons.Count + " buttons, expected 2");
                var forget = FindButton(buttons, "Forget");
                var cancel = FindButton(buttons, "Cancel");
                Expect(forget != null, "empty forget dialog is missing the Forget button");
                Expect(cancel != null, "empty forget dialog is missing the Cancel button");
                if (forget != null)
                {
                    Expect(forget.DialogResult == DialogResult.Yes, "Forget button should return Yes");
                }

                if (cancel != null)
                {
                    Expect(cancel.DialogResult == DialogResult.Cancel, "Cancel button should return Cancel");
                }
            }
        }

        private static void CheckForgetEmptyNoNote()
        {
            Expect(!EnvironmentPrompt.ShowsForgetDialog(new string[0], null), "empty list without a note should keep the old 'no answers' path");
            Expect(!EnvironmentPrompt.ShowsForgetDialog(new string[0], "   "), "whitespace note should count as no note");
            Expect(!EnvironmentPrompt.ShowsForgetDialog(null, null), "null list and null note should keep the old 'no answers' path");
            Expect(EnvironmentPrompt.ShowsForgetDialog(new[] { "https://contoso-dev.crm.dynamics.com" }, null), "remembered answers should show the forget dialog");
        }

        private static void CheckForgetNote()
        {
            var lines = new[] { "https://contoso-dev.crm.dynamics.com" };
            var note = "Deletes will be blocked again on these environments.";

            using (var form = EnvironmentPrompt.CreateForgetForm(lines, note))
            {
                var noteLabel = FindLabel(form, note);
                Expect(noteLabel != null, "forget dialog should show the note");
                if (noteLabel != null)
                {
                    Expect(noteLabel.ForeColor.ToArgb() == Theme.Muted.ToArgb(), "forget note should be muted");
                    var table = (TableLayoutPanel)noteLabel.Parent;
                    var noteRow = table.GetRow(noteLabel);
                    var buttonRow = table.GetRow(FindButton(FindButtons(form), "Cancel").Parent);
                    Expect(noteRow < buttonRow, "forget note should sit above the buttons");
                }
            }

            using (var plain = EnvironmentPrompt.CreateForgetForm(lines, null))
            {
                Expect(FindLabel(plain, note) == null, "forget dialog without a note should not show it");
                Expect(FindButtons(plain).Count == 2, "forget dialog should have 2 buttons");
            }
        }

        private static void CheckBadgeVerbAndHint()
        {
            using (var badge = new EnvironmentBadge())
            {
                Expect(badge.BlockedVerb == "pushes", "BlockedVerb default should be 'pushes'");
                Expect(badge.ChangeHint == "To change the answer, use Settings › Forget environment answers.", "ChangeHint default is wrong");

                badge.Set(Name, false);
                Expect(badge.Text == "⛔ " + Name + ": production, pushes blocked", "default production text was '" + badge.Text + "'");
                Expect(badge.ToolTipText.Contains("Settings › Forget environment answers"), "default tooltip should carry the hint");

                badge.BlockedVerb = "publishes";
                badge.ChangeHint = string.Empty;
                badge.Set(Name, false);
                Expect(badge.Text == "⛔ " + Name + ": production, publishes blocked", "verb text was '" + badge.Text + "'");
                Expect(!badge.ToolTipText.Contains("Settings"), "empty ChangeHint should leave the hint out of the tooltip");
            }
        }

        private static void CheckBadgeTypeLabel()
        {
            using (var badge = new EnvironmentBadge())
            {
                badge.Set(Name, true, "dev");
                Expect(badge.Text == "● " + Name + ": dev", "typeLabel dev text was '" + badge.Text + "'");

                badge.Set(Name, true, "test");
                Expect(badge.Text == "● " + Name + ": test", "typeLabel test text was '" + badge.Text + "'");

                badge.Set(Name, true, null);
                Expect(badge.Text == "● " + Name + ": dev/test", "null typeLabel should keep dev/test, was '" + badge.Text + "'");
            }
        }

        private static void CheckPromptRememberNote()
        {
            using (var defaults = EnvironmentPrompt.CreateAskForm(Name, "https://contoso-dev.crm.dynamics.com", "Push", "Test explanation."))
            {
                Expect(FindLabelContaining(defaults, "remembered for this environment") != null, "default prompt should show the remember note");
            }

            using (var hidden = EnvironmentPrompt.CreateAskForm(Name, "https://contoso-dev.crm.dynamics.com", "Push", "Test explanation.", ""))
            {
                Expect(FindLabelContaining(hidden, "remembered for this environment") == null, "empty rememberNote should hide the note label");
                Expect(FindButtons(hidden).Count == 3, "prompt with hidden note should still have 3 buttons");
            }
        }

        private static Label FindLabelContaining(Control root, string fragment)
        {
            foreach (Control child in root.Controls)
            {
                var label = child as Label;
                if (label != null && label.Text.Contains(fragment))
                {
                    return label;
                }

                var nested = FindLabelContaining(child, fragment);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static void CheckPromptButtons()
        {
            using (var form = EnvironmentPrompt.CreateAskForm(Name, "https://contoso-dev.crm.dynamics.com", "Push", "Test explanation."))
            {
                var buttons = FindButtons(form);
                Expect(buttons.Count == 3, "prompt has " + buttons.Count + " buttons, expected 3");

                var yes = FindButton(buttons, "Yes, development or test");
                var no = FindButton(buttons, "No, it's production");
                var cancel = FindButton(buttons, "Cancel");
                Expect(yes != null, "prompt is missing the development or test button");
                Expect(no != null, "prompt is missing the production button");
                Expect(cancel != null, "prompt is missing the Cancel button");
                if (yes == null || no == null || cancel == null)
                {
                    return;
                }

                Expect(yes.DialogResult == DialogResult.Yes, "development or test button should return Yes");
                Expect(no.DialogResult == DialogResult.No, "production button should return No");
                Expect(cancel.DialogResult == DialogResult.Cancel, "Cancel button should return Cancel");
                Expect(ReferenceEquals(form.CancelButton, cancel), "CancelButton must be the Cancel button");
                Expect(ReferenceEquals(form.AcceptButton, cancel), "AcceptButton must be the Cancel button");
            }
        }

        private static void CheckPromptHeading()
        {
            using (var form = EnvironmentPrompt.CreateAskForm(Name, "https://contoso-dev.crm.dynamics.com", "Push", "Test explanation."))
            {
                var heading = FindLabel(form, "Is " + Name + " a development or test environment?");
                Expect(heading != null, "prompt heading does not contain the environment name");
                if (heading != null)
                {
                    Expect(heading.Font.Bold && heading.Font.Size == 12f, "prompt heading should use Theme.Heading");
                }
            }
        }

        private static void CheckBadge()
        {
            using (var badge = new EnvironmentBadge())
            {
                Expect(badge.Alignment == ToolStripItemAlignment.Right, "badge should be right-aligned");

                badge.Set(Name, null);
                Expect(badge.Text == "● " + Name + ": type not set yet", "unanswered badge text was '" + badge.Text + "'");
                Expect(badge.ForeColor.ToArgb() == Theme.Muted.ToArgb(), "unanswered badge should be muted");

                badge.Set(Name, true);
                Expect(badge.Text == "● " + Name + ": dev/test", "dev/test badge text was '" + badge.Text + "'");
                Expect(badge.ForeColor.ToArgb() == Theme.RowDone.ToArgb(), "dev/test badge should use RowDone");

                badge.Set(Name, false);
                Expect(badge.Text == "⛔ " + Name + ": production, pushes blocked", "production badge text was '" + badge.Text + "'");
                Expect(badge.ForeColor.ToArgb() == Theme.RowConflict.ToArgb(), "production badge should use RowConflict");
                Expect(badge.Font.Bold, "production badge should be bold");

                badge.Set(null, null);
                Expect(badge.Text == "Not connected", "not-connected badge text was '" + badge.Text + "'");
                Expect(badge.ForeColor.ToArgb() == Theme.Muted.ToArgb(), "not-connected badge should be muted");

                badge.Set(null, false);
                Expect(badge.Text == "Not connected", "not-connected badge ignores the answer");
            }
        }

        private static void Expect(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("Environment check failed: " + message);
            }
        }

        private static List<Button> FindButtons(Control root)
        {
            var found = new List<Button>();
            foreach (Control child in root.Controls)
            {
                var button = child as Button;
                if (button != null)
                {
                    found.Add(button);
                }

                found.AddRange(FindButtons(child));
            }

            return found;
        }

        private static List<ListBox> FindListBoxes(Control root)
        {
            var found = new List<ListBox>();
            foreach (Control child in root.Controls)
            {
                var list = child as ListBox;
                if (list != null)
                {
                    found.Add(list);
                }

                found.AddRange(FindListBoxes(child));
            }

            return found;
        }

        private static Button FindButton(List<Button> buttons, string text)
        {
            foreach (var button in buttons)
            {
                if (button.Text == text)
                {
                    return button;
                }
            }

            return null;
        }

        private static Label FindLabel(Control root, string text)
        {
            foreach (Control child in root.Controls)
            {
                var label = child as Label;
                if (label != null && label.Text == text)
                {
                    return label;
                }

                var nested = FindLabel(child, text);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }
    }
}
