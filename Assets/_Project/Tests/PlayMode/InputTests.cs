using System.Collections;
using NUnit.Framework;
using Oil.Core;
using Oil.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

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
            keyboard = InputSystem.AddDevice<Keyboard>();
            gamepad = InputSystem.AddDevice<Gamepad>();
            yield return driver.Open();
            yield return GameDriver.NewGame();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(gamepad);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.ResetAndDisableNonBackgroundDevices;
            InputSystem.settings.editorInputBehaviorInPlayMode = default;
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

        private static string Selected() =>
            UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(GameDriver.Root, "tract-name").text;
    }
}
