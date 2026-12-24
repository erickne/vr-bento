using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Vida dos vilões (pedido do dono): vários golpes, bolinhas de vida, só o último manda para a mochila.</summary>
    public class VillainsHealthPlayTests
    {
        private VillainsKit _k;

        [TearDown] public void TearDown() => _k?.Dispose();

        [UnityTest]
        public IEnumerator Chaser_tem_vida_por_dificuldade()
        {
            _k = new VillainsKit(0);
            yield return null;
            var x = -20f;
            foreach (var (level, hp) in new[] { (0, 2), (1, 3), (2, 4) })
            {
                _k.Game.Inventory.Set(Difficulty.SaveKind, level);
                var v = _k.Spawn<Villain>("chaser", new Vector3(x, 0f, 0f));
                Assert.AreEqual(hp, v.HitsLeft, "dificuldade " + level);
                x += 10f;
            }
            var custom = _k.Spawn<Villain>("chaser", new Vector3(x, 0f, 0f), "hp=5");
            Assert.AreEqual(5, custom.HitsLeft, "hp= da fase manda");
        }

        [UnityTest]
        public IEnumerator Chaser_so_vai_para_a_mochila_no_ultimo_golpe_e_mostra_as_bolinhas()
        {
            _k = new VillainsKit(1);
            yield return null;
            var v = _k.Spawn<Villain>("chaser", Vector3.zero);
            _k.PlayerAt(0f, 20f);
            var captured = 0;
            _k.Game.Events.Subscribe<VillainCaptured>(_ => captured++);
            Assert.IsFalse(v.HealthView.PipsShown, "sem bolinhas antes do primeiro golpe");
            var start = v.transform.position;
            ((IBubbleTarget)v).OnBubbleHit();
            Assert.AreEqual(VillainState.Stunned, v.State, "primeira bolha só atordoa");
            Assert.IsTrue(v.HealthView.PipsShown);
            Assert.AreEqual(2, v.HealthView.PipsFull);
            Assert.IsTrue(v.HealthView.Flashing);
            yield return new WaitForSeconds(0.1f);
            Assert.Greater(v.HealthView.Knocked ? 1 : 0, 0, "o corpo voa para trás");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(start, v.transform.position, "o vilão antigo não sai do caminho dele");
            ((IBubbleTarget)v).OnBubbleHit();
            Assert.AreEqual(1, v.HealthView.PipsFull);
            Assert.AreNotEqual(VillainState.Captured, v.State);
            ((IBubbleTarget)v).OnBubbleHit();
            Assert.AreEqual(VillainState.Captured, v.State);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(1, captured, "conta uma vez, no último golpe");
            Assert.AreEqual(1, _k.Game.Inventory.Get("villain"));
        }

        [UnityTest]
        public IEnumerator Chaser_fica_mais_bravo_depois_de_um_golpe()
        {
            _k = new VillainsKit(1);
            yield return null;
            var calm = _k.Spawn<Villain>("chaser", new Vector3(-6f, 0f, 0f));
            var angry = _k.Spawn<Villain>("chaser", new Vector3(6f, 0f, 0f), "hp=3");
            _k.Game.Events.Publish(new ActionMove { Kind = "pound", Position = angry.transform.position });
            yield return new WaitForSeconds(2.4f);
            _k.PlayerAt(0f, 5f);
            var a0 = angry.transform.position; var c0 = calm.transform.position;
            yield return new WaitForSeconds(1.6f);
            Assert.Greater((angry.transform.position - a0).magnitude, (calm.transform.position - c0).magnitude, "bravo anda mais");
        }

        [UnityTest]
        public IEnumerator Missao_de_capturar_vilao_completa_no_ultimo_golpe()
        {
            _k = new VillainsKit(1);
            yield return null;
            var done = false;
            _k.Game.Events.Subscribe<MissionCompleted>(_ => done = true);
            var runner = new MissionRunner(_k.Game, "l1", new[]
            {
                new MissionDef { id = "m", steps = new[] { new StepDef { goal = "collect:villain", count = 1, icon = "i" } } }
            });
            runner.Start();
            var v = _k.Spawn<Hopper>("hopper", Vector3.zero);
            _k.PlayerAt(0f, 30f);
            ((IBubbleTarget)v).OnBubbleHit();
            ((IBubbleTarget)v).OnBubbleHit();
            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(done, "ainda tem vida");
            yield return _k.BubbleUntilBeaten(v);
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(done);
            runner.Dispose();
        }

        [UnityTest]
        public IEnumerator Tipo_novo_tem_vida_por_tamanho_e_bolinhas()
        {
            _k = new VillainsKit(1);
            yield return null;
            Assert.AreEqual(Health.SmallHp, _k.Spawn<Monkey>("monkey", new Vector3(-20f, 0f, 0f)).HitsMax);
            Assert.AreEqual(Health.NormalHp, _k.Spawn<Hopper>("hopper", new Vector3(-10f, 0f, 0f)).HitsMax);
            Assert.AreEqual(Health.BigHp, _k.Spawn<Snowman>("snowman", new Vector3(0f, 0f, -20f)).HitsMax);
            Assert.GreaterOrEqual(_k.Spawn<Boss>("boss", new Vector3(20f, 0f, -20f)).HitsMax, Health.BossHp);
            var h = _k.Spawn<Hopper>("hopper", new Vector3(10f, 0f, 0f), "superjump=0");
            _k.PlayerAt(10f, 30f);
            ((IBubbleTarget)h).OnBubbleHit();
            Assert.IsTrue(h.HealthView.PipsShown);
            Assert.AreEqual(2, h.HealthView.PipsFull);
            Assert.AreEqual(BaddieState.Stunned, h.State);
        }

        [UnityTest]
        public IEnumerator Cada_tipo_tem_voz_aviso_golpe_e_despedida()
        {
            _k = new VillainsKit(1);
            yield return null;
            var cannon = _k.Spawn<CannonPlant>("spitter", Vector3.zero, "hp=2");
            _k.PlayerAt(0f, 8f);
            yield return VillainsKit.Until(() => cannon.Warning, 3f);
            yield return null;
            Assert.AreEqual(1, _k.Audio.Count(Cue.VoiceCannonWarn), "aviso tem som");
            _k.PlayerAt(0f, 30f);
            ((IBubbleTarget)cannon).OnBubbleHit();
            Assert.AreEqual(1, _k.Audio.Count(Cue.VoiceCannonHit));
            ((IBubbleTarget)cannon).OnBubbleHit();
            Assert.AreEqual(1, _k.Audio.Count(Cue.VoiceCannonDefeat));
        }

        [UnityTest]
        public IEnumerator Grandes_fazem_passos_que_se_ouvem()
        {
            _k = new VillainsKit(1);
            yield return null;
            _k.Spawn<Giant>("giant", Vector3.zero);
            _k.PlayerAt(0f, 13f);
            yield return new WaitForSeconds(3f);
            Assert.Greater(_k.Audio.Count(Cue.VoiceGiantStep), 0);
        }
    }
}
