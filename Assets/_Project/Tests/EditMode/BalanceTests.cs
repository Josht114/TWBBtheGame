using System;
using System.Linq;
using NUnit.Framework;
using Oil.Negotiation;
using Oil.Simulation;

namespace Oil.Tests.EditMode
{
    /// <summary>Automated players run 40 weeks on many fields. None may get stuck.</summary>
    public class BalanceTests
    {
        private const int Weeks = 40;
        private const int Seeds = 25;

        /// <summary>Pays promises, surveys by eye and keeps money in reserve.</summary>
        private static void Careful(LandGame game, Random random)
        {
            if (game.State.week == 0) TestLand.WinRanch(game);
            foreach (PromiseState promise in game.State.promises)
                if (promise.dueWeek != PromiseState.AfterFirstWell) game.KeepPromise(promise);
            long owed = game.State.promises.Where(p => p.status == PromiseStatus.Open).Sum(p => p.costCents);
            CapPoorWells(game);
            if (game.State.wells.Count > 0 && game.State.cashCents - owed < LandGame.Cents(2500)) return;
            if (!DrillBest(game)) BuyNext(game);
        }

        /// <summary>Pays everything at once, before earning anything.</summary>
        private static void Eager(LandGame game, Random random)
        {
            if (game.State.week == 0) TestLand.WinRanch(game);
            foreach (PromiseState promise in game.State.promises) game.KeepPromise(promise);
            CapPoorWells(game);
            if (!DrillBest(game)) BuyNext(game);
        }

        /// <summary>Drills with every dollar, breaks every promise.</summary>
        private static void Greedy(LandGame game, Random random)
        {
            if (game.State.week == 0) TestLand.WinRanch(game);
            CapPoorWells(game);
            if (!DrillBest(game)) BuyNext(game);
        }

        /// <summary>Insults people, drills anywhere, never caps a dry well.</summary>
        private static void Careless(LandGame game, Random random)
        {
            foreach (string tract in new[] { "ranch", "farm" })
            {
                PitchSession pitch = TestLand.Pitch(game, tract, true);
                if (pitch == null) continue;
                var all = (Approach[])Enum.GetValues(typeof(Approach));
                while (pitch.Outcome == PitchOutcome.Open)
                    TestLand.Say(pitch, all[random.Next(all.Length)]);
            }
            game.Drill(random.Next(LandMap.Width), random.Next(LandMap.Height));
            if (game.State.week % 5 == 0) game.BuyListed(game.Map.Tracts[random.Next(game.Map.Tracts.Count)]);
        }

        private static void CapPoorWells(LandGame game)
        {
            foreach (WellState well in game.State.wells)
                if (well.lastBarrels > 0 && well.lastBarrels * game.Tuning.oilPriceCents < LandGame.Cents(game.Tuning.wellWeeklyCostDollars))
                    game.Cap(well.x, well.y);
        }

        private static bool DrillBest(LandGame game)
        {
            int bestX = -1, bestY = -1, best = 3000;
            for (int y = 0; y < LandMap.Height; y++)
                for (int x = 0; x < LandMap.Width; x++)
                    if (game.CanDrill(x, y) && game.State.field.BarrelsAt(x, y) > best)
                    {
                        best = game.State.field.BarrelsAt(x, y);
                        bestX = x;
                        bestY = y;
                    }
            return bestX >= 0 && game.Drill(bestX, bestY);
        }

        /// <summary>Buys land only when there is money left to drill it.</summary>
        private static void BuyNext(LandGame game)
        {
            foreach (TractDef tract in game.Map.Tracts)
                if (game.State.cashCents >= LandGame.Cents(tract.askingDollars + game.Tuning.wellCostDollars)
                    && game.BuyListed(tract)) return;
        }

        [TestCase("careful")]
        [TestCase("eager")]
        [TestCase("greedy")]
        [TestCase("careless")]
        public void Player_IsNeverStuck(string style)
        {
            long lowest = long.MaxValue, highest = 0, total = 0, worstDebt = 0;
            double wells = 0, trust = 0, holdout = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                LandGame game = TestLand.NewGame(seed);
                var random = new Random(seed);
                for (int week = 0; week < Weeks; week++)
                {
                    if (style == "careful") Careful(game, random);
                    else if (style == "eager") Eager(game, random);
                    else if (style == "greedy") Greedy(game, random);
                    else Careless(game, random);
                    game.AdvanceWeek();
                    bool canGoOn = game.State.cashCents > 0 && (game.State.wells.Exists(w => !w.capped)
                        || game.State.cashCents >= LandGame.Cents(game.Tuning.wellCostDollars));
                    Assert.IsTrue(canGoOn, $"seed {seed}, week {week}");
                }
                long worth = (game.State.cashCents - game.State.debtCents) / 100;
                lowest = Math.Min(lowest, worth);
                highest = Math.Max(highest, worth);
                total += worth;
                worstDebt = Math.Max(worstDebt, game.State.debtCents / 100);
                wells += game.State.wells.Count;
                trust += game.State.townTrust;
                holdout += 100.0 * game.State.field.UnitsIn(game.Map.Holdout) / game.State.holdoutStartUnits;
            }
            TestContext.WriteLine($"BALANCE {style}: net worth ${lowest:N0} to ${highest:N0}, mean ${total / Seeds:N0}; "
                + $"worst debt ${worstDebt:N0}; wells {wells / Seeds:F1}; trust {trust / Seeds:F0}; holdout left {holdout / Seeds:F0}%");
        }
    }
}
