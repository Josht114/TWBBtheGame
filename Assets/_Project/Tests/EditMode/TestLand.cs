using Oil.Core;
using Oil.Negotiation;
using Oil.Simulation;
using UnityEditor;

namespace Oil.Tests.EditMode
{
    /// <summary>Shared helpers. Tests run on the real game data, so bad tuning fails them too.</summary>
    internal static class TestLand
    {
        public static LandDef Def => AssetDatabase.LoadAssetAtPath<LandDef>("Assets/_Project/Data/OilCountry.asset");

        public static LandGame NewGame(int seed = 1911) => Def.CreateGame(new SimulationState { randomSeed = seed });

        public static PitchSession Pitch(LandGame game, string tractId, bool lowOffer = false)
        {
            TractDef tract = game.Map.Get(tractId);
            return PitchSession.Begin(game, tract, Def.PersonFor(tract), Def.PitchTuning, lowOffer);
        }

        public static PitchSession Say(PitchSession pitch, params Approach[] approaches)
        {
            foreach (Approach approach in approaches)
                if (pitch.CanUse(approach)) pitch.Use(approach);
            return pitch;
        }

        public static void WinRanch(LandGame game) => Say(Pitch(game, "ranch"),
            Approach.PromiseWater, Approach.PromiseCrops, Approach.PlainTalk, Approach.FamilyMan);

        public static void WinFarm(LandGame game) => Say(Pitch(game, "farm"),
            Approach.PromiseSchool, Approach.FamilyMan, Approach.PlainTalk);
    }
}
