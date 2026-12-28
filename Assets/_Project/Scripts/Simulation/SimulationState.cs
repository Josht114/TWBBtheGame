using System;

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
    }
}
