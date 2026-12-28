using System;
using Oil.Core;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UIElements;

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
        private InputActionRebindingExtensions.RebindingOperation rebinding;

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
            panel.Add(list);
            var done = new Button(Close) { name = "settings-done", text = "Done" };
            done.AddToClassList("menu-button");
            panel.Add(done);
            panel.style.display = DisplayStyle.None;
            panel.RegisterCallback<DetachFromPanelEvent>(_ => StopRebinding());
            root.Add(panel);
            ApplyTextSize(root);
        }

        public void BringToFront() => panel.BringToFront();

        public void Open()
        {
            panel.style.display = DisplayStyle.Flex;
            Build();
            list.Q<Button>("text-size").Focus();
        }

        private void Close()
        {
            StopRebinding();
            GameSettings.Save();
            panel.style.display = DisplayStyle.None;
            closed();
        }

        public static void ApplyTextSize(VisualElement root)
        {
            for (int i = 1; i < GameSettings.TextSizes; i++) root.EnableInClassList("text-size-" + i, GameSettings.TextSize == i);
        }

        private void Build()
        {
            list.Clear();
            Row("Text size", Button("text-size", SizeNames[GameSettings.TextSize], () =>
            {
                GameSettings.TextSize = (GameSettings.TextSize + 1) % GameSettings.TextSizes;
                ApplyTextSize(root);
                Rebuild("text-size");
            }));
            Switch("no-timing", "Physical work without timing", GameSettings.NoTiming, v => GameSettings.NoTiming = v);
            Switch("skip-intense", "Summarise the most violent scenes", GameSettings.SkipIntense, v => GameSettings.SkipIntense = v);
            Switch("captions", "Describe sounds on screen", GameSettings.SoundCaptions, v => GameSettings.SoundCaptions = v);

            var volume = new Slider(0, 1) { name = "volume", value = GameSettings.Volume };
            volume.AddToClassList("setting-control");
            volume.RegisterValueChangedCallback(e => { GameSettings.Volume = e.newValue; game.ApplySettings(); });
            Row("Volume", volume);

            InputAction move = game.Controls.FindAction("Move", true);
            foreach (string part in new[] { "up", "down", "left", "right" }) KeyRow("Move " + part, move, move.bindings.IndexOf(b => b.name == part));
            foreach (string action in new[] { "Interact", "Pause" }) KeyRow(action, game.Controls.FindAction(action, true), 0);
            Row("Keys", Button("reset-keys", "Reset to defaults", () =>
            {
                GameSettings.BindingOverrides = "";
                game.Controls.RemoveAllBindingOverrides();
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

        private void KeyRow(string label, InputAction action, int binding)
        {
            string name = "key-" + label.Replace(' ', '-');
            Button button = null;
            button = Button(name, action.GetBindingDisplayString(binding), () =>
            {
                StopRebinding();
                button.text = "Press a key...";
                game.Controls.Disable();
                rebinding = action.PerformInteractiveRebinding(binding)
                    .WithControlsHavingToMatchPath("<Keyboard>")
                    .WithCancelingThrough("<Keyboard>/escape")
                    .OnCancel(_ => Rebound(name))
                    .OnComplete(_ => Rebound(name))
                    .Start();
            });
            Row(label, button);
        }

        private void Rebound(string name)
        {
            StopRebinding();
            GameSettings.BindingOverrides = game.Controls.SaveBindingOverridesAsJson();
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
