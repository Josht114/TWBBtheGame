using System.Collections.Generic;
using NUnit.Framework;
using Oil.Simulation;

namespace Oil.Tests.EditMode
{
    public class OilFieldTests
    {
        private static readonly int[,] BesideHoldout =
            { { 9, 6 }, { 9, 9 }, { 14, 6 }, { 14, 9 }, { 10, 5 }, { 13, 5 }, { 10, 10 }, { 13, 10 } };
        private static readonly int[,] FarAway =
            { { 2, 2 }, { 21, 2 }, { 2, 13 }, { 21, 13 }, { 2, 7 }, { 21, 8 }, { 7, 1 }, { 16, 14 } };

        /// <summary>Percentage left under the holdout of a uniform field after some weeks.</summary>
        private static double HoldoutLeft(int[,] wells, int weeks)
        {
            LandGame game = TestLand.NewGame();
            OilField field = OilField.Uniform(LandMap.Width, LandMap.Height, 5000);
            long before = field.TotalUnits(), extracted = 0, start = field.UnitsIn(game.Map.Holdout);
            for (int week = 0; week < weeks; week++)
            {
                for (int i = 0; i < wells.GetLength(0); i++) extracted += field.Extract(wells[i, 0], wells[i, 1], game.Tuning);
                field.Flow(game.Tuning.flowPercent);
            }
            Assert.AreEqual(before, field.TotalUnits() + extracted, "Oil was created or lost.");
            return 100.0 * field.UnitsIn(game.Map.Holdout) / start;
        }

        [TestCase(20, 75)]
        [TestCase(40, 51)]
        [TestCase(100, 21)]
        public void WellsBesideHoldout_DrainIt(int weeks, int planned) =>
            Assert.AreEqual(planned, HoldoutLeft(BesideHoldout, weeks), 1.0);

        [Test]
        public void DistantWells_BarelyTouchHoldout() => Assert.Greater(HoldoutLeft(FarAway, 40), 99.0);

        [Test]
        public void By1927_HoldoutIsBelowTenPercent_HoweverThePlayerDrilled()
        {
            const int weeks = 16 * 52;
            for (int seed = 1; seed <= 20; seed++)
            {
                LandGame game = TestLand.NewGame(seed);
                game.State.field.SkipYears(weeks, new List<WellState>(), game.Map.Holdout, game.Tuning);
                double left = 100.0 * game.State.field.UnitsIn(game.Map.Holdout) / game.State.holdoutStartUnits;
                Assert.Less(left, 10.0, $"seed {seed}");
            }
        }

        [Test]
        public void GeneratedFields_MatchBySeedAndAverage()
        {
            OilField a = OilField.Generate(24, 16, 5000, 7), b = OilField.Generate(24, 16, 5000, 7);
            CollectionAssert.AreEqual(a.units, b.units);
            CollectionAssert.AreNotEqual(a.units, OilField.Generate(24, 16, 5000, 8).units);
            Assert.AreEqual(5000.0, a.TotalUnits() / 100.0 / a.units.Length, 1.0);
        }
    }
}
