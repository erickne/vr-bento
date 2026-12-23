using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class ItemsPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            ItemMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            if (_game.LevelRoot != null) Object.Destroy(_game.LevelRoot.gameObject);
            if (_player.Body != null) Object.Destroy(_player.Body.gameObject);
        }

        private GameObject Spawn(string name, Vector3 at, string args = "") =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));

        private static bool Visible(GameObject go) => go.GetComponentsInChildren<Renderer>().Any(r => r.enabled);

        [UnityTest]
        public IEnumerator PowerUp_Jump_DaEfeitoEVoltaDepoisDoRespawn()
        {
            var started = new List<BuffStarted>();
            _game.Events.Subscribe<BuffStarted>(started.Add);
            var item = Spawn("powerup", new Vector3(0f, 0f, 5f), "stat=jump;respawn=0.5");
            Assert.IsTrue(Visible(item));

            _player.Teleport(new Vector3(0f, 0f, 5f), 0f);
            yield return null;
            yield return null;
            Assert.AreEqual(1.4f, _player.Abilities.Multiplier(Stat.Jump), 0.001f);
            Assert.AreEqual(1, started.Count);
            Assert.IsFalse(Visible(item));

            yield return new WaitForSeconds(0.6f);
            yield return null;
            Assert.AreEqual(2, started.Count);
        }

        [UnityTest]
        public IEnumerator Ability_ConcedeUmaVezEOutroIgualNaoAparece()
        {
            var granted = new List<AbilityGranted>();
            _game.Events.Subscribe<AbilityGranted>(granted.Add);
            Spawn("ability", Vector3.zero, "id=double_jump");
            yield return null;
            yield return null;
            Assert.IsTrue(_player.Abilities.Has(Ability.DoubleJump));
            Assert.AreEqual(1, granted.Count);

            var second = Spawn("ability", Vector3.zero, "id=double_jump");
            yield return null;
            Assert.IsFalse(Visible(second));
            Assert.AreEqual(1, granted.Count);
        }

        [UnityTest]
        public IEnumerator Chest_SoAbreComInteragirEUmaVez()
        {
            Spawn("chest", Vector3.zero);
            yield return null;
            yield return null;
            Assert.AreEqual(0, _game.Inventory.Get("nut"));

            _input.Held = new InputFrame { InteractPressed = true };
            yield return null;
            yield return null;
            Assert.AreEqual(8, _game.Inventory.Get("nut"));

            yield return null;
            Assert.AreEqual(8, _game.Inventory.Get("nut"));
        }

        [UnityTest]
        public IEnumerator Workshop_FaltaPorcasAvisaEComPorcasConcede()
        {
            var signals = new List<string>();
            _game.Events.Subscribe<Signal>(s => signals.Add(s.Name));
            _game.Inventory.Set("nut", 4);
            Spawn("workshop", Vector3.zero, "ability=glide;cost=10");
            _input.Held = new InputFrame { InteractPressed = true };
            yield return null;
            yield return null;
            Assert.Contains("workshop_need", signals);
            Assert.AreEqual(4, _game.Inventory.Get("nut"));
            Assert.IsFalse(_player.Abilities.Has(Ability.Glide));

            _game.Inventory.Set("nut", 12);
            yield return null;
            yield return null;
            Assert.AreEqual(2, _game.Inventory.Get("nut"));
            Assert.IsTrue(_player.Abilities.Has(Ability.Glide));
            Assert.Contains("workshop_done", signals);
        }

        [UnityTest]
        public IEnumerator Interactables_AnyNear_FalsoDepoisDeAbrirBau()
        {
            Spawn("chest", Vector3.zero);
            yield return null;
            Assert.IsTrue(Interactables.AnyNear(_game));

            _input.Held = new InputFrame { InteractPressed = true };
            yield return null;
            yield return null;
            _input.Held = default;
            Assert.IsFalse(Interactables.AnyNear(_game));
        }

        [Test]
        public void Register_RegistraOsQuatroNomes()
        {
            var registry = new MechanicRegistry();
            ItemMechanics.Register(registry);
            foreach (var name in new[] { "powerup", "ability", "chest", "workshop" })
                Assert.IsTrue(registry.Has(name), name);
        }
    }
}
