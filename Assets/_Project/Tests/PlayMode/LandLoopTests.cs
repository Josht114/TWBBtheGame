using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Oil.Core;
using Oil.Presentation;
using Oil.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Oil.Tests.PlayMode
{
    /// <summary>Milestone 1 acceptance: buy, drill and play 40 weeks, with two pitches, using the real buttons.</summary>
    public class LandLoopTests
    {
        private string directory;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "OilTests_" + Guid.NewGuid().ToString("N"));
            GameRoot.SaveDirectoryOverride = directory;
            yield return SceneManager.LoadSceneAsync(GameRoot.BootScene);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameRoot.Instance != null) UnityEngine.Object.Destroy(GameRoot.Instance.gameObject);
            yield return null;
            GameRoot.SaveDirectoryOverride = null;
            Directory.Delete(directory, true);
        }

        private static VisualElement Root => UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
        private static LandScreen Screen => UnityEngine.Object.FindAnyObjectByType<LandScreen>();

        private static void Click(string name)
        {
            var button = Root.Q<Button>(name);
            Assert.IsNotNull(button, name);
            Assert.AreNotEqual(DisplayStyle.None, button.style.display.value, name + " is hidden");
            Assert.IsTrue(button.enabledInHierarchy, name + " is disabled");
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        private static IEnumerator Settle()
        {
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator FortyWeeks_WithTwoPitches_ThenReload()
        {
            Click("new-game");
            yield return Settle();
            Click("next-chapter");
            yield return Settle();
            LandGame game = Screen.Game;

            Screen.Select(9, 6);
            Click("ask");
            Click("pitch-fair");
            foreach (string approach in new[] { "PromiseWater", "PromiseCrops", "PlainTalk", "FamilyMan" }) Click("approach-" + approach);
            Click("pitch-leave");
            Assert.IsTrue(game.TractState(game.Map.Get("ranch")).owned);
            Click("drill");
            Click("next-week");
            Assert.Greater(game.State.wells[0].lastBarrels, 0);

            Screen.Select(14, 6);
            Click("pitch-fair");
            foreach (string approach in new[] { "PromiseSchool", "FamilyMan", "PlainTalk" }) Click("approach-" + approach);
            Click("pitch-leave");
            Assert.IsTrue(game.TractState(game.Map.Get("farm")).owned);

            Click("underground");
            Click("ledger-toggle");
            while (game.State.week < 40)
            {
                Click("next-week");
                if (game.State.week % 10 == 0) yield return null;
            }

            string finished = JsonUtility.ToJson(GameRoot.Instance.State);
            Click("menu");
            yield return Settle();
            Click("continue");
            yield return Settle();
            Assert.AreEqual(40, Screen.Game.State.week);
            Assert.AreEqual(finished, JsonUtility.ToJson(GameRoot.Instance.State));
        }

        [UnityTest]
        public IEnumerator EveryCell_CanBePickedThroughTheCamera()
        {
            Click("new-game");
            yield return Settle();
            Click("next-chapter");
            yield return Settle();
            Camera camera = Camera.main;
            camera.aspect = 16f / 9f;
            for (int y = 0; y < LandMap.Height; y++)
            {
                for (int x = 0; x < LandMap.Width; x++)
                {
                    Vector3 point = camera.WorldToViewportPoint(LandMapView.CellCentre(x, y) + Vector3.up * 0.3f);
                    Assert.IsTrue(point.x > 0 && point.x < 0.75f && point.y > 0 && point.y < 0.92f, $"cell {x},{y} is hidden");
                    Assert.IsTrue(LandMapView.TryGetCell(camera.ViewportPointToRay(point), out int px, out int py));
                    Assert.AreEqual((x, y), (px, py));
                }
            }
        }
    }
}
