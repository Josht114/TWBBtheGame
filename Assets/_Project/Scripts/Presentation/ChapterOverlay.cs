using Oil.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Oil.Presentation
{
    /// <summary>Temporary in-chapter panel for testing saving. Replaced by the ledger interface.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class ChapterOverlay : MonoBehaviour
    {
        private Label status;

        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            status = root.Q<Label>("status");

            // Allows pressing Play directly in a chapter scene, without going through Boot.
            if (GameRoot.Instance == null || GameRoot.Instance.State == null)
            {
                status.text = "Start from the Boot scene to save and load.";
                root.Q("buttons").SetEnabled(false);
                return;
            }

            root.Q<Label>("title").text = GameRoot.Instance.CurrentChapter.Title;
            root.Q<Button>("next-week").clicked += () => { GameRoot.Instance.State.simulation.week++; Refresh(); };
            root.Q<Button>("save").clicked += () => { GameRoot.Instance.Save(); Refresh("Saved."); };
            root.Q<Button>("reload").clicked += () => GameRoot.Instance.Continue();
            root.Q<Button>("menu").clicked += () => GameRoot.Instance.ReturnToMenu();
            Refresh();
        }

        private void Refresh(string note = "") =>
            status.text = $"Week {GameRoot.Instance.State.simulation.week}  {note}";
    }
}
