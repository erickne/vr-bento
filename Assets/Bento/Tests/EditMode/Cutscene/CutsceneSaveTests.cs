using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>"Já vista" das cenas no save: campo novo e opcional, save antigo continua abrindo.</summary>
    public class CutsceneSaveTests
    {
        private const string OldSave =
            "{\"version\":1,\"story\":\"nave-do-bipe\",\"level\":\"caverna-1\",\"mission\":\"juntar\",\"step\":1," +
            "\"abilities\":[],\"inventory\":[],\"completedLevels\":[\"floresta-1\"],\"heard\":[\"floresta-1-intro\"]," +
            "\"respawnX\":0,\"respawnY\":0,\"respawnZ\":0,\"hasRespawn\":false,\"stories\":[],\"items\":[],\"activeItem\":\"\"}";

        [Test]
        public void OldSaveLoadsWithNothingSeen()
        {
            var data = SaveData.FromJson(OldSave);
            Assert.IsNotNull(data);
            Assert.IsNotNull(data.seen);
            Assert.AreEqual(0, data.seen.Length);
            CollectionAssert.AreEqual(new[] { "floresta-1" }, data.completedLevels);
        }

        [Test]
        public void MarkSeenIsKeptAndComesBack()
        {
            var game = TestKit.Game(out _, out _);
            var store = new MemorySaveStore();
            var save = new SaveService(game, store, 0, "nave-do-bipe");
            Assert.IsFalse(save.HasSeen("cena-vale"));
            save.MarkSeen("cena-vale");
            save.MarkSeen("cena-vale");
            Assert.IsTrue(save.HasSeen("cena-vale"));
            var data = save.Capture("floresta-1", null);
            CollectionAssert.AreEqual(new[] { "cena-vale" }, data.seen);

            var again = new SaveService(game, store, 0, "nave-do-bipe");
            again.Apply(SaveData.FromJson(data.ToJson()));
            Assert.IsTrue(again.HasSeen("cena-vale"));
            again.ClearSeen();
            Assert.IsFalse(again.HasSeen("cena-vale"));
            UnityEngine.Object.DestroyImmediate(game.LevelRoot.gameObject);
            UnityEngine.Object.DestroyImmediate(game.Player.Body.gameObject);
        }

        [Test]
        public void ClearSeenOfAStoryAlsoReachesItsSavedSlot()
        {
            var inner = new SaveData { story = "espaco", seen = new[] { "cena-clandestino" } };
            var data = new SaveData
            {
                story = "nave-do-bipe",
                seen = new[] { "cena-vale" },
                stories = new[] { new SaveData.StorySlot { story = "espaco", data = inner.ToJson() } }
            };
            data.ClearSeen("espaco");
            CollectionAssert.AreEqual(new[] { "cena-vale" }, data.seen, "a outra historinha fica");
            Assert.AreEqual(0, SaveData.FromJson(data.stories[0].data).seen.Length);
            data.ClearSeen("nave-do-bipe");
            Assert.AreEqual(0, data.seen.Length);
        }
    }
}
