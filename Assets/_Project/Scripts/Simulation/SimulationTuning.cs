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
        public int influenceForKeptPromise = -4;
        public int influenceForBrokenPromise = 8;

        /// <summary>Extra land price, in percent, for each point of trust below 50.</summary>
        public int landPricePerDistrust = 2;
        /// <summary>Extra crew cost, in percent, for each point of trust below 50.</summary>
        public int crewCostPerDistrust = 1;
        /// <summary>Below this, nobody will sell to you at any price.</summary>
        public int trustToSell = 20;
        public int fundTownDollars = 500;
        public int trustForFunding = 6;

        /// <summary>The player's half. The partner company pays the rest.</summary>
        public int pipelineDollars = 30000;
        public int weeksTo1927 = 832;
    }
}
