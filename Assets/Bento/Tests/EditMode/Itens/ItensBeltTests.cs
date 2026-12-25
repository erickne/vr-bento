using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cinto de itens: bolha sempre, itens só onde a fase deixa, troca, e o save (inclusive o antigo).</summary>
    public class ItensBeltTests
    {
        private static ItemBelt Belt(out List<BeltChanged> changes, out List<ItemGranted> grants)
        {
            var bus = new EventBus();
            var c = new List<BeltChanged>(); var g = new List<ItemGranted>();
            bus.Subscribe<BeltChanged>(c.Add);
            bus.Subscribe<ItemGranted>(g.Add);
            changes = c; grants = g;
            var belt = new ItemBelt(bus);
            belt.Register("jetpack", "jetpack");
            belt.Register("icegun", "icegun");
            belt.Register("magnet", "magnet");
            return belt;
        }

        [Test]
        public void ItensBelt_comeca_so_com_a_bolha()
        {
            var belt = Belt(out _, out _);
            CollectionAssert.AreEqual(new[] { ItemBelt.Bubbler }, belt.Available.ToArray());
            Assert.AreEqual(ItemBelt.Bubbler, belt.Active);
            Assert.AreEqual("bubble", belt.IconOf(ItemBelt.Bubbler));
            belt.Next();
            Assert.AreEqual(ItemBelt.Bubbler, belt.Active, "com um item só, trocar não faz nada");
        }

        [Test]
        public void ItensBelt_item_so_vale_na_fase_que_deixa()
        {
            var belt = Belt(out _, out var grants);
            belt.Give("jetpack");
            Assert.AreEqual(1, grants.Count);
            belt.Give("jetpack");
            Assert.AreEqual(1, grants.Count, "ganhar de novo não publica outra vez");
            Assert.AreEqual(1, belt.Available.Count, "fase sem o campo items: só a bolha");
            Assert.IsFalse(belt.Select("jetpack"));
            Assert.AreEqual(ItemBelt.Bubbler, belt.Active);

            belt.AllowForLevel(new[] { "jetpack", "icegun" });
            CollectionAssert.AreEqual(new[] { ItemBelt.Bubbler, "jetpack" }, belt.Available.ToArray(), "o que não tem não aparece");
            Assert.IsTrue(belt.Select("jetpack"));
            Assert.IsTrue(belt.IsActive("jetpack"));

            belt.AllowForLevel(null);
            Assert.AreEqual(ItemBelt.Bubbler, belt.Active, "na fase seguinte sem o campo volta a bolha");
            belt.AllowForLevel(new[] { "jetpack" });
            Assert.AreEqual("jetpack", belt.Active, "e o item escolhido volta onde vale");
        }

        [Test]
        public void ItensBelt_proximo_da_a_volta_e_avisa()
        {
            var belt = Belt(out var changes, out _);
            belt.AllowForLevel(new[] { "jetpack", "icegun", "magnet" });
            foreach (var item in new[] { "magnet", "jetpack", "icegun" }) belt.Give(item);
            belt.Select(ItemBelt.Bubbler);
            CollectionAssert.AreEqual(new[] { ItemBelt.Bubbler, "jetpack", "icegun", "magnet" }, belt.Available.ToArray(), "ordem de registro");
            changes.Clear();
            belt.Next(); Assert.AreEqual("jetpack", belt.Active);
            belt.Next(); Assert.AreEqual("icegun", belt.Active);
            belt.Next(); Assert.AreEqual("magnet", belt.Active);
            belt.Next(); Assert.AreEqual(ItemBelt.Bubbler, belt.Active);
            Assert.AreEqual(4, changes.Count);
            Assert.AreEqual(4, changes[0].Available);
        }

        [Test]
        public void ItensBelt_toque_na_fileira_passa_pelo_gancho()
        {
            var belt = Belt(out _, out _);
            Assert.IsFalse(belt.TryScreenTap(Vector2.zero), "sem HUD ninguém pega o toque");
            belt.ScreenTap = p => p.x > 10f;
            Assert.IsTrue(belt.TryScreenTap(new Vector2(20f, 0f)));
            Assert.IsFalse(belt.TryScreenTap(new Vector2(5f, 0f)));
        }

        [Test]
        public void ItensSave_guarda_e_devolve_o_cinto()
        {
            var game = TestKit.Game(out var player, out _);
            game.Items.Register("jetpack", "jetpack");
            game.Items.Register("icegun", "icegun");
            game.Items.AllowForLevel(new[] { "jetpack", "icegun" });
            game.Items.Give("jetpack");
            game.Items.Give("icegun");
            game.Items.Select("icegun");
            var data = new SaveService(game, new MemorySaveStore(), 0, "bento").Capture("l1", null);
            var back = SaveData.FromJson(data.ToJson());
            CollectionAssert.AreEquivalent(new[] { "jetpack", "icegun" }, back.items);
            Assert.AreEqual("icegun", back.activeItem);
            Object.DestroyImmediate(player.Body.gameObject);
            Object.DestroyImmediate(game.LevelRoot.gameObject);

            var game2 = TestKit.Game(out var player2, out _);
            game2.Items.Register("jetpack", "jetpack");
            game2.Items.Register("icegun", "icegun");
            new SaveService(game2, new MemorySaveStore(), 0, "bento").Apply(back);
            Assert.IsTrue(game2.Items.Owns("jetpack"));
            Assert.AreEqual(ItemBelt.Bubbler, game2.Items.Active, "fora de fase com o campo, a bolha");
            game2.Items.AllowForLevel(new[] { "jetpack", "icegun" });
            Assert.AreEqual("icegun", game2.Items.Active, "na fase certa volta o último escolhido");
            Object.DestroyImmediate(player2.Body.gameObject);
            Object.DestroyImmediate(game2.LevelRoot.gameObject);
        }

        [Test]
        public void ItensSave_carrega_save_antigo_sem_o_cinto()
        {
            // Save gravado antes do cinto existir (como está no tablet): sem "items" nem "activeItem".
            const string old = "{\"version\":1,\"story\":\"nave-do-bipe\",\"level\":\"lago-3\",\"mission\":\"m\",\"step\":1," +
                "\"abilities\":[\"double_jump\",\"glide\"],\"inventory\":[{\"kind\":\"nut\",\"total\":42},{\"kind\":\"gear\",\"total\":7}]," +
                "\"completedLevels\":[\"floresta-1\",\"floresta-2\",\"lago-1\",\"lago-2\"],\"respawnX\":1.0,\"respawnY\":2.0,\"respawnZ\":3.0," +
                "\"hasRespawn\":true,\"stories\":[]}";
            var data = SaveData.FromJson(old);
            Assert.IsNotNull(data, "o save antigo abre");
            Assert.IsNotNull(data.items);
            Assert.AreEqual(0, data.items.Length);
            Assert.IsTrue(string.IsNullOrEmpty(data.activeItem));
            CollectionAssert.AreEqual(new[] { "floresta-1", "floresta-2", "lago-1", "lago-2" }, data.completedLevels, "progresso intacto");

            var game = TestKit.Game(out var player, out _);
            game.Items.Register("jetpack", "jetpack");
            var service = new SaveService(game, new MemorySaveStore(), 0, "nave-do-bipe");
            Assert.DoesNotThrow(() => service.Apply(data));
            Assert.AreEqual(42, game.Inventory.Get("nut"));
            Assert.IsTrue(player.Abilities.Has(Ability.Glide));
            CollectionAssert.AreEqual(new[] { ItemBelt.Bubbler }, game.Items.Available.ToArray(), "só a bolha, como antes");
            Assert.AreEqual(0, game.Items.Owned.Length);

            // Salvar de novo mantém os níveis concluídos e passa a ter o cinto.
            var again = service.Capture("lago-3", null);
            CollectionAssert.IsSubsetOf(data.completedLevels, again.completedLevels);
            Assert.AreEqual(ItemBelt.Bubbler, again.activeItem);
            Object.DestroyImmediate(player.Body.gameObject);
            Object.DestroyImmediate(game.LevelRoot.gameObject);
        }

        [Test]
        public void ItensLevel_campo_items_e_opcional()
        {
            var plain = JsonUtility.FromJson<LevelDef>("{\"id\":\"x\",\"height\":[\"00\"],\"things\":[\"..\"]}");
            Assert.IsNotNull(plain.items);
            Assert.AreEqual(0, plain.items.Length);
            var park = LevelLoader.Load("playground", "parquinho");
            CollectionAssert.IsSubsetOf(new[] { "jetpack", "icegun", "magnet", "boomerang", "paint", "blower" }, park.items);
            // Cartão 64A: as fases da nave do Bipe liberam os itens do cinto (só os que existem).
            // Cartão 105: mais cinco itens, e a historinha 2 passa a liberar só esses cinco.
            var added = new[] { "springboots", "umbrella", "lantern", "shield", "skate" };
            var known = new[] { "jetpack", "icegun", "magnet", "boomerang", "paint", "blower" }.Concat(added).ToArray();
            foreach (var story in ContentStories.Stories)
                foreach (var id in LevelLoader.Levels(story))
                {
                    var items = LevelLoader.Load(story, id).items ?? new string[0];
                    if (story == "nave-do-bipe") CollectionAssert.IsSubsetOf(items, known, story + "/" + id);
                    else if (story == "espaco") CollectionAssert.IsSubsetOf(items, added, story + "/" + id);
                    else Assert.AreEqual(0, items.Length, story + "/" + id);
                }
        }
    }
}
