using System.Linq;
using NUnit.Framework;
using Oil.Core;
using Oil.Simulation;
using UnityEngine;

namespace Oil.Tests.EditMode
{
    public class LandGameTests
    {
        private LandGame game;

        [SetUp]
        public void SetUp() => game = TestLand.NewGame();

        [Test]
        public void Opening_LeavesTheBonusJustOutOfReach()
        {
            TestLand.WinRanch(game);
            Assert.IsTrue(game.Drill(9, 6));
            Assert.AreEqual(LandGame.Cents(4300), game.State.cashCents);
            Assert.Less(game.State.cashCents, LandGame.Cents(game.Tuning.churchBonusDollars));
        }

        [Test]
        public void Drilling_NeedsOwnedEmptyLand()
        {
            Assert.IsFalse(game.Drill(9, 6), "not owned");
            Assert.IsFalse(game.Drill(-1, 0), "off the map");
            TestLand.WinRanch(game);
            Assert.IsTrue(game.Drill(9, 6));
            Assert.IsFalse(game.Drill(9, 6), "already drilled");
        }

        [Test]
        public void Holdout_CannotBeBoughtOrSurveyed()
        {
            Assert.IsFalse(game.BuyListed(game.Map.Holdout));
            Assert.IsFalse(game.Acquire(game.Map.Holdout, 0));
            Assert.IsFalse(game.Survey(game.Map.Holdout));
        }

        [Test]
        public void RefusedPurchase_ChangesNothing()
        {
            game.State.cashCents = 100;
            Assert.IsFalse(game.BuyListed(game.Map.Get("west")));
            Assert.AreEqual(100, game.State.cashCents);
            Assert.IsFalse(game.TractState(game.Map.Get("west")).owned);
        }

        [Test]
        public void ChurchBonus_FallsDueOnlyAfterTheFirstWell()
        {
            TestLand.WinRanch(game);
            PromiseState bonus = game.State.promises.Single(p => p.kind == PromiseKind.ChurchBonus);
            game.AdvanceWeek();
            Assert.AreEqual(PromiseState.AfterFirstWell, bonus.dueWeek);
            game.Drill(9, 6);
            WeekReport report = game.AdvanceWeek();
            Assert.AreEqual(game.State.week + game.Tuning.churchBonusWeeks, bonus.dueWeek);
            Assert.IsTrue(report.events.Any(e => e.kind == WeekEventKind.BonusNowDue));
        }

        [Test]
        public void Promises_CanBeKeptThroughTheDueWeekAndBreakAfterIt()
        {
            game.AddPromise(PromiseKind.Road, "farmer", LandGame.Cents(500));
            game.AddPromise(PromiseKind.School, "farmer", LandGame.Cents(800));
            for (int i = 0; i < game.Tuning.promiseWeeks; i++) game.AdvanceWeek();
            Assert.IsTrue(game.State.promises.All(p => p.status == PromiseStatus.Open));

            int trust = game.State.townTrust;
            Assert.IsTrue(game.KeepPromise(game.State.promises[0]));
            Assert.AreEqual(trust + game.Tuning.trustForKeptPromise, game.State.townTrust);
            game.AdvanceWeek();
            Assert.AreEqual(PromiseStatus.Kept, game.State.promises[0].status);
            Assert.AreEqual(PromiseStatus.Broken, game.State.promises[1].status);
            Assert.IsFalse(game.KeepPromise(game.State.promises[1]), "too late");
        }

        [Test]
        public void RunningOutOfMoney_BringsALoanNotAnEnding()
        {
            TestLand.WinRanch(game);
            game.Drill(9, 6);
            game.State.cashCents = 0;
            game.State.field = OilField.Uniform(LandMap.Width, LandMap.Height, 0);
            WeekReport report = game.AdvanceWeek();
            Assert.IsTrue(report.events.Any(e => e.kind == WeekEventKind.LoanTaken));
            Assert.Greater(game.State.cashCents, 0);
            Assert.AreEqual(LandGame.Cents(game.Tuning.loanRepayDollars), game.State.debtCents);
        }

        [Test]
        public void NoWellAndTooLittleToDrill_BringsALoan()
        {
            TestLand.WinRanch(game);
            game.State.cashCents = LandGame.Cents(100);
            game.AdvanceWeek();
            Assert.IsTrue(game.CanDrill(9, 6));
            Assert.Greater(game.State.debtCents, 0);
        }

        [Test]
        public void OneRig_DrillsOneWellAWeek()
        {
            TestLand.WinRanch(game);
            Assert.IsTrue(game.Drill(9, 6));
            Assert.IsFalse(game.Drill(9, 7));
            game.AdvanceWeek();
            Assert.IsTrue(game.Drill(9, 7));
        }

        [Test]
        public void FirstWell_PaysForItselfInAboutSixWeeks()
        {
            TestLand.WinRanch(game);
            long before = game.State.cashCents;
            game.State.field = OilField.Uniform(LandMap.Width, LandMap.Height, 5000);
            game.Drill(9, 6);
            int weeks = 0;
            while (game.State.cashCents < before && weeks < 50) { game.AdvanceWeek(); weeks++; }
            Assert.AreEqual(6, weeks, 1);
        }

        [Test]
        public void DrillingBesideHoldout_GivesBothCluesOnce()
        {
            TestLand.WinRanch(game);
            game.State.cashCents = LandGame.Cents(100000);
            TestLand.WinFarm(game);
            int seep = 0, pool = 0;
            for (int i = 0; i < 80; i++)
            {
                if (i < 8) Assert.IsTrue(game.Drill(i < 4 ? 9 : 14, 6 + i % 4));
                foreach (WeekEvent e in game.AdvanceWeek().events)
                {
                    if (e.kind == WeekEventKind.HoldoutSeepDry) seep++;
                    if (e.kind == WeekEventKind.HoldoutPoolGone) pool++;
                }
            }
            Assert.AreEqual(1, seep);
            Assert.AreEqual(1, pool);
        }

        [Test]
        public void SavingMidGame_DoesNotChangeTheFuture()
        {
            TestLand.WinRanch(game);
            game.Drill(9, 6);
            for (int i = 0; i < 5; i++) game.AdvanceWeek();
            var copy = JsonUtility.FromJson<SimulationState>(JsonUtility.ToJson(game.State));
            LandGame loaded = TestLand.Def.CreateGame(copy);
            for (int i = 0; i < 20; i++)
            {
                game.AdvanceWeek();
                loaded.AdvanceWeek();
            }
            Assert.AreEqual(JsonUtility.ToJson(game.State), JsonUtility.ToJson(loaded.State));
        }
    }
}
