using System;
using Oil.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;

namespace Oil.Presentation
{
    /// <summary>Reading, comfort, sound and key settings. Changes apply at once.</summary>
    public class SettingsPanel
    {
        private static readonly string[] SizeNames = { "Normal", "Large", "Largest" };

        private readonly VisualElement root;
        private readonly VisualElement panel;
        private readonly ScrollView list;
        private readonly GameRoot game;
        private readonly Action closed;
        private readonly InputAction back, pause;
        private InputActionRebindingExtensions.RebindingOperation rebinding;
        private Action uncover;

        public int ClosedFrame { get; private set; } = -1;

        public bool IsOpen => panel.style.display == DisplayStyle.Flex;

        public SettingsPanel(VisualElement root, GameRoot game, Action closed)
        {
            this.root = root;
            this.game = game;
            this.closed = closed;
            panel = new VisualElement { name = "settings" };
            panel.AddToClassList("overlay");
            var heading = new Label("Settings");
            heading.AddToClassList("heading");
            panel.Add(heading);
            list = new ScrollView();
            list.AddToClassList("settings-list");
            // Moving with a gamepad scrolls the list along.
            list.RegisterCallback<FocusInEvent>(e => list.ScrollTo((VisualElement)e.target));
            panel.Add(list);
            var done = new Button(Close) { name = "settings-done", text = "Done" };
            done.AddToClassList("menu-button");
            panel.Add(done);
            panel.style.display = DisplayStyle.None;
            panel.RegisterCallback<DetachFromPanelEvent>(_ => StopRebinding());
            root.Add(panel);
            ApplyTextStyle(root);
            back = game.Controls.FindAction("Back", true);
            pause = game.Controls.FindAction("Pause", true);
            root.schedule.Execute(() =>
            {
                if (IsOpen && rebinding == null && (back.WasPressedThisFrame() || pause.WasPressedThisFrame())) Close();
            }).Every(0);
        }

        public void BringToFront() => panel.BringToFront();

        public void Open()
        {
            panel.style.display = DisplayStyle.Flex;
            uncover = MenuFocus.Cover(panel);
            Build();
            list.Q<Button>("text-size").Focus();
        }

        private void Close()
        {
            StopRebinding();
            GameSettings.Save();
            panel.style.display = DisplayStyle.None;
            ClosedFrame = Time.frameCount;
            uncover();
            closed();
        }

        public static void ApplyTextStyle(VisualElement root)
        {
            root.EnableInClassList("period-font", !GameSettings.PlainFont);
            for (int i = 1; i < GameSettings.TextSizes; i++) root.EnableInClassList("text-size-" + i, GameSettings.TextSize == i);
        }

        private void Build()
        {
            list.Clear();
            Row("Text size", Button("text-size", SizeNames[GameSettings.TextSize], () =>
            {
                GameSettings.TextSize = (GameSettings.TextSize + 1) % GameSettings.TextSizes;
                ApplyTextStyle(root);
                Rebuild("text-size");
            }));
            Row("Font", Button("font", GameSettings.PlainFont ? "Plain" : "Period", () =>
            {
                GameSettings.PlainFont = !GameSettings.PlainFont;
                ApplyTextStyle(root);
                Rebuild("font");
            }));
            Switch("gentle", "Gentle action: nothing knocks you over", GameSettings.Gentle, v => GameSettings.Gentle = v);
            Switch("skip-intense", "Summarise the most violent scenes", GameSettings.SkipIntense, v => GameSettings.SkipIntense = v);
            Switch("captions", "Describe sounds on screen", GameSettings.SoundCaptions, v => GameSettings.SoundCaptions = v);
            Switch("vibration", "Gamepad vibration", GameSettings.Vibration, v => GameSettings.Vibration = v);

            var volume = new Slider(0, 1) { name = "volume", value = GameSettings.Volume };
            volume.AddToClassList("setting-control");
            volume.RegisterValueChangedCallback(e => { GameSettings.Volume = e.newValue; game.ApplySettings(); });
            Row("Volume", volume);

            InputAction move = game.Controls.FindAction("Move", true);
            foreach (string part in new[] { "up", "down", "left", "right" }) KeyRow("Move " + part, move, move.bindings.IndexOf(b => b.name == part));
            string[] actions = { "Interact", "Run", "Back", "Next Week", "Promises", "Underground", "Pause" };
            foreach (string name in actions) KeyRow(name, name, "Keyboard");
            foreach (string name in actions) KeyRow("Gamepad: " + name, name, "Gamepad");
            Row("Keys and buttons", Button("reset-keys", "Reset to defaults", () =>
            {
                GameSettings.BindingOverrides = "";
                game.Controls.RemoveAllBindingOverrides();
                ActiveInput.BindingsChanged();
                Rebuild("reset-keys");
            }));
        }

