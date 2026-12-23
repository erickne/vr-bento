using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Catálogo e guarda-roupa: lógica pura sobre o inventário.</summary>
    public class WardrobeTests
    {
        [Test]
        public void CatalogHas24UniqueIdsSixPerWorld()
        {
            Assert.AreEqual(24, CosmeticCatalog.All.Count);
            Assert.AreEqual(24, CosmeticCatalog.All.Select(c => c.Id).Distinct().Count());
            foreach (var world in CosmeticWorld.All) Assert.AreEqual(6, CosmeticCatalog.ForWorld(world).Count, world);
            foreach (var slot in CosmeticSlot.All) Assert.GreaterOrEqual(CosmeticCatalog.ForSlot(slot).Count, 2, slot);
            Assert.IsNotNull(CosmeticCatalog.Find("floresta_chapeu"));
            Assert.IsNull(CosmeticCatalog.Find("nada"));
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
                Assert.AreEqual(6, w.TotalCount(CosmeticWorld.Lake));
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
