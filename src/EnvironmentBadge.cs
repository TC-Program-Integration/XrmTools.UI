using System.Windows.Forms;

namespace XrmTools.UI
{
    /// <summary>
    /// Toolbar label that shows the safety state of the connected environment: not connected, type not
    /// answered yet, development or test, or production. It sits at the right of the toolbar.
    /// </summary>
    internal class EnvironmentBadge : ToolStripLabel
    {
        private const string DefaultActionPhrase = "pushes and publishes";
        private const string DefaultBlockedVerb = "pushes";
        private const string DefaultChangeHint = "To change the answer, use Settings › Forget environment answers.";
        private const string DefaultTypeLabel = "dev/test";

        private string _actionPhrase;
        private string _blockedVerb;
        private string _changeHint;

        private string _environmentName;
        private bool? _isDevOrTest;
        private string _typeLabel;

        /// <summary>Creates the badge aligned to the right, showing "Not connected".</summary>
        public EnvironmentBadge()
        {
            Alignment = ToolStripItemAlignment.Right;
            ActionPhrase = DefaultActionPhrase;
            BlockedVerb = DefaultBlockedVerb;
            ChangeHint = DefaultChangeHint;
            Set(null, null);
        }

        /// <summary>
        /// Plural noun phrase for the action being guarded, used in every tooltip, for example "pushes and publishes".
        /// Setting it refreshes the current text and tooltip.
        /// </summary>
        public string ActionPhrase
        {
            get { return _actionPhrase; }
            set
            {
                _actionPhrase = value;
                Render();
            }
        }

        /// <summary>Verb shown in the production text, for example "pushes" or "publishes". Setting it refreshes the current text and tooltip.</summary>
        public string BlockedVerb
        {
            get { return _blockedVerb; }
            set
            {
                _blockedVerb = value;
                Render();
            }
        }

        /// <summary>Sentence at the end of the tooltip that says how to change the answer. Empty leaves it out. Setting it refreshes the current tooltip.</summary>
        public string ChangeHint
        {
            get { return _changeHint; }
            set
            {
                _changeHint = value;
                Render();
            }
        }

        /// <summary>Shows the safety state of an environment.</summary>
        /// <param name="environmentName">Friendly name of the connected environment, or null when not connected.</param>
        /// <param name="isDevOrTest">True for development or test, false for production, null when not answered yet.</param>
        public void Set(string environmentName, bool? isDevOrTest)
        {
            Set(environmentName, isDevOrTest, null);
        }

        /// <summary>Shows the safety state of an environment, with its own name for the development or test type.</summary>
        /// <param name="environmentName">Friendly name of the connected environment, or null when not connected.</param>
        /// <param name="isDevOrTest">True for development or test, false for production, null when not answered yet.</param>
        /// <param name="typeLabel">Replaces "dev/test" in the development or test text, for example "dev" or "test". Null or empty keeps "dev/test".</param>
        public void Set(string environmentName, bool? isDevOrTest, string typeLabel)
        {
            _environmentName = environmentName;
            _isDevOrTest = isDevOrTest;
            _typeLabel = typeLabel;
            Render();
        }

        private void Render()
        {
            var phrase = ActionPhrase;

            if (string.IsNullOrWhiteSpace(_environmentName))
            {
                Text = "Not connected";
                ForeColor = Theme.Muted;
                Font = Theme.Font;
                ToolTipText = "No environment is connected. Connect to one to see whether " + phrase + " are allowed there.";
                return;
            }

            if (!_isDevOrTest.HasValue)
            {
                Text = "● " + _environmentName + ": type not set yet";
                ForeColor = Theme.Muted;
                Font = Theme.Font;
                ToolTipText = JoinHint("Not answered yet. Before " + phrase + " are allowed, whether this environment is development or test is asked once and remembered.");
                return;
            }

            if (_isDevOrTest.Value)
            {
                var label = string.IsNullOrWhiteSpace(_typeLabel) ? DefaultTypeLabel : _typeLabel;
                Text = "● " + _environmentName + ": " + label;
                ForeColor = Theme.RowDone;
                Font = Theme.Font;
                ToolTipText = JoinHint("Development or test: " + phrase + " are allowed here.");
                return;
            }

            var verb = string.IsNullOrWhiteSpace(BlockedVerb) ? string.Empty : BlockedVerb + " ";
            Text = Theme.Glyph(Severity.Danger) + " " + _environmentName + ": production, " + verb + "blocked";
            ForeColor = Theme.RowConflict;
            Font = Theme.Bold;
            ToolTipText = JoinHint("Production: " + phrase + " are blocked here, and changes go through solutions.");
        }

        private string JoinHint(string sentence)
        {
            return string.IsNullOrWhiteSpace(ChangeHint) ? sentence : sentence + " " + ChangeHint;
        }
    }
}
