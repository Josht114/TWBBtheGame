using System;
using System.IO;
using UnityEngine;

namespace Oil.Core
{
    /// <summary>Reads and writes the autosave as versioned JSON.</summary>
    public class SaveService
    {
        private readonly string path;
        private readonly string tempPath;
        private readonly string backupPath;

        public SaveService(string directory)
        {
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "autosave.json");
            tempPath = path + ".tmp";
            backupPath = path + ".bak";
        }

        public bool HasSave => File.Exists(path) || File.Exists(backupPath);

        /// <summary>Writes to a temporary file first, so a crash cannot destroy the existing save.</summary>
        public void Save(SaveData data)
        {
            File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
            if (File.Exists(path)) File.Replace(tempPath, path, backupPath);
            else File.Move(tempPath, path);
        }

        /// <summary>Loads the autosave, falling back to the previous one if it is unreadable.</summary>
        public bool TryLoad(out SaveData data) => TryRead(path, out data) || TryRead(backupPath, out data);

        private static bool TryRead(string file, out SaveData data)
        {
            data = null;
            if (!File.Exists(file)) return false;
            try
            {
                // Start from version 0 so a file without a version is rejected, not assumed current.
                var loaded = new SaveData { version = 0 };
                JsonUtility.FromJsonOverwrite(File.ReadAllText(file), loaded);
                // Versions 1 and 2 only lacked fields whose defaults mean "not started yet".
                if (loaded.version == 1 || loaded.version == 2) loaded.version = SaveData.CurrentVersion;
                if (loaded.version != SaveData.CurrentVersion || string.IsNullOrEmpty(loaded.chapterId))
                {
                    Debug.LogWarning($"Ignoring save with unsupported version {loaded.version}: {file}");
                    return false;
                }
                data = loaded;
                return true;
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not read save {file}: {e.Message}");
                return false;
            }
        }
    }
}
