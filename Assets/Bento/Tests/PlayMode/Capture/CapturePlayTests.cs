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
    /// <summary>Captura de ponta a ponta: bolha, bicho, fila e cercadinho.</summary>
    public class CapturePlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private FakeCamera _camera;
        private GameObject _floor;
        private BubblerTool _tool;
        private readonly List<GameObject> _extra = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _camera = (FakeCamera)_game.Camera;
            _camera.AimOrigin = new Vector3(0f, 1.2f, 0f);
            _camera.AimDirection = Vector3.forward;
            _floor = TestKit.Floor();
            CaptureMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            if (_tool != null) Object.Destroy(_tool.gameObject);
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            Object.Destroy(_floor);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private Creature Spawn(Vector3 at, string args)
        {
            var go = _game.Mechanics.Spawn("creature", TestKit.At(_game, at, args));
            _extra.Add(go);
            return go.GetComponent<Creature>();
        }

        private IEnumerator Shoot()
        {
            _input.Held.UsePressed = true;
            yield return null;
            _input.Held.UsePressed = false;
        }

        [UnityTest]
        public IEnumerator Usar_a_bolha_captura_bicho_na_frente()
        {
            yield return null;
            var creature = Spawn(new Vector3(0f, 0f, 6f), "species=fox;behavior=sleepy");
            _tool = BubblerTool.Attach(_game, _game.LevelRoot);
            var bubbled = 0;
            _game.Events.Subscribe<CreatureBubbled>(e => bubbled++);

            yield return Shoot();
            var t = 0f;
            while (bubbled == 0 && t < 2f) { t += Time.deltaTime; yield return null; }

            Assert.AreEqual(1, bubbled);
            Assert.AreEqual(1, _tool.Carrying);
            Assert.AreEqual(CreatureState.Bubbled, creature.State);
        }

        [UnityTest]
        public IEnumerator Toque_num_bicho_fora_do_cone_captura()
        {
            yield return null;
            var at = new Vector3(6f, 0f, 3f);
            var creature = Spawn(at, "species=bunny;behavior=sleepy");
            _tool = BubblerTool.Attach(_game, _game.LevelRoot);
            _input.Held.HasAimPoint = true;
            _input.Held.AimPoint = at;

            yield return Shoot();
            var t = 0f;
            while (_tool.Carrying == 0 && t < 2f) { t += Time.deltaTime; yield return null; }

            Assert.AreEqual(CreatureState.Bubbled, creature.State);
        }

        [UnityTest]
        public IEnumerator Bicho_na_bolha_segue_a_crianca()
        {
            yield return null;
            var creature = Spawn(new Vector3(0f, 0f, 4f), "species=bird;behavior=sleepy");
            creature.Bubble(_player.Body);

            _player.Teleport(new Vector3(10f, 0f, 0f), 0f);
            yield return new WaitForSeconds(2f);

            Assert.Less(Vector3.Distance(creature.transform.position, _player.Body.position), 4f);
            Assert.AreEqual(CreatureState.Bubbled, creature.State);
        }

        [UnityTest]
        public IEnumerator Cercadinho_recebe_bicho_da_bolha()
        {
            yield return null;
            var pen = _game.Mechanics.Spawn("pen", TestKit.At(_game, new Vector3(0f, 0f, 3f), "radius=2.5"));
            _extra.Add(pen);
            Spawn(new Vector3(0f, 0f, 6f), "species=fox;behavior=sleepy");
            _tool = BubblerTool.Attach(_game, _game.LevelRoot);
            string delivered = null;
            _game.Events.Subscribe<CreatureDelivered>(e => delivered = e.Species);

            yield return Shoot();
            var t = 0f;
            while (delivered == null && t < 3f) { t += Time.deltaTime; yield return null; }

            Assert.AreEqual("fox", delivered);
            Assert.AreEqual(0, _tool.Carrying);
        }

        [UnityTest]
        public IEnumerator Escape_devolve_o_bicho_para_casa()
        {
            yield return null;
            var home = new Vector3(3f, 0f, 5f);
            var creature = Spawn(home, "species=frog;behavior=sleepy");
            var escaped = 0;
            _game.Events.Subscribe<CreatureEscaped>(e => escaped++);
            creature.Bubble(_player.Body);
            _player.Teleport(new Vector3(-8f, 0f, 0f), 0f);
            yield return new WaitForSeconds(1f);

            creature.Escape();

            Assert.AreEqual(1, escaped);
            Assert.AreEqual(CreatureState.Free, creature.State);
            Assert.Less(Vector3.Distance(creature.transform.position, home), 0.5f);
        }

        [UnityTest]
        public IEnumerator Bicho_timido_foge_da_crianca()
        {
            yield return null;
            var creature = Spawn(new Vector3(0f, 0f, 3f), "species=bunny;behavior=shy;roam=4");
            var before = Vector3.Distance(creature.transform.position, _player.Body.position);

            yield return new WaitForSeconds(1f);

            Assert.Greater(Vector3.Distance(creature.transform.position, _player.Body.position), before);
        }

        [UnityTest]
        public IEnumerator Bicho_passeador_fica_perto_de_casa_e_no_chao()
        {
            yield return null;
            var home = new Vector3(2f, 0f, 2f);
            var creatures = new[]
            {
                Spawn(home, "species=fox;behavior=wander;roam=4"),
                Spawn(home, "species=fox;behavior=wander;roam=4"),
                Spawn(home, "species=fox;behavior=jumper;roam=4"),
            };

            var t = 0f;
            while (t < 3f)
            {
                t += Time.deltaTime;
                yield return null;
                foreach (var c in creatures)
                {
                    var p = c.transform.position;
                    Assert.LessOrEqual(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(home.x, home.z)), 5f);
                    Assert.Less(Mathf.Abs(p.y), 0.3f);
                }
            }
        }
    }
}
