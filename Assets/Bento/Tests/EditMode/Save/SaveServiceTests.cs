using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    public class SaveServiceTests
    {
        [Test]
        public void CaptureThenApplyRestoresInventoryAndAbilities()
        {
            var game = TestKit.Game(out var player, out _);
            game.Inventory.Set("nut", 7);
            game.Inventory.Set("gear", 2);
            player.Abilities.Grant(Ability.DoubleJump);
            var data = new SaveService(game, new MemorySaveStore(), 0, "bento").Capture("l1", null);
            Object.DestroyImmediate(player.Body.gameObject);
            Object.DestroyImmediate(game.LevelRoot.gameObject);

            var game2 = TestKit.Game(out var player2, out _);
            new SaveService(game2, new MemorySaveStore(), 0, "bento").Apply(data);

            Assert.AreEqual(7, game2.Inventory.Get("nut"));
            Assert.AreEqual(2, game2.Inventory.Get("gear"));
            Assert.IsTrue(player2.Abilities.Has(Ability.DoubleJump));
            Object.DestroyImmediate(player2.Body.gameObject);
            Object.DestroyImmediate(game2.LevelRoot.gameObject);
        }

        [Test]
        public void JsonRoundTripKeepsFields()
        {
            var data = new SaveData
            {
                story = "s", level = "l", mission = "m", step = 2,
                abilities = new[] { "glide" },
                inventory = new[] { new SaveData.Counter { kind = "nut", total = 4 } },
                completedLevels = new[] { "a", "b" },
                respawnX = 1f, respawnY = 2f, respawnZ = 3f, hasRespawn = true,
            };
            var back = SaveData.FromJson(data.ToJson());

            Assert.AreEqual(1, back.version);
            Assert.AreEqual("s", back.story);
            Assert.AreEqual("l", back.level);
            Assert.AreEqual("m", back.mission);
            Assert.AreEqual(2, back.step);
            CollectionAssert.AreEqual(data.abilities, back.abilities);
            Assert.AreEqual("nut", back.inventory[0].kind);
            Assert.AreEqual(4, back.inventory[0].total);
            CollectionAssert.AreEqual(data.completedLevels, back.completedLevels);
            Assert.AreEqual(3f, back.respawnZ);
            Assert.IsTrue(back.hasRespawn);
            Assert.IsNull(SaveData.FromJson("lixo"));
            Assert.IsNull(SaveData.FromJson(""));
        }

        [Test]
        public void BindSavesOnCheckpointAndLevelCompleted()
        {
            var game = TestKit.Game(out var player, out _);
            var store = new MemorySaveStore();
            var service = new SaveService(game, store, 1, "bento");
            service.Bind("l1", null);

            game.Events.Publish(new CheckpointReached { Id = "c", Position = new Vector3(1, 2, 3) });
            Assert.IsTrue(store.Exists(1));
            Assert.AreEqual(2f, store.Load(1).respawnY);

            game.Events.Publish(new LevelCompleted { Level = "l1" });
            game.Events.Publish(new LevelCompleted { Level = "l1" });
            Assert.AreEqual(new[] { "l1" }, store.Load(1).completedLevels.ToArray());

            service.Dispose();
            Object.DestroyImmediate(player.Body.gameObject);
            Object.DestroyImmediate(game.LevelRoot.gameObject);
        }

        [Test]
        public void PlayerPrefsStoreRoundTrip()
        {
            var store = new PlayerPrefsSaveStore();
            try
            {
                store.Delete(9);
                Assert.IsFalse(store.Exists(9));
                store.Save(9, new SaveData { story = "s", level = "l1" });
                Assert.IsTrue(store.Exists(9));
                Assert.AreEqual("l1", store.Load(9).level);
                store.Delete(9);
                Assert.IsFalse(store.Exists(9));
            }
            finally { store.Delete(9); }
        }
    }
}
