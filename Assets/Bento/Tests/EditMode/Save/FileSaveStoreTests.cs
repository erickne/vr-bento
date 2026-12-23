using System.IO;
using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    public class FileSaveStoreTests
    {
        private string _dir;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(UnityEngine.Application.temporaryCachePath, "bento-filesave-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static SaveData Sample() => new SaveData
        {
            story = "bento", level = "l2", mission = "m1", step = 3,
            abilities = new[] { "DoubleJump" },
            inventory = new[] { new SaveData.Counter { kind = "nut", total = 5 } },
            completedLevels = new[] { "l1" },
            respawnX = 1f, respawnY = 2f, respawnZ = 3f, hasRespawn = true,
        };

        [Test]
        public void SavesAndLoadsBackEqual()
        {
            var store = new FileSaveStore(_dir);
            store.Save(1, Sample());

            Assert.IsTrue(store.Exists(1));
            var data = store.Load(1);
            Assert.AreEqual("bento", data.story);
            Assert.AreEqual("l2", data.level);
            Assert.AreEqual(3, data.step);
            Assert.AreEqual(new[] { "DoubleJump" }, data.abilities);
            Assert.AreEqual(5, data.inventory[0].total);
            Assert.AreEqual(new[] { "l1" }, data.completedLevels);
            Assert.AreEqual(3f, data.respawnZ);
            Assert.IsTrue(data.hasRespawn);
            StringAssert.Contains("\"version\":2", File.ReadAllText(Path.Combine(_dir, "save-1.json")));
        }

        [Test]
        public void MissingFileLoadsNull()
        {
            var store = new FileSaveStore(_dir);
            Assert.IsNull(store.Load(0));
            Assert.IsFalse(store.Exists(0));
        }

        [Test]
        public void OverwriteLeavesNoTmpFile()
        {
            var store = new FileSaveStore(_dir);
            store.Save(0, Sample());
            var second = Sample(); second.level = "l9";
            store.Save(0, second);

            Assert.AreEqual("l9", store.Load(0).level);
            Assert.AreEqual(0, Directory.GetFiles(_dir, "*.tmp").Length);
        }

        [Test]
        public void BrokenFileIsMovedAsideAndLoadsNull()
        {
            File.WriteAllText(Path.Combine(_dir, "save-0.json"), "{ isto nao e json");
            var store = new FileSaveStore(_dir);

            Assert.IsNull(store.Load(0));
            Assert.IsFalse(store.Exists(0));
            Assert.IsTrue(File.Exists(Path.Combine(_dir, "save-0.bad-1.json")));
        }

        [Test]
        public void SecondBrokenFileGetsNextNumber()
        {
            var store = new FileSaveStore(_dir);
            File.WriteAllText(Path.Combine(_dir, "save-0.json"), "lixo");
            store.Load(0);
            File.WriteAllText(Path.Combine(_dir, "save-0.json"), "lixo");
            store.Load(0);

            Assert.IsTrue(File.Exists(Path.Combine(_dir, "save-0.bad-2.json")));
        }

        [Test]
        public void NewerVersionIsMovedAsideAndLoadsNull()
        {
            File.WriteAllText(Path.Combine(_dir, "save-2.json"), "{\"version\":99,\"story\":\"bento\"}");
            var store = new FileSaveStore(_dir);

            Assert.IsNull(store.Load(2));
            Assert.IsTrue(File.Exists(Path.Combine(_dir, "save-2.bad-1.json")));
        }

        [Test]
        public void DeleteRemovesTheFile()
        {
            var store = new FileSaveStore(_dir);
            store.Save(1, Sample());
            store.Delete(1);
            Assert.IsFalse(store.Exists(1));
        }

        [Test]
        public void MigrateCopiesMissingSlotsAndKeepsExisting()
        {
            var from = new MemorySaveStore();
            var a = Sample(); a.level = "velho";
            from.Save(0, a);
            from.Save(1, Sample());
            var to = new FileSaveStore(_dir);
            var kept = Sample(); kept.level = "novo";
            to.Save(0, kept);

            FileSaveStore.Migrate(from, to);

            Assert.AreEqual("novo", to.Load(0).level);
            Assert.AreEqual("l2", to.Load(1).level);
            Assert.IsFalse(to.Exists(2));
            Assert.IsTrue(from.Exists(0) && from.Exists(1));
        }
    }
}
