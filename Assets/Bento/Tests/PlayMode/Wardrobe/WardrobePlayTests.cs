using System.Collections;
using System.Linq;
using System.Collections.Generic;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Itens escondidos, boneco vestido e tela do guarda-roupa.</summary>
    public class WardrobePlayTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _made) if (go != null) Object.Destroy(go);
            _made.Clear();
        }

        [UnityTest]
        public IEnumerator SecretPublishesOnceAndDisappears()
        {
            var game = TestKit.Game(out var player, out _, new Vector3(10f, 0f, 0f));
            var count = 0;
            game.Events.Subscribe<SecretFound>(_ => count++);
            var go = MechanicBehaviour.Create<Secret>(TestKit.At(game, Vector3.zero, "id=lago_bolhas"), "Secret");
            _made.Add(go); _made.Add(game.LevelRoot.gameObject); _made.Add(player.Body.gameObject);
            yield return null;
            Assert.AreEqual(0, count);
            player.Body.position = Vector3.zero;
            yield return null; yield return null; yield return null;
            Assert.AreEqual(1, count);
            Assert.IsTrue(go.GetComponent<Secret>().Found);
            Assert.IsFalse(go.activeSelf);
        }

        [UnityTest]
        public IEnumerator SecretOfOwnedItemDoesNothing()
        {
            var game = TestKit.Game(out var player, out _, Vector3.zero);
            game.Inventory.Set(Wardrobe.SkinKey("lago_bolhas"), 1);
            var count = 0;
            game.Events.Subscribe<SecretFound>(_ => count++);
            var go = MechanicBehaviour.Create<Secret>(TestKit.At(game, Vector3.zero, "id=lago_bolhas"), "Secret");
            _made.Add(go); _made.Add(game.LevelRoot.gameObject); _made.Add(player.Body.gameObject);
            yield return null; yield return null; yield return null;
            Assert.AreEqual(0, count);
            Assert.IsFalse(go.GetComponent<Secret>().Found);
        }

        [UnityTest]
        public IEnumerator ApplyAddsChildrenAndClearRemoves()
        {
            var game = new GameContext();
            var body = new GameObject("Body");
            _made.Add(body);
            var avatar = PlayerAvatar.Create(body.transform);
            using (var w = new Wardrobe(game))
            {
                w.Unlock("floresta_chapeu");
                w.Wear("floresta_chapeu");
                w.Apply(avatar);
                Assert.Greater(avatar.HeadAnchor.childCount, 0);
                w.Clear(CosmeticSlot.Head);
                w.Apply(avatar);
                yield return null;
                Assert.AreEqual(0, avatar.HeadAnchor.childCount);
            }
        }

        [UnityTest]
        public IEnumerator WearingNewBiomeItemsDressesAvatar()
        {
            var game = new GameContext();
            var body = new GameObject("Body");
            _made.Add(body);
            var avatar = PlayerAvatar.Create(body.transform);
            using (var w = new Wardrobe(game))
            {
                foreach (var id in new[] { "vulcao_coroa", "gelo_cachecol", "pantano_botas", "nuvens_arcoiris" }) { w.Unlock(id); w.Wear(id); }
                w.Apply(avatar);
                yield return null;
                Assert.AreEqual("vulcao_coroa", w.Worn(CosmeticSlot.Head));
                Assert.AreEqual("gelo_cachecol", w.Worn(CosmeticSlot.Back));
                Assert.AreEqual("pantano_botas", w.Worn(CosmeticSlot.Feet));
                Assert.AreEqual("nuvens_arcoiris", w.Worn(CosmeticSlot.Trail));
                Assert.Greater(avatar.HeadAnchor.childCount, 0);
                Assert.Greater(avatar.BackAnchor.childCount, 0);
                Assert.Greater(avatar.FeetAnchor.childCount, 0);
            }
        }

        [UnityTest]
        public IEnumerator ScreenWearsNewBiomeItemByTap()
        {
            var game = new GameContext();
            var parent = new GameObject("UiRoot");
            _made.Add(parent);
            using (var w = new Wardrobe(game))
            {
                w.Unlock("nuvens_asas");
                var screen = ShopScreen.Create(game, new MemorySaveStore(), parent.transform);
                screen.Show(0, StoryCatalog.Default, game);
                screen.SelectTab(CosmeticSlot.Back);
                yield return null;
                screen.TileButton(screen.TileIds.ToList().IndexOf("nuvens_asas")).onClick.Invoke();
                Assert.AreEqual("nuvens_asas", w.Worn(CosmeticSlot.Back));
                Assert.Greater(screen.Avatar.BackAnchor.childCount, 0);
                screen.Hide();
            }
        }

        [Test]
        public void SetBodyColorsChangesRenderer()
        {
            var body = new GameObject("Body");
            _made.Add(body);
            var avatar = PlayerAvatar.Create(body.transform);
            var before = body.GetComponentsInChildren<Renderer>()[0].sharedMaterial.color;
            avatar.SetBodyColors(Color.green, Color.magenta);
            Assert.AreNotEqual(before, body.GetComponentsInChildren<Renderer>()[0].sharedMaterial.color);
            avatar.ResetBodyColors();
            Assert.AreEqual(before, body.GetComponentsInChildren<Renderer>()[0].sharedMaterial.color);
        }

        [UnityTest]
        public IEnumerator ScreenShowsFoundForSaleAndHiddenItemsAndTapsWearAndClear()
        {
            var game = new GameContext();
            var parent = new GameObject("UiRoot");
            _made.Add(parent);
            using (var w = new Wardrobe(game))
            {
                w.Unlock("floresta_chapeu");
                var screen = ShopScreen.Create(game, new MemorySaveStore(), parent.transform);
                screen.Show(0, StoryCatalog.Default, game);
                yield return null;
                var total = 0;
                foreach (var slot in CosmeticSlot.All)
                {
                    screen.SelectTab(slot);
                    yield return null;
                    total += screen.TileCount;
                    Assert.AreEqual(screen.TileCount, screen.ReachableCount, "a rolagem alcança a aba toda: " + slot);
                }
                // Os 54 das fases e os 29 da lojinha; o prêmio da fase secreta só aparece depois de achado.
                Assert.AreEqual(83, total);

                screen.SelectTab(CosmeticSlot.Head);
                yield return null;
                var ids = screen.TileIds.ToList();
                Assert.AreEqual("floresta_chapeu", ids[0], "o que já é da criança vem primeiro");
                Assert.Less(ids.FindIndex(id => CosmeticCatalog.FindGood(id) != null), ids.IndexOf("caverna_capacete"), "à venda antes do escondido");

                screen.TileButton(ids.IndexOf("caverna_capacete")).onClick.Invoke();
                Assert.IsNull(w.Worn(CosmeticSlot.Head));
                Assert.IsFalse(screen.BuyButton.interactable, "o que se acha nas fases não se compra");
                screen.TileButton(0).onClick.Invoke();
                Assert.AreEqual("floresta_chapeu", w.Worn(CosmeticSlot.Head));
                Assert.Greater(screen.Avatar.HeadAnchor.childCount, 0);
                screen.TileButton(0).onClick.Invoke();
                Assert.IsNull(w.Worn(CosmeticSlot.Head));
                screen.Hide();
            }
        }
    }
}
