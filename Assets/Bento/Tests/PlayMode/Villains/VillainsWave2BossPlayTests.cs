using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Leva 2 (cartão 66): os chefões novos (janela clara, três fases) e a arena com lava, gelo, vento e escuro.</summary>
    public class VillainsWave2BossPlayTests
    {
        private VillainsKit _k;

        [SetUp] public void SetUp() => _k = new VillainsKit();
        [TearDown] public void TearDown() => _k.Dispose();

        private static IEnumerator Until(System.Func<bool> done, float maxS) => VillainsKit.Until(done, maxS);

        public static readonly string[] AllBosses =
        {
            "boss_frog", "boss_bull", "boss_flower", "boss_armadillo", "boss_bird",
            "boss_eagle", "boss_magma", "boss_yeti", "boss_worm", "boss_glow", "boss_storm", "boss_duo", "boss_robot", "boss_slime"
        };

        [UnityTest]
        public IEnumerator Quatorze_chefoes_com_nome_cada_um_de_uma_classe()
        {
            yield return null;
            var seen = new HashSet<System.Type>();
            var x = -70f;
            foreach (var n in AllBosses)
            {
                var b = _k.Spawn<Boss>(n, new Vector3(x, 0f, -40f));
                x += 10f;
                Assert.IsNotNull(b, n);
                Assert.GreaterOrEqual(b.HitsMax, Health.BossHp - 1, n + " tem vida de chefão");
                Assert.AreEqual(1, b.Phase, n);
                Assert.AreEqual(3, b.Phases, n);
                Assert.IsTrue(seen.Add(b.GetType()), n + " repete a classe");
                Object.Destroy(b.gameObject);
            }
            Assert.GreaterOrEqual(seen.Count, 10, "ao menos dez chefões");
        }

        [UnityTest]
        public IEnumerator Eagle_no_alto_a_bolha_estoura_e_preso_no_chao_leva_golpe()
        {
            yield return null;
            var e = _k.Spawn<EagleKing>("boss_eagle", Vector3.zero, "hp=6");
            Assert.Greater(e.transform.position.y, 5f);
            _k.PlayerAt(0f, 4f);
            ((IBubbleTarget)e).OnBubbleHit();
            Assert.AreEqual(6, e.HitsLeft, "no alto não conta");
            yield return Until(() => e.Aiming, 6f);
            _k.PlayerAt(6f, 4f);
            yield return Until(() => e.Stuck, 4f);
            Assert.IsTrue(e.Stuck && e.Weak, "derrubado: a janela");
            ((IBubbleTarget)e).OnBubbleHit();
            Assert.AreEqual(5, e.HitsLeft);
        }

        [UnityTest]
        public IEnumerator Magma_some_na_lava_sobe_e_so_esfriado_conta()
        {
            yield return null;
            var m = _k.Spawn<MagmaKing>("boss_magma", Vector3.zero, "hp=6");
            Assert.IsTrue(m.Hidden);
            Assert.IsFalse(((IBubbleTarget)m).CanBeBubbled);
            _k.Player.Frozen = true;
            _k.PlayerAt(0f, 6f);
            yield return Until(() => m.Cooled, 8f);
            Assert.IsTrue(m.Cooled && m.Weak);
            Assert.Greater(_k.Audio.Count(Cue.Crackle), 0, "cuspiu fogo");
            ((IBubbleTarget)m).OnBubbleHit();
            Assert.AreEqual(5, m.HitsLeft);
        }

        [UnityTest]
        public IEnumerator Yeti_corre_cai_escorregando_e_ganha_super_salto_na_fase_2()
        {
            yield return null;
            var y = _k.Spawn<YetiKing>("boss_yeti", Vector3.zero, "hp=6");
            Assert.IsNull(y.Kit.SuperJump);
            Assert.AreEqual("snow", y.Kit.Shoot.Kind, "bolas de neve");
            _k.Player.Frozen = true;
            _k.PlayerAt(0f, 6f);
            yield return Until(() => y.Weak, 8f);
            Assert.IsTrue(y.Weak);
            ((IBubbleTarget)y).OnBubbleHit();
            yield return new WaitForSeconds(Boss.HurtStunS + 0.1f);
            yield return Until(() => y.Weak, 8f);
            ((IBubbleTarget)y).OnBubbleHit();
            Assert.AreEqual(2, y.Phase);
            Assert.IsNotNull(y.Kit.SuperJump, "fase 2: super salto");
        }

        [UnityTest]
        public IEnumerator Worm_some_na_areia_sai_no_anel_e_fica_cansada()
        {
            yield return null;
            var w = _k.Spawn<WormQueen>("boss_worm", Vector3.zero, "hp=6");
            Assert.IsTrue(w.Hidden);
            Assert.IsFalse(((IBubbleTarget)w).CanBeBubbled, "sumida: a bolha não acha");
            _k.PlayerAt(0f, 6f);
            yield return Until(() => _k.Marks() > 0, 6f);
            Assert.AreEqual(1, _k.Marks(), "anel na areia");
            _k.PlayerAt(8f, 6f);
            yield return Until(() => w.Out, 3f);
            Assert.IsTrue(w.Out && w.Weak);
            ((IBubbleTarget)w).OnBubbleHit();
            Assert.AreEqual(5, w.HitsLeft);
        }

        [UnityTest]
        public IEnumerator Glow_apagada_nao_leva_bolha_e_tonta_depois_do_rasante()
        {
            yield return null;
            var g = _k.Spawn<GlowQueen>("boss_glow", Vector3.zero, "hp=6;dark=1");
            Assert.IsFalse(g.Lit);
            Assert.IsFalse(((IBubbleTarget)g).CanBeBubbled, "no escuro a bolha não acha");
            _k.Player.Frozen = true;
            _k.PlayerAt(0f, 5f);
            yield return Until(() => g.Lit, 5f);
            Assert.IsTrue(g.Warning, "acende forte antes do rasante");
            yield return Until(() => g.Dazed, 4f);
            Assert.IsTrue(g.Dazed && g.Weak);
            ((IBubbleTarget)g).OnBubbleHit();
            Assert.AreEqual(5, g.HitsLeft);
        }

        [UnityTest]
        public IEnumerator Storm_sopra_marca_raios_e_fica_sem_folego()
        {
            yield return null;
            var s = _k.Spawn<StormKing>("boss_storm", Vector3.zero, "hp=6");
            _k.PlayerAt(0f, 6f);
            yield return Until(() => s.Blowing, 4f);
            Assert.IsTrue(s.Blowing);
            yield return Until(() => _k.Player.LastLaunch.sqrMagnitude > 0f, 1f);
            Assert.Greater(_k.Player.LastLaunch.z, 2f, "vento para longe");
            yield return Until(() => s.Marks > 0, 3f);
            Assert.AreEqual(1, s.Marks, "fase 1: um raio");
            _k.PlayerAt(10f, 0f);
            yield return Until(() => s.OutOfBreath, 3f);
            Assert.IsTrue(s.Weak);
            ((IBubbleTarget)s).OnBubbleHit();
            Assert.AreEqual(5, s.HitsLeft);
        }

        [UnityTest]
        public IEnumerator Duo_um_luta_o_outro_na_concha_e_trocam_depois_do_golpe()
        {
            yield return null;
            var d = _k.Spawn<DuoKings>("boss_duo", Vector3.zero, "hp=6");
            Assert.AreEqual(0, d.Active);
            Assert.Greater(Vector3.Distance(d.RestingPosition, d.transform.position), 2f, "o outro descansa longe");
            _k.Player.Frozen = true;
            _k.PlayerAt(0f, 6f);
            yield return Until(() => d.Weak, 8f);
            Assert.IsTrue(d.Weak, "cansou depois da corrida");
            ((IBubbleTarget)d).OnBubbleHit();
            Assert.AreEqual(5, d.HitsLeft);
            yield return new WaitForSeconds(Boss.HurtStunS + 0.2f);
            Assert.AreEqual(1, d.Active, "trocaram");
            Assert.Greater(d.Swaps, 0);
        }

        [UnityTest]
        public IEnumerator Robot_perde_pecas_a_cada_fase()
        {
            yield return null;
            var r = _k.Spawn<RobotKing>("boss_robot", Vector3.zero, "hp=6");
            Assert.IsNotNull(r.Kit.Shoot);
            _k.Player.Frozen = true;
            _k.PlayerAt(0f, 7f);
            for (var i = 0; i < 4 && r.Phase < 3; i++)
            {
                yield return Until(() => r.Weak, 8f);
                ((IBubbleTarget)r).OnBubbleHit();
                yield return new WaitForSeconds(Boss.HurtStunS + 0.1f);
            }
            Assert.AreEqual(3, r.Phase);
            Assert.GreaterOrEqual(r.PartsLost, 3, "braços e esteiras caíram");
            Assert.IsNull(r.Kit.Shoot, "sem braços, sem tiro");
            Assert.IsNotNull(r.Kit.Hop, "vai aos pulinhos");
            Assert.Greater(_k.Audio.Count(Cue.PartFall), 0);
        }

        [UnityTest]
        public IEnumerator Slime_cresce_a_cada_fase()
        {
            yield return null;
            var s = _k.Spawn<SlimeKing>("boss_slime", Vector3.zero, "hp=3");
            var h1 = s.HeightM;
            _k.Player.Frozen = true;
            _k.PlayerAt(0f, 6f);
            yield return Until(() => s.Weak, 8f);
            Assert.IsTrue(s.Weak, "tonto depois do super salto");
            ((IBubbleTarget)s).OnBubbleHit();
            Assert.AreEqual(2, s.Phase);
            Assert.Greater(s.HeightM, h1 * 1.3f, "fase 2: maior");
            yield return new WaitForSeconds(Boss.HurtStunS + 0.1f);
            Assert.AreEqual(SlimeKing.Phase2Scale, s.Scale, 0.01f);
        }

        // ---------- Arena ----------

        [UnityTest]
        public IEnumerator Arena_de_gelo_escorrega_quem_esta_dentro()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=boss_yeti;floor=ice");
            _k.PlayerAt(0f, 4f);
            yield return null;
            yield return null;
            Assert.AreEqual(ArenaState.Fighting, arena.State);
            Assert.Less(_k.Player.TerrainGrip, 0.5f, "gelo");
        }

        [UnityTest]
        public IEnumerator Arena_de_lava_manda_de_volta_e_o_chao_afunda_na_fase_2()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=boss_magma;floor=lava;radius=9;hp=3");
            _k.PlayerAt(0f, 4f);
            yield return null;
            yield return null;
            var safe = arena.SafeRadius;
            Assert.AreEqual(9f * Arena.LavaSafeByPhase[0], safe, 0.01f);
            Assert.Less(Vector3.Distance(_k.Player.RespawnPoint, Vector3.zero), safe, "ponto seguro no chão firme");
            _k.PlayerAt(0f, 8.2f);
            yield return null;
            Assert.AreEqual(1, _k.Player.Respawns, "pisou na lava");
            var boss = arena.Boss.GetComponent<MagmaKing>();
            _k.Player.Frozen = true;
            _k.PlayerAt(0f, 3f);
            yield return Until(() => boss.Cooled, 8f);
            ((IBubbleTarget)boss).OnBubbleHit();
            Assert.AreEqual(2, boss.Phase);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(arena.SafeRadius, safe - 1f, "o chão afundou");
        }

        [UnityTest]
        public IEnumerator Arena_de_vento_sopra_de_tempos_em_tempos()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=hopper;wind=1");
            _k.PlayerAt(0f, 3f);
            yield return null;
            yield return null;
            yield return Until(() => arena.Gusting, Arena.WindEveryS + 0.5f);
            Assert.IsTrue(arena.Gusting);
            yield return Until(() => _k.Player.LastLaunch.sqrMagnitude > 0f, 1f);
            Assert.Greater(new Vector2(_k.Player.LastLaunch.x, _k.Player.LastLaunch.z).magnitude, 2f, "rajada de lado");
        }

        [UnityTest]
        public IEnumerator Arena_sem_argumentos_novos_nao_muda()
        {
            yield return null;
            var arena = _k.Spawn<Arena>("arena", Vector3.zero, "boss=hopper");
            _k.PlayerAt(0f, 3f);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual("", arena.Floor);
            Assert.IsFalse(arena.Gusting);
            Assert.AreEqual(0, _k.Player.TerrainRequests);
        }
    }
}
