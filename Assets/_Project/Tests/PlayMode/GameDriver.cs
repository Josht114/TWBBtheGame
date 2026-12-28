using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Oil.Core;
using Oil.Presentation;
using Oil.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Oil.Tests.PlayMode
{
    /// <summary>Plays the real game through its buttons, with its own save folder and default settings.</summary>
    internal class GameDriver
    {
        private readonly string directory = Path.Combine(Path.GetTempPath(), "OilTests_" + Guid.NewGuid().ToString("N"));

        public static VisualElement Root => UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
        public static StoryScreen Story => UnityEngine.Object.FindAnyObjectByType<StoryScreen>();
        public static LandScreen Land => UnityEngine.Object.FindAnyObjectByType<LandScreen>();
        public static string Scene => SceneManager.GetActiveScene().name;

        public IEnumerator Open()
        {
            GameRoot.SaveDirectoryOverride = directory;
            GameSettings.Reset();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return Boot();
        }

        public static IEnumerator Boot()
        {
            yield return SceneManager.LoadSceneAsync(GameRoot.BootScene);
            yield return null;
        }

        public IEnumerator Close()
        {
            Time.timeScale = 1f;
            if (GameRoot.Instance != null) UnityEngine.Object.Destroy(GameRoot.Instance.gameObject);
            yield return SceneManager.LoadSceneAsync(GameRoot.BootScene);
            if (GameRoot.Instance != null) UnityEngine.Object.Destroy(GameRoot.Instance.gameObject);
            yield return null;
            GameSettings.Reset();
            GameRoot.SaveDirectoryOverride = null;
            Directory.Delete(directory, true);
        }

        public static IEnumerator Settle()
        {
            yield return null;
            yield return null;
        }

        public static void Click(string name)
        {
            var button = Root.Q<Button>(name);
            Assert.IsNotNull(button, name);
            Assert.IsTrue(button.enabledInHierarchy, name + " is disabled");
            for (VisualElement e = button; e != null; e = e.parent)
                Assert.AreNotEqual(DisplayStyle.None, e.resolvedStyle.display, name + " is hidden");
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        public static IEnumerator NewGame()
        {
            Click("new-game");
            yield return null;
            Click("begin");
            yield return Settle();
        }

        public static IEnumerator OpenLand(string goal)
        {
            GameRoot.Instance.EnterLand(goal, "Test", "");
            yield return Settle();
        }

        public static IEnumerator Until(Func<bool> done, float realSeconds, string what)
        {
            float limit = Time.realtimeSinceStartup + realSeconds;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, limit, $"Timed out: {what} (scene {Scene}, waiting for {(Story != null ? Story.Waiting.ToString() : "-")})");
                yield return null;
            }
        }

        /// <summary>One visit to the land map: pay promises, buy, drill and wait until the goal is met.</summary>
        public static IEnumerator MeetLandGoal()
        {
            LandGame game = Land.Game;
            for (int week = 0; week < 150; week++)
            {
                if (Root.Q<Button>("continue-story").resolvedStyle.display != DisplayStyle.None) break;
                if (!game.TractState(game.Map.Get("ranch")).owned && game.CanPitch(game.Map.Get("ranch")))
                {
                    Land.Select(9, 6);
                    Click("pitch-fair");
                    yield return null;
                    foreach (string approach in new[] { "PromiseWater", "PromiseCrops", "PlainTalk", "FamilyMan" })
                        if (Root.Q<Button>("approach-" + approach).enabledSelf) Click("approach-" + approach);
                    Click("pitch-leave");
                }
                foreach (PromiseState promise in game.State.promises.Where(p => p.dueWeek != PromiseState.AfterFirstWell).ToList())
                    game.KeepPromise(promise);
                foreach (TractDef tract in game.Map.Tracts)
                    if (game.State.cashCents > game.ListedPriceCents(tract) + LandGame.Cents(3000) && !Land.Game.State.pipelineBuilt
                        && game.State.tracts.Count(t => t.owned) < 4) game.BuyListed(tract);
                Drill(game);
                Land.Select(0, 0);
                yield return null;
                var pipeline = Root.Q<Button>("pipeline");
                if (pipeline.resolvedStyle.display != DisplayStyle.None && pipeline.enabledSelf) Click("pipeline");
                else Click("next-week");
                yield return null;
            }
            Click("continue-story");
            yield return Settle();
        }

        private static void Drill(LandGame game)
        {
            if (game.State.cashCents < LandGame.Cents(2500)) return;
            var best = (from y in Enumerable.Range(0, LandMap.Height)
                        from x in Enumerable.Range(0, LandMap.Width)
                        where game.CanDrill(x, y)
                        orderby game.State.field.BarrelsAt(x, y) descending
                        select (x, y)).Take(1).ToList();
            foreach ((int x, int y) in best) game.Drill(x, y);
        }
    }
}
