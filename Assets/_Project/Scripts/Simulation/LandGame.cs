using System;

namespace Oil.Simulation
{
    /// <summary>
    /// The rules of the weekly loop. Every change to the simulation goes through here,
    /// so the interface, tests and automated players all play by the same rules.
    /// Commands return false and change nothing when they are not allowed.
    /// </summary>
    public class LandGame
    {
        public SimulationState State { get; }
        public LandMap Map { get; }
        public SimulationTuning Tuning { get; }

        public LandGame(SimulationState state, LandMap map, SimulationTuning tuning)
        {
            State = state;
            Map = map;
            Tuning = tuning;
            if (!state.landStarted) Start();
        }

        public static long Cents(int dollars) => dollars * 100L;

        private void Start()
        {
            State.landStarted = true;
            State.week = 0;
            State.cashCents = Cents(Tuning.startingCashDollars - Tuning.tipCostDollars);
            State.field = OilField.Generate(LandMap.Width, LandMap.Height, Tuning.averageBarrelsPerCell, State.randomSeed);
            State.holdoutStartUnits = State.field.UnitsIn(Map.Holdout);
            foreach (TractDef tract in Map.Tracts) State.tracts.Add(new TractState { id = tract.id });
        }

        public TractState TractState(TractDef tract) => State.tracts.Find(t => t.id == tract.id);

        public WellState WellAt(int x, int y) => State.wells.Find(w => w.x == x && w.y == y);

        // --- Land ---

        public bool CanAskAround => State.lastAskWeek != State.week;

        /// <summary>Learns one of the owner's needs. Neighbours only have time to talk once a week.</summary>
        public bool AskAround(TractDef tract, int needCount)
        {
            TractState tractState = TractState(tract);
            if (!CanAskAround || tractState.owned || tractState.needsLearned >= needCount) return false;
            tractState.needsLearned++;
            State.lastAskWeek = State.week;
            return true;
        }

        public bool Survey(TractDef tract)
        {
            TractState tractState = TractState(tract);
            if (tractState.surveyed || tract.sale == SaleKind.Holdout || !Spend(Cents(Tuning.surveyCostDollars))) return false;
            tractState.surveyed = true;
            return true;
        }

        private int Distrust => Math.Max(0, 50 - State.townTrust);

        /// <summary>People charge more to someone they do not trust.</summary>
        public long ListedPriceCents(TractDef tract) =>
            Cents(tract.askingDollars) * (100 + Distrust * Tuning.landPricePerDistrust) / 100;

        public bool WillSell => State.townTrust >= Tuning.trustToSell;

        public bool BuyListed(TractDef tract) =>
            tract.sale == SaleKind.ListedPrice && WillSell && Acquire(tract, ListedPriceCents(tract));

        public long WellWeeklyCostCents => Cents(Tuning.wellWeeklyCostDollars) * (100 + Distrust * Tuning.crewCostPerDistrust) / 100;

        public bool CanFundTown => State.lastFundWeek != State.week && State.townTrust < 100
            && State.cashCents >= Cents(Tuning.fundTownDollars);

        /// <summary>Buys back a little goodwill, so no reputation is beyond repair.</summary>
        public bool FundTown()
        {
            if (!CanFundTown) return false;
            Spend(Cents(Tuning.fundTownDollars));
            State.lastFundWeek = State.week;
            ChangeTrust(Tuning.trustForFunding);
            return true;
        }

        public bool BuildPipeline()
        {
            if (State.pipelineBuilt || !Spend(Cents(Tuning.pipelineDollars))) return false;
            State.pipelineBuilt = true;
            return true;
        }

        /// <summary>Jumps to 1927 while the company goes on pumping.</summary>
        public void SkipTo1927()
        {
            if (State.skippedWeeks > 0) return;
            State.field.SkipYears(Tuning.weeksTo1927, State.wells, Map.Holdout, Tuning);
            State.skippedWeeks = Tuning.weeksTo1927;
        }

        /// <summary>Transfers land once a price is agreed, by listing or by pitch.</summary>
        public bool Acquire(TractDef tract, long priceCents)
        {
            TractState tractState = TractState(tract);
            if (tractState.owned || tract.sale == SaleKind.Holdout || !Spend(priceCents)) return false;
            tractState.owned = true;
            tractState.surveyed = true;
            return true;
        }

        public bool CanPitch(TractDef tract)
        {
            TractState tractState = TractState(tract);
            return tract.sale == SaleKind.Pitch && !tractState.owned && State.week >= tractState.nextPitchWeek;
        }

        public void PitchFailed(TractDef tract)
        {
            TractState tractState = TractState(tract);
            tractState.failedPitches++;
            tractState.nextPitchWeek = State.week + Tuning.pitchCooldownWeeks;
        }

        // --- Wells ---

        /// <summary>There is one rig, and each well keeps it busy for a week.</summary>
        public bool RigFree => State.lastDrillWeek != State.week;

        public bool CanDrill(int x, int y)
        {
            TractDef tract = Map.At(x, y);
            return tract != null && TractState(tract).owned && WellAt(x, y) == null
                && RigFree && State.cashCents >= Cents(Tuning.wellCostDollars);
        }

        public bool Drill(int x, int y)
        {
            if (!CanDrill(x, y)) return false;
            Spend(Cents(Tuning.wellCostDollars));
            State.lastDrillWeek = State.week;
            State.wells.Add(new WellState { x = x, y = y, drilledWeek = State.week });
            return true;
        }

