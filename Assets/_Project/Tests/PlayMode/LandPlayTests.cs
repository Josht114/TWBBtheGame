using System.Collections;
using NUnit.Framework;
using Oil.Core;
using Oil.Presentation;
using Oil.Simulation;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Oil.Tests.PlayMode
{
    public class LandPlayTests
    {
        private readonly GameDriver driver = new GameDriver();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return driver.Open();
            yield return GameDriver.NewGame();
        }

        [UnityTearDown]
        public IEnumerator TearDown() => driver.Close();

        [UnityTest]
        public IEnumerator FortyWeeks_WithTwoPitches_ThenReload()
        {
            yield return GameDriver.OpenLand("own=2 wells=1");
            LandGame game = GameDriver.Land.Game;
            GameDriver.Land.Select(9, 6);
            yield return null;
            GameDriver.Click("ask");
            GameDriver.Click("pitch-fair");
            yield return null;
            foreach (string approach in new[] { "PromiseWater", "PromiseCrops", "PlainTalk", "FamilyMan" }) GameDriver.Click("approach-" + approach);
            GameDriver.Click("pitch-leave");
            yield return null;
            Assert.IsTrue(game.TractState(game.Map.Get("ranch")).owned);
            GameDriver.Click("drill");
            GameDriver.Click("next-week");
            Assert.Greater(game.State.wells[0].lastBarrels, 0);
            Assert.AreEqual(DisplayStyle.None, GameDriver.Root.Q("continue-story").style.display.value);

            GameDriver.Land.Select(14, 6);
            yield return null;
            GameDriver.Click("pitch-fair");
            yield return null;
            foreach (string approach in new[] { "PromiseSchool", "FamilyMan", "PlainTalk" }) GameDriver.Click("approach-" + approach);
            GameDriver.Click("pitch-leave");
            yield return null;
            Assert.IsTrue(game.TractState(game.Map.Get("farm")).owned);
            Assert.AreEqual(DisplayStyle.Flex, GameDriver.Root.Q("continue-story").style.display.value);

            GameDriver.Click("underground");
            GameDriver.Click("ledger-toggle");
            while (game.State.week < 40) GameDriver.Click("next-week");

            string finished = JsonUtility.ToJson(GameRoot.Instance.State);
            GameDriver.Click("pause");
            yield return null;
            GameDriver.Click("quit-to-menu");
            yield return GameDriver.Settle();
            GameDriver.Click("continue");
            yield return GameDriver.Settle();
            Assert.AreEqual(40, GameDriver.Land.Game.State.week);
            Assert.AreEqual(finished, JsonUtility.ToJson(GameRoot.Instance.State));
        }

        [UnityTest]
        public IEnumerator SidePanel_FitsAtEveryTextSizeInBothFonts()
        {
            yield return GameDriver.OpenLand("pipeline=1");
            GameDriver.Land.Game.State.townTrust = 10;
            VisualElement root = GameDriver.Root, side = root.Q("side");
            string tooTall = "";
            foreach (bool plain in new[] { false, true })
                for (int size = 0; size < 3; size++)
                    foreach (int x in new[] { 1, 9, 17 })
                    {
                        GameSettings.PlainFont = plain;
                        GameSettings.TextSize = size;
                        SettingsPanel.ApplyTextStyle(root);
                        GameDriver.Land.Select(x, 6);
                        yield return GameDriver.Settle();
                        string where = $"plain {plain}, size {size}, column {x}";
                        Assert.AreNotEqual(DisplayStyle.None, root.Q("fund-town").resolvedStyle.display, where);
                        Assert.AreNotEqual(DisplayStyle.None, root.Q("pipeline").resolvedStyle.display, where);
                        float bottom = root.Q("son").parent.layout.yMax;
                        if (bottom > side.contentRect.yMax + 1f) tooTall += $"{where}: {bottom - side.contentRect.yMax:0}px over\n";
                    }
            Assert.AreEqual("", tooTall);
        }

        [UnityTest]
        public IEnumerator FourWeeks_StopsWhenSomethingHappens()
        {
            yield return GameDriver.OpenLand("weeks=4");
            LandGame game = GameDriver.Land.Game;
            game.State.wells.Add(new WellState { x = 6, y = 7 });
            game.AddPromise(PromiseKind.Road, "rancher", 100);
            game.State.promises[0].dueWeek = 1;
            GameDriver.Click("next-month");
            Assert.AreEqual(2, game.State.week);
            Assert.AreEqual(PromiseStatus.Broken, game.State.promises[0].status);
        }

        [UnityTest]
        public IEnumerator EveryCell_CanBePickedThroughTheCamera()
        {
            yield return GameDriver.OpenLand("weeks=4");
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
