using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 74: vilões não atravessam parede (nem o caranguejo entra no farol pela parede, como na fase lago-4)
    /// e o caranguejo dá para vencer no difícil (3 estrelas): no máximo 3 golpes, casco que abre, seta do ponto fraco.
    /// </summary>
    public sealed class VillainsWallsPlayTests
    {
        private const int Hard = 2;
        private VillainsKit _k;

        [TearDown] public void TearDown() => _k?.Dispose();

        private static IEnumerator Until(System.Func<bool> done, float maxS) => VillainsKit.Until(done, maxS);

        // ---------- Paredes ----------

        // Parede inteira entre o vilão e a criança: ele chega na parede e para (ou escorrega), nunca passa.
        private IEnumerator NeverCrosses(Transform villain, float wallZ, float seconds)
        {
            var maxZ = float.MinValue;
            for (var t = 0f; t < seconds && villain != null; t += Time.deltaTime)
            {
                maxZ = Mathf.Max(maxZ, villain.position.z);
                yield return null;
            }
            Assert.Less(maxZ, wallZ - 0.25f, "atravessou a parede");
        }

        [UnityTest]
        public IEnumerator Crab_nao_atravessa_parede_no_dificil()
        {
            _k = new VillainsKit(Hard);
            _k.Wall(new Vector3(0f, 1.5f, 3f), new Vector3(30f, 3f, 0.5f));
            var crab = _k.Spawn<Crab>("crab", Vector3.zero, "hp=9");
            _k.PlayerAt(0f, 6f);
            yield return NeverCrosses(crab.transform, 3f, 6f);
        }

        [UnityTest]
        public IEnumerator Chaser_nao_atravessa_parede()
        {
            _k = new VillainsKit(Hard);
            _k.Wall(new Vector3(0f, 1.5f, 3f), new Vector3(30f, 3f, 0.3f));
            var v = _k.Spawn<Villain>("chaser", Vector3.zero, "look=alien;speed=2.8;sight=7;leash=9");
            _k.PlayerAt(0f, 5f);
            yield return NeverCrosses(v.transform, 3f, 5f);
        }

        [UnityTest]
        public IEnumerator Vilao_nao_passa_numa_fresta_mais_estreita_que_o_corpo()
        {
            // Duas paredes com uma fresta de 0,3 m: o raio fino passava, o corpo não passa.
            _k = new VillainsKit(Hard);
            _k.Wall(new Vector3(-8f, 1.5f, 3f), new Vector3(15.7f, 3f, 0.5f));
            _k.Wall(new Vector3(8f, 1.5f, 3f), new Vector3(15.7f, 3f, 0.5f));
            var crab = _k.Spawn<Crab>("crab", Vector3.zero, "hp=9");
            _k.PlayerAt(0f, 6f);
            yield return NeverCrosses(crab.transform, 3f, 6f);
        }

        [UnityTest]
        public IEnumerator Soprador_nao_empurra_atraves_da_parede()
        {
            _k = new VillainsKit(Hard);
            _k.Wall(new Vector3(0f, 1.5f, 2f), new Vector3(30f, 3f, 0.3f));
            var crab = _k.Spawn<Crab>("crab", Vector3.zero, "hp=9");
            _k.PlayerAt(0f, -12f);
            yield return null;
            ((IToyTarget)crab).OnToyHit(new ToyHit { Tool = BlowerTool.Name, Direction = Vector3.forward, Power = 1.6f, From = crab.transform.position - Vector3.forward });
            yield return NeverCrosses(crab.transform, 2f, 1.5f);
        }

        [UnityTest]
        public IEnumerator Vilao_escorrega_ao_longo_da_parede_em_diagonal()
        {
            _k = new VillainsKit(Hard);
            _k.Wall(new Vector3(0f, 1.5f, 2f), new Vector3(30f, 3f, 0.4f));
            var v = _k.Spawn<Villain>("chaser", Vector3.zero, "look=alien;speed=3;sight=20;leash=40");
            _k.PlayerAt(10f, 6f);
            yield return new WaitForSeconds(2.5f);
            Assert.Greater(v.transform.position.x, 2f, "escorregou de lado em vez de travar");
            Assert.Less(v.transform.position.z, 2f - 0.2f);
        }

        // Como na fase lago-4: farol de 5 andares com porta ao sul, criança lá dentro, caranguejo do lado norte.
        // Ele só pode entrar pela porta: nunca fica na faixa da parede fora do vão da porta.
        [UnityTest]
        public IEnumerator Crab_nao_entra_no_farol_pela_parede()
        {
            _k = new VillainsKit(Hard);
            CastleMechanics.Register(_k.Game.Mechanics);
            _k.Spawn<Lighthouse>("lighthouse", Vector3.zero, "floors=5;door=s");
            Physics.SyncTransforms();
            var crab = _k.Spawn<Crab>("crab", new Vector3(0f, 0f, 7.5f), "hp=9;sight=12", 180f);
            _k.PlayerAt(2.2f, 0f, 0.05f);
            var inner = CastleTower.InnerRM + 0.05f;
            var outer = CastleTower.OuterRM - 0.05f;
            var bad = 0;
            for (var t = 0f; t < 8f; t += Time.deltaTime)
            {
                var p = crab.transform.position;
                var r = new Vector2(p.x, p.z).magnitude;
                var fromSouth = Vector2.Angle(new Vector2(p.x, p.z), Vector2.down);
                if (r > inner && r < outer && fromSouth > 20f) bad++;
                yield return null;
            }
            Assert.AreEqual(0, bad, "entrou pela parede do farol");
        }

        [UnityTest]
        public IEnumerator Vilao_travado_desiste_e_volta_para_casa()
        {
            _k = new VillainsKit(Hard);
            _k.Wall(new Vector3(0f, 1.5f, 3f), new Vector3(30f, 3f, 0.5f));
            var hopper = _k.Spawn<Baddie>("crab", Vector3.zero, "hp=9");
            _k.PlayerAt(0f, 6f);
            yield return Until(() => hopper.Bored, 8f);
            Assert.IsTrue(hopper.Bored, "travado na parede, perde o interesse");
        }

        // ---------- O caranguejo dá para vencer ----------

        [UnityTest]
        public IEnumerator Crab_tem_no_maximo_3_de_vida_no_dificil()
        {
            _k = new VillainsKit(Hard);
            var crab = _k.Spawn<Crab>("crab", Vector3.zero);
            yield return null;
            Assert.AreEqual(Crab.CrabHits, crab.HitsMax);
        }

        [UnityTest]
        public IEnumerator Crab_abre_o_casco_e_a_bolha_pega_de_frente_com_seta()
        {
            _k = new VillainsKit(Hard);
            var crab = _k.Spawn<Crab>("crab", Vector3.zero);
            _k.PlayerAt(0f, 5f);
            yield return null;
            ((IBubbleTarget)crab).OnBubbleHit();
            Assert.AreEqual(Crab.CrabHits, crab.HitsLeft, "fechado, de frente, a bolha estoura no casco");
            yield return Until(() => crab.Open, Crab.ClosedS + 1f);
            Assert.IsTrue(crab.Open, "abre o casco sozinho de tempos em tempos");
            yield return null;
            Assert.IsTrue(crab.WeakShown, "a seta amarela mostra que agora dá");
            ((IBubbleTarget)crab).OnBubbleHit();
            Assert.AreEqual(Crab.CrabHits - 1, crab.HitsLeft, "aberto, a bolha pega de frente");
            Assert.IsTrue(crab.HealthView.PipsShown, "as bolinhas de vida aparecem");
        }

        [UnityTest]
        public IEnumerator Crab_vence_em_3_golpes_no_dificil()
        {
            _k = new VillainsKit(Hard);
            var crab = _k.Spawn<Crab>("crab", Vector3.zero);
            _k.PlayerAt(0f, -4f);   // pelas costas
            yield return null;
            Assert.IsTrue(crab.WeakShown, "perto, a seta aponta as costas");
            for (var i = 0; i < Crab.CrabHits; i++)
            {
                Assert.AreNotEqual(BaddieState.Captured, crab.State);
                _k.PlayerAt(crab.transform.position.x - crab.transform.forward.x * 3f, crab.transform.position.z - crab.transform.forward.z * 3f);
                ((IBubbleTarget)crab).OnBubbleHit();
                Assert.AreEqual(Crab.CrabHits - i - 1, crab.HitsLeft);
                yield return null;
            }
            Assert.AreEqual(BaddieState.Captured, crab.State, "três golpes: vai para a mochila");
        }

        [UnityTest]
        public IEnumerator Crab_pisao_conta_de_qualquer_lado_no_dificil()
        {
            _k = new VillainsKit(Hard);
            var crab = _k.Spawn<Crab>("crab", Vector3.zero);
            _k.PlayerAt(0f, 5f);
            yield return null;
            yield return _k.StompOn(crab);
            Assert.AreEqual(Crab.CrabHits - 1, crab.HitsLeft, "pisão conta mesmo com o casco fechado");
        }
    }
}
