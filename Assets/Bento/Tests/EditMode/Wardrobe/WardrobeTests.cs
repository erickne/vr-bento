using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Catálogo e guarda-roupa: lógica pura sobre o inventário.</summary>
    public class WardrobeTests
    {
        // Itens por mundo: 7 nos quatro primeiros e 4 nos novos, mais os 6 do começo da jornada (cartão 105):
        // floresta +2, lago +2, pântano +1, deserto +1.
        private static readonly Dictionary<string, int> PerWorld = new Dictionary<string, int>
        {
            { CosmeticWorld.Forest, 9 }, { CosmeticWorld.Cave, 7 }, { CosmeticWorld.Lake, 9 }, { CosmeticWorld.Mountain, 7 },
            { CosmeticWorld.Desert, 5 }, { CosmeticWorld.Volcano, 4 }, { CosmeticWorld.Ice, 4 }, { CosmeticWorld.Swamp, 5 },
            { CosmeticWorld.Clouds, 4 },
        };

        [Test]
        public void CatalogHas54UniqueIdsWithTheRightCountPerWorld()
        {
            Assert.AreEqual(9, CosmeticWorld.All.Length);
            Assert.AreEqual(54, CosmeticCatalog.All.Count);   // 39 de antes + 9 do cartão 105 (um por mundo) + 6 do começo
            Assert.AreEqual(54, CosmeticCatalog.All.Select(c => c.Id).Distinct().Count());
            foreach (var world in CosmeticWorld.All) Assert.AreEqual(PerWorld[world], CosmeticCatalog.ForWorld(world).Count, world);
            foreach (var c in CosmeticCatalog.All) CollectionAssert.Contains(CosmeticWorld.All, c.World, c.Id);
            foreach (var slot in CosmeticSlot.All) Assert.GreaterOrEqual(CosmeticCatalog.ForSlot(slot).Count, 2, slot);
            Assert.IsNotNull(CosmeticCatalog.Find("floresta_chapeu"));
            Assert.IsNull(CosmeticCatalog.Find("nada"));
        }

        [TestCase("deserto_turbante", "deserto", CosmeticSlot.Head)]
        [TestCase("deserto_capa", "deserto", CosmeticSlot.Back)]
        [TestCase("deserto_sandalias", "deserto", CosmeticSlot.Feet)]
        [TestCase("vulcao_capacete", "vulcao", CosmeticSlot.Head)]
        [TestCase("vulcao_botas", "vulcao", CosmeticSlot.Feet)]
        [TestCase("vulcao_coroa", "vulcao", CosmeticSlot.Head)]
        [TestCase("gelo_gorro", "gelo", CosmeticSlot.Head)]
        [TestCase("gelo_patins", "gelo", CosmeticSlot.Feet)]
        [TestCase("gelo_cachecol", "gelo", CosmeticSlot.Back)]
        [TestCase("pantano_chapeu", "pantano", CosmeticSlot.Head)]
        [TestCase("pantano_capa", "pantano", CosmeticSlot.Back)]
        [TestCase("pantano_botas", "pantano", CosmeticSlot.Feet)]
        [TestCase("nuvens_aureola", "nuvens", CosmeticSlot.Head)]
        [TestCase("nuvens_asas", "nuvens", CosmeticSlot.Back)]
        [TestCase("nuvens_arcoiris", "nuvens", CosmeticSlot.Trail)]
        public void NewBiomeItemExistsInRightWorldAndSlot(string id, string world, string slot)
        {
            var item = CosmeticCatalog.Find(id);
            Assert.IsNotNull(item, id);
            Assert.AreEqual(world, item.World, id);
            Assert.AreEqual(slot, item.Slot, id);
            Assert.IsNotNull(item.Build, id);
        }

        [Test]
        public void WardrobeCountsEveryWorldsItems()
        {
            var game = new GameContext();
            using (var w = new Wardrobe(game))
            {
                foreach (var world in CosmeticWorld.All) Assert.AreEqual(PerWorld[world], w.TotalCount(world), world);
                w.Unlock("gelo_patins");
                Assert.AreEqual(1, w.OwnedCount(CosmeticWorld.Ice));
            }
        }

        [Test]
        public void UnlockWearAndWorn()
        {
            var game = new GameContext();
            using (var w = new Wardrobe(game))
            {
                Assert.IsFalse(w.Owns("floresta_chapeu"));
                w.Unlock("floresta_chapeu");
                Assert.IsTrue(w.Owns("floresta_chapeu"));
                w.Wear("floresta_chapeu");
                Assert.AreEqual("floresta_chapeu", w.Worn(CosmeticSlot.Head));
                w.Clear(CosmeticSlot.Head);
                Assert.IsNull(w.Worn(CosmeticSlot.Head));
            }
        }

        [Test]
        public void WearOfMissingItemDoesNothing()
        {
            using (var w = new Wardrobe(new GameContext()))
            {
                w.Wear("floresta_chapeu");
                Assert.IsNull(w.Worn(CosmeticSlot.Head));
            }
        }

        [Test]
        public void WearingInSameSlotLeavesOnlyOne()
        {
            var game = new GameContext();
            using (var w = new Wardrobe(game))
            {
                w.Unlock("floresta_chapeu");
                w.Unlock("caverna_capacete");
                w.Wear("floresta_chapeu");
                w.Wear("caverna_capacete");
                Assert.AreEqual("caverna_capacete", w.Worn(CosmeticSlot.Head));
                Assert.AreEqual(0, game.Inventory.Get("wear:head:floresta_chapeu"));
            }
        }

        [Test]
        public void SecretFoundUnlocks()
        {
            var game = new GameContext();
            using (var w = new Wardrobe(game))
            {
                game.Events.Publish(new SecretFound { Id = "lago_bolhas" });
                Assert.IsTrue(w.Owns("lago_bolhas"));
                Assert.AreEqual(1, w.OwnedCount(CosmeticWorld.Lake));
                Assert.AreEqual(7, w.TotalCount(CosmeticWorld.Lake));
            }
        }

        [Test]
        public void NewWardrobeOnSameInventoryReadsSameState()
        {
            var game = new GameContext();
            using (var a = new Wardrobe(game))
            {
                a.Unlock("lago_azul");
                a.Wear("lago_azul");
            }
            using (var b = new Wardrobe(game))
            {
                Assert.IsTrue(b.Owns("lago_azul"));
                Assert.AreEqual("lago_azul", b.Worn(CosmeticSlot.Body));
            }
        }
    }
}
