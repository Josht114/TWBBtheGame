using System.Linq;
using NUnit.Framework;
using Oil.Negotiation;
using Oil.Simulation;

namespace Oil.Tests.EditMode
{
    public class PitchTests
    {
        private LandGame game;

        [SetUp]
        public void SetUp() => game = TestLand.NewGame();

        [Test]
        public void WorkedExampleFromThePlan()
        {
            int kinship = game.State.kinship;
            PitchSession pitch = TestLand.Pitch(game, "farm");
            TestLand.Say(pitch, Approach.PromiseSchool, Approach.FamilyMan, Approach.PlainTalk);
            Assert.AreEqual(75, pitch.Interest);
            Assert.AreEqual(15, pitch.Suspicion);
            Assert.AreEqual(PitchOutcome.Accepted, pitch.Outcome);
            Assert.IsTrue(game.TractState(game.Map.Get("farm")).owned);
            Assert.AreEqual(PromiseKind.School, game.State.promises.Single().kind);
            Assert.Less(game.State.kinship, kinship);
        }

        [Test]
        public void Ranch_BringsTheChurchBonus()
        {
            TestLand.WinRanch(game);
            Assert.IsTrue(game.TractState(game.Map.Get("ranch")).owned);
            Assert.AreEqual(1, game.State.promises.Count(p => p.kind == PromiseKind.ChurchBonus));
        }

        [Test]
        public void IntolerableApproach_Backfires()
        {
            PitchSession pitch = TestLand.Pitch(game, "ranch");
            int interest = pitch.Interest, suspicion = pitch.Suspicion;
            Assert.AreEqual(Reaction.Offended, pitch.Use(Approach.Flattery));
            Assert.Less(pitch.Interest, interest);
            Assert.Greater(pitch.Suspicion, suspicion);
        }

        [Test]
        public void TooMuchSuspicion_EndsThePitchWithoutPromisesAndForcesAWait()
        {
            PitchSession pitch = TestLand.Say(TestLand.Pitch(game, "farm"), Approach.PromiseCrops,
                Approach.Pressure, Approach.Pressure, Approach.Pressure, Approach.Pressure);
            Assert.AreEqual(PitchOutcome.Refused, pitch.Outcome);
            Assert.IsEmpty(game.State.promises);
            Assert.IsNull(TestLand.Pitch(game, "farm"));
            for (int i = 0; i < TestLand.Def.PitchTuning.exchanges; i++) game.AdvanceWeek();
            Assert.Greater(TestLand.Pitch(game, "farm").Suspicion, 20, "They remember.");
        }

        [Test]
        public void Repetition_WorksLessAndExchangesRunOut()
        {
            PitchSession pitch = TestLand.Pitch(game, "ranch");
            pitch.Use(Approach.PlainTalk);
            Assert.AreEqual(25, pitch.Interest);
            pitch.Use(Approach.PlainTalk);
            Assert.AreEqual(30, pitch.Interest);
            for (int i = 0; i < 4; i++) pitch.Use(Approach.PlainTalk);
            Assert.AreEqual(PitchOutcome.Refused, pitch.Outcome);
        }

        [Test]
        public void NobodyCanOfferMoneyTheyDoNotHave()
        {
            game.State.cashCents = LandGame.Cents(1400);
            Assert.IsNull(TestLand.Pitch(game, "ranch"));
            PitchSession pitch = TestLand.Pitch(game, "farm");
            Assert.IsFalse(pitch.CanUse(Approach.RaiseOffer));
        }

        [Test]
        public void LowOffer_IsCheaperButHarder()
        {
            PitchSession low = TestLand.Pitch(game, "ranch", true), fair = TestLand.Pitch(game, "ranch");
            Assert.AreEqual(LandGame.Cents(2220), low.PriceCents);
            Assert.Less(low.Interest, fair.Interest);
            Assert.Greater(low.Suspicion, fair.Suspicion);
        }

        [Test]
        public void ColdHeart_LosesPlainTalk_AndNeglectedSonStopsHelping()
        {
            game.State.contempt = 90;
            game.State.kinship = 5;
            PitchSession pitch = TestLand.Pitch(game, "farm");
            Assert.IsFalse(pitch.CanUse(Approach.PlainTalk));
            Assert.IsFalse(pitch.CanUse(Approach.FamilyMan));
        }
    }
}
