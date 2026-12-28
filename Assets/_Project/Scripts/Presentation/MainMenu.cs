using Oil.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Oil.Presentation
{
    /// <summary>New game, continue and quit.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenu : MonoBehaviour
    {
        // Start, not OnEnable: GameRoot must finish Awake first.
        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            var continueButton = root.Q<Button>("continue");
            var message = root.Q<Label>("message");

            continueButton.SetEnabled(GameRoot.Instance.HasSave);
            continueButton.clicked += () =>
            {
                if (!GameRoot.Instance.Continue()) message.text = "The save could not be loaded.";
            };
            root.Q<Button>("new-game").clicked += () => GameRoot.Instance.NewGame();
            root.Q<Button>("quit").clicked += Application.Quit;
        }
    }
}
