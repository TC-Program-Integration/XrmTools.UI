using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using XrmTools.UI;
using XrmTools.UI.Diff;

namespace UiKitChecks
{
    /// <summary>Console checks for the shared dialogs: they build, hold their content and validate input.</summary>
    internal static class DialogChecks
    {
        /// <summary>Runs every dialog check and throws on the first failure</summary>
        public static void Run()
        {
            ConstructEveryDialog();
            TextOutputHoldsText();
            LineDiffFindsChangedLines();
            ConfirmListShowsEveryItem();
            InputValidationBlocksOk();
        }

        private static void Expect(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("DialogChecks: " + message);
            }
        }

        /// <summary>Finds the first control of a type anywhere under the root</summary>
        private static T Find<T>(Control root) where T : Control
        {
            foreach (Control child in root.Controls)
            {
                var match = child as T;
                if (match != null)
                {
                    return match;
                }

                var nested = Find<T>(child);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static void ConstructEveryDialog()
        {
            var comparisons = new List<Comparison> { new Comparison("Tab", "- old   + new", "a\nb", "a\nc") };

            using (new TextOutputDialog("Title", "Intro", "text")) { }
            using (new TextOutputDialog("Title", "Intro", "text", false)) { }
            using (new CompareForm("Name", comparisons)) { }
            using (new CompareForm("Name", comparisons, new CompareOptions())) { }
            using (new HelpForm("Help", new[] { new KeyValuePair<string, string>("Topic", "## Heading\n- item **bold** [link](https://example.com)") })) { }
            using (new ConfirmListDialog("Confirm", "Message", new[] { "a" }, "Push", "Careful")) { }
            using (new InputDialog("Input", "Label", "Hint", "", null, InputBrowse.None)) { }
            using (new InputDialog("Input", "Label", "Hint", "", null, InputBrowse.Folder)) { }
        }

        private static void TextOutputHoldsText()
        {
            const string text = "first line\nsecond line";
            using (var dialog = new TextOutputDialog("Title", "Intro", text))
            {
                var box = Find<TextBox>(dialog);
                Expect(box != null, "TextOutputDialog has no TextBox");
                Expect(box.ReadOnly, "TextOutputDialog TextBox should be read-only");
                Expect(box.Text.Replace("\r\n", "\n") == text, "TextOutputDialog TextBox should hold the text");
            }
        }

        private static void LineDiffFindsChangedLines()
        {
            var diff = LineDiff.Compute("a\nb\nc", "a\nB\nc");
            Expect(diff != null, "LineDiff returned null for small texts");

            var removed = diff.Where(l => l.Kind == DiffKind.Removed).Select(l => l.Text).ToList();
            var added = diff.Where(l => l.Kind == DiffKind.Added).Select(l => l.Text).ToList();
            Expect(removed.Count == 1 && removed[0] == "b", "LineDiff should report b as removed");
            Expect(added.Count == 1 && added[0] == "B", "LineDiff should report B as added");

            var same = LineDiff.Compute("x\ny", "x\r\ny\r\n");
            Expect(same.All(l => l.Kind == DiffKind.Same), "LineDiff should ignore line endings");
        }

        private static void ConfirmListShowsEveryItem()
        {
            var items = Enumerable.Range(1, 40).Select(i => "Component " + i).ToList();
            using (var dialog = new ConfirmListDialog("Push", "Push 40 components?", items, "Push 40 components", "Warning text"))
            {
                var list = Find<ListBox>(dialog);
                Expect(list != null, "ConfirmListDialog has no ListBox");
                Expect(list.Items.Count == 40, "ConfirmListDialog should list 40 of 40 items, got " + list.Items.Count);

                var count = dialog.Controls.Find("lblCount", true);
                Expect(count.Length == 1 && count[0].Text == "40 items", "ConfirmListDialog count label should read 40 items");
            }
        }

        private static void InputValidationBlocksOk()
        {
            Func<string, string> mustBeOk = v => v == "ok" ? null : "Must be ok";
            using (var dialog = new InputDialog("Input", "Label", "Hint", "bad", mustBeOk, InputBrowse.None))
            {
                var box = Find<TextBox>(dialog);
                var ok = dialog.Controls.Find("btnOk", true)[0] as Button;
                var error = dialog.Controls.Find("lblError", true)[0];

                Expect(box != null && ok != null, "InputDialog should have a TextBox and an OK button");
                Expect(!ok.Enabled, "OK should be blocked for an invalid initial value");
                Expect(error.Text == "Must be ok", "InputDialog should show the validation error");

                box.Text = "ok";
                Expect(ok.Enabled, "OK should be enabled for a valid value");
                Expect(error.Text.Length == 0, "Error text should clear for a valid value");

                box.Text = "nope";
                Expect(!ok.Enabled, "OK should be blocked again when the value becomes invalid");
            }
        }
    }
}
