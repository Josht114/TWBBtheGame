using Oil.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Oil.Presentation
{
    /// <summary>Pause, settings and leaving, over whichever screen is open.</summary>
    public class PauseMenu
    {
        private readonly VisualElement panel;
        private readonly Button resume;
        private readonly SettingsPanel settings;
        private readonly InputAction pauseAction;

        public bool IsOpen { get; private set; }

        public PauseMenu(VisualElement root, GameRoot game, string saveNote)
        {
            panel = new VisualElement { name = "pause-menu" };
            panel.AddToClassList("overlay");
            var heading = new Label("Paused");
            heading.AddToClassList("title");
            panel.Add(heading);
            resume = Add("resume", "Resume", Toggle);
            settings = new SettingsPanel(root, game, () => resume.Focus());
            Add("open-settings", "Settings", settings.Open);
            Add("quit-to-menu", "Quit to menu", () =>
            {
                Time.timeScale = 1f;
                game.ReturnToMenu();
            });
            var note = new Label(saveNote);
            note.AddToClassList("text");
            panel.Add(note);
            root.Add(panel);
            settings.BringToFront();
            panel.style.display = DisplayStyle.None;

            root.Q<Button>("pause").clicked += Toggle;
            pauseAction = game.Controls.FindAction("Pause", true);
            // Polled through the panel's scheduler, which stops when the screen goes away.
            root.schedule.Execute(() =>
            {
                if (pauseAction.WasPressedThisFrame() && !settings.IsOpen) Toggle();
            }).Every(0);
        }

        private Button Add(string name, string text, System.Action action)
        {
            var button = new Button(action) { name = name, text = text };
            button.AddToClassList("menu-button");
            panel.Add(button);
            return button;
        }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            Time.timeScale = IsOpen ? 0f : 1f;
            panel.style.display = IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            if (IsOpen) resume.Focus();
        }
    }
}
