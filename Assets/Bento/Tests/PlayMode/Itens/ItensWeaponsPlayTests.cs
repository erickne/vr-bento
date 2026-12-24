using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Armas de brinquedo: efeito de cada uma, recarga no anel, troca no cinto e ausência em fase sem o campo.</summary>
    public class ItensWeaponsPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private FakeCamera _camera;
        private GameObject _root, _floor;
        private readonly List<ToolRecharge> _recharges = new List<ToolRecharge>();
        private readonly List<ToolUsed> _used = new List<ToolUsed>();

        [SetUp]
        public void SetUp()
        {
            _recharges.Clear();
            _used.Clear();
            _game = TestKit.Game(out _player, out _input);
            _camera = (FakeCamera)_game.Camera;
            _camera.AimOrigin = new Vector3(0f, 1f, 0f);
            _camera.AimDirection = Vector3.forward;
            _root = new GameObject("ItensWeaponsRoot");
            _floor = TestKit.Floor(80f);
            VillainMechanics.Register(_game.Mechanics);
            _game.Events.Subscribe<ToolRecharge>(_recharges.Add);
            _game.Events.Subscribe<ToolUsed>(_used.Add);
            BubblerTool.Attach(_game, _root.transform);
            ToyBelt.Attach(_game, _root.transform);
            _recharges.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_floor);
            if (_game.LevelRoot != null) Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private static readonly string[] All = { JetpackTool.Name, IceRayTool.Name, MagnetTool.Name, BoomerangTool.Name, PaintTool.Name, BlowerTool.Name };

        private void Hold(string item)
        {
            _game.Items.AllowForLevel(All);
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

        private T Spawn<T>(string type, Vector3 at, string args) where T : MechanicBehaviour =>
            _game.Mechanics.Spawn(type, TestKit.At(_game, at, args)).GetComponent<T>();

        // Vilão parado de frente, longe da criança (ela fica atrás, fora da vista dele).
        private Villain Deer(float z, int hp = 3, float x = 0f) => Spawn<Villain>("patrol", new Vector3(x, 0f, z), "look=deer;hp=" + hp + ";speed=0.1;sight=0.5");

        [UnityTest]
        public IEnumerator ItensIce_congela_em_bloco_de_pisar_sem_tirar_vida()
        {
            _player.Teleport(new Vector3(0f, 0f, -20f), 0f);
            _camera.AimOrigin = new Vector3(0f, 1f, 0f);
            var deer = Deer(6f);
            yield return null;
            Hold(IceRayTool.Name);
            yield return Fire();
            var status = deer.GetComponent<ToyStatus>();
            Assert.IsNotNull(status, "o raio acertou");
            Assert.Greater(status.FrozenLeft, ToyStatus.FreezeS, "forte contra vilão: gelo mais longo");
            Assert.IsFalse(deer.enabled, "congelado não anda");
            Assert.IsNotNull(status.Ice, "bloco de gelo de pisar");
            Assert.IsFalse(status.Ice.isTrigger);
            Assert.AreEqual(3, deer.HitsLeft, "gelo não tira vida");
            Assert.AreEqual(1, _used.FindAll(u => u.Tool == IceRayTool.Name).Count);
            // A bolha ainda vale com ele congelado.
            deer.OnBubbleHit();
            Assert.AreEqual(2, deer.HitsLeft);
        }

        [UnityTest]
        public IEnumerator ItensIce_recarga_vai_de_1_a_0_e_o_toque_cedo_espera()
        {
            Hold(IceRayTool.Name);
            yield return Fire();
            Assert.AreEqual(1, _used.Count);
            var mine = _recharges.FindAll(r => r.Tool == IceRayTool.Name);
            Assert.AreEqual(1f, mine[0].Left, 0.001f, "logo depois de usar, anel vazio");
            yield return Fire();
            Assert.AreEqual(1, _used.Count, "ainda recarregando");
            yield return new WaitForSeconds(1.7f);
            mine = _recharges.FindAll(r => r.Tool == IceRayTool.Name);
            Assert.AreEqual(0f, mine[mine.Count - 1].Left, 0.001f, "pronta");
            Assert.IsFalse(_recharges.Exists(r => r.Tool == "bubbler"), "a bolha guardada não mexe no anel");
            yield return Fire();
            Assert.AreEqual(2, _used.Count);
        }

        [UnityTest]
        public IEnumerator ItensMagnet_puxa_de_longe_e_tira_a_peca_do_ladrao()
        {
            _player.Teleport(new Vector3(0f, 0f, 0f), 0f);
            var thief = Spawn<Thief>("thief", new Vector3(0f, 0f, 5f), "steal=nut;speed=0.1;camp=0,30");
            yield return null;
            Hold(MagnetTool.Name);
            Assert.AreEqual(1f, _player.Abilities.Multiplier(Stat.Magnet), 0.001f);
            yield return Fire();
            Assert.AreEqual(MagnetTool.PullMultiplier, _player.Abilities.Multiplier(Stat.Magnet), 0.001f, "moedas vêm de longe");
            Assert.IsTrue(thief.Dropped, "forte contra ladrão: arranca a peça");
        }

        [UnityTest]
        public IEnumerator ItensBoomerang_vai_volta_e_tira_uma_vida_de_cada()
        {
            _player.Teleport(new Vector3(0f, 0f, -0.5f), 0f);
            _camera.AimOrigin = new Vector3(0f, 1f, 0f);
            var near = Deer(3f, 3);
            var far = Deer(6.5f, 3, 0.3f);
            var last = Deer(4.5f, 1, -0.3f);
            yield return null;
            Hold(BoomerangTool.Name);
            var tool = _root.GetComponentInChildren<BoomerangTool>();
            yield return Fire();
            Assert.IsNotNull(tool.Flying, "no ar");
            for (var i = 0; i < 40 && tool.Flying != null; i++) yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(tool.Flying == null, "voltou para a mão");
            Assert.AreEqual(2, near.HitsLeft);
            Assert.AreEqual(2, far.HitsLeft);
            Assert.AreNotEqual(VillainState.Captured, last.State, "último golpe é da bolha ou do pisão, não do bumerangue");
            Assert.IsNotNull(last.GetComponent<ToyStatus>(), "mas fica tonto");
        }

        [UnityTest]
        public IEnumerator ItensPaint_pinta_o_vilao_e_mancha_o_chao()
        {
            _player.Teleport(new Vector3(0f, 0f, -20f), 0f);
            var deer = Deer(6f);
            yield return null;
            Hold(PaintTool.Name);
            yield return Fire();
            for (var i = 0; i < 30 && deer.GetComponent<ToyStatus>() == null; i++) yield return new WaitForSeconds(0.05f);
            var status = deer.GetComponent<ToyStatus>();
            Assert.IsNotNull(status, "a bola chegou");
            Assert.Greater(status.BlindLeft, 0f, "pintado não vê");
            var at = deer.transform.position;
            yield return new WaitForSeconds(1f);
            Assert.Greater((deer.transform.position - at).magnitude, 0.2f, "anda perdido");

            // Sem alvo: a bola cai no chão e vira mancha que some.
            Object.Destroy(deer.gameObject);
            yield return new WaitForSeconds(1.3f);
            _camera.AimDirection = new Vector3(1f, -0.2f, 0f).normalized;
            yield return Fire();
            PaintBall ball = null;
            for (var i = 0; i < 40; i++)
            {
                ball = _game.LevelRoot.GetComponentInChildren<PaintBall>();
                if (ball != null && ball.Landed) break;
                yield return new WaitForSeconds(0.05f);
            }
            Assert.IsNotNull(ball);
            Assert.IsTrue(ball.Landed, "virou mancha no chão");
            Assert.AreEqual(0f, ball.transform.position.y, 0.1f);
        }

        [UnityTest]
        public IEnumerator ItensBlower_empurra_para_longe()
        {
            _player.Teleport(new Vector3(0f, 0f, 0f), 0f);
            var deer = Deer(3f);
            yield return null;
            Hold(BlowerTool.Name);
            var before = deer.transform.position.z;
            yield return Fire();
            yield return new WaitForSeconds(0.8f);
            Assert.Greater(deer.transform.position.z, before + 0.5f, "o vento levou para longe");
            Assert.IsTrue(deer.GetComponent<ToyStatus>() != null);
        }

        [UnityTest]
        public IEnumerator ItensWeapons_trocam_no_cinto_e_somem_em_fase_sem_o_campo()
        {
            _game.Items.AllowForLevel(All);
            foreach (var item in All) _game.Items.Give(item);
            _game.Items.Select(ItemBelt.Bubbler);
            var seen = new List<string> { _game.Items.Active };
            for (var i = 0; i < All.Length; i++) { _game.Items.Next(); seen.Add(_game.Items.Active); }
            CollectionAssert.AreEqual(new[] { ItemBelt.Bubbler, JetpackTool.Name, IceRayTool.Name, MagnetTool.Name, BoomerangTool.Name, PaintTool.Name, BlowerTool.Name }, seen);
            Assert.AreEqual("boomerang", _game.Items.IconOf(BoomerangTool.Name), "cada um com seu ícone");

            // Fase sem "items": tudo continua no cinto (no save), mas só a bolha dispara.
            _game.Items.AllowForLevel(null);
            Assert.AreEqual(1, _game.Items.Available.Count);
            yield return Fire();
            yield return null;
            Assert.AreEqual(1, _used.Count);
            Assert.AreEqual("bubbler", _used[0].Tool);
        }
    }
}
