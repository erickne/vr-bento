using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Leva 2 (cartão 66): os voadores avisam, atacam do jeito deles e descem para serem vencidos.</summary>
    public class VillainsWave2FlyersPlayTests
    {
        private VillainsKit _k;

        [SetUp] public void SetUp() => _k = new VillainsKit();
        [TearDown] public void TearDown() => _k.Dispose();

        private static IEnumerator Until(System.Func<bool> done, float maxS) => VillainsKit.Until(done, maxS);

        [UnityTest]
        public IEnumerator Diver_marca_o_chao_mergulha_e_fica_de_bico_preso()
        {
            yield return null;
            var hawk = _k.Spawn<DiveHawk>("diver", Vector3.zero, "hp=1");
            Assert.Greater(hawk.Altitude, 4f, "voa alto");
            _k.PlayerAt(0f, 4f);
            yield return Until(() => hawk.Aiming, 6f);
            Assert.IsTrue(hawk.Aiming);
            Assert.AreEqual(1, _k.Marks(), "alvo no chão");
            Assert.IsTrue(hawk.Warning);
            Assert.Greater(_k.Audio.Count(Cue.VillainScreech), 0, "grita");
            _k.PlayerAt(5f, 4f);
            yield return Until(() => hawk.Stuck, 4f);
            Assert.IsTrue(hawk.Stuck, "bico preso");
            Assert.Less(hawk.Altitude, 1f);
            Assert.AreEqual(0, _k.Player.Respawns, "quem saiu do alvo escapa");
            yield return _k.StompOn(hawk);
            Assert.AreEqual(BaddieState.Captured, hawk.State);
        }

        [UnityTest]
        public IEnumerator Flock_voa_na_altura_da_cabeca_buzina_e_perde_um_ganso_por_golpe()
        {
            yield return null;
            var flock = _k.Spawn<GooseFlock>("flock", Vector3.zero, "lane=14");
            Assert.AreEqual(GooseFlock.HeadM, flock.Altitude, 0.2f);
            _k.PlayerAt(0f, 6f);
            yield return Until(() => flock.Rushing, 2f);
            Assert.IsTrue(flock.Rushing, "acelera com a criança na frente");
            Assert.Greater(_k.Audio.Count(Cue.VillainHonk), 0);
            yield return Until(() => _k.Player.Respawns > 0, 4f);
            Assert.AreEqual(1, _k.Player.Respawns, "o bando pega quem fica na faixa");
            var before = flock.BirdsLeft;
            ((IBubbleTarget)flock).OnBubbleHit();
            Assert.Less(flock.BirdsLeft, before, "um ganso a menos");
            yield return _k.BubbleUntilBeaten(flock);
            Assert.AreEqual(BaddieState.Captured, flock.State);
        }

        [UnityTest]
        public IEnumerator Owl_dorme_no_claro_e_ataca_no_escuro()
        {
            yield return null;
            var ambient = RenderSettings.ambientLight;
            try
            {
                RenderSettings.ambientLight = Color.white;
                var owl = _k.Spawn<NightOwl>("owl", Vector3.zero);
                _k.PlayerAt(0f, 3f);
                yield return new WaitForSeconds(3.5f);
                Assert.IsFalse(owl.Awake, "dormindo no claro");
                Assert.IsFalse(owl.Swooping);
                Assert.AreEqual(0, _k.Player.Respawns, "dá para passar de mansinho");
                var dark = _k.Spawn<NightOwl>("owl", new Vector3(20f, 0f, 0f), "dark=1");
                _k.PlayerAt(20f, 3f);
                yield return Until(() => dark.Swooping, 5f);
                Assert.IsTrue(dark.Awake);
                Assert.IsTrue(dark.Swooping, "plana até a criança no escuro");
                Assert.Greater(_k.Audio.Count(Cue.VillainHoot), 0);
                yield return _k.BubbleUntilBeaten(dark);
                Assert.AreEqual(BaddieState.Captured, dark.State);
            }
            finally { RenderSettings.ambientLight = ambient; }
        }

        [UnityTest]
        public IEnumerator Bat_pendurado_cai_quando_a_crianca_passa_embaixo()
        {
            yield return null;
            var bat = _k.Spawn<CaveBat>("bat", Vector3.zero);
            Assert.IsTrue(bat.Hanging);
            Assert.Greater(bat.transform.position.y, 3f, "no teto");
            _k.PlayerAt(0f, 8f);
            yield return new WaitForSeconds(2.5f);
            Assert.IsTrue(bat.Hanging, "longe: continua pendurado");
            _k.PlayerAt(0f, 1f);
            yield return Until(() => bat.Chasing, 4f);
            Assert.IsTrue(bat.Chasing, "caiu e persegue");
            yield return new WaitForSeconds(0.8f);
            Assert.Less(bat.Altitude, 3f);
            yield return Until(() => _k.Player.Respawns > 0, 4f);
            Assert.AreEqual(1, _k.Player.Respawns);
        }

        [UnityTest]
        public IEnumerator Bee_vem_em_zigue_zague_e_cai_com_pisao()
        {
            yield return null;
            var bee = _k.Spawn<ZigzagBee>("bee", Vector3.zero);
            _k.PlayerAt(0f, 9f);
            float minX = 0f, maxX = 0f;
            for (var t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                minX = Mathf.Min(minX, bee.transform.position.x);
                maxX = Mathf.Max(maxX, bee.transform.position.x);
                yield return null;
            }
            Assert.Greater(maxX - minX, 0.8f, "zigue-zague largo");
            Assert.Greater(bee.transform.position.z, 1.5f, "avança para a criança");
            Assert.Less(bee.Altitude, 1.6f, "voa baixinho");
            var p = bee.transform.position;
            _k.PlayerAt(p.x + 30f, p.z);
            yield return null;
            for (var i = 0; i < 4 && bee.State != BaddieState.Captured; i++) { yield return _k.StompOn(bee); yield return new WaitForSeconds(0.3f); }
            Assert.AreEqual(BaddieState.Captured, bee.State, "pisão alcança");
        }

        [UnityTest]
        public IEnumerator Dragonfly_treme_da_o_bote_e_fica_cansada_baixinho()
        {
            yield return null;
            var fly = _k.Spawn<Dragonfly>("dragonfly", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 6f);
            yield return Until(() => fly.Warning, 4f);
            Assert.IsTrue(fly.Warning, "treme antes do bote");
            yield return Until(() => fly.Lunging, 2f);
            Assert.IsTrue(fly.Lunging);
            _k.PlayerAt(8f, 6f);
            yield return Until(() => fly.Tired, 2f);
            Assert.IsTrue(fly.Tired);
            yield return new WaitForSeconds(0.8f);
            Assert.Less(fly.Altitude, 1.2f, "cansada, desce");
            yield return _k.StompOn(fly);
            Assert.AreEqual(BaddieState.Captured, fly.State);
        }

        [UnityTest]
        public IEnumerator Gull_rouba_uma_porca_e_devolve_com_a_bolha()
        {
            yield return null;
            _k.Game.Inventory.Add("nut", 3);
            var gull = _k.Spawn<ThiefGull>("gull", Vector3.zero);
            _k.PlayerAt(0f, 3f);
            yield return Until(() => gull.Carrying, 7f);
            Assert.IsTrue(gull.Carrying, "roubou");
            Assert.AreEqual(2, _k.Game.Inventory.Get("nut"));
            Assert.AreEqual(0, _k.Player.Respawns, "roubar não manda de volta");
            ((IBubbleTarget)gull).OnBubbleHit();
            Assert.IsFalse(gull.Carrying);
            Assert.AreEqual(3, _k.Game.Inventory.Get("nut"), "a porca volta");
        }

        [UnityTest]
        public IEnumerator Vulture_marca_quem_fica_parado_e_pousa_depois_de_dois_ovos()
        {
            yield return null;
            var v = _k.Spawn<Vulture>("vulture", Vector3.zero, "hp=1");
            _k.Player.Frozen = true;   // o ovo não manda de volta: o teste quer ver o urubu pousar
            _k.PlayerAt(0f, 3f);
            yield return Until(() => v.Marking, 4f);
            Assert.IsTrue(v.Marking, "parada: alvo debaixo dos pés");
            Assert.AreEqual(1, _k.Marks());
            yield return Until(() => v.Resting, 8f);
            Assert.IsTrue(v.Resting, "pousou cansado");
            yield return new WaitForSeconds(1.5f);
            Assert.Less(v.Altitude, 1f);
            _k.Player.Frozen = false;
            yield return _k.StompOn(v);
            Assert.AreEqual(BaddieState.Captured, v.State);
        }

        [UnityTest]
        public IEnumerator Vulture_nao_marca_quem_anda()
        {
            yield return null;
            var v = _k.Spawn<Vulture>("vulture", Vector3.zero);
            for (var t = 0f; t < 4f; t += Time.deltaTime)
            {
                _k.PlayerAt(Mathf.Sin(t * 2f) * 3f, 3f);
                yield return null;
            }
            Assert.IsFalse(v.Marking);
            Assert.AreEqual(0, _k.Marks());
        }

        [UnityTest]
        public IEnumerator Balloonist_solta_pedra_com_alvo_e_murcha_a_cada_bolha()
        {
            yield return null;
            var b = _k.Spawn<Balloonist>("balloonist", Vector3.zero, "hp=3");
            _k.PlayerAt(0f, 6f);
            yield return Until(() => _k.Marks() > 0, 6f);
            Assert.Greater(_k.Marks(), 0, "alvo onde a pedra cai");
            var high = b.Altitude;
            var size = b.BalloonSize;
            ((IBubbleTarget)b).OnBubbleHit();
            yield return new WaitForSeconds(2.5f);
            Assert.Less(b.BalloonSize, size, "murchou");
            Assert.Less(b.Altitude, high - 0.8f, "desceu");
            yield return _k.BubbleUntilBeaten(b);
            Assert.AreEqual(BaddieState.Captured, b.State);
        }

        [UnityTest]
        public IEnumerator Flyfish_salta_da_agua_no_alvo_e_se_debate_na_margem()
        {
            yield return null;
            var fish = _k.Spawn<Flyfish>("flyfish", Vector3.zero, "hp=1");
            Assert.IsTrue(fish.Hidden);
            Assert.IsFalse(((IBubbleTarget)fish).CanBeBubbled, "escondido: a bolha não alcança");
            _k.PlayerAt(0f, 5f);
            yield return Until(() => fish.Jumping, 5f);
            Assert.IsTrue(fish.Jumping);
            _k.PlayerAt(6f, 5f);
            yield return Until(() => fish.Flopping, 3f);
            Assert.IsTrue(fish.Flopping, "se debate onde caiu");
            Assert.Greater(fish.transform.position.z, 3f);
            Assert.AreEqual(0, _k.Player.Respawns);
            yield return _k.StompOn(fish);
            Assert.AreEqual(BaddieState.Captured, fish.State);
        }
    }
}
