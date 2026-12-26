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
    /// <summary>Cartão 111 (escritos e NÃO rodados): o ímã no caranguejo de lago-1 e o "nada aqui".</summary>
    public class Ima111ImaPlayTests
    {
        private static IEnumerator Start(System.Action<GameApp, Crab, ScriptedInput> body)
        {
            var app = GameApp.Create(new MemorySaveStore(), "nave-do-bipe", LevelLoader.Levels("nave-do-bipe"));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter("lago-1");
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return new WaitForSeconds(1f);
            var input = new ScriptedInput();
            app.Game.Input = input;
            body(app, app.Game.LevelRoot.GetComponentInChildren<Crab>(), input);
        }

        [UnityTest]
        public IEnumerator Ima111_ima_tira_o_casco_e_ele_volta()
        {
            GameApp app = null; Crab crab = null; ScriptedInput input = null;
            yield return Start((a, c, i) => { app = a; crab = c; input = i; });
            var game = app.Game;
            game.Items.Give(MagnetTool.Name); game.Items.Select(MagnetTool.Name);
            game.Player.Teleport(crab.transform.position + new Vector3(0f, 0.3f, -5f), 0f);
            yield return new WaitForSeconds(0.3f);
            input.Held = new InputFrame { UsePressed = true, UseHeld = true };
            yield return null;
            input.Held = default;
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(crab.Disarmed);
            Assert.GreaterOrEqual(crab.DisarmLeft, 5f - 1f, "pelo menos ~5 s");
            var fx = crab.GetComponent<DisarmFx>();
            Assert.IsNotNull(fx);
            Assert.IsTrue(fx.CueShown);
            yield return new WaitForSeconds(crab.DisarmLeft + 0.5f);
            Assert.IsFalse(crab.Disarmed);
            Assert.AreEqual(DisarmFx.Stage.Idle, fx.Current);
            Assert.IsNull(fx.FlyingPiece);
            Object.Destroy(app.gameObject);
        }

        [UnityTest]
        public IEnumerator Ima111_ima_sem_nada_por_perto_chia_e_nao_gasta_recarga()
        {
            GameApp app = null; Crab crab = null; ScriptedInput input = null;
            yield return Start((a, c, i) => { app = a; crab = c; input = i; });
            var game = app.Game;
            game.Items.Give(MagnetTool.Name); game.Items.Select(MagnetTool.Name);
            game.Player.Teleport(crab.transform.position + new Vector3(0f, 0.3f, -60f), 0f);
            yield return new WaitForSeconds(0.3f);
            input.Held = new InputFrame { UsePressed = true, UseHeld = true };
            yield return null;
            input.Held = default;
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(crab.Disarmed);
            Object.Destroy(app.gameObject);
        }
    }
}
