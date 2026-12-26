using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Save do jeito de antes (do iPad) continua abrindo, com os itens que já tinha, nas duas historinhas.</summary>
    public class Historinha2SaveTests
    {
        // Perfil gravado antes deste cartão: nave do Bipe no topo, com itens achados e vestidos;
        // a Viagem ao espaço guardada em "stories", com um item da nave do Bipe que vazou para lá e uma missão no meio.
        private const string OldProfile =
            "{\"version\":1,\"story\":\"nave-do-bipe\",\"level\":\"caverna-1\",\"mission\":\"m2\",\"step\":1," +
            "\"abilities\":[\"double_jump\"]," +
            "\"inventory\":[{\"kind\":\"nut\",\"total\":12},{\"kind\":\"skin:floresta_chapeu\",\"total\":1}," +
            "{\"kind\":\"skin:caverna_morcego\",\"total\":1},{\"kind\":\"wear:head:floresta_chapeu\",\"total\":1}," +
            "{\"kind\":\"wear:back:caverna_morcego\",\"total\":1},{\"kind\":\"difficulty\",\"total\":1}]," +
            "\"completedLevels\":[\"floresta-1\"],\"respawnX\":1.0,\"respawnY\":2.0,\"respawnZ\":3.0,\"hasRespawn\":true," +
            "\"stories\":[{\"story\":\"espaco\",\"data\":\"{\\\"version\\\":1,\\\"story\\\":\\\"espaco\\\",\\\"level\\\":\\\"marte-1\\\"," +
            "\\\"mission\\\":\\\"fogo\\\",\\\"step\\\":0,\\\"abilities\\\":[],\\\"inventory\\\":[{\\\"kind\\\":\\\"crystal\\\",\\\"total\\\":3}," +
            "{\\\"kind\\\":\\\"skin:lago_bolhas\\\",\\\"total\\\":1},{\\\"kind\\\":\\\"wear:trail:lago_bolhas\\\",\\\"total\\\":1}]," +
            "\\\"completedLevels\\\":[\\\"lua-1\\\"],\\\"respawnX\\\":0.0,\\\"respawnY\\\":0.0,\\\"respawnZ\\\":0.0,\\\"hasRespawn\\\":false," +
            "\\\"stories\\\":[]}\"}]}";

        private static GameContext Load(string story, out FakePlayer player)
        {
            var game = TestKit.Game(out player, out _);
            var data = StoryProgress.ForStory(SaveData.FromJson(OldProfile), story);
            Assert.IsNotNull(data, story);
            new SaveService(game, new MemorySaveStore(), 0, story).Apply(data);
            return game;
        }

        private static void Drop(GameContext game, FakePlayer player)
        {
            Object.DestroyImmediate(player.Body.gameObject);
            Object.DestroyImmediate(game.LevelRoot.gameObject);
        }

        private static int Level(SaveData data) =>
            System.Array.FindIndex(data.inventory, c => c.kind == Difficulty.SaveKind) is var at && at >= 0 ? data.inventory[at].total : -1;

        [Test]
        public void Historinha2DificuldadeDoPerfilNovoNaoSeApaga()
        {
            var store = new MemorySaveStore();
            Difficulty.Save(store, 0, DifficultyLevel.Hard);
            StoryProgress.Switch(store, 0, "espaco");
            Assert.AreEqual((int)DifficultyLevel.Hard, Level(store.Load(0)));
        }

        [Test]
        public void Historinha2DificuldadeDeAgoraValeAoTrocar()
        {
            var store = new MemorySaveStore();
            store.Save(0, SaveData.FromJson(OldProfile));
            StoryProgress.Switch(store, 0, "espaco");
            Difficulty.Save(store, 0, DifficultyLevel.Hard);
            StoryProgress.Switch(store, 0, "nave-do-bipe");
            Assert.AreEqual((int)DifficultyLevel.Hard, Level(store.Load(0)));
            Assert.AreEqual("caverna-1", store.Load(0).level);
        }

        [Test]
        public void Historinha2SaveAntigoDaNaveDoBipeAbreComTudoQueTinha()
        {
            var data = StoryProgress.ForStory(SaveData.FromJson(OldProfile), StoryCatalog.Default);
            Assert.AreEqual("caverna-1", data.level);
            Assert.AreEqual("m2", data.mission);
            Assert.AreEqual(1, data.step);
            var game = Load(StoryCatalog.Default, out var player);
            using (var w = new Wardrobe(game, StoryCatalog.Default))
            {
                Assert.IsTrue(w.Owns("floresta_chapeu"));
                Assert.IsTrue(w.Owns("caverna_morcego"));
                Assert.AreEqual("floresta_chapeu", w.Worn(CosmeticSlot.Head));
                Assert.AreEqual("caverna_morcego", w.Worn(CosmeticSlot.Back));
                Assert.AreEqual(1, w.OwnedCount(CosmeticWorld.Forest));
                Assert.AreEqual(9, w.Worlds.Length);
            }
            Assert.AreEqual(12, game.Inventory.Get("nut"));
            Drop(game, player);
        }

        [Test]
        public void Historinha2SaveAntigoDoEspacoAbre_ItemAntigoContinuaValendo_EOGuardaRoupaEhODoEspaco()
        {
            var data = StoryProgress.ForStory(SaveData.FromJson(OldProfile), "espaco");
            Assert.AreEqual("marte-1", data.level);
            Assert.AreEqual("fogo", data.mission);
            CollectionAssert.AreEqual(new[] { "lua-1" }, data.completedLevels);
            var game = Load("espaco", out var player);
            using (var w = new Wardrobe(game, "espaco"))
            {
                // O item que o save já tinha continua sendo da criança (não some do save).
                Assert.IsTrue(w.Owns("lago_bolhas"));
                Assert.AreEqual(1, game.Inventory.Get("wear:trail:lago_bolhas"));
                // Mas o guarda-roupa do espaço mostra e veste só os itens do espaço.
                CollectionAssert.AreEqual(CosmeticWorld.Space, w.Worlds);
                Assert.IsNull(w.Worn(CosmeticSlot.Trail));
                foreach (var world in CosmeticWorld.Space) Assert.AreEqual(0, w.OwnedCount(world), world);

                // Achar um item do espaço numa fase entra no mesmo inventário e veste.
                game.Events.Publish(new SecretFound { Id = "marte_poeira" });
                w.Wear("marte_poeira");
                Assert.AreEqual("marte_poeira", w.Worn(CosmeticSlot.Trail));
                Assert.AreEqual(1, w.OwnedCount(CosmeticWorld.Mars));
            }
            Assert.AreEqual(3, game.Inventory.Get("crystal"));

            // Gravar de novo não perde a nave do Bipe nem o item antigo.
            var store = new MemorySaveStore();
            store.Save(0, SaveData.FromJson(OldProfile));
            var service = new SaveService(game, store, 0, "espaco");
            store.Save(0, StoryProgress.Merge(store.Load(0), service.Capture("marte-1", null)));
            var profile = store.Load(0);
            Assert.AreEqual("espaco", profile.story);
            var bipe = StoryProgress.ForStory(profile, StoryCatalog.Default);
            Assert.AreEqual("caverna-1", bipe.level);
            var game2 = TestKit.Game(out var player2, out _);
            new SaveService(game2, store, 0, StoryCatalog.Default).Apply(bipe);
            using (var w2 = new Wardrobe(game2))
                Assert.AreEqual("floresta_chapeu", w2.Worn(CosmeticSlot.Head));
            var space = StoryProgress.ForStory(profile, "espaco");
            var game3 = TestKit.Game(out var player3, out _);
            new SaveService(game3, store, 0, "espaco").Apply(space);
            using (var w3 = new Wardrobe(game3, "espaco"))
            {
                Assert.IsTrue(w3.Owns("lago_bolhas"));
                Assert.AreEqual("marte_poeira", w3.Worn(CosmeticSlot.Trail));
            }
            Drop(game, player);
            Drop(game2, player2);
            Drop(game3, player3);
        }

        [Test]
        public void Historinha2ItemDeOutraHistorinhaNaoVesteAqui()
        {
            using (var w = new Wardrobe(new GameContext(), "espaco"))
            {
                w.Unlock("floresta_chapeu");
                w.Wear("floresta_chapeu");
                Assert.IsTrue(w.Owns("floresta_chapeu"));
                Assert.IsNull(w.Worn(CosmeticSlot.Head));
            }
        }
    }
}
