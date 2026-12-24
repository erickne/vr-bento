using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Narração: nomes por convenção, manifesto e "já ouvida" no save sem quebrar save antigo.</summary>
    public class NarracaoSaveTests
    {
        // Um save de antes da narração, como o aparelho gravou (sem o campo "heard").
        private const string OldSave =
            "{\"version\":1,\"story\":\"nave-do-bipe\",\"level\":\"caverna-1\",\"mission\":\"juntar\",\"step\":1," +
            "\"abilities\":[\"DoubleJump\"],\"inventory\":[{\"kind\":\"nut\",\"total\":3}],\"completedLevels\":[\"floresta-1\"]," +
            "\"respawnX\":1.0,\"respawnY\":2.0,\"respawnZ\":3.0,\"hasRespawn\":true,\"stories\":[],\"items\":[],\"activeItem\":\"\"}";

        [Test]
        public void ClipNamesFollowConvention()
        {
            Assert.AreEqual("floresta-1-intro", Narration.ClipName("floresta-1", Narration.Intro));
            Assert.AreEqual("floresta-1-outro", Narration.ClipName("floresta-1", Narration.Outro));
            Assert.AreEqual("floresta-1-mjuntar", Narration.ClipName("floresta-1", Narration.Mission, "juntar"));
            Assert.AreEqual("Stories/nave-do-bipe/narration/floresta-1-intro",
                Narration.ClipPath("nave-do-bipe", "floresta-1-intro"));
        }

        [Test]
        public void ManifestReadsLinesIconsAndClipOverride()
        {
            var book = NarrationBook.FromJson(
                "{\"story\":\"s\",\"lines\":[" +
                "{\"level\":\"f1\",\"kind\":\"intro\",\"text\":\"Oi!\",\"icons\":[\"gear\",\"star\"]}," +
                "{\"level\":\"f1\",\"kind\":\"mission\",\"mission\":\"juntar\",\"clip\":\"outro-nome\",\"text\":\"Junte\"}]}");
            var intro = book.Find("f1", Narration.Intro);
            Assert.AreEqual("f1-intro", intro.Clip);
            CollectionAssert.AreEqual(new[] { "gear", "star" }, intro.icons);
            Assert.AreEqual("outro-nome", book.Find("f1", Narration.Mission, "juntar").Clip);
            Assert.IsNull(book.Find("f1", Narration.Mission, "outra"));
            Assert.IsNull(book.Find("f2", Narration.Intro));
            Assert.AreEqual(0, NarrationBook.FromJson("isto não é json").lines.Length);
            Assert.AreEqual(0, NarrationBook.FromJson(null).lines.Length);
        }

        [Test]
        public void OldSaveStillLoads()
        {
            var data = SaveData.FromJson(OldSave);
            Assert.IsNotNull(data);
            Assert.AreEqual("caverna-1", data.level);
            Assert.AreEqual(1, data.step);
            CollectionAssert.AreEqual(new[] { "floresta-1" }, data.completedLevels);
            Assert.IsNotNull(data.heard, "campo novo começa vazio, não nulo");
            Assert.AreEqual(0, data.heard.Length);

            var game = TestKit.Game(out var player, out _);
            var service = new SaveService(game, new MemorySaveStore(), 0, "nave-do-bipe");
            service.Apply(data);
            Assert.AreEqual(3, game.Inventory.Get("nut"));
            Assert.IsFalse(service.HasHeard("floresta-1-intro"));
            Object.DestroyImmediate(player.Body.gameObject);
            Object.DestroyImmediate(game.LevelRoot.gameObject);
        }

        [Test]
        public void HeardLinesGoIntoTheSaveAndComeBack()
        {
            var store = new MemorySaveStore();
            var game = TestKit.Game(out var player, out _);
            var service = new SaveService(game, store, 0, "nave-do-bipe");
            service.Bind("floresta-1", null);
            service.MarkHeard("floresta-1-intro");
            service.MarkHeard("floresta-1-intro");
            var saved = store.Load(0);
            CollectionAssert.AreEqual(new[] { "floresta-1-intro" }, saved.heard, "grava na hora, sem repetir");
            service.Dispose();
            Object.DestroyImmediate(player.Body.gameObject);
            Object.DestroyImmediate(game.LevelRoot.gameObject);

            var game2 = TestKit.Game(out var player2, out _);
            var again = new SaveService(game2, store, 0, "nave-do-bipe");
            again.Apply(SaveData.FromJson(saved.ToJson()));
            Assert.IsTrue(again.HasHeard("floresta-1-intro"));
            Assert.IsFalse(again.HasHeard("floresta-1-outro"));
            Object.DestroyImmediate(player2.Body.gameObject);
            Object.DestroyImmediate(game2.LevelRoot.gameObject);
        }
    }
}
