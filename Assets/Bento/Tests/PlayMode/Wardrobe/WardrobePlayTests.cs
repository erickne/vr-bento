using System.Collections;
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
        public IEnumerator ScreenShows24TilesAndTapsWearAndClear()
        {
            var game = new GameContext();
            var parent = new GameObject("UiRoot");
            _made.Add(parent);
            using (var w = new Wardrobe(game))
            {
                w.Unlock("floresta_chapeu");
                var screen = WardrobeScreen.Create(parent.transform);
                screen.Show(w);
                yield return null;
                var total = 0;
                foreach (var slot in CosmeticSlot.All)
                {
                    screen.SelectSlot(slot);
                    yield return null;
                    total += screen.Tiles.Count;
                }
                Assert.AreEqual(24, total);

                screen.SelectSlot(CosmeticSlot.Head);
                yield return null;
                var ids = CosmeticCatalog.ForSlot(CosmeticSlot.Head);
                var owned = ids.FindIndex(c => c.Id == "floresta_chapeu");
                var missing = ids.FindIndex(c => c.Id == "caverna_capacete");
                screen.Tiles[missing].onClick.Invoke();
                Assert.IsNull(w.Worn(CosmeticSlot.Head));
                screen.Tiles[owned].onClick.Invoke();
                Assert.AreEqual("floresta_chapeu", w.Worn(CosmeticSlot.Head));
                Assert.Greater(screen.Avatar.HeadAnchor.childCount, 0);
                screen.Tiles[owned].onClick.Invoke();
                Assert.IsNull(w.Worn(CosmeticSlot.Head));
                screen.Hide();
            }
        }
    }
}
