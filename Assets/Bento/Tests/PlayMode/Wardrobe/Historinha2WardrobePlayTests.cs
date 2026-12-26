using System.Collections;
using System.Linq;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>O guarda-roupa da Viagem ao espaço mostra o herói dela e os itens dela (achados e faltando).</summary>
    public class Historinha2WardrobePlayTests
    {
        private const string Space = "espaco";

        // Confere herói, contadores e a grade de cada aba contra o catálogo da historinha.
        private static void AssertShowsStory(WardrobeScreen screen, string story, CharacterDef hero)
        {
            Assert.IsTrue(screen.Visible, "o guarda-roupa deveria estar aberto");
            Assert.AreEqual(hero?.Id, screen.Hero?.Id, "herói da sala");
            if (hero != null)
            {
                Assert.AreEqual(hero.Head, screen.Avatar.Head, "cabeça do herói");
                Assert.AreEqual(hero.Main, screen.Avatar.CharacterMain, "cor do herói");
                Assert.IsFalse(screen.Avatar.FullSuit, "o herói tem o corpo do robô das fases (cartão 127)");
            }
            CollectionAssert.AreEqual(CosmeticCatalog.Worlds(story), screen.CounterWorlds.ToArray(), "contadores dos mundos");
            foreach (var slot in CosmeticSlot.All)
            {
                screen.SelectSlot(slot);
                var expected = CosmeticCatalog.ForSlot(story, slot).Select(c => c.Id).Take(12).ToArray();
                CollectionAssert.AreEqual(expected, screen.TileIds.ToArray(), "itens da aba " + slot);
            }
            screen.SelectSlot(CosmeticSlot.Head);
        }

        [UnityTest]
        public IEnumerator Historinha2GuardaRoupaDoEspacoMostraAAstronautaEOsItensDoEspaco()
        {
            var app = GameApp.Create(new MemorySaveStore(), Space, LevelLoader.Levels(Space));
            yield return null;
            try
            {
                app.Play(0, ViewMode.Screen);
                var hero = CharacterRoster.InGame(Space, 0);
                Assert.IsNotNull(hero, "a viagem tem herói próprio");
                Assert.AreEqual("astronauta", hero.Id);
                // Um item achado e vestido; os outros aparecem faltando.
                app.Game.Events.Publish(new SecretFound { Id = "lua_aneis" });
                app.Wardrobe.Wear("lua_aneis");

                app.Map.WardrobeButton.onClick.Invoke();
                yield return null;
                AssertShowsStory(app.WardrobeScreen, Space, hero);
                Assert.IsTrue(app.Wardrobe.Owns("lua_aneis"));
                Assert.IsFalse(app.Wardrobe.Owns("lua_botas"));
                Assert.Greater(app.WardrobeScreen.Avatar.HeadAnchor.childCount, 0, "o anel vestido aparece na cabeça");
                Assert.AreEqual("1/5", app.WardrobeScreen.GetComponentsInChildren<UnityEngine.UI.Text>(true)
                    .First(t => t.name == "Count_" + CosmeticWorld.Moon).text);
                app.WardrobeScreen.BackButton.onClick.Invoke();
                yield return null;
                Assert.IsFalse(app.WardrobeScreen.Visible);

                // O espelho da base na Lua abre o mesmo guarda-roupa do espaço.
                app.Enter(GameApp.HubLevel);
                yield return null;
                Assert.AreEqual(GameApp.HubLevel, app.CurrentLevel);
                Assert.IsTrue(app.Game.LevelRoot.GetComponentsInChildren<Bento.Mechanics.Mirror>(true).Length > 0, "a base tem espelho");
                app.Game.Events.Publish(new Signal { Name = "wardrobe" });
                yield return null;
                AssertShowsStory(app.WardrobeScreen, Space, hero);
                app.WardrobeScreen.BackButton.onClick.Invoke();
                yield return null;
            }
            finally
            {
                Object.Destroy(app.gameObject);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Historinha2GuardaRoupaDaNaveDoBipeContinuaComORoboAzul()
        {
            var app = GameApp.Create(new MemorySaveStore(), StoryCatalog.Default, LevelLoader.Levels(StoryCatalog.Default));
            yield return null;
            try
            {
                app.Play(0, ViewMode.Screen);
                app.Map.WardrobeButton.onClick.Invoke();
                yield return null;
                AssertShowsStory(app.WardrobeScreen, StoryCatalog.Default, null);
                app.WardrobeScreen.BackButton.onClick.Invoke();
                yield return null;
            }
            finally
            {
                Object.Destroy(app.gameObject);
            }
            yield return null;
        }
    }
}
