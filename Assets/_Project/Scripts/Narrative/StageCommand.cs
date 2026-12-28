using System;
using System.Collections.Generic;
using System.Globalization;

namespace Oil.Narrative
{
    /// <summary>
    /// A stage direction written in an ink file: <c>>>> verb arg arg "text"</c>.
    /// Ink decides what happens; the stage decides how it looks.
    /// </summary>
    public class StageCommand
    {
        public const string Prefix = ">>>";

        public string Verb { get; private set; }
        public IReadOnlyList<string> Args { get; private set; }
        /// <summary>The quoted part, or null if there was none.</summary>
        public string Text { get; private set; }

        public static bool TryParse(string line, out StageCommand command)
        {
            command = null;
            if (!line.StartsWith(Prefix, StringComparison.Ordinal)) return false;
            string body = line.Substring(Prefix.Length).Trim();
            string text = null;
            int quote = body.IndexOf('"');
            if (quote >= 0)
            {
                int end = body.LastIndexOf('"');
                if (end <= quote) throw new FormatException($"Unclosed quote: {line}");
                text = body.Substring(quote + 1, end - quote - 1);
                body = body.Substring(0, quote);
            }
            string[] words = body.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) throw new FormatException($"Empty stage direction: {line}");
            command = new StageCommand
            {
                Verb = words[0],
                Args = new ArraySegment<string>(words, 1, words.Length - 1),
                Text = text
            };
            return true;
        }

        public string Arg(int index) => index < Args.Count
            ? Args[index]
            : throw new FormatException($"'{Verb}' needs at least {index + 1} argument(s).");

        public float Number(int index) => float.Parse(Arg(index), CultureInfo.InvariantCulture);
    }
}
