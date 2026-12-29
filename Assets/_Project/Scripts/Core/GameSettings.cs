using UnityEngine;

namespace Oil.Core
{
    /// <summary>Player preferences. Kept separate from saves, so they apply to every playthrough.</summary>
    public static class GameSettings
    {
        public const int TextSizes = 3;

        public static int TextSize = 0;
        /// <summary>A plain modern font instead of the period one, which some people find harder to read.</summary>
        public static bool PlainFont;
        /// <summary>Falling debris and fire are seen but never knock you over, and work takes one go.</summary>
        public static bool Gentle;
        /// <summary>The most intense scenes are summarised instead of played.</summary>
        public static bool SkipIntense;
        /// <summary>Important sounds are described on screen.</summary>
        public static bool SoundCaptions = true;
        public static bool Vibration = true;
        public static float Volume = 0.8f;
        public static string BindingOverrides = "";

        public static void Load()
        {
            TextSize = Mathf.Clamp(PlayerPrefs.GetInt("textSize", 0), 0, TextSizes - 1);
            PlainFont = PlayerPrefs.GetInt("plainFont", 0) == 1;
            Gentle = PlayerPrefs.GetInt("gentle", 0) == 1;
            SkipIntense = PlayerPrefs.GetInt("skipIntense", 0) == 1;
            SoundCaptions = PlayerPrefs.GetInt("soundCaptions", 1) == 1;
            Vibration = PlayerPrefs.GetInt("vibration", 1) == 1;
            Volume = PlayerPrefs.GetFloat("volume", 0.8f);
            BindingOverrides = PlayerPrefs.GetString("bindings", "");
        }

        public static void Save()
        {
            // Tests change settings in memory and must not overwrite the player's own.
            if (GameRoot.SaveDirectoryOverride != null) return;
            PlayerPrefs.SetInt("textSize", TextSize);
            PlayerPrefs.SetInt("plainFont", PlainFont ? 1 : 0);
            PlayerPrefs.SetInt("gentle", Gentle ? 1 : 0);
            PlayerPrefs.SetInt("skipIntense", SkipIntense ? 1 : 0);
            PlayerPrefs.SetInt("soundCaptions", SoundCaptions ? 1 : 0);
            PlayerPrefs.SetInt("vibration", Vibration ? 1 : 0);
            PlayerPrefs.SetFloat("volume", Volume);
            PlayerPrefs.SetString("bindings", BindingOverrides);
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            TextSize = 0;
            PlainFont = Gentle = SkipIntense = false;
            SoundCaptions = Vibration = true;
            Volume = 0.8f;
            BindingOverrides = "";
        }
    }
}
