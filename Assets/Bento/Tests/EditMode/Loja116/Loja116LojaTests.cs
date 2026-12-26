using System.Collections.Generic;
using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Lojinha do título (cartão 116): preços válidos, compra sem passar do saldo, uma cobrança só e save que guarda.</summary>
    public class Loja116LojaTests
    {
        private const string Story = "nave-do-bipe";

        private static MemorySaveStore StoreWith(int nuts, int gears, int slot = 0)
        {
            var store = new MemorySaveStore();
            store.Save(slot, new SaveData
            {
                story = Story,
                inventory = new[]
                {
                    new SaveData.Counter { kind = "nut", total = nuts },
                    new SaveData.Counter { kind = "gear", total = gears },
                },
            });
            return store;
        }

        private static int Count(MemorySaveStore store, string kind, int slot = 0)
        {
            foreach (var c in store.Load(slot).inventory) if (c.kind == kind) return c.total;
            return 0;
        }

        [Test]
        public void Loja116PriceTableIsValid()
        {
            var goods = CosmeticCatalog.ShopGoods;
            Assert.GreaterOrEqual(goods.Count, 24);
            var ids = new HashSet<string>();
            var perSlot = new Dictionary<string, int>();
            var secret = new HashSet<string>();
            foreach (var s in CosmeticCatalog.Secret) secret.Add(s.Id);
            foreach (var g in goods)
            {
                Assert.IsTrue(ids.Add(g.Id), "id repetido " + g.Id);
                Assert.IsFalse(secret.Contains(g.Id), "item de fase escondida à venda " + g.Id);
                Assert.IsNotNull(CosmeticCatalog.Find(g.Id), "Find não acha " + g.Id);
                Assert.IsTrue(System.Array.IndexOf(CosmeticSlot.All, g.Slot) >= 0, "slot inválido " + g.Id);
                Assert.GreaterOrEqual(g.Nuts, 0);
                Assert.GreaterOrEqual(g.Gears, 0);
                Assert.Greater(g.Nuts + g.Gears, 0, "item de graça " + g.Id);
                // Faixas: barato 20-60 porcas, médio 100-300, especial 3-15 engrenagens (com ou sem porcas).
                if (g.Gears == 0) Assert.IsTrue((g.Nuts >= 20 && g.Nuts <= 60) || (g.Nuts >= 100 && g.Nuts <= 300), "preço fora das faixas " + g.Id);
                else { Assert.GreaterOrEqual(g.Gears, 3); Assert.LessOrEqual(g.Gears, 15); Assert.LessOrEqual(g.Nuts, 300); }
                perSlot[g.Slot] = perSlot.TryGetValue(g.Slot, out var n) ? n + 1 : 1;
            }
            // Uma página da grade (3 linhas de 4) cabe qualquer aba.
            foreach (var pair in perSlot) Assert.LessOrEqual(pair.Value, 12, "aba cheia demais " + pair.Key);
            // Nem tudo cabe no bolso de um save de 900 porcas e 86 engrenagens.
            int nuts = 0, gearsTotal = 0;
            foreach (var g in goods) { nuts += g.Nuts; gearsTotal += g.Gears; }
            Assert.Greater(nuts, 900);
            Assert.Greater(gearsTotal, 0);
        }

        [Test]
        public void Loja116CannotOverspend()
        {
            var store = StoreWith(10, 0);
            using (var ledger = new ShopLedger(store, 0, Story))
            {
                var cheapest = CosmeticCatalog.ShopGoods[0];
                foreach (var g in CosmeticCatalog.ShopGoods) if (g.Nuts > 0 && g.Gears == 0 && g.Nuts < cheapest.Nuts) cheapest = g;
                Assert.AreEqual(BuyResult.NotEnough, ledger.Buy(cheapest.Id));
                Assert.AreEqual(10, ledger.Nuts);
                Assert.IsFalse(ledger.Owns(cheapest.Id));
                // Falta uma das duas moedas: nada é cobrado da outra.
                var mixed = CosmeticCatalog.FindGood("loja_coroa");
                Assert.AreEqual(BuyResult.NotEnough, ledger.Buy(mixed.Id));
                Assert.AreEqual(10, ledger.Nuts);
            }
            Assert.AreEqual(10, Count(store, "nut"));
        }

        [Test]
        public void Loja116DoubleTapChargesOnce()
        {
            var store = StoreWith(900, 86);
            using (var ledger = new ShopLedger(store, 0, Story))
            {
                var good = CosmeticCatalog.FindGood("loja_cartola");
                Assert.AreEqual(BuyResult.Bought, ledger.Buy(good.Id));
                Assert.AreEqual(BuyResult.AlreadyOwned, ledger.Buy(good.Id));
                Assert.AreEqual(900 - good.Nuts, ledger.Nuts);
                Assert.IsTrue(ledger.IsWorn(good.Id), "o que foi comprado já vem vestido");
            }
            Assert.AreEqual(900 - CosmeticCatalog.FindGood("loja_cartola").Nuts, Count(store, "nut"));
        }

        [Test]
        public void Loja116BalanceNeverGoesNegative()
        {
            var store = StoreWith(900, 86);
            using (var ledger = new ShopLedger(store, 0, Story))
            {
                foreach (var g in CosmeticCatalog.ShopGoods) ledger.Buy(g.Id);
                Assert.GreaterOrEqual(ledger.Nuts, 0);
                Assert.GreaterOrEqual(ledger.Gears, 0);
            }
            Assert.GreaterOrEqual(Count(store, "nut"), 0);
            Assert.GreaterOrEqual(Count(store, "gear"), 0);
        }

        [Test]
        public void Loja116PurchasePersistsAndStaysOwnedOnReload()
        {
            var store = StoreWith(900, 86);
            var good = CosmeticCatalog.FindGood("loja_ouro");
            using (var ledger = new ShopLedger(store, 0, Story)) Assert.AreEqual(BuyResult.Bought, ledger.Buy(good.Id));
            using (var again = new ShopLedger(store, 0, Story))
            {
                Assert.IsTrue(again.Owns(good.Id));
                Assert.IsTrue(again.IsWorn(good.Id));
                Assert.AreEqual(86 - good.Gears, again.Gears);
                Assert.AreEqual(BuyResult.AlreadyOwned, again.Buy(good.Id));
                Assert.AreEqual(86 - good.Gears, again.Gears);
                // E dá para tirar e vestir de novo sem pagar nada.
                again.ToggleWear(good.Id);
                Assert.IsFalse(again.IsWorn(good.Id));
            }
            using (var third = new ShopLedger(store, 0, Story)) Assert.IsFalse(third.IsWorn(good.Id));
        }

        [Test]
        public void Loja116ProfilesAreIndependent()
        {
            var store = StoreWith(500, 5, 0);
            store.Save(1, new SaveData { story = Story, inventory = new[] { new SaveData.Counter { kind = "nut", total = 500 } } });
            using (var a = new ShopLedger(store, 0, Story)) a.Buy("loja_boina");
            using (var b = new ShopLedger(store, 1, Story))
            {
                Assert.IsFalse(b.Owns("loja_boina"));
                Assert.AreEqual(500, b.Nuts);
            }
        }

        [Test]
        public void Loja116KeepsTheRestOfTheSave()
        {
            var store = StoreWith(500, 5);
            var data = store.Load(0);
            data.completedLevels = new[] { "a", "b" };
            data.inventory = new List<SaveData.Counter>(data.inventory) { new SaveData.Counter { kind = "album:x", total = 3 } }.ToArray();
            store.Save(0, data);
            using (var ledger = new ShopLedger(store, 0, Story)) ledger.Buy("loja_boina");
            var after = store.Load(0);
            Assert.AreEqual(2, after.completedLevels.Length);
            Assert.AreEqual(3, Count(store, "album:x"));
            Assert.AreEqual(Story, after.story);
        }

        [Test]
        public void Loja116BoughtItemsShowInTheWardrobe()
        {
            var store = StoreWith(900, 0);
            using (var ledger = new ShopLedger(store, 0, Story))
            {
                var good = CosmeticCatalog.FindGood("loja_boina");
                Assert.IsFalse(ledger.Wardrobe.ForSlot(good.Slot).Contains(good.Item));
                ledger.Buy(good.Id);
                Assert.IsTrue(ledger.Wardrobe.ForSlot(good.Slot).Contains(good.Item));
                Assert.AreEqual(good.Id, ledger.Wardrobe.Worn(good.Slot));
            }
        }

        [Test]
        public void Loja116TipIsRememberedPerProfile()
        {
            var store = StoreWith(0, 0);
            using (var ledger = new ShopLedger(store, 0, Story))
            {
                Assert.IsFalse(ledger.TipSeen(CosmeticCatalog.ShopTipKind));
                ledger.MarkTip(CosmeticCatalog.ShopTipKind);
            }
            using (var again = new ShopLedger(store, 0, Story)) Assert.IsTrue(again.TipSeen(CosmeticCatalog.ShopTipKind));
        }
    }
}
