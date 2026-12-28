using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Oil.Core
{
    /// <summary>
    /// Lives for the whole session. Owns the current game state, chapter flow and saving.
    /// Starts in the Boot scene, which is also the main menu.
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        public const string BootScene = "Boot";
        public const string StoryScene = "Story";
        public const string LandScene = "Land";

        [SerializeField] private ChapterCatalog catalog;
        [SerializeField] private NameTable names;
        [SerializeField] private LandDef land;
        [SerializeField] private InputActionAsset controls;

        private SaveService saves;

        public static GameRoot Instance { get; private set; }

        /// <summary>Tests set this so they never touch the player's real save.</summary>
        public static string SaveDirectoryOverride { get; set; }

        public ChapterCatalog Catalog => catalog;
        public NameTable Names => names;
        public LandDef Land => land;
        public InputActionAsset Controls => controls;
        public SaveData State { get; private set; }
        public ChapterDef CurrentChapter { get; private set; }
        public bool HasSave => saves.HasSave;
        public ActiveInput Input { get; private set; }

        private void Awake()
        {
            // Returning to the menu reloads Boot, which contains a second copy.
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            saves = new SaveService(SaveDirectoryOverride ?? Path.Combine(Application.persistentDataPath, "Saves"));
            if (SaveDirectoryOverride == null) GameSettings.Load();
            ApplySettings();
            controls.Enable();
            Input = gameObject.AddComponent<ActiveInput>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ApplySettings()
        {
            controls.LoadBindingOverridesFromJson(GameSettings.BindingOverrides);
            AudioListener.volume = GameSettings.Volume;
        }

        public void NewGame()
        {
            State = new SaveData();
            State.simulation.randomSeed = Random.Range(1, int.MaxValue);
            StartChapter(catalog.First);
        }

        /// <summary>Restores the last save. Returns false if there is none that can be used.</summary>
        public bool Continue()
        {
            if (!saves.TryLoad(out SaveData loaded)) return false;
            if (!catalog.TryGet(loaded.chapterId, out ChapterDef chapter))
            {
                Debug.LogWarning($"Save refers to unknown chapter '{loaded.chapterId}'.");
                return false;
            }
            State = loaded;
            CurrentChapter = chapter;
            SceneManager.LoadScene(string.IsNullOrEmpty(State.landGoal) ? StoryScene : LandScene);
            return true;
        }

        /// <summary>Moves the story to a chapter and autosaves at its start.</summary>
        public void StartChapter(ChapterDef chapter)
        {
            State.chapterId = chapter.Id;
            State.storyState = "";
            State.landGoal = "";
            CurrentChapter = chapter;
            Save();
            SceneManager.LoadScene(StoryScene);
        }

        /// <summary>Opens the next chapter, or the menu after the last one.</summary>
        public void FinishChapter()
        {
            ChapterDef next = catalog.After(CurrentChapter);
            if (next != null) StartChapter(next);
            else ReturnToMenu();
        }

        /// <summary>Hands over to the land map until the goal is met, then the story picks up from storyState.</summary>
        public void EnterLand(string goal, string objective, string storyState)
        {
            State.storyState = storyState;
            State.landGoal = goal;
            State.landObjective = objective;
            State.landGoalStartWeek = State.simulation.week;
            Save();
            SceneManager.LoadScene(LandScene);
        }

        public void ReturnToStory()
        {
            State.landGoal = "";
            Save();
            SceneManager.LoadScene(StoryScene);
        }

        /// <summary>Saves the story so that loading resumes at this point.</summary>
        public void SaveStory(string storyState)
        {
            State.storyState = storyState;
            Save();
        }

        public void Save() => saves.Save(State);

        public void ReturnToMenu()
        {
            CurrentChapter = null;
            State = null;
            SceneManager.LoadScene(BootScene);
        }
    }
}
