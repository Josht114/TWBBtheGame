using System;
using System.Collections.Generic;
using Oil.Simulation;

namespace Oil.Core
{
    /// <summary>The saved game. Holds state only, never references to scene objects.</summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>Raise this when the format changes, and upgrade old saves in SaveService.</summary>
        public const int CurrentVersion = 3;

        public int version = CurrentVersion;
        public string chapterId;
        public SimulationState simulation = new SimulationState();
        public List<string> storyFlags = new List<string>();

        /// <summary>Where the chapter's story has got to. Empty at the start of a chapter.</summary>
        public string storyState = "";
        /// <summary>What the story is waiting for on the land map. Empty while in a story scene.</summary>
        public string landGoal = "";
        public string landObjective = "";
        public int landGoalStartWeek;
    }
}
