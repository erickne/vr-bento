using System.Collections;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 111: tabela de lições dos itens, "tip:" no save e "nada aqui" (testes ainda não rodados).</summary>
    public class Ima111ItensPlayTests
    {
        [Test]
        public void Ima111_tabela_tem_tres_icones_por_item()
        {
            foreach (var item in new[] { "magnet", "icegun", "boomerang", "paint", "blower", "springboots", "umbrella", "lantern", "shield", "skate" })
            {
                var icons = ItemLessons.IconsOf(item);
                Assert.IsNotNull(icons, item);
                Assert.AreEqual(3, icons.Length, item);
            }
            Assert.IsNull(ItemLessons.IconsOf("jetpack"), "jetpack tem dica própria");
        }

        [UnityTest]
        public IEnumerator Ima111_pegar_grava_tip_e_usar_perto_grava_tipuse()
        {
            var app = GameApp.Create(new MemorySaveStore(), "nave-do-bipe", LevelLoader.Levels("nave-do-bipe"));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter("lago-1");
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return new WaitForSeconds(1f);
            var game = app.Game;
            var input = new ScriptedInput();
            game.Input = input;
            var crab = game.LevelRoot.GetComponentInChildren<Crab>();
            game.Items.Give(IceRayTool.Name); game.Items.Select(IceRayTool.Name);
            Assert.AreEqual(1, game.Inventory.Get("tip:icegun"));
            // sem bicho por perto: usar não conta
            game.Player.Teleport(crab.transform.position + new Vector3(0f, 0.3f, -60f), 0f);
            yield return new WaitForSeconds(0.3f);
            input.Held = new InputFrame { UsePressed = true, UseHeld = true };
            yield return null;
            input.Held = default;
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0, game.Inventory.Get("tip:icegunuse"));
            // perto do bicho: conta
            game.Player.Teleport(crab.transform.position + new Vector3(0f, 0.3f, -5f), 0f);
            yield return new WaitForSeconds(2f);
            input.Held = new InputFrame { UsePressed = true, UseHeld = true };
            yield return null;
            input.Held = default;
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1, game.Inventory.Get("tip:icegunuse"));
            Object.Destroy(app.gameObject);
        }
    }
}
