using System.Collections;
using NUnit.Framework;
using Oil.Core;
using Oil.Presentation;
using Oil.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Oil.Tests.PlayMode
{
    /// <summary>Plays with a pretend keyboard and gamepad, through the real key bindings.</summary>
    public class InputTests
    {
        private readonly GameDriver driver = new GameDriver();
        private Keyboard keyboard;
        private Gamepad gamepad;

        /// <summary>Otherwise the game pauses, and the tests with it, as soon as another window is in front.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void KeepRunning() => Application.runInBackground = true;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Batch mode never has focus, and unfocused input is ignored by default.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            gamepad = InputSystem.AddDevice<Gamepad>();
            yield return driver.Open();
            yield return GameDriver.NewGame();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(keyboard);
            if (gamepad.added) InputSystem.RemoveDevice(gamepad);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.ResetAndDisableNonBackgroundDevices;
            InputSystem.settings.editorInputBehaviorInPlayMode = default;
            yield return driver.Close();
        }

        private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        private static IEnumerator WaitFor(Waiting what) =>
            GameDriver.Until(() => GameDriver.Story.Waiting == what, 20, what.ToString());

        private IEnumerator Press(Key key)
        {
            Keys(key);
            yield return new WaitForSeconds(0.1f);
            Keys();
        }

        [UnityTest]
        public IEnumerator Keyboard_FindsThePick_AndBreaksTheRock()
        {
            yield return WaitFor(Waiting.Explore);
            StoryScreen story = GameDriver.Story;
            Vector3 start = story.Stage.Player.transform.position;
            Keys(Key.D, Key.W);
            yield return new WaitForSeconds(0.5f);
            Vector3 moved = story.Stage.Player.transform.position - start;
            Assert.Greater(moved.x, 0.5f);
            Assert.Greater(moved.z, 0.5f);
            Keys();
            yield return null;
            // E from far away walks to the next thing; E again picks it up.
            yield return Press(Key.E);
            yield return GameDriver.Until(() => story.Stage.PlayerDistance("tools") < 0.5f, 10, "walking there");
            Assert.IsNull(story.Holding);
            yield return Press(Key.E);
            yield return GameDriver.Until(() => story.Holding == "pick", 3, "picking it up");
            yield return new WaitForSeconds(0.6f);
            yield return Press(Key.E);
            yield return GameDriver.Until(() => story.Stage.PlayerDistance("vein") < 0.5f, 10, "walking to the vein");
            // Holding the key goes on swinging.
            Keys(Key.E);
            yield return GameDriver.Until(() => story.Holding == null, 8, "breaking the rock");
            Keys();
        }

        [UnityTest]
        public IEnumerator Keyboard_RunsWithShift()
        {
            yield return WaitFor(Waiting.Explore);
            Transform man = GameDriver.Story.Stage.Player.transform;
            var gone = new float[2];
            for (int i = 0; i < 2; i++)
            {
                float from = man.position.x;
                if (i == 0) Keys(Key.D); else Keys(Key.A, Key.LeftShift);
                yield return new WaitForSeconds(0.5f);
                Keys();
                yield return new WaitForSeconds(0.1f);
                gone[i] = Mathf.Abs(man.position.x - from);
            }
            Assert.Greater(gone[1], gone[0] * 1.25f);
        }

        [UnityTest]
        public IEnumerator Keyboard_ClimbsTheLadder_ThenFalls()
        {
            GameSettings.Gentle = true;
            Time.timeScale = 10f;
            yield return GameDriver.Until(() =>
            {
                if (GameDriver.Story.Waiting == Waiting.Climb) return true;
                GameDriver.Story.Press();
                return false;
            }, 40, "reaching the ladder");
            Time.timeScale = 1f;
            Transform man = GameDriver.Story.Stage.Player.transform;
            Assert.Less(man.position.y, 0.3f);
            Keys(Key.W);
            yield return GameDriver.Until(() => man.position.y > 0.5f, 2, "going up as you push up");
            Keys();
            yield return new WaitForSeconds(0.6f);
            float height = man.position.y;
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(height, man.position.y, 0.1f, "and stays there when you stop");
            Keys(Key.E);
            float highest = 0;
            yield return GameDriver.Until(() =>
            {
                highest = Mathf.Max(highest, man.position.y);
                return GameDriver.Story.Waiting == Waiting.Act;
            }, 12, "the fall");
            Keys();
            Assert.Greater(highest, 1.8f);
            Assert.Less(man.position.y, 0.3f, "he falls");
            Assert.Less(GameDriver.Story.Stage.PlayerDistance("bottom"), 0.3f);
        }

        [UnityTest]
        public IEnumerator Hazards_KnockYouBack_UnlessGentle()
        {
            yield return WaitFor(Waiting.Explore);
            StageView stage = GameDriver.Story.Stage;
            int hits = 0;
            stage.Hazards.Hit += _ => hits++;
            stage.Hazards.Flare("start");
            Vector3 start = stage.Player.transform.position;
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0, hits, "there is time to move away");
            yield return GameDriver.Until(() => hits > 0, 4, "the fire");
            yield return new WaitForSeconds(0.6f);
            Assert.Greater((stage.Player.transform.position - start).magnitude, 0.8f);
            Assert.AreEqual(Waiting.Explore, GameDriver.Story.Waiting);
            stage.Player.transform.position = start;
            stage.Hazards.Gentle = GameSettings.Gentle = true;
            yield return new WaitForSeconds(4.5f);
            Assert.AreEqual(1, hits);
        }

        [UnityTest]
        public IEnumerator Gamepad_ChoosesOneOption_AndOnePressIsOneStep()
        {
            GameRoot.Instance.StartChapter(GameRoot.Instance.Catalog.Chapters[2]);
            yield return GameDriver.Settle();
            Time.timeScale = 5f;
            yield return WaitFor(Waiting.Line);
            Time.timeScale = 1f;
            string first = GameDriver.Story.LineText;
            yield return new WaitForSeconds(0.3f);
            InputSystem.QueueStateEvent(gamepad, new GamepadState(GamepadButton.South));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(Waiting.Choice, GameDriver.Story.Waiting, "a held button must not also pick: " + first);
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(gamepad, new GamepadState { leftStick = Vector2.down });
            yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(gamepad, new GamepadState(GamepadButton.South));
            yield return WaitFor(Waiting.Line);
            StringAssert.Contains("my partner", GameDriver.Story.LineText, "the second option brings the boy forward");
        }

        [UnityTest]
        public IEnumerator Escape_PausesAndResumes()
        {
            yield return WaitFor(Waiting.Explore);
            for (int i = 0; i < 2; i++)
            {
                Keys(Key.Escape);
                yield return new WaitForSecondsRealtime(0.2f);
                Keys();
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.AreEqual(i == 0 ? 0f : 1f, Time.timeScale);
            }
        }

        [UnityTest]
        public IEnumerator Gamepad_MovesTheMapCursor()
        {
            yield return GameDriver.OpenLand("weeks=4");
            string before = Selected();
            InputSystem.QueueStateEvent(gamepad, new GamepadState { rightStick = Vector2.right });
            yield return new WaitForSecondsRealtime(1.2f);
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return null;
            Assert.AreNotEqual(before, Selected());
        }

        /// <summary>The editor's menus ignore gamepads unless its window is in front. A built player has no such limit.</summary>
        private static void NeedsFocus()
        {
            if (Application.isEditor && !Application.isFocused) Assert.Ignore("Run this in a player: -testPlatform StandaloneWindows64");
        }

        private IEnumerator Tap(GamepadButton button)
        {
            InputSystem.QueueStateEvent(gamepad, new GamepadState(button));
            yield return new WaitForSecondsRealtime(0.1f);
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return new WaitForSecondsRealtime(0.1f);
        }

        private static string Focused() => (GameDriver.Root.focusController.focusedElement as VisualElement)?.name;

        private static bool Visible(string name) => GameDriver.Root.Q(name).resolvedStyle.display != DisplayStyle.None;

        [UnityTest]
        public IEnumerator Gamepad_AloneStartsAGame()
        {
            NeedsFocus();
            yield return GameDriver.Boot();
            // There is a save from SetUp, so Continue comes first.
            Assert.AreEqual("continue", Focused());
            yield return Tap(GamepadButton.DpadDown);
            Assert.AreEqual("new-game", Focused());
            yield return Tap(GamepadButton.South);
            Assert.AreEqual("begin", Focused());
            yield return Tap(GamepadButton.East);
            Assert.AreEqual("new-game", Focused(), "B goes back");
            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.South);
            yield return GameDriver.Until(() => GameDriver.Scene == GameRoot.StoryScene, 5, "the story to open");
        }

        [UnityTest]
        public IEnumerator Gamepad_PausesChangesSettingsAndResumes_WithoutSkippingALine()
        {
            NeedsFocus();
            GameRoot.Instance.StartChapter(GameRoot.Instance.Catalog.Chapters[2]);
            yield return GameDriver.Settle();
            yield return WaitFor(Waiting.Line);
            string line = GameDriver.Story.LineText;
            yield return Tap(GamepadButton.Start);
            Assert.AreEqual("resume", Focused());
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            Assert.AreEqual("text-size", Focused());
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            Assert.IsTrue(GameSettings.PlainFont);
            Assert.IsFalse(GameDriver.Root.ClassListContains("period-font"));
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            Assert.IsTrue(GameSettings.Gentle);
            for (int i = 0; i < 4; i++) yield return Tap(GamepadButton.DpadDown);
            Assert.AreEqual("volume", Focused());
            yield return Tap(GamepadButton.DpadLeft);
            Assert.Less(GameSettings.Volume, 0.8f);
            yield return Tap(GamepadButton.East);
            Assert.AreEqual(0f, Time.timeScale, "B closes the settings but not the pause menu");
            Assert.AreEqual("resume", Focused());
            yield return Tap(GamepadButton.South);
            Assert.AreEqual(1f, Time.timeScale);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(line, GameDriver.Story.LineText, "resuming must not also continue");
        }

        [UnityTest]
        public IEnumerator Gamepad_RunsTheLandMap()
        {
            NeedsFocus();
            yield return GameDriver.OpenLand("weeks=9");
            LandScreen land = GameDriver.Land;
            int week = land.Game.State.week;
            yield return Tap(GamepadButton.North);
            Assert.AreEqual(week + 1, land.Game.State.week);
            yield return Tap(GamepadButton.West);
            Assert.IsTrue(Visible("ledger"));
            yield return Tap(GamepadButton.East);
            Assert.IsFalse(Visible("ledger"));
            land.Select(9, 6);
            GameDriver.Root.Q<Button>("pitch-fair").Focus();
            yield return Tap(GamepadButton.South);
            Assert.IsTrue(Visible("pitch"));
            StringAssert.StartsWith("approach-", Focused());
            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.East);
            Assert.AreEqual("pitch-leave", Focused(), "B points at the way out first");
            yield return Tap(GamepadButton.South);
            Assert.IsFalse(Visible("pitch"));
            yield return null;
            Assert.IsTrue(MenuFocus.Usable((VisualElement)GameDriver.Root.focusController.focusedElement));
        }

        [UnityTest]
        public IEnumerator Gamepad_ButtonsCanBeSwapped()
        {
            NeedsFocus();
            yield return GameDriver.OpenLand("weeks=9");
            yield return Tap(GamepadButton.Start);
            GameDriver.Click("open-settings");
            yield return null;
            GameDriver.Root.Q<Button>("key-Gamepad-Next-Week").Focus();
            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.West);
            yield return new WaitForSecondsRealtime(0.2f);
            InputActionAsset controls = GameRoot.Instance.Controls;
            StringAssert.EndsWith("buttonWest", PadPath(controls, "Next Week"));
            StringAssert.EndsWith("buttonNorth", PadPath(controls, "Promises"));
            GameDriver.Click("reset-keys");
            StringAssert.EndsWith("buttonNorth", PadPath(controls, "Next Week"));
        }

        private static string PadPath(InputActionAsset controls, string action)
        {
            foreach (InputBinding binding in controls.FindAction(action).bindings)
                if (binding.groups == "Gamepad") return binding.effectivePath;
            return null;
        }

        [UnityTest]
        public IEnumerator Gamepad_PromptsFollowTheDevice_AndUnpluggingPauses()
        {
            yield return WaitFor(Waiting.Explore);
            VisualElement glyph = GameDriver.Root.Q("prompt").Q(className: "glyph");
            yield return Tap(GamepadButton.DpadUp);
            Assert.IsTrue(glyph.ClassListContains("glyph-pad-south"));
            Keys(Key.W);
            yield return new WaitForSecondsRealtime(0.1f);
            Keys();
            Assert.IsTrue(glyph.ClassListContains("glyph-key"));
            yield return Tap(GamepadButton.DpadUp);
            InputSystem.RemoveDevice(gamepad);
            yield return null;
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(Visible("pause-menu"));
        }

        private static string Selected() =>
            GameDriver.Root.Q<Label>("tract-name").text;
    }
}