        private void Rebuild(string focus)
        {
            Build();
            list.Q(focus).Focus();
        }

        private void Row(string label, VisualElement control)
        {
            var row = new VisualElement();
            row.AddToClassList("setting-row");
            var text = new Label(label);
            text.AddToClassList("text");
            row.Add(text);
            row.Add(control);
            list.Add(row);
        }

        private static Button Button(string name, string text, Action action)
        {
            var button = new Button(action) { name = name, text = text };
            button.AddToClassList("small-button");
            button.AddToClassList("setting-control");
            return button;
        }

        private void Switch(string name, string label, bool value, Action<bool> set) =>
            Row(label, Button(name, value ? "On" : "Off", () => { set(!value); Rebuild(name); }));

        private void KeyRow(string label, string actionName, string device)
        {
            InputAction action = game.Controls.FindAction(actionName, true);
            KeyRow(label, action, action.bindings.IndexOf(b => b.path.StartsWith($"<{device}>")));
        }

        private void KeyRow(string label, InputAction action, int binding)
        {
            string device = action.bindings[binding].path.StartsWith("<Gamepad>") ? "<Gamepad>" : "<Keyboard>";
            string name = "key-" + label.Replace(":", "").Replace(' ', '-');
            Button button = null;
            button = Button(name, action.GetBindingDisplayString(binding), () =>
            {
                StopRebinding();
                button.text = device == "<Gamepad>" ? "Press a button..." : "Press a key...";
                string before = action.bindings[binding].effectivePath;
                game.Controls.Disable();
                rebinding = action.PerformInteractiveRebinding(binding)
                    .WithControlsHavingToMatchPath(device)
                    // The sticks and d-pad always move, so menus stay usable.
                    .WithControlsExcluding("<Gamepad>/leftStick")
                    .WithControlsExcluding("<Gamepad>/rightStick")
                    .WithControlsExcluding("<Gamepad>/dpad")
                    // Someone without a keyboard can wait instead of pressing Escape.
                    .WithTimeout(8)
                    .WithCancelingThrough("<Keyboard>/escape")
                    .OnCancel(_ => Rebound(name))
                    .OnComplete(_ => { Swap(action, binding, before); Rebound(name); })
                    .Start();
            });
            Row(label, button);
        }

        /// <summary>One key must not do two things, so whatever had this key gets the old one.</summary>
        private void Swap(InputAction action, int binding, string before)
        {
            string taken = action.bindings[binding].effectivePath;
            foreach (InputAction other in game.Controls)
                for (int i = 0; i < other.bindings.Count; i++)
                    if ((other != action || i != binding) && other.bindings[i].effectivePath == taken)
                        other.ApplyBindingOverride(i, before);
        }

        private void Rebound(string name)
        {
            StopRebinding();
            GameSettings.BindingOverrides = game.Controls.SaveBindingOverridesAsJson();
            ActiveInput.BindingsChanged();
            Rebuild(name);
        }

        private void StopRebinding()
        {
            if (rebinding == null) return;
            rebinding.Dispose();
            rebinding = null;
            game.Controls.Enable();
        }
    }
}
