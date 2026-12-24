using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Arena escura do chefão (cartão 82): escurece ao entrar, em um segundo, e devolve a luz ao sair, na volta ao
    /// começo (sem corações, respawn longe), na vitória e no fim do nível; a roda de braseiros entra e sai do campo de luzes.
    /// </summary>
    public class ArenaClimaPlayTests
    {
        private VillainsKit _k;
        private static readonly int DarkId = Shader.PropertyToID("_VrDark");
        private static readonly int FogColorId = Shader.PropertyToID("_VrFogColor");

        [SetUp]
        public void SetUp()
        {
            Shader.SetGlobalFloat(DarkId, 0f);
            Shader.SetGlobalColor(FogColorId, new Color(0.8f, 0.85f, 0.9f));
            _k = new VillainsKit();
        }

        [TearDown]
        public void TearDown() => _k.Dispose();

        private static float Dark => Shader.GetGlobalFloat(DarkId);

        private IEnumerator Enter(Arena arena)
        {
            _k.PlayerAt(0f, 4f);
            yield return null;
            yield return null;
            Assert.AreEqual(ArenaState.Fighting, arena.State);
        }

        [UnityTest]
        public IEnumerator Arena_escurece_aos_poucos_ao_entrar_e_clareia_ao_sair()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=hopper;hp=3");
            yield return null;
            Assert.AreEqual(0f, Dark, 0.001f, "fora da luta, dia claro");
            yield return Enter(arena);
            yield return new WaitForSeconds(0.35f);
            Assert.Greater(Dark, 0.02f, "começou a escurecer");
            Assert.Less(Dark, MoodDirector.DramaDark - 0.05f, "aos poucos, não de uma vez");
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(MoodDirector.DramaDark, Dark, 0.01f, "luta escura");
            Assert.AreEqual(1f, arena.Director.Drama, 0.001f);
            Assert.AreNotEqual(new Color(0.8f, 0.85f, 0.9f), Shader.GetGlobalColor(FogColorId), "névoa da luta");
            _k.PlayerAt(0f, 40f);   // saiu do anel: tudo volta ao começo
            yield return null;
            Assert.AreEqual(ArenaState.Waiting, arena.State);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(0f, Dark, 0.001f, "luz de volta");
            Assert.AreEqual(new Color(0.8f, 0.85f, 0.9f), Shader.GetGlobalColor(FogColorId), "névoa de antes");
        }

        [UnityTest]
        public IEnumerator Arena_clareia_na_hora_no_respawn_sem_coracoes()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=hopper;hp=3");
            yield return Enter(arena);
            yield return new WaitForSeconds(1.2f);
            Assert.Greater(Dark, 0.5f);
            _k.Game.Events.Publish(new OutOfLives { Max = 3 });
            yield return null;
            _k.Player.RespawnPoint = new Vector3(0f, 0f, 40f);
            _k.Player.Respawn();
            yield return null;
            yield return null;
            Assert.AreEqual(ArenaState.Waiting, arena.State);
            Assert.AreEqual(0f, Dark, 0.001f, "respawn não deixa o nível escuro");
        }

        [UnityTest]
        public IEnumerator Arena_respawn_dentro_da_luta_continua_escura()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=hopper;hp=3");
            yield return Enter(arena);
            yield return new WaitForSeconds(1.2f);
            _k.Player.Respawn();   // caiu: volta ao ponto seguro dentro do anel
            yield return null;
            yield return null;
            Assert.AreEqual(ArenaState.Fighting, arena.State);
            Assert.AreEqual(MoodDirector.DramaDark, Dark, 0.01f);
        }

        [UnityTest]
        public IEnumerator Arena_vitoria_devolve_a_luz_com_festa_e_braseiros_acesos()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=hopper;hp=1");
            yield return Enter(arena);
            yield return new WaitForSeconds(1.2f);
            Assert.Greater(Dark, 0.5f);
            ((IBubbleTarget)arena.Boss.GetComponent<Baddie>()).OnBubbleHit();
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(ArenaState.Won, arena.State);
            Assert.IsTrue(arena.Stage.Lit, "braseiros continuam acesos na festa");
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(0f, Dark, 0.001f, "luz de volta depois da captura");
            Assert.IsFalse(arena.Stage.BossLight.enabled, "sem chefão, sem luz dele");
        }

        [UnityTest]
        public IEnumerator Arena_braseiros_entram_e_saem_do_campo_de_luzes()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=hopper;hp=3");
            yield return null;
            var field = _k.Game.LevelRoot.GetComponent<GlowField>();
            foreach (var l in arena.Stage.Lights) Assert.IsTrue(field == null || !Contains(field, l), "apagados fora da luta");
            yield return Enter(arena);
            yield return new WaitForSeconds(1.2f);
            field = _k.Game.LevelRoot.GetComponent<GlowField>();
            Assert.IsNotNull(field, "a luta liga o campo de luzes");
            Assert.AreEqual(ArenaStage.Fires, arena.Stage.Lights.Count);
            foreach (var l in arena.Stage.Lights) Assert.IsTrue(Contains(field, l), "braseiro aceso inscrito");
            Assert.IsTrue(Contains(field, arena.Stage.BossLight), "luz do chefão inscrita");
            Assert.Greater(field.Active, 2, "luzes chegando ao shader");
            _k.PlayerAt(0f, 40f);
            yield return null;
            yield return null;
            foreach (var l in arena.Stage.Lights) Assert.IsFalse(Contains(field, l), "apagado sai do campo");
            Assert.IsFalse(Contains(field, arena.Stage.BossLight));
        }

        [UnityTest]
        public IEnumerator Arena_em_fase_escura_escurece_mais_e_volta_ao_escuro_dela()
        {
            yield return null;
            GlowField.Apply(_k.Game, _k.Game.LevelRoot, 0.75f);
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=hopper;hp=3");
            yield return null;
            Assert.AreEqual(0.75f, Dark, 0.001f);
            yield return Enter(arena);
            yield return new WaitForSeconds(1.3f);
            Assert.AreEqual(Mathf.Min(MoodDirector.DramaMaxDark, 0.75f + MoodDirector.DramaExtraDark), Dark, 0.01f, "mais dramático, nunca breu");
            Assert.LessOrEqual(Dark, MoodDirector.DramaMaxDark + 0.001f);
            _k.PlayerAt(0f, 40f);
            yield return new WaitForSeconds(1.3f);
            Assert.AreEqual(0.75f, Dark, 0.001f, "volta ao escuro da fase, não ao dia");
        }

        [UnityTest]
        public IEnumerator Arena_fim_do_nivel_no_meio_da_luta_devolve_a_luz()
        {
            yield return null;
            var game = TestKit.Game(out var player, out _, new Vector3(0f, 0f, 60f));
            var floor = TestKit.Floor(80f);
            VillainMechanics.Register(game.Mechanics);
            if (!game.Mechanics.Has("heart")) BasicMechanics.Register(game.Mechanics);
            var arena = game.Mechanics.Spawn("arena", TestKit.At(game, Vector3.zero, "boss=hopper;hp=3")).GetComponent<Arena>();
            yield return null;
            player.Teleport(new Vector3(0f, 0f, 4f), 0f);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(ArenaState.Fighting, arena.State);
            Assert.Greater(Dark, 0.5f);
            Object.Destroy(game.LevelRoot.gameObject);   // o nível acabou com a luta escura
            yield return null;
            yield return null;
            Assert.AreEqual(0f, Dark, 0.001f, "o próximo nível não começa escuro");
            Assert.AreEqual(new Color(0.8f, 0.85f, 0.9f), Shader.GetGlobalColor(FogColorId), "névoa de antes");
            Object.Destroy(floor);
            Object.Destroy(player.Body.gameObject);
        }

        private static bool Contains(GlowField field, GlowSource s)
        {
            foreach (var x in field.Sources) if (x == s) return true;
            return false;
        }
    }
}
