using System;
using System.Collections.Generic;
using Ink.Runtime;
using Oil.Core;
using Oil.Simulation;

namespace Oil.Narrative
{
    public enum StepKind { Line, Choices, Command, End }

    public struct StoryStep
    {
        public StepKind kind;
        /// <summary>Name-table id of the speaker, or null for narration.</summary>
        public string speaker;
        public string text;
        public StageCommand command;
    }

    public struct StoryChoice
    {
        public string text;
        /// <summary>Shown struck through: something he can no longer bring himself to say.</summary>
        public bool locked;
    }

    /// <summary>
    /// Plays one chapter's ink story a step at a time. Applies changes to relationships and
    /// flags itself, so a chapter plays the same with or without a stage in front of it.
    /// </summary>
    public class StoryRunner
    {
        private const string LockedMark = "LOCKED";

        private readonly Story story;
        private readonly SaveData data;
        private readonly HashSet<string> speakers = new HashSet<string>();

        /// <summary>Ink's state just before the latest step. Saving it replays that step on load.</summary>
        public string Checkpoint { get; private set; }

        /// <summary>Ink's state now, for picking the story up after the latest step.</summary>
        public string StateNow => story.state.ToJson();

        /// <summary>Mistakes in the most recent physical task. Ink reads it as slips().</summary>
        public int Slips { get; set; }

        public IReadOnlyList<StoryChoice> Choices { get; private set; } = Array.Empty<StoryChoice>();

        public StoryRunner(string json, SaveData data, NameTable names, Func<bool> skipIntense)
        {
            this.data = data;
            story = new Story(json);
            story.onError += (message, type) =>
            {
                if (type == Ink.ErrorType.Error) throw new InvalidOperationException(message);
            };
            Bind(skipIntense);
            if (!string.IsNullOrEmpty(data.storyState)) story.state.LoadJson(data.storyState);
            foreach (NameTable.Entry entry in names.Entries)
            {
                string variable = InkName(entry.id);
                speakers.Add(variable);
                if (story.variablesState.GlobalVariableExistsWithName(variable))
                    story.variablesState[variable] = entry.displayName;
            }
        }

        public static string InkName(string id) => id.Replace('-', '_');

        public StoryStep Next()
        {
            while (story.canContinue)
            {
                Checkpoint = story.state.ToJson();
                string line = story.Continue().Trim();
                if (line.Length == 0) continue;
                if (StageCommand.TryParse(line, out StageCommand command))
                {
                    if (ApplyEffect(command)) continue;
                    return new StoryStep { kind = StepKind.Command, command = command };
                }
                return SplitSpeaker(line);
            }
            if (story.currentChoices.Count == 0) return new StoryStep { kind = StepKind.End };

            var choices = new List<StoryChoice>();
            foreach (Choice choice in story.currentChoices)
            {
                string text = choice.text.Trim();
                bool locked = text.StartsWith(LockedMark, StringComparison.Ordinal);
                choices.Add(new StoryChoice { text = locked ? text.Substring(LockedMark.Length).Trim() : text, locked = locked });
            }
            Choices = choices;
            return new StoryStep { kind = StepKind.Choices };
        }

        public void Choose(int index)
        {
            if (Choices[index].locked) throw new InvalidOperationException("That choice is locked.");
            Choices = Array.Empty<StoryChoice>();
            story.ChooseChoiceIndex(index);
        }

        private StoryStep SplitSpeaker(string line)
        {
            int colon = line.IndexOf(':');
            if (colon > 0 && speakers.Contains(line.Substring(0, colon)))
                return new StoryStep { kind = StepKind.Line, speaker = line.Substring(0, colon).Replace('_', '-'), text = line.Substring(colon + 1).Trim() };
            return new StoryStep { kind = StepKind.Line, text = line };
        }

        private bool ApplyEffect(StageCommand command)
        {
            SimulationState sim = data.simulation;
            switch (command.Verb)
            {
                case "kinship": sim.ChangeKinship((int)command.Number(0)); return true;
                case "contempt": sim.ChangeContempt((int)command.Number(0)); return true;
                case "trust": sim.ChangeTrust((int)command.Number(0)); return true;
                case "influence": sim.ChangeInfluence((int)command.Number(0)); return true;
                case "son": sim.sonAway = command.Arg(0) == "away"; return true;
                case "flag":
                    if (!data.storyFlags.Contains(command.Arg(0))) data.storyFlags.Add(command.Arg(0));
                    return true;
                default: return false;
            }
        }

        // Read-only, so ink may safely look ahead through them.
        private void Bind(Func<bool> skipIntense)
        {
            story.BindExternalFunction("has", (string flag) => data.storyFlags.Contains(flag), true);
            story.BindExternalFunction("kinship", () => data.simulation.kinship, true);
            story.BindExternalFunction("contempt", () => data.simulation.contempt, true);
            story.BindExternalFunction("trust", () => data.simulation.townTrust, true);
            story.BindExternalFunction("influence", () => data.simulation.influence, true);
            story.BindExternalFunction("wells", () => data.simulation.wells.Count, true);
            story.BindExternalFunction("skip", () => skipIntense(), true);
            story.BindExternalFunction("slips", () => Slips, true);
            story.BindExternalFunction("kept", (string kind) => data.simulation.promises.Exists(
                p => p.status == PromiseStatus.Kept && p.kind.ToString() == kind), true);
            story.BindExternalFunction("promised", (string kind) => data.simulation.promises.Exists(
                p => p.kind.ToString() == kind), true);
        }
    }
}
