using System.IO;
using System.Linq;
using NUnit.Framework;
using Oil.Core;
using Oil.Negotiation;
using Oil.Simulation;
using UnityEditor;

namespace Oil.Tests.EditMode
{
    /// <summary>Catches broken content data before anyone plays it.</summary>
    public class ContentTests
    {
        private static T Load<T>(string name) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Data/{name}.asset");

        [Test]
        public void Chapters_AreCompleteAndScenesAreInTheBuild()
        {
            var chapters = Load<ChapterCatalog>("ChapterCatalog").Chapters;
            Assert.AreEqual(9, chapters.Count);
            CollectionAssert.AllItemsAreUnique(chapters.Select(c => c.Id));
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled)
                .Select(s => Path.GetFileNameWithoutExtension(s.path)).ToList();
            foreach (ChapterDef chapter in chapters)
            {
                Assert.IsNotEmpty(chapter.Title);
                Assert.IsNotEmpty(chapter.StoryJson, chapter.Id);
            }
            CollectionAssert.AreEqual(new[] { GameRoot.BootScene, GameRoot.StoryScene, GameRoot.LandScene }, scenes);
        }

        [Test]
        public void Land_CoversEveryCellOnce()
        {
            var tracts = Load<LandDef>("OilCountry").Tracts;
            CollectionAssert.AllItemsAreUnique(tracts.Select(t => t.id));
            Assert.AreEqual(1, tracts.Count(t => t.sale == SaleKind.Holdout));
            for (int y = 0; y < LandMap.Height; y++)
                for (int x = 0; x < LandMap.Width; x++)
                    Assert.AreEqual(1, tracts.Count(t => t.Contains(x, y)), $"cell {x},{y}");
        }

        [Test]
        public void Land_PeopleAreCompleteAndNamed()
        {
            var land = Load<LandDef>("OilCountry");
            var names = Load<NameTable>("NameTable");
            foreach (TractDef tract in land.Tracts)
            {
                Assert.IsNotEmpty(names.Get(tract.ownerId));
                Assert.AreEqual(tract.sale == SaleKind.Pitch, land.PersonFor(tract) != null, tract.id);
            }
            foreach (PersonDef person in land.People)
            {
                Assert.AreEqual(2, person.needs.Count, person.id);
                Assert.AreEqual(person.needs.Count, person.needHints.Count, person.id);
                foreach (string line in new[] { person.greeting, person.warmLine, person.coldLine,
                    person.offendedLine, person.acceptLine, person.refuseLine })
                    Assert.IsNotEmpty(line, person.id);
            }
            foreach (string id in new[] { "preacher", "holdout", "town", "son", "informant", "rancher" })
                Assert.IsNotEmpty(names.Get(id));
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
