using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 105: o que cada item de uso novo faz no botão de usar (o mesmo no toque, no controle e no óculos, que
    /// chegam todos pelo InputFrame), a recarga no anel do HUD, a fileira de ícones cheia e a prateleira do guarda-roupa.
    /// </summary>
    public class Itens105PlayTests
    {
        private static readonly string[] Tools = { SpringBootsTool.Name, UmbrellaTool.Name, LanternTool.Name, ShieldTool.Name, SkateTool.Name };

        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root, _floor;
        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<ToolRecharge> _recharges = new List<ToolRecharge>();
        private readonly List<ToolUsed> _used = new List<ToolUsed>();

        [SetUp]
        public void SetUp()
        {
            _recharges.Clear();
            _used.Clear();
            _game = TestKit.Game(out _player, out _input);
            var camera = (FakeCamera)_game.Camera;
            camera.AimOrigin = new Vector3(0f, 1f, 0f);
            camera.AimDirection = Vector3.forward;
            _root = new GameObject("Itens105Root");
            _floor = TestKit.Floor(80f);
            VillainMechanics.Register(_game.Mechanics);
            _game.Events.Subscribe<ToolRecharge>(_recharges.Add);
            _game.Events.Subscribe<ToolUsed>(_used.Add);
            BubblerTool.Attach(_game, _root.transform);
            ToyBelt.Attach(_game, _root.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_floor);
            foreach (var go in _made) if (go != null) Object.Destroy(go);
            _made.Clear();
            if (_game.LevelRoot != null) Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private void Hold(string item)
        {
            _game.Items.AllowForLevel(Tools);
            _game.Items.Give(item);
            Assert.IsTrue(_game.Items.Select(item));
        }

        private IEnumerator Fire()
        {
            _input.Held = new InputFrame { UsePressed = true };
            yield return null;
            _input.Held = default;
            yield return null;
        }

        // O FakePlayer não conta o tempo dos efeitos (quem conta é o motor de verdade): o teste conta por ele.
        private IEnumerator Wait(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return null;
                _player.Abilities.Tick(Time.deltaTime);
            }
        }

        private Villain Deer(Vector3 at) =>
            _game.Mechanics.Spawn("patrol", TestKit.At(_game, at, "look=deer;hp=3;speed=0.1;sight=0.5")).GetComponent<Villain>();

        [UnityTest]
        public IEnumerator Itens105Botas_pulao_so_do_chao_e_com_recarga()
        {
            Hold(SpringBootsTool.Name);
            _player.Velocity = new Vector3(2f, 0f, 1f);
            // No ar o toque não gasta a mola.
            _player.Grounded = false;
            yield return Fire();
            Assert.AreEqual(0, _used.Count);
            Assert.AreEqual(Vector3.zero, _player.LastLaunch);
            yield return new WaitForSeconds(0.5f);
            _player.Grounded = true;
            yield return Fire();
            Assert.AreEqual(1, _used.Count);
            Assert.AreEqual(SpringBootsTool.Name, _used[0].Tool);
            // 5,5 m de pulo (o comum sobe 2,2 m), levando junto o embalo que a criança tinha.
            Assert.AreEqual(SpringBootsTool.LaunchMps, _player.LastLaunch.y, 0.01f);
            Assert.Greater(_player.LastLaunch.y * _player.LastLaunch.y / (2f * 25f), 5f);
            Assert.AreEqual(2f, _player.LastLaunch.x, 0.01f);
            Assert.IsTrue(_recharges.Any(r => r.Tool == SpringBootsTool.Name && r.Left > 0.5f), "o anel do HUD mostra a mola armando");
            // Logo depois ainda não está pronta; passada a recarga, pula de novo.
            yield return Fire();
            Assert.AreEqual(1, _used.Count);
            yield return new WaitForSeconds(SpringBootsTool.RechargeS);
            yield return Fire();
            Assert.AreEqual(2, _used.Count);
        }

        [UnityTest]
        public IEnumerator Itens105GuardaChuva_segurando_no_ar_desce_devagar_e_cansa()
        {
            Hold(UmbrellaTool.Name);
            var umbrella = _root.GetComponentInChildren<UmbrellaTool>();
            // No chão, segurar não faz nada.
            _input.Held = new InputFrame { UseHeld = true };
            yield return null;
            yield return null;
            Assert.IsFalse(umbrella.Open);
            Assert.AreEqual(0, _player.GravityRequests);
            // No ar, caindo: abre, pede gravidade fraca e freia a queda rápida.
            _player.Grounded = false;
            _player.Velocity = new Vector3(0f, -9f, 0f);
            yield return null;
            yield return null;
            Assert.IsTrue(umbrella.Open);
            Assert.AreEqual(UmbrellaTool.OpenGravity, _player.GravityScale, 0.001f);
            Assert.Greater(_player.RiseRequests, 0, "freia a queda que vinha rápida");
            Assert.Less(umbrella.Left, UmbrellaTool.OpenS);
            Assert.IsTrue(_recharges.Any(r => r.Tool == UmbrellaTool.Name && r.Left > 0f), "o anel do HUD mostra o fôlego do guarda-chuva");
            Assert.IsNotNull(_player.Body.Find("UmbrellaInHand"), "o guarda-chuva aparece na mão");
            // Subindo (acabou de pular) ele não abre: não atrapalha o pulo.
            _player.Velocity = new Vector3(0f, 6f, 0f);
            yield return null;
            Assert.IsFalse(umbrella.Open);
            // Aberto o tempo todo, cansa e fecha sozinho.
            _player.Velocity = new Vector3(0f, -1f, 0f);
            yield return new WaitForSeconds(UmbrellaTool.OpenS + 0.3f);
            Assert.IsFalse(umbrella.Open);
            Assert.AreEqual(0f, umbrella.Left, 0.001f);
            // No chão fica pronto de novo.
            _player.Grounded = true;
            _input.Held = default;
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(UmbrellaTool.OpenS, umbrella.Left, 0.001f);
            // Com outro item na mão ele não abre.
            _game.Items.Select(ItemBelt.Bubbler);
            _player.Grounded = false;
            _player.Velocity = new Vector3(0f, -5f, 0f);
            var before = _player.GravityRequests;
            _input.Held = new InputFrame { UseHeld = true };
            yield return null;
            yield return null;
            Assert.IsFalse(umbrella.Open);
            Assert.AreEqual(before, _player.GravityRequests);
        }

        [UnityTest]
        public IEnumerator Itens105Lanterna_acende_luz_grande_assusta_quem_esta_perto_e_apaga()
        {
            Hold(LanternTool.Name);
            var lantern = _root.GetComponentInChildren<LanternTool>();
            var near = Deer(new Vector3(0f, 0f, 4f));
            var far = Deer(new Vector3(0f, 0f, 20f));
            yield return null;
            yield return Fire();
            Assert.AreEqual(1, _used.Count);
            Assert.Greater(lantern.LitLeft, LanternTool.LightS - 0.5f);
            Assert.IsNotNull(lantern.Glow);
            Assert.IsTrue(lantern.Glow.gameObject.activeInHierarchy);
            Assert.AreEqual(LanternTool.LightRadiusM, lantern.Glow.Radius, 0.01f);
            Assert.Less(Vector3.Distance(lantern.Glow.transform.position, _player.Center), 1.5f, "a luz anda com a criança");
            Assert.IsTrue(ToyStatus.On(near).Pushed, "o vilão de perto leva o susto");
            Assert.IsFalse(ToyStatus.On(far).Pushed, "o de longe nem vê");
            _player.Body.position = new Vector3(6f, 0f, 0f);
            yield return null;
            Assert.Less(Vector3.Distance(lantern.Glow.transform.position, _player.Center), 1.5f);
            yield return new WaitForSeconds(LanternTool.LightS + 0.2f);
            Assert.AreEqual(0f, lantern.LitLeft);
            Assert.IsFalse(lantern.Glow.gameObject.activeInHierarchy, "apagou");
        }

        [UnityTest]
        public IEnumerator Itens105Escudo_aguenta_um_encostao_estoura_e_depois_nao_protege_mais()
        {
            Hold(ShieldTool.Name);
            Assert.IsFalse(ShieldTool.Absorb(_game), "sem bolha, nada segura");
            yield return Fire();
            Assert.IsTrue(ShieldTool.Up(_game));
            yield return null;
            Assert.IsNotNull(_player.Body.Find("ShieldBubble"));
            Assert.IsTrue(_player.Body.Find("ShieldBubble").gameObject.activeSelf);
            var deer = Deer(new Vector3(0f, 0f, 2f));
            yield return null;
            // O encostão: a bolha segura, estoura e empurra o vilão.
            Assert.IsTrue(ShieldTool.Absorb(_game));
            Assert.IsFalse(ShieldTool.Up(_game));
            Assert.IsTrue(ToyStatus.On(deer).Pushed);
            Assert.AreEqual(0, _player.Respawns);
            // Um instante de proteção para fugir, e acabou: o próximo encostão pega.
            Assert.IsTrue(ShieldTool.Absorb(_game));
            yield return Wait(ShieldTool.GraceS + 0.2f);
            Assert.IsFalse(ShieldTool.Absorb(_game));
            Assert.IsFalse(_player.Body.Find("ShieldBubble").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Itens105Escudo_o_vilao_que_pega_a_crianca_bate_na_bolha()
        {
            Hold(ShieldTool.Name);
            var caught = 0;
            _game.Events.Subscribe<PlayerCaught>(_ => caught++);
            yield return Fire();
            // Vilão rápido, de frente para a criança e colado nela.
            var deer = _game.Mechanics.Spawn("chaser", TestKit.At(_game, new Vector3(0f, 0f, 3f), "look=deer;speed=4;sight=9;leash=20")).GetComponent<Villain>();
            for (var t = 0f; t < 4f && ShieldTool.Up(_game); t += Time.deltaTime) yield return null;
            Assert.IsFalse(ShieldTool.Up(_game), "o vilão chegou e estourou a bolha");
            Assert.AreEqual(0, caught);
            Assert.AreEqual(0, _player.Respawns, "a criança não voltou para o começo");
            Assert.IsNotNull(deer);
        }

        [UnityTest]
        public IEnumerator Itens105Skate_corre_mais_por_uns_segundos_com_a_prancha_no_pe()
        {
            Hold(SkateTool.Name);
            Assert.AreEqual(1f, _player.Abilities.Multiplier(Stat.Speed), 0.001f);
            yield return Fire();
            Assert.AreEqual(SkateTool.SpeedMultiplier, _player.Abilities.Multiplier(Stat.Speed), 0.001f);
            yield return null;
            var board = _player.Body.Find("SkateUnderFeet");
            Assert.IsNotNull(board);
            Assert.IsTrue(board.gameObject.activeSelf);
            yield return Wait(SkateTool.RideS + 0.2f);
            Assert.AreEqual(1f, _player.Abilities.Multiplier(Stat.Speed), 0.001f);
            Assert.IsFalse(board.gameObject.activeSelf, "a prancha some quando a corrida acaba");
            // Ainda descansando: não anda de novo antes da recarga.
            yield return Fire();
            Assert.AreEqual(1, _used.Count);
            yield return Wait(SkateTool.RechargeS - SkateTool.RideS);
            yield return Fire();
            Assert.AreEqual(2, _used.Count);
        }

        [UnityTest]
        public IEnumerator Itens105Hud_cinto_cheio_cabe_na_tela_e_troca_pelo_botao()
        {
            var parent = new GameObject("Itens105Hud");
            _made.Add(parent);
            var hud = Hud.Create(_game, parent.transform);
            _game.Items.AllowForLevel(_game.Items.Registered);
            foreach (var item in _game.Items.Registered) _game.Items.Give(item);
            yield return null;
            yield return null;
            Assert.AreEqual(12, hud.ItemBar.Count, "a bolha, os seis de antes e os cinco novos");
            var rect = (RectTransform)hud.ItemBar.transform;
            Assert.LessOrEqual(rect.sizeDelta.x, 781f, "a fileira cheia encolhe para caber entre os cantos do HUD");
            // O botão de trocar passa por todos e volta.
            var seen = new HashSet<string>();
            for (var i = 0; i < 12; i++) { seen.Add(_game.Items.Active); _game.Items.Next(); }
            Assert.AreEqual(12, seen.Count);
            foreach (var tool in Tools) CollectionAssert.Contains(seen.ToList(), tool);
        }

        [UnityTest]
        public IEnumerator Itens105GuardaRoupa_mostra_itens_de_uso_e_roupas_novas_como_pendentes()
        {
            var parent = new GameObject("Itens105Wardrobe");
            _made.Add(parent);
            _game.Items.Give(SkateTool.Name);
            using (var w = new Wardrobe(_game))
            {
                var screen = WardrobeScreen.Create(parent.transform);
                screen.Belt = _game.Items;
                screen.Show(w);
                yield return null;
                // Prateleira: os 11 itens de uso (sem a bolha); só o skate aceso, o resto apagado e com cadeado.
                Assert.AreEqual(11, screen.ShelfItems.Count);
                foreach (var item in screen.ShelfItems)
                {
                    var chip = screen.GetComponentsInChildren<Transform>(true).First(t => t.name == "Tool_" + item);
                    Assert.AreEqual(item != SkateTool.Name, chip.Find("LockBody") != null, item);
                }
                // A roupa nova aparece na aba dela, pendente (com cadeado), na segunda página da cabeça.
                screen.SelectSlot(CosmeticSlot.Head);
                yield return null;
                Assert.AreEqual(2, screen.PageCount);
                screen.FlipPage(1);
                yield return null;
                Assert.AreEqual(4, screen.Tiles.Count);
                foreach (var tile in screen.Tiles) Assert.IsNotNull(tile.transform.Find("LockBody"), "sem cadeado");
                screen.Hide();
            }
            yield return null;
        }
    }
}
