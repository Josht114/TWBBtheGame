using System;
using System.IO;
using NUnit.Framework;
using Oil.Core;
using UnityEngine;

namespace Oil.Tests.EditMode
{
    public class SaveServiceTests
    {
        private string directory;
        private SaveService service;

        private string SavePath => Path.Combine(directory, "autosave.json");

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "OilTests_" + Guid.NewGuid().ToString("N"));
            service = new SaveService(directory);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(directory, true);

        private static SaveData Sample(int week)
        {
            var data = new SaveData { chapterId = "chapter-00" };
            data.simulation.week = week;
            data.simulation.cashCents = 1_000_000_000_000L;
            data.simulation.randomSeed = 1911;
            data.storyFlags.Add("claim-staked");
            return data;
        }

        [Test]
        public void NoSave_ReportsNothingToLoad()
        {
            Assert.IsFalse(service.HasSave);
            Assert.IsFalse(service.TryLoad(out _));
        }

        [Test]
        public void SaveAndLoad_GivesIdenticalState()
        {
            SaveData original = Sample(12);
            service.Save(original);
            Assert.IsTrue(service.TryLoad(out SaveData loaded));
            Assert.AreEqual(JsonUtility.ToJson(original), JsonUtility.ToJson(loaded));
            Assert.AreEqual(1_000_000_000_000L, loaded.simulation.cashCents);
        }

        [Test]
        public void SavingAgain_ReplacesOldSave()
        {
            service.Save(Sample(1));
            service.Save(Sample(2));
            service.TryLoad(out SaveData loaded);
            Assert.AreEqual(2, loaded.simulation.week);
        }

        [Test]
        public void DamagedSave_FallsBackToPrevious()
        {
            service.Save(Sample(1));
            service.Save(Sample(2));
            File.WriteAllText(SavePath, "{ not json");
            Assert.IsTrue(service.TryLoad(out SaveData loaded));
            Assert.AreEqual(1, loaded.simulation.week);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void OlderSave_IsUpgraded(int version)
        {
            File.WriteAllText(SavePath, "{\"version\":" + version + ",\"chapterId\":\"chapter-00\",\"simulation\":{\"week\":3}}");
            Assert.IsTrue(service.TryLoad(out SaveData loaded));
            Assert.AreEqual(SaveData.CurrentVersion, loaded.version);
            Assert.AreEqual(3, loaded.simulation.week);
            Assert.IsFalse(loaded.simulation.landStarted);
            Assert.AreEqual("", loaded.storyState);
            Assert.AreEqual(20, loaded.simulation.influence);
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{ not json")]
        [TestCase("{\"version\":999,\"chapterId\":\"chapter-00\"}")]
        public void UnusableSave_IsRejected(string contents)
        {
            File.WriteAllText(SavePath, contents);
            Assert.IsFalse(service.TryLoad(out _));
        }
    }
}
