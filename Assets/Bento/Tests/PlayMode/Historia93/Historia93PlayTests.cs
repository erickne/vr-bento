using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>A jornada nova no jogo: o save antigo abre o mapa na primeira fase, a cena do Cume não repete a fala e o cervo é dourado.</summary>
    public class Historia93PlayTests
    {
        private static string RealSave => File.ReadAllText(Path.Combine(Application.dataPath,
            "Bento", "Tests", "EditMode", "Historia93", "Fixtures", "ipad-20261224-1957-save-0.json"));

        [UnityTest]
        public IEnumerator SaveAntigoAbreOMapaNaPrimeiraFaseComOAlbumInteiro()
        {
            var store = new MemorySaveStore();
            store.Save(0, SaveData.FromJson(RealSave));
            Assert.AreEqual(0, store.Load(0).journey);
            var app = GameApp.Create(store);
            yield return null;
            app.Play(0, ViewMode.Screen);
            yield return null;
            try
            {
                Assert.AreEqual(0, app.Map.Page, "o mapa abre no primeiro mundo");
                CollectionAssert.Contains(app.Map.Open, "floresta-1");
                Assert.AreEqual(15, app.Game.Inventory.Get("album:bunny"), "o álbum ficou");
                Assert.AreEqual(1, app.Game.Inventory.Get("wear:back:caverna_foguete"), "a roupa vestida ficou");
                Assert.IsTrue(app.Game.Items.Owns("boomerang"), "o bumerangue ficou");
                var saved = store.Load(0);
                Assert.AreEqual(JourneyRestart.Current, saved.journey);
                Assert.IsEmpty(saved.completedLevels);
            }
            finally { Object.Destroy(app.gameObject); }
        }

        [UnityTest]
        public IEnumerator FalaDoFimQueACenaDizNaoToca()
        {
            var game = TestKit.Game(out var player, out _, Vector3.zero);
            var narration = NarrationPlayer.Create(game, null);
            narration.ClipLoader = path => AudioClip.Create(path, 8000, 1, 8000, false);
            narration.TextLoader = path => Resources.Load<TextAsset>(path)?.text;
            narration.UseStory("nave-do-bipe");
            yield return null;
            try
            {
                Assert.AreEqual(0f, narration.LevelFinished("montanha-5"), 0.001f, "a cena da mão de fumaça já diz esta fala");
                Assert.Greater(narration.LevelFinished("montanha-4"), 0f);
            }
            finally
            {
                Object.Destroy(narration.gameObject);
                Object.Destroy(game.LevelRoot.gameObject);
                Object.Destroy(player.Body.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator OCervoDaNoiteEhDourado()
        {
            var game = TestKit.Game(out var player, out _, new Vector3(0f, 0f, 30f));
            NightMechanics.Register(game.Mechanics);
            var go = game.Mechanics.Spawn("hider", TestKit.At(game, Vector3.zero, ""));
            yield return null;
            try
            {
                var gold = 0;
                foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>())
                {
                    Color.RGBToHSV(renderer.sharedMaterial.color, out var h, out var s, out var v);
                    if (h > 0.1f && h < 0.15f && s > 0.6f && v > 0.9f) gold++;
                }
                Assert.GreaterOrEqual(gold, 8, "corpo, pescoço, cabeça, patas e orelhas de ouro");
            }
            finally
            {
                Object.Destroy(go);
                Object.Destroy(game.LevelRoot.gameObject);
                Object.Destroy(player.Body.gameObject);
            }
        }
    }
}