        /// <summary>Stops a well for good, ending its running cost.</summary>
        public bool Cap(int x, int y)
        {
            WellState well = WellAt(x, y);
            if (well == null || well.capped) return false;
            well.capped = true;
            well.cappedWeek = State.week;
            well.lastBarrels = 0;
            return true;
        }

        // --- Promises ---

        public void AddPromise(PromiseKind kind, string personId, long costCents)
        {
            bool waitsForWell = kind == PromiseKind.ChurchBonus && !HasProduced;
            int weeks = kind == PromiseKind.ChurchBonus ? Tuning.churchBonusWeeks : Tuning.promiseWeeks;
            State.promises.Add(new PromiseState
            {
                kind = kind,
                personId = personId,
                costCents = costCents,
                dueWeek = waitsForWell ? PromiseState.AfterFirstWell : State.week + weeks
            });
        }

        public bool KeepPromise(PromiseState promise)
        {
            if (promise.status != PromiseStatus.Open || !Spend(promise.costCents)) return false;
            promise.status = PromiseStatus.Kept;
            ChangeTrust(Tuning.trustForKeptPromise);
            State.ChangeInfluence(Tuning.influenceForKeptPromise);
            return true;
        }

        // --- Relationships ---

        public void ChangeTrust(int amount) => State.ChangeTrust(amount);
        public void ChangeKinship(int amount) => State.ChangeKinship(amount);
        public void ChangeContempt(int amount) => State.ChangeContempt(amount);

        // --- Time ---

        private bool HasProduced => State.wells.Exists(w => w.lastBarrels > 0 || w.capped);

        /// <summary>One week, always in this order: extract, flow, sell, pay, promises, land events.</summary>
        public WeekReport AdvanceWeek()
        {
            bool hadProduced = HasProduced;
            State.week++;
            var report = new WeekReport { week = State.week };

            long unitsSold = 0;
            int running = 0;
            foreach (WellState well in State.wells)
            {
                if (well.capped) continue;
                int extracted = State.field.Extract(well.x, well.y, Tuning);
                well.lastBarrels = extracted / OilField.UnitsPerBarrel;
                unitsSold += extracted;
                running++;
            }
            State.field.Flow(Tuning.flowPercent);

            report.barrels = (int)(unitsSold / OilField.UnitsPerBarrel);
            report.incomeCents = unitsSold * Tuning.oilPriceCents / OilField.UnitsPerBarrel;
            report.costCents = running * WellWeeklyCostCents;
            State.cashCents += report.incomeCents - report.costCents;

            SettleDebt(report);
            if (!hadProduced && HasProduced) StartBonusClock(report);
            BreakOverduePromises(report);
            GiveHoldoutClues(report);
            return report;
        }

        private void SettleDebt(WeekReport report)
        {
            if (State.debtCents > 0 && State.cashCents > 0)
            {
                long share = report.incomeCents * Tuning.loanIncomePercent / 100;
                report.repaidCents = Math.Min(Math.Min(share, State.debtCents), State.cashCents);
                State.debtCents -= report.repaidCents;
                State.cashCents -= report.repaidCents;
            }
            // Running out of money is never the end of the game, only expensive. That includes
            // having no working well and too little left to drill one.
            bool working = State.wells.Exists(w => !w.capped);
            while (State.cashCents <= 0 || (!working && State.cashCents < Cents(Tuning.wellCostDollars)))
            {
                State.cashCents += Cents(Tuning.loanDollars);
                State.debtCents += Cents(Tuning.loanRepayDollars);
                report.Add(WeekEventKind.LoanTaken);
            }
        }

        private void StartBonusClock(WeekReport report)
        {
            foreach (PromiseState promise in State.promises)
            {
                if (promise.status != PromiseStatus.Open || promise.dueWeek != PromiseState.AfterFirstWell) continue;
                promise.dueWeek = State.week + Tuning.churchBonusWeeks;
                report.Add(WeekEventKind.BonusNowDue, promise);
            }
        }

        private void BreakOverduePromises(WeekReport report)
        {
            foreach (PromiseState promise in State.promises)
            {
                if (promise.status != PromiseStatus.Open || promise.dueWeek == PromiseState.AfterFirstWell
                    || State.week <= promise.dueWeek) continue;
                promise.status = PromiseStatus.Broken;
                ChangeTrust(Tuning.trustForBrokenPromise);
                State.ChangeInfluence(Tuning.influenceForBrokenPromise);
                report.Add(WeekEventKind.PromiseBroken, promise);
            }
        }

        // Hints that the holdout's land is draining. The map itself never says so.
        private void GiveHoldoutClues(WeekReport report)
        {
            long percent = State.field.UnitsIn(Map.Holdout) * 100 / State.holdoutStartUnits;
            if (State.holdoutCluesGiven == 0 && percent < 80)
            {
                State.holdoutCluesGiven = 1;
                report.Add(WeekEventKind.HoldoutSeepDry);
            }
            else if (State.holdoutCluesGiven == 1 && percent < 55)
            {
                State.holdoutCluesGiven = 2;
                report.Add(WeekEventKind.HoldoutPoolGone);
            }
        }

        private bool Spend(long cents)
        {
            if (State.cashCents < cents) return false;
            State.cashCents -= cents;
            return true;
        }
    }
}
