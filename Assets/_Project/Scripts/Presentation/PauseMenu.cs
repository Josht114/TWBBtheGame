using System;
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
        private readonly InputAction pauseAction, backAction;
        private Action uncover;

        public bool IsOpen { get; private set; }

        public PauseMenu(VisualElement root, GameRoot game, string saveNote)
        {
            panel = new VisualElement { name = "pause-menu" };
            panel.AddToClassList("overlay");
            var heading = new Label("Paused");
            heading.AddToClassList("title");
            panel.Add(heading);
            var card = new VisualElement();
            card.AddToClassList("card-panel");
            panel.Add(card);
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
            backAction = game.Controls.FindAction("Back", true);
            // Polled through the panel's scheduler, which stops when the screen goes away.
            root.schedule.Execute(() =>
            {
                // The press that closed the settings must not also close this.
                if (settings.IsOpen || settings.ClosedFrame == Time.frameCount) return;
                if (pauseAction.WasPressedThisFrame() || (IsOpen && backAction.WasPressedThisFrame())) Toggle();
            }).Every(0);
            Action padLost = () => { if (!IsOpen) Toggle(); };
            ActiveInput.PadLost += padLost;
            panel.RegisterCallback<DetachFromPanelEvent>(_ => ActiveInput.PadLost -= padLost);
            MenuFocus.Keep(root, "next-week");
        }

        private Button Add(string name, string text, Action action)
        {
            var button = new Button(action) { name = name, text = text };
            button.AddToClassList("menu-button");
            panel.Q(className: "card-panel").Add(button);
            return button;
        }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            Time.timeScale = IsOpen ? 0f : 1f;
            panel.style.display = IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            if (IsOpen)
            {
                uncover = MenuFocus.Cover(panel);
                resume.Focus();
            }
            else uncover();
        }
    }
}
