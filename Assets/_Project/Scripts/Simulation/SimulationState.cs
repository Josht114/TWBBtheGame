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
        public int lastAskWeek = -1;
        public int lastDrillWeek = -1;
        public int holdoutCluesGiven;
        public long holdoutStartUnits;

        public OilField field = new OilField();
        public List<WellState> wells = new List<WellState>();
        public List<TractState> tracts = new List<TractState>();
        public List<PromiseState> promises = new List<PromiseState>();
    }

    [Serializable]
    public class WellState
    {
        public int x;
        public int y;
        public bool capped;
        public int lastBarrels;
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
