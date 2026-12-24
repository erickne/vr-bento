using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cinto de itens jogando: troca por toque e por joystick, mochila a jato e os dois discos voadores.</summary>
    public class ItensPlayTests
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
            _root = new GameObject("ItensTestRoot");
            _floor = TestKit.Floor(80f);
            ItemMechanics.Register(_game.Mechanics);
            NightMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_floor);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private void Own(params string[] items)
        {
            _game.Items.AllowForLevel(items);
            foreach (var item in items) _game.Items.Give(item);
        }

        private IEnumerator Press(System.Func<InputFrame, InputFrame> set)
        {
            _input.Held = set(default);
            yield return null;
            _input.Held = default;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ItensBar_so_aparece_com_mais_de_um_item_e_troca_pelo_joystick()
        {
            var hud = Hud.Create(_game, _root.transform);
            JetpackTool.Attach(_game, _root.transform);
            ToyTool.Attach<IceRayTool>(_game, _root.transform);
            yield return null;
            Assert.IsFalse(hud.ItemBar.Shown, "só a bolha: sem fileira");

            Own(JetpackTool.Name, IceRayTool.Name);
            yield return null;
            Assert.IsTrue(hud.ItemBar.Shown);
            Assert.AreEqual(3, hud.ItemBar.Count);
            Assert.AreEqual(IceRayTool.Name, hud.ItemBar.Highlighted, "o último achado vai para a mão");
            Assert.AreEqual("icegun", hud.ActiveItemIcon, "o anel mostra o item da mão");

            // Botão de cima do joystick: próximo item.
            yield return Press(f => { f.SwitchToolPressed = true; return f; });
            Assert.AreEqual(ItemBelt.Bubbler, _game.Items.Active);
            yield return Press(f => { f.SwitchToolPressed = true; return f; });
            Assert.AreEqual(JetpackTool.Name, _game.Items.Active);
            Assert.AreEqual(JetpackTool.Name, hud.ItemBar.Highlighted);
        }

        [UnityTest]
        public IEnumerator ItensBar_toque_no_icone_troca_sem_disparar()
        {
            var settings = InputSystem.settings;
            var keepEditor = settings.editorInputBehaviorInPlayMode;
            var keepBackground = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                var hud = Hud.Create(_game, _root.transform);
                var touch = TouchInput.Create(_game, _root.transform);
                JetpackTool.Attach(_game, _root.transform);
                ToyTool.Attach<IceRayTool>(_game, _root.transform);
                Own(JetpackTool.Name, IceRayTool.Name);
                _game.Items.Select(ItemBelt.Bubbler);
                yield return null;
                yield return null;
                var at = hud.ItemBar.ScreenCenterOf(JetpackTool.Name);
                Assert.AreNotEqual(Vector2.zero, at);

                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 7, phase = UnityEngine.InputSystem.TouchPhase.Began, position = at });
                yield return null;
                var frame = touch.Read();
                Assert.AreEqual(JetpackTool.Name, _game.Items.Active, "tocar no ícone troca o item");
                Assert.IsFalse(frame.UsePressed, "e não vira tiro");
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 7, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = at });
                yield return null;
                frame = touch.Read();
                Assert.IsFalse(frame.UsePressed, "nem ao soltar");
                Assert.IsFalse(frame.HasAimPoint);
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
                settings.editorInputBehaviorInPlayMode = keepEditor;
                settings.backgroundBehavior = keepBackground;
            }
        }

        [UnityTest]
        public IEnumerator ItensJetpack_voa_gasta_e_enche()
        {
            var jet = JetpackTool.Attach(_game, _root.transform);
            Own(JetpackTool.Name);
            Assert.AreEqual(JetpackTool.Name, _game.Items.Active);
            _player.Grounded = false;
            _input.Held = new InputFrame { UseHeld = true };
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(jet.Firing);
            Assert.Greater(_player.RiseRequests, 0);
            Assert.AreEqual(JetpackTool.RiseMps, _player.RiseSpeed, 0.001f);
            Assert.Less(jet.Fuel, JetpackTool.TankS - 0.3f, "o jato gasta");

            // Soltou no ar: cai devagar.
            _input.Held = default;
            yield return null; yield return null;
            Assert.IsFalse(jet.Firing);
            Assert.IsTrue(jet.Gliding);
            Assert.AreEqual(JetpackTool.FallGravity, _player.GravityScale, 0.001f);

            // Teto de altura: acima dele o jato não sobe mais.
            _player.Teleport(new Vector3(0f, JetpackTool.MaxHeightM + 1f, 0f), 0f);
            _input.Held = new InputFrame { UseHeld = true };
            var before = _player.RiseRequests;
            yield return null; yield return null;
            Assert.AreEqual(before, _player.RiseRequests, "passou do teto");

            // No chão enche devagar; no posto enche na hora.
            _input.Held = default;
            _player.Grounded = true;
            var low = jet.Fuel;
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(jet.Fuel, low);
            Assert.Less(jet.Fuel, JetpackTool.TankS);
            _game.Events.Publish(new Signal { Name = Jetpack.FuelSignal });
            Assert.AreEqual(JetpackTool.TankS, jet.Fuel, 0.001f);
        }

        [UnityTest]
        public IEnumerator ItensJetpack_some_na_fase_sem_o_campo()
        {
            var jet = JetpackTool.Attach(_game, _root.transform);
            _game.Items.Give(JetpackTool.Name);
            var def = new LevelDef { id = "sem", cell = 2f, step = 1f, height = new[] { "000" }, things = new[] { "S.." } };
            Object.Destroy(_game.LevelRoot.gameObject);
            var level = LevelBuilder.Build(_game, def, _root.transform);
            Assert.AreEqual(ItemBelt.Bubbler, _game.Items.Active);
            Assert.IsFalse(_game.Items.Select(JetpackTool.Name));
            _player.Grounded = false;
            _input.Held = new InputFrame { UseHeld = true };
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(jet.Firing);
            Assert.AreEqual(0, _player.RiseRequests);
            LevelBuilder.Unload(_game, level);
            _game.LevelRoot = new GameObject("TestLevel").transform;
        }

        [UnityTest]
        public IEnumerator ItensPickup_poe_no_cinto_e_na_mao()
        {
            JetpackTool.Attach(_game, _root.transform);
            _game.Items.AllowForLevel(new[] { JetpackTool.Name });
            var pickup = _game.Mechanics.Spawn("itempickup", TestKit.At(_game, new Vector3(0f, 0f, 5f), "id=jetpack")).GetComponent<ItemPickup>();
            yield return null;
            Assert.IsFalse(pickup.Gone);
            _player.Teleport(new Vector3(0f, 0.6f, 5f), 0f);
            yield return null; yield return null;
            Assert.IsTrue(pickup.Gone);
            Assert.IsTrue(_game.Items.Owns(JetpackTool.Name));
            Assert.AreEqual(JetpackTool.Name, _game.Items.Active);
        }

        [UnityTest]
        public IEnumerator ItensSaucer_disco_de_hoje_leva_a_crianca_em_pe()
        {
            var saucer = _game.Mechanics.Spawn("saucer", TestKit.At(_game, Vector3.zero, "radius=3")).GetComponent<Saucer>();
            yield return null;
            _player.Grounded = true;
            _player.Teleport(new Vector3(0.4f, saucer.TopY, 0.2f), 0f);
            var ys = new List<float>();
            for (var t = 0f; t < 1.3f; t += Time.deltaTime)
            {
                yield return null;
                Assert.IsTrue(saucer.Carrying, "aos " + t + " s");
                Assert.AreEqual(saucer.TopY, _player.Body.position.y, 0.02f, "os pés acompanham o topo");
                ys.Add(_player.Body.position.y);
            }
            Assert.Greater(Mathf.Max(ys.ToArray()) - Mathf.Min(ys.ToArray()), 0.005f, "o disco balança e leva junto");
            var flat = new Vector2(_player.Body.position.x, _player.Body.position.z);
            Assert.AreEqual(new Vector2(0.4f, 0.2f).x, flat.x, 0.001f, "sem escorregar");
            Assert.AreEqual(0.2f, flat.y, 0.001f);
            Assert.IsNotNull(saucer.GetComponentInChildren<BoxCollider>(), "tem onde pisar");
        }

        [UnityTest]
        public IEnumerator ItensRideSaucer_embarca_pilota_na_area_e_desce_no_pulo()
        {
            var ride = _game.Mechanics.Spawn("ridesaucer", TestKit.At(_game, Vector3.zero, "area=3;height=2.5;speed=3")).GetComponent<RideSaucer>();
            yield return new WaitForSeconds(0.1f); // a física já viu o chão do teste
            Assert.IsNotNull(ride.Shadow);
            Assert.AreEqual(0f, ride.Shadow.position.y, 0.1f, "a sombra fica no chão");
            _player.Grounded = true;
            _player.Teleport(ride.Center + Vector3.up * 0.225f, 0f);
            yield return null; yield return null;
            Assert.IsTrue(ride.Riding);
            Assert.IsTrue(_player.Held, "o motor fica parado, o disco leva");
            var y = ride.Center.y;

            _input.Held = new InputFrame { Move = new Vector2(0f, 1f) };
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(ride.Center.z, 0.3f, "o direcional anda para a frente da câmera");
            Assert.AreEqual(y, ride.Center.y, 0.2f, "altura fixa");
            Assert.AreEqual(ride.Center.z, _player.Body.position.z, 0.05f, "a criança vai junto");
            yield return new WaitForSeconds(2f);
            Assert.LessOrEqual(new Vector2(ride.Center.x, ride.Center.z).magnitude, 3.01f, "não sai da área");
            Assert.AreEqual(ride.Center.z, ride.Shadow.position.z, 0.01f, "a sombra acompanha");

            yield return Press(f => { f.JumpPressed = true; return f; });
            Assert.IsFalse(ride.Riding);
            Assert.IsFalse(_player.Held);
            Assert.Greater(_player.LastLaunch.y, 0f, "pulo para descer");
        }

        [UnityTest]
        public IEnumerator ItensRideSaucer_nao_atravessa_parede()
        {
            var ride = _game.Mechanics.Spawn("ridesaucer", TestKit.At(_game, Vector3.zero, "area=12;height=2.5;speed=3")).GetComponent<RideSaucer>();
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0f, 2.5f, 4f);
            wall.transform.localScale = new Vector3(8f, 5f, 0.5f);
            try
            {
                yield return null;
                _player.Grounded = true;
                _player.Teleport(ride.Center + Vector3.up * 0.225f, 0f);
                yield return null; yield return null;
                Assert.IsTrue(ride.Riding);
                _input.Held = new InputFrame { Move = new Vector2(0f, 1f) };
                yield return new WaitForSeconds(3f);
                Assert.Less(ride.Center.z, 4f - 0.25f - 1f, "parou antes da parede");
            }
            finally { Object.Destroy(wall); }
        }
    }
}
