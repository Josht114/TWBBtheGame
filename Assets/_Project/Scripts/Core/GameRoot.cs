using System.IO;
using UnityEngine;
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

        [SerializeField] private ChapterCatalog catalog;
        [SerializeField] private NameTable names;

        private SaveService saves;

        public static GameRoot Instance { get; private set; }

        /// <summary>Tests set this so they never touch the player's real save.</summary>
        public static string SaveDirectoryOverride { get; set; }

        public ChapterCatalog Catalog => catalog;
        public NameTable Names => names;
        public SaveData State { get; private set; }
        public ChapterDef CurrentChapter { get; private set; }
        public bool HasSave => saves.HasSave;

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
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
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
            Enter(chapter);
            return true;
        }

        /// <summary>Moves the story to a chapter and autosaves at its start.</summary>
        public void StartChapter(ChapterDef chapter)
        {
            State.chapterId = chapter.Id;
            Save();
            Enter(chapter);
        }

        public void Save() => saves.Save(State);

        public void ReturnToMenu()
        {
            CurrentChapter = null;
            State = null;
            SceneManager.LoadScene(BootScene);
        }

        private void Enter(ChapterDef chapter)
        {
            CurrentChapter = chapter;
            SceneManager.LoadScene(chapter.SceneName);
        }
    }
}
