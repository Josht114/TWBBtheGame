using System;
using System.Collections.Generic;

namespace Oil.Simulation
{
    /// <summary>
    /// Everything the weekly simulation needs to resume. Plain data, saved as-is.
    /// Money is stored in cents so repeated turns never accumulate rounding errors.
    /// </summary>
    [Serializable]
    public class SimulationState
    {
        public int week;
        public long cashCents;
        public int randomSeed;

        /// <summary>False until the player first reaches the oil country.</summary>
        public bool landStarted;
        public long debtCents;
        public int townTrust = 50;
        public int kinship = 60;
        public int contempt = 20;
        /// <summary>How much the church has grown at the player's expense.</summary>
        public int influence = 20;
        /// <summary>The boy cannot help while he is away.</summary>
        public bool sonAway;
        public bool pipelineBuilt;
        public int lastFundWeek = -1;
        /// <summary>Weeks between the last played week and 1927, once the story has jumped there.</summary>
        public int skippedWeeks;
        public int lastAskWeek = -1;
        public int lastDrillWeek = -1;
        public int holdoutCluesGiven;
        public long holdoutStartUnits;

        public OilField field = new OilField();
        public List<WellState> wells = new List<WellState>();
        public List<TractState> tracts = new List<TractState>();
        public List<PromiseState> promises = new List<PromiseState>();

        public void ChangeTrust(int amount) => townTrust = Clamp(townTrust + amount);
        public void ChangeKinship(int amount) => kinship = Clamp(kinship + amount);
        public void ChangeContempt(int amount) => contempt = Clamp(contempt + amount);
        public void ChangeInfluence(int amount) => influence = Clamp(influence + amount);

        private static int Clamp(int value) => Math.Max(0, Math.Min(100, value));
    }

    [Serializable]
    public class WellState
    {
        public int x;
        public int y;
        public bool capped;
        public int lastBarrels;
        public int drilledWeek;
        public int cappedWeek;

        public bool RanIn(int week) => week > drilledWeek && (!capped || week <= cappedWeek);
    }

    [Serializable]
    public class TractState
    {
        public string id;
        public bool owned;
        public bool surveyed;
        public int needsLearned;
        public int failedPitches;
        public int nextPitchWeek;
    }

    public enum PromiseKind { School, Road, Water, Crops, ChurchBonus }

    public enum PromiseStatus { Open, Kept, Broken }

    [Serializable]
    public class PromiseState
    {
        /// <summary>Due week for a promise that is not due until the first well produces.</summary>
        public const int AfterFirstWell = -1;

        public PromiseKind kind;
        public string personId;
        public long costCents;
        public int dueWeek;
        public PromiseStatus status;
    }
}
