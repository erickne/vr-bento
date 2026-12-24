using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Armas de brinquedo, rasteira e ladrão de arma nos vilões (cartão 71).</summary>
    public class ViloesArmasPlayTests
    {
        private VillainsKit _k;

        [SetUp] public void SetUp() => _k = new VillainsKit();
        [TearDown] public void TearDown() => _k.Dispose();

        private static IEnumerator Until(System.Func<bool> done, float maxS) => VillainsKit.Until(done, maxS);

        private void Shoot(Component target, string tool) =>
            ToyTargets.Apply(_k.Game, target, tool, target.transform.position + Vector3.back * 3f, Vector3.forward);

        private static readonly string[] All = { IceRayTool.Name, MagnetTool.Name, BoomerangTool.Name, PaintTool.Name, BlowerTool.Name };

        [UnityTest]
        public IEnumerator ViloesBumerangue_tira_vida_mas_no_ultimo_ponto_so_atordoa()
        {
            yield return null;
            var hopper = _k.Spawn<Hopper>("hopper", new Vector3(0f, 0f, 0f), "hp=2");
            _k.PlayerAt(0f, 30f);
            yield return null;
            Assert.AreEqual(2, hopper.HitsLeft);
            Shoot(hopper, BoomerangTool.Name);
            Assert.AreEqual(1, hopper.HitsLeft, "um ponto de vida");
            yield return Until(() => hopper.State == BaddieState.Active, 4f);
            Shoot(hopper, BoomerangTool.Name);
            Assert.AreEqual(1, hopper.HitsLeft, "o último ponto fica para a bolha ou o pisão");
            Assert.AreEqual(BaddieState.Stunned, hopper.State);
            yield return _k.BubbleUntilBeaten(hopper);
            Assert.AreEqual(BaddieState.Captured, hopper.State, "a bolha ainda leva para a mochila");
        }

        [UnityTest]
        public IEnumerator ViloesGelo_congela_sem_tirar_vida_e_o_bloco_e_degrau()
        {
            yield return null;
            var hopper = _k.Spawn<Hopper>("hopper", Vector3.zero, "hp=3");
            _k.PlayerAt(0f, 30f);
            yield return null;
            Shoot(hopper, IceRayTool.Name);
            Assert.IsTrue(hopper.Frozen);
            Assert.AreEqual(3, hopper.HitsLeft, "gelo não tira vida");
            Assert.IsTrue(hopper.enabled, "o Baddie continua ligado: só para de pensar");
            Assert.IsNotNull(hopper.GetComponentInChildren<BoxCollider>(), "o bloco de gelo tem colisor para pisar");
            var at = hopper.transform.position;
            yield return new WaitForSeconds(1f);
            Assert.Less(Vector3.Distance(at, hopper.transform.position), 0.05f, "congelado não anda");
            ((IBubbleTarget)hopper).OnBubbleHit();
            Assert.AreEqual(2, hopper.HitsLeft, "a bolha vale no gelo");
        }

        [UnityTest]
        public IEnumerator ViloesTinta_deixa_perdido_e_o_sopro_empurra()
        {
            yield return null;
            var a = _k.Spawn<Hopper>("hopper", new Vector3(-6f, 0f, 0f), "hp=3");
            var b = _k.Spawn<Hopper>("hopper", new Vector3(6f, 0f, 0f), "hp=3");
            _k.PlayerAt(0f, 40f);
            yield return null;
            Shoot(a, PaintTool.Name);
            Assert.Greater(a.Toy.BlindLeft, 0f);
            Assert.AreEqual(3, a.HitsLeft);
            var bz = b.transform.position.z;
            Shoot(b, BlowerTool.Name);
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(b.transform.position.z, bz + 0.5f, "o sopro empurra para longe");
            Assert.AreEqual(3, b.HitsLeft, "sopro não tira vida");
        }

        [UnityTest]
        public IEnumerator ViloesIma_arranca_o_casco_e_a_bolha_vale_de_frente()
        {
            yield return null;
            var crab = _k.Spawn<Crab>("crab", Vector3.zero, "hp=3");
            _k.PlayerAt(0f, 3f);   // de frente para ele
            yield return null;
            ((IBubbleTarget)crab).OnBubbleHit();
            Assert.AreEqual(3, crab.HitsLeft, "de frente o casco segura");
            Shoot(crab, MagnetTool.Name);
            Assert.IsTrue(crab.Disarmed);
            ((IBubbleTarget)crab).OnBubbleHit();
            Assert.AreEqual(2, crab.HitsLeft, "sem casco, de frente vale");
        }

        [UnityTest]
        public IEnumerator ViloesChefao_fora_da_janela_so_efeito_fraco_e_na_janela_um_ponto()
        {
            yield return null;
            var frog = _k.Spawn<FrogKing>("boss_frog", Vector3.zero, "hp=6");
            _k.PlayerAt(0f, 30f);
            yield return null;
            Assert.IsFalse(frog.Weak);
            Shoot(frog, BoomerangTool.Name);
            Shoot(frog, IceRayTool.Name);
            Assert.AreEqual(6, frog.HitsLeft, "fora da janela nada conta");
            Assert.IsFalse(frog.Frozen, "fora da janela nem congela");

            var c = frog.Kit.SuperJump.Clock;
            c.Tick(30f);
            Assert.IsTrue(c.Start());
            for (var i = 0; i < 5 && c.Phase != MovePhase.Weak; i++) c.Tick(30f);
            Assert.IsTrue(frog.Weak);
            Shoot(frog, BoomerangTool.Name);
            Shoot(frog, BoomerangTool.Name);
            Shoot(frog, BoomerangTool.Name);
            Assert.AreEqual(5, frog.HitsLeft, "no máximo um ponto por janela, e nunca pula fase");
        }

        [UnityTest]
        public IEnumerator ViloesSopro_desfaz_o_vento_do_soprador()
        {
            yield return null;
            var blower = _k.Spawn<Blower>("blower", Vector3.zero, "hp=2");
            _k.PlayerAt(0f, 30f);
            yield return null;
            Assert.IsFalse(blower.Swapping);
            Shoot(blower, BlowerTool.Name);
            Assert.AreEqual(0, blower.Wind, "o ventilador para");
            Assert.IsTrue(blower.Swapping, "e abre a janela da troca");
        }

        [UnityTest]
        public IEnumerator ViloesRasteira_derruba_o_pequeno_e_nao_o_grande()
        {
            yield return null;
            var small = _k.Spawn<Pickpocket>("pickpocket", new Vector3(-10f, 0f, 0f), "hp=2");
            var big = _k.Spawn<Crab>("crab", new Vector3(10f, 0f, 0f), "hp=2");
            _k.PlayerAt(0f, 40f);
            yield return null;
            _k.Game.Events.Publish(new ActionMove { Kind = "slide", Position = small.transform.position + Vector3.back * 0.8f, Power = 1f });
            _k.Game.Events.Publish(new ActionMove { Kind = "slide", Position = big.transform.position + Vector3.back * 0.8f, Power = 1f });
            Assert.AreEqual(BaddieState.Stunned, small.State, "o pequeno cai");
            Assert.AreEqual(2, small.HitsLeft, "rasteira não tira vida");
            Assert.AreEqual(BaddieState.Active, big.State, "o grande nem sente");
        }

        [UnityTest]
        public IEnumerator ViloesLadrao_leva_o_item_da_mao_e_devolve_quando_atingido()
        {
            yield return null;
            var items = _k.Game.Items;
            foreach (var tool in All) items.Register(tool, tool);   // o cinto só mostra item registrado (quem registra é a arma, que aqui não existe)
            items.AllowForLevel(All);
            items.Give(IceRayTool.Name);
            Assert.IsTrue(items.Select(IceRayTool.Name));
            _k.Player.RespawnPoint = new Vector3(0f, 0f, 20f);   // longe: em cima do ponto de volta é zona segura
            var thief = _k.Spawn<Pickpocket>("pickpocket", new Vector3(0f, 0f, 63f), "hp=2");
            _k.PlayerAt(0f, 60f);
            yield return Until(() => thief.Stolen != null, 7f);
            Assert.AreEqual(IceRayTool.Name, thief.Stolen, "levou o raio de gelo");
            Assert.AreEqual(ItemBelt.Bubbler, items.Active, "na mão fica a bolha");
            items.Select(IceRayTool.Name);
            yield return null;
            Assert.AreEqual(ItemBelt.Bubbler, items.Active, "enquanto ele está com o item, o cinto passa direto");
            ((IBubbleTarget)thief).OnBubbleHit();
            Assert.IsNull(thief.Stolen);
            Assert.AreEqual(IceRayTool.Name, items.Active, "acertou: o item volta para a mão");
        }

        [UnityTest]
        public IEnumerator ViloesLadrao_devolve_no_fim_do_tempo_e_nunca_leva_a_bolha()
        {
            yield return null;
            var items = _k.Game.Items;
            foreach (var tool in All) items.Register(tool, tool);   // o cinto só mostra item registrado (quem registra é a arma, que aqui não existe)
            items.AllowForLevel(All);
            items.Give(PaintTool.Name);
            Assert.IsTrue(items.Select(PaintTool.Name));
            _k.Player.RespawnPoint = new Vector3(0f, 0f, 20f);   // longe: em cima do ponto de volta é zona segura
            var thief = _k.Spawn<Pickpocket>("pickpocket", new Vector3(0f, 0f, 63f), "hp=2;hold=1");
            _k.PlayerAt(0f, 60f);
            yield return Until(() => thief.Stolen != null, 6f);
            Assert.AreEqual(PaintTool.Name, thief.Stolen);
            yield return Until(() => thief.Stolen == null, 2.5f);
            Assert.IsNull(thief.Stolen, "o tempo acabou");
            Assert.AreEqual(PaintTool.Name, items.Active, "devolveu");
        }

        [UnityTest]
        public IEnumerator ViloesVilaoAntigo_entende_as_armas_pelo_proprio_alvo()
        {
            yield return null;
            var deer = _k.Spawn<Villain>("patrol", Vector3.zero, "look=deer;hp=3;speed=0.1;sight=0.5");
            _k.PlayerAt(0f, 30f);
            yield return null;
            Assert.IsTrue(deer is IToyTarget);
            Shoot(deer, IceRayTool.Name);
            var status = deer.GetComponent<ToyStatus>();
            Assert.IsNotNull(status);
            Assert.Greater(status.FrozenLeft, ToyStatus.FreezeS, "gelo é forte contra o vilão antigo");
            Assert.AreEqual(3, deer.HitsLeft);
        }
    }
}
