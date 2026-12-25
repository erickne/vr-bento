using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 106 jogando: pedestal com luz e seta, aviso do Bipe, jato no óculos e dica de primeiro uso.</summary>
    public class Jato106PlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;
        private GameObject _floor;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _root = new GameObject("Jato106Root");
            _floor = TestKit.Floor(80f);
            ItemMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_floor);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator Jato106_pedestal_tem_luz_seta_e_avisa_o_bipe_uma_vez()
        {
            JetpackTool.Attach(_game, _root.transform);
            _game.Items.AllowForLevel(new[] { JetpackTool.Name });
            var hints = 0;
            using var sub = _game.Events.Subscribe<Signal>(e => { if (e.Name == ItemPickup.HintSignalPrefix + JetpackTool.Name) hints++; });
            _player.Teleport(new Vector3(0f, 0f, -30f), 0f);
            var pickup = _game.Mechanics.Spawn("itempickup", TestKit.At(_game, new Vector3(0f, 0f, 0f), "id=jetpack")).GetComponent<ItemPickup>();
            yield return null;
            Assert.IsTrue(pickup.BeaconShown, "luz e seta à vista de longe");
            Assert.AreEqual(0, hints, "longe: o Bipe ainda não fala");
            _player.Teleport(new Vector3(0f, 0f, -ItemPickup.HintRadiusM + 2f), 0f);
            yield return null; yield return null;
            Assert.AreEqual(1, hints, "chegou perto: um aviso");
            _player.Teleport(new Vector3(0f, 0f, -30f), 0f);
            yield return null;
            _player.Teleport(new Vector3(0f, 0f, -10f), 0f);
            yield return null; yield return null;
            Assert.AreEqual(1, hints, "só a primeira vez");
            _player.Teleport(new Vector3(0f, 0.6f, 0f), 0f);
            yield return null; yield return null;
            Assert.IsTrue(pickup.Gone);
            Assert.IsFalse(pickup.BeaconShown);
            Assert.AreEqual(JetpackTool.Name, _game.Items.Active, "já na mão");
        }

        [UnityTest]
        public IEnumerator Jato106_bipe_mostra_o_icone_do_item_perto()
        {
            JetpackTool.Attach(_game, _root.transform);
            var bipe = Bipe.Attach(_game, _root.transform);
            yield return null;
            _game.Events.Publish(new Signal { Name = ItemPickup.HintSignalPrefix + JetpackTool.Name });
            yield return null;
            Assert.AreEqual("jetpack", bipe.BalloonIcon);
            Object.Destroy(bipe.gameObject);
        }

        [UnityTest]
        public IEnumerator Jato106_no_oculos_segurar_o_pulo_no_ar_liga_o_jato()
        {
            var jet = JetpackTool.Attach(_game, _root.transform);
            _game.Items.AllowForLevel(new[] { JetpackTool.Name });
            _game.Items.Give(JetpackTool.Name);
            ((FakeCamera)_game.Camera).Goggles = true;
            _player.Grounded = true;
            yield return null;
            _player.Grounded = false;
            _input.Held = new InputFrame { JumpHeld = true };
            yield return new WaitForSeconds(JetpackTool.GogglesJetDelayS + 0.1f);
            Assert.IsTrue(jet.Firing, "segurou no ar: jato");
            _input.Held = default;

            // Fora do óculos o pulo segurado não liga o jato (lá é o botão de usar).
            ((FakeCamera)_game.Camera).Goggles = false;
            _player.Grounded = true;
            yield return null;
            _player.Grounded = false;
            _input.Held = new InputFrame { JumpHeld = true };
            yield return new WaitForSeconds(JetpackTool.GogglesJetDelayS + 0.1f);
            Assert.IsFalse(jet.Firing);
            _input.Held = default;
        }

        [UnityTest]
        public IEnumerator Jato106_dica_de_primeiro_uso_some_depois_de_voar()
        {
            var jet = JetpackTool.Attach(_game, _root.transform);
            _game.Items.AllowForLevel(new[] { JetpackTool.Name });
            _game.Items.Give(JetpackTool.Name);
            yield return null; yield return null;
            Assert.IsTrue(jet.PromptShown, "acabou de pegar: ícone e seta");
            _player.Grounded = false;
            _input.Held = new InputFrame { UseHeld = true };
            yield return null; yield return null;
            Assert.IsTrue(jet.Firing);
            Assert.AreEqual(1, _game.Inventory.Get(JetpackTool.TipKind), "usou: fica no save");
            _input.Held = default;
            yield return null;
            Assert.IsFalse(jet.PromptShown, "depois de voar a dica some");
        }

        [UnityTest]
        public IEnumerator Jato106_botao_de_usar_mostra_o_tanque_e_pisca_com_item_novo()
        {
            var wasOn = UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.enabled;
            if (!wasOn) UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Enable();
            var touch = TouchInput.Create(_game, _root.transform);
            JetpackTool.Attach(_game, _root.transform);
            _game.Items.AllowForLevel(new[] { JetpackTool.Name });
            yield return null;
            Assert.IsFalse(touch.FuelGaugeShown, "sem a mochila: anel de sempre");
            _game.Items.Give(JetpackTool.Name);
            touch.Read();
            Assert.IsTrue(touch.FuelGaugeShown, "com a mochila na mão o anel é o tanque");
            Assert.AreEqual(1f, touch.RechargeFill, 0.01f, "tanque cheio");
            Assert.IsTrue(touch.NewItemHintShowing, "item novo: o botão pisca");
            _game.Events.Publish(new ToolRecharge { Tool = JetpackTool.Name, Left = 0.75f });
            touch.Read();
            Assert.AreEqual(0.25f, touch.RechargeFill, 0.01f);
            Assert.Greater(touch.UseIconAlpha, 0.5f, "com combustível o ícone fica aceso");
            Object.Destroy(touch.gameObject);
            if (!wasOn) UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Disable();
        }
    }
}
