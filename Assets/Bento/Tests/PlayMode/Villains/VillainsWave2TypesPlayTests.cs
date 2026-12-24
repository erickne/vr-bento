using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Leva 2 (cartão 66): vilões de bioma, de comportamento e os grandes — cada um vencido do jeito dele.</summary>
    public class VillainsWave2TypesPlayTests
    {
        private VillainsKit _k;

        [SetUp] public void SetUp() => _k = new VillainsKit();
        [TearDown] public void TearDown() => _k.Dispose();

        private static IEnumerator Until(System.Func<bool> done, float maxS) => VillainsKit.Until(done, maxS);

        // ---------- Bioma ----------

        [UnityTest]
        public IEnumerator Magma_sobe_cospe_fogo_e_so_esfriado_leva_golpe()
        {
            yield return null;
            var m = _k.Spawn<MagmaBlob>("magma", Vector3.zero, "hp=1");
            Assert.IsTrue(m.Sunk);
            Assert.IsFalse(((IBubbleTarget)m).CanBeBubbled, "dentro da lava");
            _k.Player.Frozen = true;
            _k.PlayerAt(0f, 6f);
            yield return Until(() => _k.Shots() > 0, 6f);
            Assert.Greater(_k.Shots(), 0, "cuspiu fogo");
            ((IBubbleTarget)m).OnBubbleHit();
            Assert.AreNotEqual(BaddieState.Captured, m.State, "quente: a bolha bate e volta");
            yield return Until(() => m.Cooled, 4f);
            Assert.IsTrue(m.Cooled, "esfriou");
            ((IBubbleTarget)m).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, m.State);
        }

        [UnityTest]
        public IEnumerator Penguin_escorrega_de_barriga_e_fica_tonto()
        {
            yield return null;
            var p = _k.Spawn<Penguin>("penguin", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 6f);
            yield return Until(() => p.Sliding, 6f);
            Assert.IsTrue(p.Sliding, "deitou e escorregou");
            _k.PlayerAt(8f, 6f);
            yield return Until(() => p.Kit.Weak, 3f);
            Assert.IsTrue(p.Kit.Weak, "tonto no fim");
            yield return _k.StompOn(p);
            Assert.AreEqual(BaddieState.Captured, p.State);
        }

        [UnityTest]
        public IEnumerator Sandshark_so_a_barbatana_ate_pular_do_anel()
        {
            yield return null;
            var s = _k.Spawn<Sandshark>("sandshark", Vector3.zero, "hp=1");
            Assert.IsTrue(s.FinOnly);
            Assert.IsFalse(((IBubbleTarget)s).CanBeBubbled, "na areia a bolha passa");
            _k.PlayerAt(0f, 5f);
            yield return Until(() => _k.Marks() > 0, 6f);
            Assert.AreEqual(1, _k.Marks(), "anel na areia");
            _k.PlayerAt(6f, 8f);
            yield return Until(() => s.Exposed, 3f);
            Assert.IsTrue(s.Exposed, "pulou e ficou para fora");
            Assert.AreEqual(0, _k.Player.Respawns);
            ((IBubbleTarget)s).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, s.State);
        }

        [UnityTest]
        public IEnumerator Stormcloud_marca_o_raio_e_desce_gasta()
        {
            yield return null;
            var c = _k.Spawn<Stormcloud>("stormcloud", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 3f);
            yield return Until(() => _k.Marks() > 0, 5f);
            Assert.AreEqual(1, _k.Marks());
            _k.PlayerAt(4f, 3f);
            yield return Until(() => c.Drained, 3f);
            Assert.IsTrue(c.Drained);
            Assert.AreEqual(0, _k.Player.Respawns, "saiu do alvo");
            Assert.Greater(_k.Audio.Count(Cue.Zap), 0);
            yield return new WaitForSeconds(1.2f);
            Assert.Less(c.Altitude, 1.7f, "desceu baixinho");
        }

        [UnityTest]
        public IEnumerator Stormcloud_pega_quem_fica_no_alvo()
        {
            yield return null;
            _k.Spawn<Stormcloud>("stormcloud", Vector3.zero);
            _k.PlayerAt(0f, 3f);
            yield return Until(() => _k.Player.Respawns > 0, 6f);
            Assert.AreEqual(1, _k.Player.Respawns);
        }

        [UnityTest]
        public IEnumerator Spider_desce_no_fio_e_cospe_teia_que_deixa_lento()
        {
            yield return null;
            var s = _k.Spawn<CaveSpider>("spider", Vector3.zero);
            Assert.Greater(s.Altitude, 3f, "no alto");
            _k.PlayerAt(0f, 4f);
            yield return Until(() => s.Down, 3f);
            Assert.IsTrue(s.Down, "desceu");
            yield return Until(() => _k.Shots() > 0, 4f);
            Assert.Greater(_k.Shots(), 0, "teia");
            yield return Until(() => _k.Player.TerrainRequests > 0, 3f);
            Assert.Greater(_k.Player.TerrainRequests, 0, "a teia deixa lento");
            Assert.AreEqual(0, _k.Player.Respawns, "e não manda de volta");
        }

        [UnityTest]
        public IEnumerator Puffer_incha_empurra_e_murcho_leva_bolha()
        {
            yield return null;
            var p = _k.Spawn<Puffer>("puffer", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 1.2f);
            yield return Until(() => p.Puffed, 4f);
            Assert.IsTrue(p.Puffed);
            ((IBubbleTarget)p).OnBubbleHit();
            Assert.AreNotEqual(BaddieState.Captured, p.State, "a bolha estoura nos espinhos");
            yield return Until(() => _k.Player.LastLaunch.sqrMagnitude > 0f, 2f);
            // Ele nada em volta de casa (o rumo depende do relógio): vale o empurrão para longe dele, de qualquer lado.
            var away = MoveMath.Planar(_k.Player.Body.position - p.transform.position).normalized;
            Assert.Greater(Vector3.Dot(MoveMath.Planar(_k.Player.LastLaunch), away), 2f, "empurrou para longe");
            Assert.AreEqual(0, _k.Player.Respawns, "sem perder coração");
            yield return Until(() => p.Tired, 3f);
            ((IBubbleTarget)p).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, p.State);
        }

        // ---------- Comportamento ----------

        [UnityTest]
        public IEnumerator Knight_escudo_bloqueia_e_so_de_costas_leva_golpe()
        {
            yield return null;
            var k = _k.Spawn<Knight>("knight", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 5f);
            yield return new WaitForSeconds(0.3f);
            ((IBubbleTarget)k).OnBubbleHit();
            Assert.AreNotEqual(BaddieState.Captured, k.State, "bolha bate no escudo");
            Assert.Greater(_k.Audio.Count(Cue.ShellBlock), 0);
            yield return Until(() => k.Kit.Sprint.Clock.Phase == MovePhase.Act, 5f);
            _k.PlayerAt(8f, 5f);
            yield return Until(() => k.BackTurned, 3f);
            Assert.IsTrue(k.BackTurned, "cansado, vira as costas");
            ((IBubbleTarget)k).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, k.State);
        }

        [UnityTest]
        public IEnumerator Mimic_parece_porca_ate_a_crianca_chegar()
        {
            yield return null;
            var m = _k.Spawn<Mimic>("mimic", Vector3.zero);
            _k.PlayerAt(0f, 6f);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(m.Disguised, "longe: continua disfarçado");
            _k.PlayerAt(0f, 1.8f);
            yield return null;
            yield return null;
            Assert.IsTrue(m.Chasing, "acordou");
            Assert.Greater(_k.Audio.Count(Cue.VillainCharge), 0);
            yield return Until(() => _k.Player.Respawns > 0, 3f);
            Assert.AreEqual(1, _k.Player.Respawns);
        }

        [UnityTest]
        public IEnumerator Whistler_chama_reforco_se_ninguem_impede()
        {
            yield return null;
            var w = _k.Spawn<Whistler>("whistler", Vector3.zero, "call=bee");
            _k.PlayerAt(0f, 8f);
            yield return Until(() => w.Called > 0, 4f);
            Assert.AreEqual(2, w.Called, "dois reforços");
            Assert.Greater(_k.Audio.Count(Cue.Whistle), 0);
            Assert.AreEqual(2, _k.Game.LevelRoot.GetComponentsInChildren<ZigzagBee>().Length);
        }

        [UnityTest]
        public IEnumerator Whistler_pego_no_aviso_nao_chama_ninguem()
        {
            yield return null;
            var w = _k.Spawn<Whistler>("whistler", Vector3.zero, "hp=2");
            _k.PlayerAt(0f, 8f);
            yield return Until(() => w.Whistling, 3f);
            Assert.IsTrue(w.Whistling);
            ((IBubbleTarget)w).OnBubbleHit();
            Assert.IsFalse(w.Whistling, "o apito parou");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0, w.Called);
        }

        [UnityTest]
        public IEnumerator Medic_cura_o_vilao_machucado()
        {
            yield return null;
            var hurt = _k.Spawn<Hopper>("hopper", new Vector3(4f, 0f, 0f), "hp=3;superjump=0");
            ((IBubbleTarget)hurt).OnBubbleHit();
            Assert.AreEqual(2, hurt.HitsLeft);
            var medic = _k.Spawn<Medic>("medic", Vector3.zero);
            yield return Until(() => medic.Healed > 0, 5f);
            Assert.Greater(medic.Healed, 0);
            Assert.AreEqual(3, hurt.HitsLeft, "vida de volta");
            Assert.Greater(_k.Audio.Count(Cue.HealChime), 0);
        }

        [UnityTest]
        public IEnumerator Beaver_ergue_muro_no_caminho_e_o_muro_some_com_ele()
        {
            yield return null;
            var b = _k.Spawn<Beaver>("beaver", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 8f);
            yield return Until(() => b.Walls > 0, 4f);
            Assert.AreEqual(1, b.Walls);
            var wall = GameObject.Find("BeaverWall");
            Assert.IsNotNull(wall);
            Assert.Greater(wall.transform.position.z, 2f, "entre os dois");
            Assert.Less(wall.transform.position.z, 6f);
            Assert.IsNotNull(wall.GetComponent<BoxCollider>(), "muro de verdade");
            ((IBubbleTarget)b).OnBubbleHit();
            yield return new WaitForSeconds(1.8f);
            Assert.IsTrue(wall == null, "o muro sumiu com o castor");
        }

        [UnityTest]
        public IEnumerator Sumo_bate_o_pe_e_empurra_sem_tirar_coracao()
        {
            yield return null;
            var s = _k.Spawn<Sumo>("sumo", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 2f);
            ((IBubbleTarget)s).OnBubbleHit();
            Assert.AreNotEqual(BaddieState.Captured, s.State, "a barriga devolve a bolha");
            yield return Until(() => s.Warning, 3f);
            Assert.IsTrue(s.Warning);
            yield return Until(() => _k.Player.LastLaunch.sqrMagnitude > 0f, 2f);
            Assert.Greater(_k.Player.LastLaunch.z, 5f, "barrigada empurra longe");
            Assert.AreEqual(0, _k.Player.Respawns);
            yield return Until(() => s.Tired, 2f);
            ((IBubbleTarget)s).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, s.State);
        }

        [UnityTest]
        public IEnumerator Popper_incha_estoura_em_confete_e_fica_murcho()
        {
            yield return null;
            var p = _k.Spawn<Popper>("popper", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 2f);
            yield return Until(() => p.Swelling, 3f);
            Assert.IsTrue(p.Swelling, "incha tremendo");
            yield return Until(() => p.Flat, 3f);
            Assert.IsTrue(p.Flat);
            Assert.Greater(_k.Audio.Count(Cue.ConfettiPop), 0);
            Assert.Greater(_k.Player.LastLaunch.magnitude, 4f, "confete empurra");
            Assert.AreEqual(0, _k.Player.Respawns);
            yield return _k.StompOn(p, p.HeightM * 0.4f);
            Assert.AreEqual(BaddieState.Captured, p.State);
        }

        [UnityTest]
        public IEnumerator Tossers_joga_o_amigo_no_alvo_e_sozinho_leva_golpe()
        {
            yield return null;
            var t = _k.Spawn<Tossers>("tossers", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 6f);
            ((IBubbleTarget)t).OnBubbleHit();
            Assert.AreNotEqual(BaddieState.Captured, t.State, "juntos, a bolha não conta");
            yield return Until(() => _k.Marks() > 0, 4f);
            Assert.AreEqual(1, _k.Marks());
            yield return Until(() => t.BuddyAway, 3f);
            Assert.IsTrue(t.BuddyAway);
            yield return Until(() => _k.Player.Respawns > 0, 2f);
            Assert.AreEqual(1, _k.Player.Respawns, "o amigo cai em quem ficou no alvo");
            ((IBubbleTarget)t).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, t.State);
        }

        [UnityTest]
        public IEnumerator Stack_tomba_na_linha_e_perde_uma_peca_por_golpe()
        {
            yield return null;
            var s = _k.Spawn<StackTower>("stack", Vector3.zero, "hp=3");
            _k.PlayerAt(0f, 1.6f);
            yield return Until(() => s.Toppled, 5f);
            Assert.IsTrue(s.Toppled, "tombou");
            Assert.AreEqual(1, _k.Player.Respawns, "quem estava na linha volta");
            ((IBubbleTarget)s).OnBubbleHit();
            Assert.AreEqual(2, s.Pieces, "a de cima caiu");
        }

        [UnityTest]
        public IEnumerator Blower_sopra_para_tras_troca_e_puxa()
        {
            yield return null;
            var b = _k.Spawn<Blower>("blower", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 4f);
            yield return Until(() => _k.Player.LastLaunch.sqrMagnitude > 0f, 2f);
            Assert.Greater(_k.Player.LastLaunch.z, 1f, "sopra para longe");
            ((IBubbleTarget)b).OnBubbleHit();
            Assert.AreNotEqual(BaddieState.Captured, b.State, "o vento leva a bolha");
            yield return Until(() => b.Swapping, 4f);
            Assert.IsTrue(b.Swapping);
            yield return Until(() => b.Wind < 0, 3f);
            _k.Player.Launch(Vector3.zero);
            yield return new WaitForSeconds(0.5f);
            Assert.Less(_k.Player.LastLaunch.z, -1f, "agora puxa");
        }

        // ---------- Grandes ----------

        [UnityTest]
        public IEnumerator Centipede_gomos_seguem_e_so_o_rabo_leva_golpe()
        {
            yield return null;
            var c = _k.Spawn<Centipede>("centipede", Vector3.zero, "hp=4");
            Assert.AreEqual(Centipede.MaxSegments, c.Segments);
            _k.PlayerAt(0f, 10f);
            yield return new WaitForSeconds(2f);
            Assert.Less(c.Tail.z, c.transform.position.z - 2f, "o rabo vem atrás");
            var tail = c.Tail;
            _k.PlayerAt(tail.x + 20f, tail.z);
            yield return _k.StompOn(c, -1f);
            Assert.AreEqual(4, c.HitsLeft, "pisão na cabeça não conta");
            var before = c.Segments;
            ((IBubbleTarget)c).OnBubbleHit();
            Assert.Less(c.Segments, before, "um gomo a menos");
        }

        [UnityTest]
        public IEnumerator Octopus_bate_quatro_bracos_e_cansa()
        {
            yield return null;
            var o = _k.Spawn<Octopus>("octopus", Vector3.zero, "hp=1");
            _k.Player.Frozen = true;
            _k.PlayerAt(0f, 6f);
            yield return Until(() => _k.Marks() > 0, 4f);
            Assert.AreEqual(1, _k.Marks(), "um braço de cada vez");
            yield return Until(() => o.Tired, 8f);
            Assert.IsTrue(o.Tired, "cansado depois do quarto");
            Assert.AreEqual(Octopus.Arms, o.ArmsUsed);
            ((IBubbleTarget)o).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, o.State);
        }

        [UnityTest]
        public IEnumerator Golem_joga_tres_pedras_e_senta()
        {
            yield return null;
            var g = _k.Spawn<Golem>("golem", Vector3.zero, "hp=1");
            _k.Player.Frozen = true;
            _k.PlayerAt(0f, 8f);
            ((IBubbleTarget)g).OnBubbleHit();
            Assert.AreNotEqual(BaddieState.Captured, g.State, "de pé, a pedra é dura");
            yield return Until(() => g.Sitting, 9.5f);
            Assert.IsTrue(g.Sitting);
            ((IBubbleTarget)g).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, g.State);
        }

        [UnityTest]
        public IEnumerator Cloudwhale_incha_sopra_e_desce_cansada()
        {
            yield return null;
            var w = _k.Spawn<Cloudwhale>("cloudwhale", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 6f);
            yield return Until(() => w.Blowing, 6f);
            Assert.IsTrue(w.Blowing);
            yield return Until(() => _k.Player.LastLaunch.sqrMagnitude > 0f, 1f);
            Assert.Greater(_k.Player.LastLaunch.magnitude, 2f, "vento empurra");
            yield return Until(() => w.Tired, 3f);
            Assert.IsTrue(w.Tired);
            ((IBubbleTarget)w).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, w.State);
        }
    }
}
