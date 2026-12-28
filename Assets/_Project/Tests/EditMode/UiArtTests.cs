using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Oil.Core;
using Oil.World;
using UnityEditor;
using UnityEngine;

namespace Oil.Tests.EditMode
{
    /// <summary>Pictures are chosen by name at run time, so a missing one would only show as a blank.</summary>
    public class UiArtTests
    {
        private const string Folder = "Assets/_Project/";
        private static readonly string Styles = File.ReadAllText(Folder + "UI/Art.uss");

        private static void AssertPicture(string name) => StringAssert.Contains($".{name.Replace('_', '-')} {{", Styles);

        [Test]
        public void EveryStyledPicture_Exists()
        {
            string all = Styles + File.ReadAllText(Folder + "UI/Game.uss");
            foreach (Match match in Regex.Matches(all, "url\\(\"\\.\\./([^\"]+)\"\\)"))
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + match.Groups[1].Value), match.Value);
        }

        [Test]
        public void EverySpeakerAndLandowner_HasAPortrait()
        {
            var speakers = Directory.GetFiles(Folder + "Dialogue", "*.ink")
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), "^\\s*([a-z_]+):", RegexOptions.Multiline).Cast<Match>())
                .Select(m => m.Groups[1].Value).Distinct().ToList();
            Assert.Greater(speakers.Count, 10);
            foreach (string speaker in speakers) AssertPicture("portrait-" + speaker);
            var cast = Directory.GetFiles(Folder + "Dialogue", "*.ink")
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), ">>> cast \\S+ \\S+ (\\S+)").Cast<Match>())
                .Select(m => m.Groups[1].Value).Distinct();
            foreach (string model in cast) AssertPicture("portrait-" + model);
            var land = AssetDatabase.LoadAssetAtPath<LandDef>(Folder + "Data/OilCountry.asset");
            foreach (var tract in land.Tracts) AssertPicture("portrait-" + tract.ownerId);
        }

        [Test]
        public void EveryIconInTheLayouts_Exists()
        {
            foreach (string file in Directory.GetFiles(Folder + "UI", "*.uxml"))
                foreach (Match match in Regex.Matches(File.ReadAllText(file), "icon-[a-z]+")) AssertPicture(match.Value);
        }
    }
}
