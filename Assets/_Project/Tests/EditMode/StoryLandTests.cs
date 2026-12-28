using System;
using System.Linq;
using NUnit.Framework;
using Oil.Negotiation;
using Oil.Simulation;

namespace Oil.Tests.EditMode
{
    /// <summary>The parts of the weekly loop that serve the story: goals, distrust, the pipeline and the replay.</summary>
    public class StoryLandTests
    {
        private static LandGame Played(int seed, int weeks)
        {
            LandGame game = TestLand.NewGame(seed);
            TestLand.WinRanch(game);
            var random = new Random(seed);
            for (int week = 0; week < weeks; week++)
            {
                game.Drill(5 + random.Next(5), 6 + random.Next(4));
                game.AdvanceWeek();
                if (week == 12) game.Cap(game.State.wells[0].x, game.State.wells[0].y);
            }
            return game;
        }

        [Test]
        public void Replay_EndsWithExactlyTheFieldThePlayerLeft()
        {
            LandGame game = Played(7, 30);
            var now = new FieldReplay(game.State, game.Map, game.Tuning);
            now.Step(1000);
            CollectionAssert.AreEqual(game.State.field.units, now.Field.units, "during play");

            game.SkipTo1927();
            var replay = new FieldReplay(game.State, game.Map, game.Tuning);
            while (!replay.Finished) replay.Step(5);
            Assert.AreEqual(30 + game.Tuning.weeksTo1927, replay.Week);
            CollectionAssert.AreEqual(game.State.field.units, replay.Field.units, "after the years skipped");
        }

        [Test]
        public void By1927_TheHoldoutIsDry_HoweverLittleThePlayerDrilled()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                LandGame game = TestLand.NewGame(seed);
                game.SkipTo1927();
                Assert.Less(game.State.field.UnitsIn(game.Map.Holdout) * 100 / game.State.holdoutStartUnits, 3, $"seed {seed}");
            }
        }

        [Test]
        public void SkipTo1927_HappensOnlyOnce()
        {
            LandGame game = Played(3, 5);
            game.SkipTo1927();
            int[] after = (int[])game.State.field.units.Clone();
            game.SkipTo1927();
            CollectionAssert.AreEqual(after, game.State.field.units);
        }

        [Test]
        public void Goal_CountsAndReports()
        {
            LandGame game = TestLand.NewGame();
            LandGoal goal = LandGoal.Parse("own=1 wells=1 weeks=2");
            Assert.IsFalse(goal.IsMet(game, 0));
            TestLand.WinRanch(game);
            game.Drill(6, 7);
            game.AdvanceWeek();
            Assert.AreEqual("properties 1/1, wells 1/1, weeks 1/2", goal.Progress(game, 0));
            game.AdvanceWeek();
            Assert.IsTrue(goal.IsMet(game, 0));
            Assert.Throws<FormatException>(() => LandGoal.Parse("gold=3"));
        }

        [Test]
        public void Distrust_RaisesPricesAndThenShutsTheDoor()
        {
            LandGame game = TestLand.NewGame();
            TractDef tract = game.Map.Tracts.First(t => t.sale == SaleKind.ListedPrice);
            Assert.AreEqual(LandGame.Cents(tract.askingDollars), game.ListedPriceCents(tract));
            long crew = game.WellWeeklyCostCents;
            game.ChangeTrust(-25);
            Assert.AreEqual(LandGame.Cents(tract.askingDollars) * 3 / 2, game.ListedPriceCents(tract));
            Assert.Greater(game.WellWeeklyCostCents, crew);
            game.ChangeTrust(-10);
            Assert.IsFalse(game.BuyListed(tract));

            // There is always a way back.
            Assert.IsTrue(game.FundTown());
            Assert.IsFalse(game.FundTown(), "only once a week");
            Assert.IsTrue(game.BuyListed(tract));
        }

        [Test]
        public void Pipeline_IsBoughtOnce()
        {
            LandGame game = TestLand.NewGame();
            Assert.IsFalse(game.BuildPipeline());
            game.State.cashCents = LandGame.Cents(game.Tuning.pipelineDollars);
            Assert.IsTrue(game.BuildPipeline());
            Assert.AreEqual(0, game.State.cashCents);
            Assert.IsTrue(LandGoal.Parse("pipeline=1").IsMet(game, 0));
        }

        [Test]
        public void FamilyMan_NeedsTheBoy()
        {
            LandGame game = TestLand.NewGame();
            Assert.IsTrue(TestLand.Pitch(game, "ranch").CanUse(Approach.FamilyMan));
            game.State.sonAway = true;
            Assert.IsFalse(TestLand.Pitch(game, "ranch").CanUse(Approach.FamilyMan));
        }
    }
}
