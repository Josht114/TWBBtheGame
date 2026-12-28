using System;
using System.Collections.Generic;

namespace Oil.Simulation
{
    /// <summary>What the story waits for on the land map, such as <c>own=2 wells=4 weeks=6</c>.</summary>
    public class LandGoal
    {
        private readonly List<KeyValuePair<string, int>> parts = new List<KeyValuePair<string, int>>();

        public static LandGoal Parse(string text)
        {
            var goal = new LandGoal();
            foreach (string part in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pair = part.Split('=');
                if (pair.Length != 2 || !int.TryParse(pair[1], out int amount)
                    || Array.IndexOf(new[] { "own", "wells", "weeks", "pipeline" }, pair[0]) < 0)
                    throw new FormatException($"Bad land goal '{part}'.");
                goal.parts.Add(new KeyValuePair<string, int>(pair[0], amount));
            }
            return goal;
        }

        public bool Wants(string kind) => parts.Exists(p => p.Key == kind);

        public bool IsMet(LandGame game, int startWeek) =>
            parts.TrueForAll(part => Current(game, startWeek, part.Key) >= part.Value);

        public string Progress(LandGame game, int startWeek)
        {
            var words = new List<string>();
            foreach (KeyValuePair<string, int> part in parts)
            {
                int now = Math.Min(part.Value, Current(game, startWeek, part.Key));
                string label = part.Key == "own" ? "properties" : part.Key;
                words.Add(part.Key == "pipeline" ? (now > 0 ? "pipeline built" : "pipeline not built") : $"{label} {now}/{part.Value}");
            }
            return string.Join(", ", words);
        }

        private static int Current(LandGame game, int startWeek, string kind)
        {
            switch (kind)
            {
                case "own": return game.State.tracts.FindAll(t => t.owned).Count;
                case "wells": return game.State.wells.Count;
                case "weeks": return game.State.week - startWeek;
                default: return game.State.pipelineBuilt ? 1 : 0;
            }
        }
    }
}
