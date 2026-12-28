using System;

namespace Oil.Simulation
{
    /// <summary>Every balance number in the weekly loop. Edited in the Inspector on the land asset.</summary>
    [Serializable]
    public class SimulationTuning
    {
        public int startingCashDollars = 10000;
        public int tipCostDollars = 500;

        public int averageBarrelsPerCell = 5000;
        public int maxBarrelsPerWellWeek = 700;
        public int maxExtractPercent = 70;
        public int flowPercent = 5;

        public int wellCostDollars = 1500;
        public int wellWeeklyCostDollars = 60;
        public int oilPriceCents = 50;
        public int surveyCostDollars = 50;

        public int churchBonusDollars = 5000;
        public int churchBonusWeeks = 6;
        public int promiseWeeks = 12;
        public int pitchCooldownWeeks = 4;

        public int loanDollars = 2000;
        public int loanRepayDollars = 2600;
        public int loanIncomePercent = 25;

        public int trustForKeptPromise = 8;
        public int trustForBrokenPromise = -15;
    }
}
