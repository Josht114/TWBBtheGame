using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Oil.Core;
using Oil.Presentation;
using Oil.World;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Oil.Tests.PlayMode
{
    public class StoryPlayTests
    {
        private readonly GameDriver driver = new GameDriver();

        [UnitySetUp]
        public IEnumerator SetUp() => driver.Open();

        [UnityTearDown]
        public IEnumerator TearDown() => driver.Close();

        /// <summary>Takes one step of the story the way a player would, through the same calls as the buttons.</summary>
        private static void PlayOn(System.Random random)
        {
            StoryScreen story = GameDriver.Story;
            if (story == null) return;
            if (story.Waiting == Waiting.Choice) story.Pick(random.Next(story.Choices.Count));
            else story.Press();
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator WholeGame_FromNewGameToCredits()
        {
            GameSettings.Gentle = true;
            yield return GameDriver.NewGame();
            var random = new System.Random(5);
            var chapters = new List<string>();
            var log = new System.Text.StringBuilder();
            float started = Time.realtimeSinceStartup;
            while (GameDriver.Scene != GameRoot.BootScene)
            {
                Assert.Less(Time.realtimeSinceStartup - started, 330, "the story stopped in " + GameRoot.Instance.CurrentChapter?.Id
                    + ", " + GameDriver.Story?.Stage.Current?.Id + ", waiting for " + GameDriver.Story?.Waiting);
                // Closing a story scene puts the clock back to normal.
                Time.timeScale = 40f;
                string id = GameRoot.Instance.CurrentChapter.Id;
                if (chapters.Count == 0 || chapters[chapters.Count - 1] != id)
                {
                    chapters.Add(id);
                    log.Append($"{id} at {Time.realtimeSinceStartup - started:F0}s; ");
                }
                if (GameDriver.Scene == GameRoot.LandScene) yield return GameDriver.MeetLandGoal();
                else PlayOn(random);
                yield return null;
            }
            TestContext.WriteLine("STORY " + log);
            Assert.AreEqual(9, chapters.Count);
            Assert.IsNull(GameRoot.Instance.State);
        }

        [UnityTest]
        public IEnumerator Quitting_MidChapter_ResumesTheSameScene()
        {
            GameSettings.Gentle = true;
            yield return GameDriver.NewGame();
            Time.timeScale = 10f;
            var random = new System.Random(1);
            yield return GameDriver.Until(() => { PlayOn(random); return GameDriver.Story.Stage.Current?.Id == "desert"; }, 60, "reaching the desert");
            yield return null;
            Time.timeScale = 1f;
            GameDriver.Click("pause");
            yield return null;
            Assert.AreEqual(0f, Time.timeScale);
            GameDriver.Click("quit-to-menu");
            yield return GameDriver.Settle();
            Assert.AreEqual(GameRoot.BootScene, GameDriver.Scene);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1, Object.FindObjectsByType<GameRoot>().Length);
            GameDriver.Click("continue");
            yield return GameDriver.Until(() => GameDriver.Story != null && GameDriver.Story.Stage.Current != null, 10, "the story reopening");
            Assert.AreEqual("desert", GameDriver.Story.Stage.Current.Id);
        }

        [UnityTest]
        public IEnumerator EverySet_BuildsAndItsPlacesCanBeStoodIn()
        {
            yield return GameDriver.NewGame();
            StageView stage = GameDriver.Story.Stage;
            GameDriver.Story.StopAllCoroutines();
            foreach (string id in stage.Sets.Keys)
            {
                stage.Place(id);
                yield return null;
                foreach (KeyValuePair<string, Vector3> anchor in stage.Current.Anchors)
                {
                    Assert.IsTrue(stage.IsFree(anchor.Value), $"{id}: '{anchor.Key}' is inside something");
                    Rect bounds = stage.Current.Bounds;
                    Assert.IsTrue(anchor.Value.x > bounds.xMin - 0.01f && anchor.Value.x < bounds.xMax + 0.01f && anchor.Value.z > bounds.yMin - 0.01f && anchor.Value.z < bounds.yMax + 0.01f, $"{id}: '{anchor.Key}' is out of bounds");
                }
            }
        }

        [UnityTest]
        public IEnumerator Figures_StandUprightOnTheGroundFacingTheCamera()
        {
            yield return GameDriver.NewGame();
            StageView stage = GameDriver.Story.Stage;
            GameDriver.Story.StopAllCoroutines();
            stage.Place("desert");
            stage.Show("oilman", "mid", "oilman");
            stage.Show("son", "far", "son");
            yield return new WaitForSeconds(0.3f);
            Bounds man = Measure(stage.Find("oilman")), boy = Measure(stage.Find("son"));
            Assert.AreEqual(1.9f, man.size.y, 0.25f);
            Assert.AreEqual(0f, man.min.y, 0.08f);
            Assert.Less(boy.size.y, man.size.y * 0.8f);
            Transform head = null;
            foreach (Transform part in stage.Find("son").GetComponentsInChildren<Transform>()) if (part.name == "head") head = part;
            Assert.Greater(head.position.y, 0.8f);
            Bounds face = head.GetComponent<Renderer>().bounds;
            Assert.AreEqual(head.position.x, face.center.x, 0.05f);
        }

        [UnityTest]
        public IEnumerator SkinnedFigure_BendsItsKneesAndSwingsItsArmsToWalk()
        {
            yield return GameDriver.NewGame();
            StageView stage = GameDriver.Story.Stage;
            GameDriver.Story.StopAllCoroutines();
            stage.Place("desert");
            stage.Show("oilman", "mid", "oilman");
            Figure man = stage.Find("oilman");
            Transform Bone(string name)
            {
                foreach (Transform part in man.GetComponentsInChildren<Transform>()) if (part.name == name) return part;
                return null;
            }
            Transform leg = Bone("leg_l"), shin = Bone("shin_l"), foot = Bone("foot_l"), right = Bone("arm_r"), left = Bone("arm_l");
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(Vector3.Dot(right.position - left.position, man.transform.right), 0.2f, "The right arm is on the right");
            man.WalkTo(man.transform.position + Vector3.right * 4);
            float bend = 0, lowest = 9;
            for (float t = 0; t < 1.5f; t += Time.deltaTime)
            {
                yield return null;
                bend = Mathf.Max(bend, Vector3.Angle(shin.position - leg.position, foot.position - shin.position));
                lowest = Mathf.Min(lowest, foot.position.y);
            }
            Assert.Greater(bend, 25f);
            Assert.Greater(lowest, 0f, "The feet stay above the ground");
        }

        private static Bounds Measure(Figure figure)
        {
            Renderer[] parts = figure.GetComponentsInChildren<Renderer>();
            Bounds bounds = Exact(parts[0]);
            foreach (Renderer part in parts) bounds.Encapsulate(Exact(part));
            return bounds;
        }

        /// <summary>A skinned model reports a loose box, so its real points are measured.</summary>
        private static Bounds Exact(Renderer part)
        {
            if (!(part is SkinnedMeshRenderer skinned)) return part.bounds;
            var mesh = new Mesh();
            skinned.BakeMesh(mesh, true);
            Vector3[] points = mesh.vertices;
            var bounds = new Bounds(part.transform.TransformPoint(points[0]), Vector3.zero);
            foreach (Vector3 point in points) bounds.Encapsulate(part.transform.TransformPoint(point));
            Object.Destroy(mesh);
            return bounds;
        }

        [UnityTest]
        public IEnumerator Settings_ApplyFromTheMenu()
        {
            GameDriver.Click("open-settings");
            yield return null;
            GameDriver.Click("text-size");
            yield return null;
            GameDriver.Click("gentle");
            yield return null;
            GameDriver.Click("captions");
            yield return null;
            Assert.AreEqual(1, GameSettings.TextSize);
            Assert.IsTrue(GameDriver.Root.ClassListContains("text-size-1"));
            Assert.IsTrue(GameSettings.Gentle);
            Assert.IsFalse(GameSettings.SoundCaptions);
            GameDriver.Click("settings-done");
            yield return null;
            Assert.AreEqual(DisplayStyle.None, GameDriver.Root.Q("settings").resolvedStyle.display);
        }

        [UnityTest]
        public IEnumerator Camera_IsDrivenByCinemachine()
        {
            yield return GameDriver.NewGame();
            Assert.IsNotNull(Camera.main.GetComponent<CinemachineBrain>().ActiveVirtualCamera);
        }

        [Test]
        public void LipReading_KeepsAboutOneWordInThree()
        {
            Assert.AreEqual("You'll ... rain. ... a", StoryScreen.LipRead("You'll be right rain. They've got a"));
        }
    }
}
