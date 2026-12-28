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
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public string chapterId;
        public SimulationState simulation = new SimulationState();
        public List<string> storyFlags = new List<string>();
    }
}
