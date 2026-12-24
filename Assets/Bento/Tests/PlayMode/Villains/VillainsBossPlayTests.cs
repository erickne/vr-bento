using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Grandes, chefões e a arena do cartão 61.</summary>
    public class VillainsBossPlayTests
    {
        private VillainsKit _k;

        [SetUp] public void SetUp() => _k = new VillainsKit();
        [TearDown] public void TearDown() => _k.Dispose();

        private static IEnumerator Until(System.Func<bool> done, float maxS) => VillainsKit.Until(done, maxS);

        [UnityTest]
        public IEnumerator Size_deixa_maior_mais_lento_e_com_mais_vida()
        {
            yield return null;
            var small = _k.Spawn<Hopper>("hopper", new Vector3(-10f, 0f, 0f));
            var big = _k.Spawn<Hopper>("hopper", new Vector3(10f, 0f, 0f), "size=3");
            Assert.AreEqual(3f, big.Scale, 0.001f);
            Assert.Greater(big.HeightM, small.HeightM * 2.5f);
            Assert.Greater(big.HitsMax, small.HitsMax);
            Assert.AreEqual(3f, big.Kit.Heft, 0.001f, "pouso mais pesado");
        }

        [UnityTest]
        public IEnumerator Giant_ergue_o_pe_pisa_e_o_anel_empurra_quem_fica_no_chao()
        {
            yield return null;
            var giant = _k.Spawn<Giant>("giant", Vector3.zero, "hp=1");
            Assert.Greater(giant.HeightM, 3f, "gigante de verdade");
            _k.PlayerAt(0f, 7f);
            yield return Until(() => giant.StompPhase == MovePhase.Warn, 4f);
            Assert.IsTrue(giant.Warning, "pé no alto: aviso");
            yield return Until(() => giant.RingRadius > 0f, 2f);
            yield return Until(() => _k.Player.LastLaunch.sqrMagnitude > 0f, 2f);
            Assert.Greater(_k.Player.LastLaunch.y, 1f, "anel empurrou");
            Assert.AreEqual(0, _k.Player.Respawns, "empurra, não manda de volta");
            yield return Until(() => giant.StompPhase == MovePhase.Weak, 2f);
            yield return _k.StompOn(giant, giant.HeightM * Giant.SitTop);
            Assert.AreEqual(BaddieState.Captured, giant.State, "sentado, a cabeça fica ao alcance");
        }

        [UnityTest]
        public IEnumerator Giant_quem_pula_por_cima_do_anel_escapa()
        {
            yield return null;
            var giant = _k.Spawn<Giant>("giant", Vector3.zero);
            _k.PlayerAt(0f, 7f);
            yield return Until(() => giant.RingRadius > 0f, 6f);
            Assert.Greater(giant.RingRadius, 0f);
            _k.PlayerAt(0f, 7f, 1.2f);   // no ar
            yield return Until(() => giant.RingRadius < 0f, 2f);
            Assert.AreEqual(0f, _k.Player.LastLaunch.sqrMagnitude, 0.001f);
        }

        [UnityTest]
        public IEnumerator Tower_e_alto_joga_longe_e_recua()
        {
            yield return null;
            var tower = _k.Spawn<Tower>("tower", Vector3.zero);
            Assert.Greater(tower.HeightM, 3f);
            _k.PlayerAt(0f, 17f);
            yield return Until(() => _k.Shots() > 0, 5f);
            Assert.AreEqual(1, _k.Shots(), "joga de longe");
            _k.PlayerAt(0f, 3f);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(tower.transform.position.z, -0.5f, "recuou");
        }

        [UnityTest]
        public IEnumerator Boulder_e_grande_e_rola()
        {
            yield return null;
            var b = _k.Spawn<BigRoller>("bigroller", Vector3.zero);
            Assert.Greater(b.Scale, 2f);
            _k.PlayerAt(0f, 7f);
            yield return Until(() => b.Kit.Sprint.Clock.Phase == MovePhase.Act, 4f);
            Assert.AreEqual(MovePhase.Act, b.Kit.Sprint.Clock.Phase);
            Assert.IsTrue(b.Kit.Ricochet);
        }

        [UnityTest]
        public IEnumerator Boss_so_conta_golpe_na_janela_de_fraqueza()
        {
            yield return null;
            var boss = _k.Spawn<Boss>("boss", Vector3.zero, "theme=volcano");
            _k.PlayerAt(0f, 30f);
            yield return null;
            var full = boss.HitsLeft;
            yield return _k.StompOn(boss);
            Assert.AreEqual(full, boss.HitsLeft, "fora da janela só quica");
            Assert.Greater(_k.Player.LastLaunch.y, 5f);
            ((IBubbleTarget)boss).OnBubbleHit();
            Assert.AreEqual(full, boss.HitsLeft, "e a bolha estoura");
            _k.PlayerAt(0f, 8f);
            yield return Until(() => boss.Kit.SuperJump.Clock.Phase == MovePhase.Warn, 4f);
            Assert.AreEqual(MovePhase.Warn, boss.Kit.SuperJump.Clock.Phase, "começa pelo super salto");
            _k.PlayerAt(6f, boss.Kit.SuperJump.Target.z + 5f);
            yield return Until(() => boss.Kit.Weak, 3f);
            Assert.IsTrue(boss.Weak);
            ((IBubbleTarget)boss).OnBubbleHit();
            Assert.AreEqual(full - 1, boss.HitsLeft, "na janela conta");
        }

        // Põe o chefão na janela de fraqueza na hora (como se tivesse acabado de pousar do super salto).
        private static void ForceWeak(Boss b)
        {
            var c = b.Kit.SuperJump.Clock;
            c.Tick(30f);
            Assert.IsTrue(c.Start());
            for (var i = 0; i < 5 && c.Phase != MovePhase.Weak; i++) c.Tick(30f);
            Assert.IsTrue(b.Weak);
        }

        [UnityTest]
        public IEnumerator Boss_muda_de_fase_quando_a_vida_cai()
        {
            yield return null;
            var frog = _k.Spawn<FrogKing>("boss_frog", Vector3.zero, "hp=6");
            _k.PlayerAt(0f, 30f);
            Assert.AreEqual(1, frog.Phase);
            Assert.IsNull(frog.Kit.Shoot, "fase 1 sem tiro");
            for (var i = 0; i < 2; i++) { ForceWeak(frog); ((IBubbleTarget)frog).OnBubbleHit(); }
            Assert.AreEqual(4, frog.HitsLeft);
            Assert.AreEqual(2, frog.Phase);
            Assert.IsNotNull(frog.Kit.Shoot, "fase 2 cospe gosma");
            Assert.IsNull(frog.Kit.Sprint);
            for (var i = 0; i < 2; i++) { ForceWeak(frog); ((IBubbleTarget)frog).OnBubbleHit(); }
            Assert.AreEqual(3, frog.Phase);
            Assert.IsNotNull(frog.Kit.Sprint, "fase 3 corre");
            ((IBubbleTarget)frog).OnBubbleHit();
            Assert.AreEqual(2, frog.HitsLeft, "fora da janela não conta");
        }

        [UnityTest]
        public IEnumerator Cinco_chefoes_com_ataques_diferentes()
        {
            yield return null;
            var names = new[] { "boss_frog", "boss_bull", "boss_flower", "boss_armadillo", "boss_bird" };
            var seen = new HashSet<string>();
            var x = -40f;
            foreach (var n in names)
            {
                var b = _k.Spawn<Boss>(n, new Vector3(x, 0f, -30f));
                x += 20f;
                Assert.IsNotNull(b, n);
                Assert.GreaterOrEqual(b.HitsMax, Health.BossHp - 1, n + " tem vida de chefão");
                Assert.AreEqual(1, b.Phase);
                var mix = (b.Kit.Hop != null ? "h" : "") + (b.Kit.SuperJump != null ? "j" : "") + (b.Kit.Sprint != null ? "s" : "")
                          + (b.Kit.Shoot != null ? "t" : "") + (b.Kit.Ricochet ? "r" : "") + (b is BirdQueen ? "f" : "");
                Assert.IsTrue(seen.Add(mix), n + " repete a mistura de outro: " + mix);
            }
        }

        [UnityTest]
        public IEnumerator BirdQueen_pousa_cansada_depois_dos_tiros()
        {
            yield return null;
            var bird = _k.Spawn<BirdQueen>("boss_bird", Vector3.zero);
            Assert.Greater(bird.transform.position.y, 4f, "voa");
            Assert.IsFalse(bird.Weak);
            _k.Player.Frozen = true;   // a gosma não manda a criança de volta: o teste quer ver a rainha pousar
            _k.PlayerAt(0f, 4f);
            yield return Until(() => bird.Landed, 9.5f);
            Assert.IsTrue(bird.Landed, "pousou");
            Assert.IsTrue(bird.Weak);
        }

        // ---------- Arena ----------

        [UnityTest]
        public IEnumerator Arena_fecha_o_portao_chama_o_chefao_e_mostra_a_vida()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=boss_bull;radius=9;springs=1");
            yield return null;
            Assert.AreEqual(ArenaState.Waiting, arena.State);
            Assert.IsFalse(arena.GateClosed);
            Assert.IsNull(arena.Boss);
            Assert.IsTrue(arena.Answers("signal:boss"));
            _k.PlayerAt(0f, 4f);
            yield return null;
            yield return null;
            Assert.AreEqual(ArenaState.Fighting, arena.State);
            Assert.IsTrue(arena.GateClosed);
            Assert.IsNotNull(arena.Boss);
            Assert.IsNotNull(arena.Boss.GetComponent<BullKing>());
            Assert.IsTrue(arena.BarShown);
            Assert.AreEqual(arena.Boss.GetComponent<Baddie>().HitsMax, arena.BarFull);
            Assert.AreEqual(arena.SafePoint, _k.Player.RespawnPoint, "volta para dentro do anel");
        }

        [UnityTest]
        public IEnumerator Arena_vencida_abre_o_portao_e_manda_o_sinal()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=hopper;hp=1;signal=porta");
            var signals = new List<string>();
            _k.Game.Events.Subscribe<Signal>(e => signals.Add(e.Name));
            _k.PlayerAt(0f, 4f);
            yield return null;
            yield return null;
            var boss = arena.Boss.GetComponent<Baddie>();
            ((IBubbleTarget)boss).OnBubbleHit();
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(ArenaState.Won, arena.State);
            Assert.Contains("porta", signals);
            Assert.IsFalse(arena.Answers("signal:porta"));
            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(arena.GateClosed, "portão abriu");
        }

        [UnityTest]
        public IEnumerator Arena_sem_coracoes_volta_ao_comeco()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=boss_frog");
            _k.PlayerAt(0f, 4f);
            yield return null;
            yield return null;
            var first = arena.Boss;
            Assert.IsNotNull(first);
            _k.Game.Events.Publish(new OutOfLives { Max = 3 });
            yield return null;
            yield return null;
            Assert.IsTrue(first == null, "chefão some");
            Assert.AreNotEqual(ArenaState.Won, arena.State);
            _k.PlayerAt(0f, 40f);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(ArenaState.Waiting, arena.State);
            Assert.IsFalse(arena.GateClosed);
            _k.PlayerAt(0f, 4f);
            yield return null;
            yield return null;
            Assert.IsNotNull(arena.Boss, "chefão novo, de vida cheia");
            Assert.AreEqual(arena.Boss.GetComponent<Baddie>().HitsMax, arena.Boss.GetComponent<Baddie>().HitsLeft);
        }
    }
}
