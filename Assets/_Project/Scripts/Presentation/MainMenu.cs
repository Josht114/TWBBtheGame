using Oil.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Oil.Presentation
{
    /// <summary>Continue, new game with its content warning, settings and quit.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenu : MonoBehaviour
    {
        private const string Warning = "This story contains violence and killing, a serious accident to a child, a parent's cruelty, "
            + "talk of a child being hit, religious humiliation and heavy drinking.\n\n"
            + "You can have the most violent scenes summarised, and change this at any time in Settings.";

        private InputAction backAction;
        private VisualElement warning;
        private System.Action back;

        // Start, not OnEnable: GameRoot must finish Awake first.
        private void Start()
        {
            GameRoot game = GameRoot.Instance;
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            var continueButton = root.Q<Button>("continue");
            var newGame = root.Q<Button>("new-game");
            var message = root.Q<Label>("message");
            VisualElement menu = root.Q("menu");
            warning = root.Q("warning");
            backAction = game.Controls.FindAction("Back", true);
            var settings = new SettingsPanel(root, game, () => root.Q<Button>("open-settings").Focus());

            continueButton.SetEnabled(game.HasSave);
            continueButton.clicked += () =>
            {
                if (!game.Continue()) message.text = "The save could not be loaded.";
            };
            newGame.clicked += () =>
            {
                menu.style.display = DisplayStyle.None;
                warning.style.display = DisplayStyle.Flex;
                root.Q<Button>("begin").Focus();
            };
            root.Q<Label>("warning-text").text = Warning
                + (game.HasSave ? "\n\nBeginning a new game replaces the one you have saved." : "");
            root.Q<Button>("begin").clicked += () => Begin(false);
            root.Q<Button>("begin-summarised").clicked += () => Begin(true);
            back = () =>
            {
                warning.style.display = DisplayStyle.None;
                menu.style.display = DisplayStyle.Flex;
                newGame.Focus();
            };
            root.Q<Button>("back").clicked += back;
            MenuFocus.Keep(root, "new-game");
            root.Q<Button>("open-settings").clicked += settings.Open;
            root.Q<Button>("quit").clicked += Application.Quit;
            warning.style.display = DisplayStyle.None;
            (game.HasSave ? continueButton : newGame).Focus();
        }

        private void Update()
        {
            if (warning.style.display == DisplayStyle.Flex && backAction.WasPressedThisFrame()) back();
        }

        private static void Begin(bool summarised)
        {
            GameSettings.SkipIntense = summarised;
            GameSettings.Save();
            GameRoot.Instance.NewGame();
        }
    }
}
