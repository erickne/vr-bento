using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Bento.Tests
{
    /// <summary>Vilões do cartão 61: cada tipo anda, avisa, ataca e é vencido do jeito dele.</summary>
    public class VillainsNewTypesPlayTests
    {
        private VillainsKit _k;

        [SetUp] public void SetUp() => _k = new VillainsKit();
        [TearDown] public void TearDown() => _k.Dispose();

        private static IEnumerator Until(System.Func<bool> done, float maxS) => VillainsKit.Until(done, maxS);

        [UnityTest]
        public IEnumerator Hopper_pula_atras_da_crianca_e_da_super_salto_com_alvo_no_chao()
        {
            yield return null;
            var hopper = _k.Spawn<Hopper>("hopper", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 9f);
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(hopper.transform.position.z, 0.8f, "anda aos pulos para a criança");
            var warned = "";
            _k.Game.Events.Subscribe<VillainWarned>(e => { if (e.Move == "superjump") warned = e.Move; });
            yield return Until(() => hopper.Kit.SuperJump.Clock.Phase == MovePhase.Warn, 3f);
            Assert.AreEqual(MovePhase.Warn, hopper.Kit.SuperJump.Clock.Phase);
            Assert.AreEqual("superjump", warned);
            Assert.AreEqual(1, _k.Marks(), "alvo no chão onde vai cair");
            Assert.IsTrue(hopper.Warning, "acende o !");
            _k.PlayerAt(6f, hopper.Kit.SuperJump.Target.z);
            yield return Until(() => hopper.Kit.Weak, 3f);
            Assert.IsTrue(hopper.Kit.Weak, "tonto depois de cair");
            Assert.AreEqual(0, _k.Marks());
            Assert.AreEqual(0, _k.Player.Respawns, "quem saiu do alvo escapa");
            yield return _k.StompOn(hopper);
            Assert.AreEqual(BaddieState.Captured, hopper.State);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(1, _k.Game.Inventory.Get("villain:hopper"));
        }

        [UnityTest]
        public IEnumerator Hopper_pula_por_cima_de_um_muro_baixo()
        {
            yield return null;
            _k.Wall(new Vector3(0f, 0.5f, 2f), new Vector3(6f, 1f, 0.4f));
            var hopper = _k.Spawn<Hopper>("hopper", Vector3.zero, "superjump=0");
            _k.PlayerAt(0f, 6f);
            yield return Until(() => hopper.transform.position.z > 2.5f, 5f);
            yield return Until(() => !hopper.Kit.Busy, 2f);
            Assert.Greater(hopper.transform.position.z, 2.5f, "passou o muro");
            Assert.Less(hopper.transform.position.y, 0.2f, "e caiu no chão do outro lado");
        }

        [UnityTest]
        public IEnumerator Charger_raspa_o_pe_e_corre_reto_quem_desvia_escapa()
        {
            yield return null;
            var charger = _k.Spawn<Charger>("charger", Vector3.zero);
            _k.PlayerAt(0f, 7f);
            yield return Until(() => charger.Kit.Sprint.Clock.Phase == MovePhase.Warn, 3f);
            Assert.AreEqual(MovePhase.Warn, charger.Kit.Sprint.Clock.Phase);
            Assert.IsTrue(charger.Warning);
            var lane = charger.Kit.Sprint.Dir;
            _k.PlayerAt(3.5f, _k.Player.Body.position.z);
            yield return Until(() => charger.Kit.Sprint.Clock.Phase == MovePhase.Weak, 3f);
            Assert.AreEqual(MovePhase.Weak, charger.Kit.Sprint.Clock.Phase, "cansado depois da corrida");
            Assert.AreEqual(lane, charger.Kit.Sprint.Dir, "não virou: linha reta");
            Assert.AreEqual(0, _k.Player.Respawns);
            Assert.Greater(charger.transform.position.z, 5f, "correu o trecho");
        }

        [UnityTest]
        public IEnumerator Charger_pega_quem_fica_na_faixa_e_fica_tonto_na_parede()
        {
            yield return null;
            var charger = _k.Spawn<Charger>("charger", Vector3.zero);
            _k.PlayerAt(0f, 6f);
            yield return Until(() => _k.Player.Respawns > 0, 5f);
            Assert.AreEqual(1, _k.Player.Respawns, "ficou na frente: volta ao ponto seguro");
            Object.Destroy(charger.gameObject);
            _k.Wall(new Vector3(10f, 1f, 5f), new Vector3(6f, 2f, 0.5f));
            var second = _k.Spawn<Charger>("charger", new Vector3(10f, 0f, 0f));
            _k.PlayerAt(10f, 8f);
            yield return new WaitForSeconds(2.2f);
            yield return Until(() => second.Kit.Sprint.Clock.Phase == MovePhase.Weak, 4f);
            Assert.AreEqual(MovePhase.Weak, second.Kit.Sprint.Clock.Phase);
            Assert.Less(second.transform.position.z, 4.8f, "parou na parede");
        }

        [UnityTest]
        public IEnumerator Cannon_avisa_atira_lama_em_arco_com_alvo_e_acerta()
        {
            yield return null;
            var cannon = _k.Spawn<CannonPlant>("spitter", Vector3.zero);
            _k.PlayerAt(0f, 8f);
            yield return Until(() => cannon.Kit.Shoot.Clock.Phase == MovePhase.Warn, 2f);
            Assert.IsTrue(cannon.Warning, "pisca antes de atirar");
            Assert.AreEqual(0, _k.Shots());
            yield return Until(() => _k.Shots() > 0, 2f);
            Assert.AreEqual(1, _k.Shots());
            Assert.AreEqual(1, _k.Marks(), "marca onde a lama vai cair");
            Assert.AreEqual(0f, cannon.transform.position.z, 0.01f, "planta não anda");
            var by = "";
            _k.Game.Events.Subscribe<PlayerCaught>(e => by = e.By);
            yield return Until(() => _k.Player.Respawns > 0, 3f);
            Assert.AreEqual(1, _k.Player.Respawns);
            Assert.AreEqual("shot:mud", by);
        }

        [UnityTest]
        public IEnumerator Cannon_quem_sai_do_alvo_escapa_e_o_pisao_fecha_a_flor()
        {
            yield return null;
            var cannon = _k.Spawn<CannonPlant>("spitter", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 8f);
            yield return Until(() => _k.Shots() > 0, 3f);
            _k.PlayerAt(4f, 8f);
            yield return Until(() => _k.Shots() == 0, 3f);
            Assert.AreEqual(0, _k.Shots(), "a lama some ao bater no chão");
            Assert.AreEqual(0, _k.Player.Respawns);
            yield return _k.StompOn(cannon);
            Assert.AreEqual(BaddieState.Captured, cannon.State);
        }

        [UnityTest]
        public IEnumerator Projetil_some_na_parede_e_a_bolha_estoura()
        {
            yield return null;
            _k.PlayerAt(0f, 20f);
            _k.Wall(new Vector3(0f, 1f, 3f), new Vector3(4f, 2f, 0.4f));
            var shot = VillainShot.Launch(_k.Game, null, null, "goo", new Vector3(0f, 1f, 0f), Vector3.forward * 5f, 0f, null);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(shot == null, "bateu na parede e sumiu");
            Assert.AreEqual(0, _k.Player.Respawns);
            var floating = VillainShot.Launch(_k.Game, null, null, "nut", new Vector3(5f, 1f, 0f), Vector3.zero, 0f, null);
            BubbleProjectile.Launch(_k.Game, null, new Vector3(5f, 1f, 6f), Vector3.back, null);
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(floating == null, "a bolha estourou a noz");
        }

        [UnityTest]
        public IEnumerator Teto_de_projeteis_por_fase()
        {
            yield return null;
            for (var i = 0; i < VillainShot.MaxPerLevel; i++)
                VillainShot.Launch(_k.Game, null, null, "mud", new Vector3(30f + i, 3f, 30f), Vector3.zero, 0f, null);
            _k.Spawn<CannonPlant>("spitter", Vector3.zero);
            _k.PlayerAt(0f, 8f);
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(VillainShot.MaxPerLevel, _k.Shots(), "não passa do teto");
        }

        [UnityTest]
        public IEnumerator Monkey_joga_coco_do_alto_e_foge_quando_a_crianca_chega()
        {
            yield return null;
            _k.Wall(new Vector3(0f, 1f, 0f), new Vector3(3f, 2f, 3f));
            var monkey = _k.Spawn<Monkey>("monkey", new Vector3(0f, 2f, 0f));
            Assert.AreEqual(2f, monkey.transform.position.y, 0.05f, "em cima da plataforma");
            _k.PlayerAt(0f, 9f);
            VillainShot coconut = null;
            yield return Until(() => (coconut = _k.Game.LevelRoot.GetComponentInChildren<VillainShot>()) != null, 3f);
            Assert.IsNotNull(coconut);
            Assert.AreEqual("coconut", coconut.Kind);
            var before = monkey.transform.position;
            _k.PlayerAt(0.5f, 1.2f, 2f);
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(MoveMath.Planar(monkey.transform.position - before).magnitude, 1f, "fugiu aos pulos");
        }

        [UnityTest]
        public IEnumerator Bomber_voa_alto_solta_gosma_e_so_a_bolha_pega()
        {
            yield return null;
            var bomber = _k.Spawn<Bomber>("bomber", Vector3.zero, "hp=1");
            yield return null;
            Assert.Greater(bomber.transform.position.y, 4f, "voa alto");
            _k.PlayerAt(0f, 6f);
            yield return Until(() => _k.Shots() > 0, 4f);
            Assert.AreEqual("goo", _k.Game.LevelRoot.GetComponentInChildren<VillainShot>().Kind);
            _k.Game.Events.Publish(new ActionMove { Kind = "pound", Position = bomber.transform.position });
            Assert.AreEqual(BaddieState.Active, bomber.State, "barrigada não alcança");
            ((IBubbleTarget)bomber).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, bomber.State);
        }

        [UnityTest]
        public IEnumerator Crab_casco_bloqueia_a_bolha_de_frente_e_por_tras_pega()
        {
            yield return null;
            var crab = _k.Spawn<Crab>("crab", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 6f);
            yield return null;
            ((IBubbleTarget)crab).OnBubbleHit();
            Assert.AreEqual(BaddieState.Active, crab.State, "estourou no casco");
            Assert.AreEqual(1, crab.HitsLeft);
            _k.PlayerAt(0f, -6f);
            ((IBubbleTarget)crab).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, crab.State, "pelas costas pega");
        }

        [UnityTest]
        public IEnumerator Crab_vira_devagar_e_pisao_pega_de_qualquer_lado()
        {
            yield return null;
            var crab = _k.Spawn<Crab>("crab", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, -6f);
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Vector3.Angle(crab.transform.forward, Vector3.forward), 60f, "ainda não virou de todo");
            yield return _k.StompOn(crab);
            Assert.AreEqual(BaddieState.Captured, crab.State);
        }

        [UnityTest]
        public IEnumerator Mole_vem_por_baixo_da_terra_avisa_e_pega_quem_fica()
        {
            yield return null;
            var mole = _k.Spawn<Mole>("mole", Vector3.zero);
            _k.PlayerAt(0f, 6f);
            yield return null;
            Assert.IsFalse(((IBubbleTarget)mole).CanBeBubbled, "debaixo da terra a bolha não chega");
            yield return Until(() => mole.Phase == MolePhase.Warn, 4f);
            Assert.AreEqual(MolePhase.Warn, mole.Phase);
            Assert.IsTrue(mole.Warning);
            Assert.AreEqual(0, _k.Player.Respawns, "o aviso não pega");
            yield return Until(() => mole.Phase == MolePhase.Up, 2f);
            Assert.AreEqual(1, _k.Player.Respawns, "ficou em cima: volta ao ponto seguro");
        }

        [UnityTest]
        public IEnumerator Mole_quem_sai_escapa_e_fora_do_chao_a_bolha_pega()
        {
            yield return null;
            var mole = _k.Spawn<Mole>("mole", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 6f);
            yield return Until(() => mole.Phase == MolePhase.Warn, 4f);
            _k.PlayerAt(3f, _k.Player.Body.position.z + 2f);
            yield return Until(() => mole.Phase == MolePhase.Up, 2f);
            Assert.AreEqual(0, _k.Player.Respawns);
            Assert.IsTrue(((IBubbleTarget)mole).CanBeBubbled);
            ((IBubbleTarget)mole).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, mole.State);
        }

        [UnityTest]
        public IEnumerator Ghost_para_quando_olhado_e_anda_quando_nao()
        {
            yield return null;
            var ghost = _k.Spawn<Ghost>("ghost", new Vector3(0f, 0f, 8f), "hp=1");
            _k.PlayerAt(0f, 0f);
            _k.Player.RespawnPoint = new Vector3(0f, 0f, -40f);
            var camera = (Bento.Core.Testing.FakeCamera)_k.Game.Camera;
            camera.PlanarForward = Vector3.forward;
            var start = ghost.transform.position;
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(ghost.Watched);
            Assert.Less(MoveMath.Planar(ghost.transform.position - start).magnitude, 0.05f, "olhado, não anda");
            camera.PlanarForward = Vector3.back;
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(ghost.Watched);
            Assert.Less(ghost.transform.position.z, 7f, "de costas, ele chega");
            yield return _k.StompOn(ghost);
            Assert.AreEqual(BaddieState.Captured, ghost.State);
        }

        [UnityTest]
        public IEnumerator Twins_vencido_se_divide_em_dois_pequenos_que_vao_para_a_mochila()
        {
            yield return null;
            var big = _k.Spawn<Twins>("twins", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 30f);
            yield return null;
            yield return _k.StompOn(big);
            yield return null;
            Assert.IsTrue(big == null, "o grande sumiu");
            var smalls = _k.Game.LevelRoot.GetComponentsInChildren<Twins>();
            Assert.AreEqual(2, smalls.Length);
            Assert.IsTrue(smalls[0].Small && smalls[1].Small);
            Assert.AreEqual(BaddieState.Stunned, smalls[0].State, "nascem tontos");
            Assert.AreEqual(Health.SmallHp, smalls[0].HitsMax, "pequeno tem vida de pequeno");
            Assert.AreEqual(0, _k.Game.Inventory.Get("villain"));
            foreach (var s in smalls) yield return _k.BubbleUntilBeaten(s);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(2, _k.Game.Inventory.Get("villain"));
        }

        [UnityTest]
        public IEnumerator Roller_enrolado_nada_pega_e_desenrolado_cansado_a_bolha_pega()
        {
            yield return null;
            var roller = _k.Spawn<Roller>("roller", Vector3.zero, "hp=1");
            _k.PlayerAt(0f, 7f);
            yield return Until(() => roller.Kit.Sprint.Clock.Phase == MovePhase.Warn, 3f);
            Assert.IsTrue(roller.Warning, "treme enrolando");
            ((IBubbleTarget)roller).OnBubbleHit();
            Assert.AreEqual(BaddieState.Active, roller.State, "bola: a bolha estoura");
            _k.PlayerAt(6f, -6f);
            yield return Until(() => roller.Kit.Sprint.Clock.Phase == MovePhase.Weak, 4f);
            Assert.AreEqual(MovePhase.Weak, roller.Kit.Sprint.Clock.Phase);
            ((IBubbleTarget)roller).OnBubbleHit();
            Assert.AreEqual(BaddieState.Captured, roller.State);
        }

        [UnityTest]
        public IEnumerator Roller_rebate_na_parede()
        {
            yield return null;
            _k.Wall(new Vector3(0f, 1f, 4f), new Vector3(8f, 2f, 0.5f));
            var roller = _k.Spawn<Roller>("roller", Vector3.zero);
            _k.PlayerAt(0f, 7f);   // atrás da parede: ele rola reto até bater
            yield return Until(() => roller.Kit.Sprint.Clock.Phase == MovePhase.Act, 4f);
            Assert.AreEqual(MovePhase.Act, roller.Kit.Sprint.Clock.Phase);
            _k.PlayerAt(0f, -8f);
            yield return Until(() => roller.Kit.Sprint.Dir.z < 0f || roller.Kit.Sprint.Clock.Phase != MovePhase.Act, 2f);
            Assert.Less(roller.Kit.Sprint.Dir.z, 0f, "voltou rebatido");
            Assert.Less(roller.transform.position.z, 4f, "não atravessou a parede");
        }

        [UnityTest]
        public IEnumerator Snowman_bola_de_neve_deixa_lenta_sem_tirar_coracao()
        {
            yield return null;
            _k.Spawn<Snowman>("snowman", Vector3.zero);
            _k.PlayerAt(0f, 8f);
            yield return Until(() => _k.Player.TerrainRequests > 0, 5f);
            Assert.Greater(_k.Player.TerrainRequests, 0, "a neve acertou");
            Assert.AreEqual(VillainShot.SlowSpeed, _k.Player.TerrainSpeed, 0.001f);
            Assert.AreEqual(0, _k.Player.Respawns, "neve não manda de volta");
        }

        [UnityTest]
        public IEnumerator Ninguem_atira_na_zona_segura()
        {
            yield return null;
            _k.Spawn<CannonPlant>("spitter", Vector3.zero);
            _k.PlayerAt(0f, 8f);
            _k.Player.RespawnPoint = new Vector3(0f, 0f, 8f);
            yield return new WaitForSeconds(3.5f);
            Assert.AreEqual(0, _k.Shots());
        }

        [UnityTest]
        public IEnumerator Dois_segundos_sem_pegar_depois_do_respawn()
        {
            yield return null;
            var twins = _k.Spawn<Twins>("twins", Vector3.zero, "small=1");
            _k.Player.Respawn();
            _k.PlayerAt(0f, 0.5f);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(1, _k.Player.Respawns, "protegida logo depois de voltar");
            _k.PlayerAt(twins.transform.position.x, twins.transform.position.z + 0.5f);
            yield return Until(() => _k.Player.Respawns > 1, 2f);
            Assert.AreEqual(2, _k.Player.Respawns, "depois dos 2 s pega");
        }

        [UnityTest]
        public IEnumerator Facil_avisa_por_mais_tempo_que_dificil()
        {
            yield return null;
            _k.Game.Inventory.Spend(Difficulty.SaveKind, 1);
            var easy = _k.Spawn<CannonPlant>("spitter", Vector3.zero);
            _k.Game.Inventory.Add(Difficulty.SaveKind, 2);
            var hard = _k.Spawn<CannonPlant>("spitter", new Vector3(10f, 0f, 0f));
            Assert.Greater(easy.Kit.Shoot.Clock.WarnS, hard.Kit.Shoot.Clock.WarnS);
            Assert.Greater(easy.Kit.Shoot.Clock.RestS, hard.Kit.Shoot.Clock.RestS);
            Assert.Less(easy.HitsMax, hard.HitsMax, "fácil tem menos vida");
        }

        [UnityTest]
        public IEnumerator Chaser_sem_argumentos_fica_igual_e_com_shoot_atira()
        {
            yield return null;
            var plain = _k.Spawn<Villain>("chaser", new Vector3(-20f, 0f, 0f));
            Assert.IsNull(plain.Kit, "vilão de sempre sem movimentos novos");
            Object.Destroy(plain.gameObject);
            var shooter = _k.Spawn<Villain>("chaser", Vector3.zero, "shoot=nut;speed=0.1");
            _k.PlayerAt(0f, 8f);
            yield return Until(() => _k.Shots() > 0, 4f);
            Assert.AreEqual(1, _k.Shots());
            Assert.AreEqual("nut", _k.Game.LevelRoot.GetComponentInChildren<VillainShot>().Kind);
            Assert.IsNotNull(shooter.Kit);
        }
    }
}
