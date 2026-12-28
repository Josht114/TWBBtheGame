using System.IO;
using System.Linq;
using NUnit.Framework;
using Oil.Core;
using UnityEditor;

namespace Oil.Tests.EditMode
{
    /// <summary>Catches broken content data before anyone plays it.</summary>
    public class ContentTests
    {
        private static T Load<T>(string name) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Data/{name}.asset");

        [Test]
        public void Chapters_HaveUniqueIdsAndScenesInTheBuild()
        {
            var chapters = Load<ChapterCatalog>("ChapterCatalog").Chapters;
            Assert.IsNotEmpty(chapters);
            CollectionAssert.AllItemsAreUnique(chapters.Select(c => c.Id));
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled)
                .Select(s => Path.GetFileNameWithoutExtension(s.path)).ToList();
            foreach (ChapterDef chapter in chapters)
            {
                Assert.IsNotEmpty(chapter.Title);
                CollectionAssert.Contains(scenes, chapter.SceneName);
            }
            Assert.AreEqual(GameRoot.BootScene, scenes[0], "Boot must be the first scene.");
        }

        [Test]
        public void Names_AreUniqueAndFilledIn()
        {
            var entries = Load<NameTable>("NameTable").Entries;
            Assert.IsNotEmpty(entries);
            CollectionAssert.AllItemsAreUnique(entries.Select(e => e.id));
            Assert.IsTrue(entries.All(e => e.id.Length > 0 && e.displayName.Length > 0));
        }
    }
}
