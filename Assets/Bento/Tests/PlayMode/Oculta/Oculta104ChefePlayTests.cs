using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Chefão da fase escondida (cartão 104): a sombra grande só fica tonta com painéis bastantes acesos.</summary>
    public class Oculta104ChefePlayTests
    {
        private const float AfterHitS = Boss.HurtStunS + 0.3f;

        private GameContext _game;
        private FakePlayer _fake;
        private readonly List<GameObject> _extra = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _fake, out _, new Vector3(0f, 0f, 30f));
            OcultaMechanics.Register(_game.Mechanics);
            VillainMechanics.Register(_game.Mechanics);
            ItemMechanics.Register(_game.Mechanics);
            _extra.Add(TestKit.Floor(120f));
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_fake.Body.gameObject);
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            _extra.Clear();
        }

        private T Spawn<T>(string name, Vector3 at, string args = "") where T : Component =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args)).GetComponent<T>();

        private IEnumerator StandOn(ShadowKing boss, int plate)
        {
            _fake.Body.position = boss.PlateAt(plate);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Oculta104_chefe_um_painel_aceso_deixa_tonta_na_fase_1()
        {
            var boss = Spawn<ShadowKing>("boss_shadow", Vector3.zero);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.AreEqual(1, boss.Phase);
            Assert.AreEqual(1, boss.LampsNeeded);
            Assert.AreEqual(0, boss.LampsLit);
            Assert.IsFalse(boss.Weak, "no escuro ninguém a pega");
            var lamps = _game.LevelRoot.Find("ShadowLamps");
            Assert.IsNotNull(lamps);
            Assert.AreEqual(ShadowKing.LampCount, lamps.childCount);
            Assert.AreEqual(0, lamps.GetComponentsInChildren<Collider>().Length, "as placas não seguram nem tropeçam ninguém");
            Assert.IsTrue(lamps.GetComponentsInChildren<GlowSource>().All(g => g.Strength == 0f));
            var left = boss.HitsLeft;
            boss.OnBubbleHit();
            Assert.AreEqual(left, boss.HitsLeft, "fora da janela a bolha estoura");

            yield return StandOn(boss, 0);
            Assert.AreEqual(1, boss.LampsLit);
            Assert.IsTrue(boss.Dazed);
            Assert.IsTrue(boss.Weak);
            Assert.AreEqual(1, lamps.GetComponentsInChildren<GlowSource>().Count(g => g.Strength > 0f));
            boss.OnBubbleHit();
            Assert.AreEqual(left - 1, boss.HitsLeft);
            yield return null;
            Assert.IsFalse(boss.Dazed, "levou o golpe: sopra a luz e volta ao escuro");
        }

        [UnityTest]
        public IEnumerator Oculta104_chefe_fase_2_pede_dois_paineis_ao_mesmo_tempo()
        {
            var boss = Spawn<ShadowKing>("boss_shadow", Vector3.zero, "hp=6");
            yield return new WaitForFixedUpdate();
            yield return null;
            // Dois golpes de seis: um terço da vida, fase 2.
            for (var i = 0; i < 2; i++)
            {
                _fake.Body.position = new Vector3(0f, 0f, 30f);
                yield return new WaitForSeconds(AfterHitS);
                yield return StandOn(boss, 0);
                Assert.IsTrue(boss.Weak, "golpe " + i);
                boss.OnBubbleHit();
            }
            Assert.AreEqual(2, boss.Phase);
            Assert.AreEqual(2, boss.LampsNeeded);
            _fake.Body.position = new Vector3(0f, 0f, 30f);
            yield return new WaitForSeconds(AfterHitS);
            yield return StandOn(boss, 0);
            Assert.AreEqual(1, boss.LampsLit);
            Assert.IsFalse(boss.Dazed, "um painel só já não basta");
            // Corre para a segunda placa enquanto o primeiro painel ainda está aceso.
            yield return StandOn(boss, 1);
            Assert.AreEqual(2, boss.LampsLit);
            Assert.IsTrue(boss.Dazed);
        }

        [UnityTest]
        public IEnumerator Oculta104_chefe_painel_apaga_sozinho_e_as_placas_somem_com_ela()
        {
            var boss = Spawn<ShadowKing>("boss_shadow", Vector3.zero, "hp=6");
            yield return new WaitForFixedUpdate();
            yield return null;
            // Fase 2 de uma vez (dois golpes na janela), para um painel aceso não bastar.
            for (var i = 0; i < 2; i++)
            {
                _fake.Body.position = new Vector3(0f, 0f, 30f);
                yield return new WaitForSeconds(AfterHitS);
                yield return StandOn(boss, 0);
                boss.OnBubbleHit();
            }
            _fake.Body.position = new Vector3(0f, 0f, 30f);
            yield return new WaitForSeconds(AfterHitS);
            yield return StandOn(boss, 2);
            Assert.AreEqual(1, boss.LampsLit);
            _fake.Body.position = new Vector3(0f, 0f, 30f);
            var end = Time.time + ShadowKing.LampS * 1.6f;
            while (boss.LampsLit > 0 && Time.time < end) yield return null;
            Assert.AreEqual(0, boss.LampsLit, "sem ninguém na placa o painel apaga");
            Object.Destroy(boss.gameObject);
            yield return null;
            yield return null;
            Assert.IsNull(_game.LevelRoot.Find("ShadowLamps"));
        }

        [UnityTest]
        public IEnumerator Oculta104_chefe_avisa_antes_do_bote_e_quem_e_pego_so_volta()
        {
            _fake.Body.position = new Vector3(0f, 0f, 5f);
            _fake.RespawnPoint = new Vector3(0f, 0f, 40f);
            var boss = Spawn<ShadowKing>("boss_shadow", Vector3.zero);
            yield return new WaitForFixedUpdate();
            var warned = false;
            var end = Time.time + ShadowKing.LurkS + ShadowKing.WarnS + ShadowKing.LungeS + 2f;
            while (Time.time < end && _fake.Respawns == 0)
            {
                warned |= boss.Swelling && boss.Warning;
                yield return null;
            }
            Assert.IsTrue(warned, "incha e mostra o aviso antes de avançar");
            Assert.AreEqual(BaddieState.Active, boss.State);
        }

        [UnityTest]
        public IEnumerator Oculta104_presente_de_premio_so_aparece_com_o_sinal()
        {
            var gift = Spawn<Secret>("secret", Vector3.zero, "id=" + CosmeticCatalog.SecretLamp + ";signal=boss");
            var found = 0;
            _game.Events.Subscribe<SecretFound>(_ => found++);
            _fake.Body.position = new Vector3(0.2f, 0f, 0f);
            yield return null;
            yield return null;
            Assert.IsFalse(gift.Shown);
            Assert.AreEqual(0, found, "escondido não se pega");
            _fake.Body.position = new Vector3(0f, 0f, 30f);
            _game.Events.Publish(new Signal { Name = "boss" });
            yield return null;
            Assert.IsTrue(gift.Shown);
            _fake.Body.position = new Vector3(0.2f, 0f, 0f);
            yield return null;
            yield return null;
            Assert.AreEqual(1, found);
        }

        [UnityTest]
        public IEnumerator Oculta104_arena_com_teto_baixa_a_vida_grande()
        {
            var low = Spawn<Arena>("arena", Vector3.zero, "radius=6;boss=boss_shadow;pillars=0;bar=3.3");
            var usual = Spawn<Arena>("arena", new Vector3(40f, 0f, 0f), "radius=6;pillars=0");
            yield return null;
            Assert.AreEqual(3.3f, low.transform.Find("BossHealth").localPosition.y, 0.001f);
            Assert.AreEqual(Arena.BarHeightM, usual.transform.Find("BossHealth").localPosition.y, 0.001f);
        }
    }
}
