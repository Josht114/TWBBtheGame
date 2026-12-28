using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Oil.Core;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Timeline;
using UnityEngine.UIElements;

namespace Oil.Tests.PlayMode
{
    /// <summary>Milestone 0 acceptance: an empty chapter loads, saves and reloads.</summary>
    public class ChapterFlowTests
    {
        private string directory;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "OilTests_" + Guid.NewGuid().ToString("N"));
            GameRoot.SaveDirectoryOverride = directory;
            yield return LoadBoot();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameRoot.Instance != null) UnityEngine.Object.Destroy(GameRoot.Instance.gameObject);
            yield return null;
            GameRoot.SaveDirectoryOverride = null;
            Directory.Delete(directory, true);
        }

        private static IEnumerator LoadBoot()
        {
            yield return SceneManager.LoadSceneAsync(GameRoot.BootScene);
            yield return null;
        }

        // Scene loads finish on the following frame; one more lets Start run.
        private static IEnumerator Settle()
        {
            yield return null;
            yield return null;
        }

        private static void Click(string button)
        {
            var root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var target = root.Q<Button>(button);
            Assert.IsTrue(target.enabledInHierarchy, button + " should be enabled");
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = target;
                target.SendEvent(submit);
            }
        }

        [UnityTest]
        public IEnumerator Chapter_LoadsSavesAndReloads_ThroughTheMenus()
        {
            Click("new-game");
            yield return Settle();
            GameRoot game = GameRoot.Instance;
            Assert.AreEqual(game.Catalog.First.SceneName, SceneManager.GetActiveScene().name);

            Click("next-week");
            Click("next-week");
            game.State.storyFlags.Add("test-flag");
            Click("save");
            string saved = JsonUtility.ToJson(game.State);
            Click("next-week");
            Assert.AreEqual(3, game.State.simulation.week);

            Click("reload");
            yield return Settle();
            Assert.AreEqual(saved, JsonUtility.ToJson(game.State), "Reload should discard unsaved changes.");

            // Discard the running game entirely, as if the player quit and came back.
            UnityEngine.Object.Destroy(game.gameObject);
            yield return null;
            yield return LoadBoot();
            Assert.IsNull(GameRoot.Instance.State);
            Click("continue");
            yield return Settle();
            Assert.AreEqual(saved, JsonUtility.ToJson(GameRoot.Instance.State));
            Assert.AreEqual(GameRoot.Instance.CurrentChapter.SceneName, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator ReturningToMenu_KeepsASingleGameRoot()
        {
            Click("new-game");
            yield return Settle();
            Click("menu");
            yield return Settle();
            Assert.AreEqual(GameRoot.BootScene, SceneManager.GetActiveScene().name);
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<GameRoot>().Length);
        }

        [UnityTest]
        public IEnumerator Chapter_CameraIsDrivenByCinemachine()
        {
            Click("new-game");
            yield return Settle();
            var brain = Camera.main.GetComponent<CinemachineBrain>();
            Assert.IsNotNull(brain.ActiveVirtualCamera);
        }

        [Test]
        public void Timeline_CanBuildASequence()
        {
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            timeline.CreateTrack<ActivationTrack>(null, "Test").CreateDefaultClip().duration = 2;
            Assert.AreEqual(2, timeline.duration, 0.001);
            UnityEngine.Object.Destroy(timeline);
        }
    }
}
