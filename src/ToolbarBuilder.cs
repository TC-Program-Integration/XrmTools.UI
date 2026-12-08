using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>Fluent builder that gives a ToolStrip the shared XrmTools toolbar style.</summary>
    internal class ToolbarBuilder
    {
        private readonly ToolStrip strip;
        private readonly List<ShortcutEntry> shortcuts = new List<ShortcutEntry>();
        private int groupCount;
        private bool rightAligned;

        /// <summary>Styles the strip: hidden grip, shared padding and font.</summary>
        /// <param name="strip">Strip to fill.</param>
        public ToolbarBuilder(ToolStrip strip)
        {
            if (strip == null)
            {
                throw new ArgumentNullException("strip");
            }

            this.strip = strip;
            strip.GripStyle = ToolStripGripStyle.Hidden;
            strip.Padding = new Padding(4, 2, 4, 2);
            strip.Font = Theme.Font;
        }

        /// <summary>Adds a separator (not before the first group) and a bold numbered heading.</summary>
        /// <param name="heading">Heading text, for example "1  Get the plan".</param>
        public ToolbarBuilder Group(string heading)
        {
            if (groupCount > 0)
            {
                Put(new ToolStripSeparator());
            }

            groupCount++;
            Put(new ToolStripLabel(heading ?? string.Empty) { Font = Theme.Bold, ForeColor = Theme.HeadingColor });
            return this;
        }

        /// <summary>Adds a push button. The shortcut is shown in the tooltip and handled by TryHandleShortcut.</summary>
        /// <param name="text">Button text, starting with a verb.</param>
        /// <param name="tooltip">Tooltip. Required.</param>
        /// <param name="onClick">Action to run on click or shortcut.</param>
        /// <param name="shortcut">Optional shortcut key.</param>
        /// <param name="primary">True to use the bold font.</param>
        public ToolStripButton Button(string text, string tooltip, Action onClick, Keys shortcut = Keys.None, bool primary = false)
        {
            var button = new ToolStripButton(text ?? string.Empty)
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                ToolTipText = Tip(tooltip, shortcut)
            };

            if (primary)
            {
                button.Font = Theme.Bold;
            }

            if (onClick != null)
            {
                button.Click += (s, e) => onClick();
            }

            if (shortcut != Keys.None)
            {
                shortcuts.Add(new ShortcutEntry(shortcut, button, onClick));
            }

            return Put(button);
        }

        /// <summary>Adds a check button that reports its state on each click.</summary>
        /// <param name="text">Button text.</param>
        /// <param name="tooltip">Tooltip. Required.</param>
        /// <param name="initial">Initial checked state.</param>
        /// <param name="changed">Receives the new checked state.</param>
        public ToolStripButton Toggle(string text, string tooltip, bool initial, Action<bool> changed)
        {
            var button = new ToolStripButton(text ?? string.Empty)
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                CheckOnClick = true,
                Checked = initial,
                ToolTipText = Tip(tooltip, Keys.None)
            };

            if (changed != null)
            {
                button.Click += (s, e) => changed(button.Checked);
            }

            return Put(button);
        }

        /// <summary>Adds a drop-down button. Add items with MenuItem.</summary>
        /// <param name="text">Button text.</param>
        /// <param name="tooltip">Tooltip. Required.</param>
        public ToolStripDropDownButton DropDown(string text, string tooltip)
        {
            return Put(new ToolStripDropDownButton(text ?? string.Empty)
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                ToolTipText = Tip(tooltip, Keys.None)
            });
        }

        /// <summary>Adds an item with a tooltip to a drop-down.</summary>
        /// <param name="parent">Drop-down that receives the item.</param>
        /// <param name="text">Item text.</param>
        /// <param name="tooltip">Tooltip. Required.</param>
        /// <param name="onClick">Action to run on click.</param>
        public ToolStripMenuItem MenuItem(ToolStripDropDownItem parent, string text, string tooltip, Action onClick)
        {
            if (parent == null)
            {
                throw new ArgumentNullException("parent");
            }

            var item = new ToolStripMenuItem(text ?? string.Empty) { ToolTipText = Tip(tooltip, Keys.None) };
            if (onClick != null)
            {
                item.Click += (s, e) => onClick();
            }

            parent.DropDownItems.Add(item);
            return item;
        }

        /// <summary>Adds a custom item, such as a ToolStripTextBox, and applies the current alignment.</summary>
        /// <param name="item">Item to add.</param>
        public T Add<T>(T item) where T : ToolStripItem
        {
            return Put(item);
        }

        /// <summary>Adds the right-aligned Help button. Its shortcut is F1.</summary>
        /// <param name="onClick">Action to open the help.</param>
        public ToolStripButton Help(Action onClick)
        {
            var button = Button("Help", "How this tool works", onClick, Keys.F1);
            button.Alignment = ToolStripItemAlignment.Right;
            return button;
        }

        /// <summary>Makes items added after this call right-aligned.</summary>
        public ToolbarBuilder Right()
        {
            rightAligned = true;
            return this;
        }

        /// <summary>Runs the enabled button bound to the key and returns true. Returns false otherwise.</summary>
        /// <param name="keyData">Key data from ProcessCmdKey.</param>
        public bool TryHandleShortcut(Keys keyData)
        {
            foreach (var entry in shortcuts)
            {
                if (entry.Shortcut != keyData)
                {
                    continue;
                }

                if (!entry.Item.Enabled || entry.Action == null)
                {
                    return false;
                }

                entry.Action();
                return true;
            }

            return false;
        }

        private T Put<T>(T item) where T : ToolStripItem
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            if (rightAligned)
            {
                item.Alignment = ToolStripItemAlignment.Right;
            }

            strip.Items.Add(item);
            return item;
        }

        private static string Tip(string tooltip, Keys shortcut)
        {
            if (string.IsNullOrWhiteSpace(tooltip))
            {
                throw new ArgumentException("Every toolbar item needs a tooltip.", "tooltip");
            }

            return shortcut == Keys.None ? tooltip : tooltip + " (" + KeyName(shortcut) + ")";
        }

        /// <summary>Readable key name such as "F5" or "Ctrl+S".</summary>
        /// <param name="keys">Key with optional modifiers.</param>
        private static string KeyName(Keys keys)
        {
            var parts = new List<string>();
            if ((keys & Keys.Control) != 0)
            {
                parts.Add("Ctrl");
            }

            if ((keys & Keys.Alt) != 0)
            {
                parts.Add("Alt");
            }

            if ((keys & Keys.Shift) != 0)
            {
                parts.Add("Shift");
            }

            var key = keys & Keys.KeyCode;
            string name;
            if (key >= Keys.D0 && key <= Keys.D9)
            {
                name = ((int)key - (int)Keys.D0).ToString();
            }
            else if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
            {
                name = "Num " + ((int)key - (int)Keys.NumPad0);
            }
            else
            {
                name = key.ToString();
            }

            parts.Add(name);
            return string.Join("+", parts);
        }

        private struct ShortcutEntry
        {
            public readonly Keys Shortcut;
            public readonly ToolStripItem Item;
            public readonly Action Action;

            public ShortcutEntry(Keys shortcut, ToolStripItem item, Action action)
            {
                Shortcut = shortcut;
                Item = item;
                Action = action;
            }
        }
    }
}
