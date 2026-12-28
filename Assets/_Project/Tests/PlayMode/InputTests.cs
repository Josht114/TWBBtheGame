using System.Collections;
using NUnit.Framework;
using Oil.Core;
using Oil.Presentation;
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

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Batch mode never has focus, and unfocused input is ignored by default.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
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
            Application.runInBackground = false;
            yield return driver.Close();
        }

        private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        private static IEnumerator WaitFor(Waiting what) =>
            GameDriver.Until(() => GameDriver.Story.Waiting == what, 20, what.ToString());

        [UnityTest]
        public IEnumerator Keyboard_WalksToTheVeinAndWorksIt()
        {
            yield return WaitFor(Waiting.Walk);
            Vector3 start = GameDriver.Story.Stage.Player.transform.position;
            Keys(Key.D, Key.W);
            yield return new WaitForSeconds(0.5f);
            Vector3 moved = GameDriver.Story.Stage.Player.transform.position - start;
            Assert.Greater(moved.x, 0.5f);
            Assert.Greater(moved.z, 0.5f);
            Keys();
            yield return null;
            // E from far away walks there; E again starts the work.
            Keys(Key.E);
            yield return new WaitForSeconds(0.1f);
            Keys();
            yield return GameDriver.Until(() => GameDriver.Story.Stage.PlayerDistance("vein") < 1f, 10, "walking there");
            Assert.AreEqual(Waiting.Walk, GameDriver.Story.Waiting);
            Keys(Key.E);
            yield return new WaitForSeconds(0.1f);
            Keys();
            yield return WaitFor(Waiting.Work);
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
            yield return WaitFor(Waiting.Walk);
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
            Assert.IsTrue(GameSettings.NoTiming);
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
            yield return WaitFor(Waiting.Walk);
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
