using System.Collections.Generic;
using System.Text;

namespace Strawhenge.Navigation.Unity.Editor.Tools.CharacterSetup
{
    // What CharacterSetupGenerator added, what was already there and kept, and anything it left as it was.
    sealed class CharacterSetupResult
    {
        readonly List<string> _added = new();
        readonly List<string> _kept = new();
        readonly List<string> _notes = new();

        public IReadOnlyList<string> Added => _added;

        public IReadOnlyList<string> Kept => _kept;

        public IReadOnlyList<string> Notes => _notes;

        internal void Add(string item) => _added.Add(item);

        internal void Keep(string item) => _kept.Add(item);

        internal void Note(string note) => _notes.Add(note);

        // For the wizard: a list under each heading, leaving out empty ones.
        internal string Describe(string addedHeading, string keptHeading)
        {
            var text = new StringBuilder();

            if (_added.Count == 0)
                text.AppendLine("Nothing to add: the character is set up.").AppendLine();

            AppendList(text, addedHeading, _added);
            AppendList(text, keptHeading, _kept);
            AppendList(text, "Left as they were:", _notes);
            return text.ToString().TrimEnd();
        }

        static void AppendList(StringBuilder text, string heading, List<string> items)
        {
            if (items.Count == 0)
                return;

            text.AppendLine(heading);

            foreach (var item in items)
                text.AppendLine($"  - {item}");

            text.AppendLine();
        }
    }
}
