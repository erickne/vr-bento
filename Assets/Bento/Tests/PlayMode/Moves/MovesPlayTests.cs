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
    /// <summary>Peças que pedem os movimentos (caixa, laje rachada, botão pesado) e o corpo de verdade fazendo a barrigada.</summary>
    public class MovesPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private readonly List<GameObject> _extra = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            MoveMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
        }

        private T Spawn<T>(string name, Vector3 at, string args = "") where T : Component =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args)).GetComponent<T>();

        private void Move(string kind, Vector3 at, float power = 1f) =>
            _game.Events.Publish(new ActionMove { Kind = kind, Position = at, Power = power });

        [UnityTest]
        public IEnumerator Crate_BreaksWithPoundNearAndDropsNuts()
        {
            var crate = Spawn<Crate>("crate", Vector3.zero);
            var collected = new List<Collected>();
            _game.Events.Subscribe<Collected>(c => collected.Add(c));
            yield return null;

            Move("pound", new Vector3(6f, 0f, 0f));
            Assert.IsFalse(crate.Broken, "longe não quebra");
            Move("roll", new Vector3(0.5f, 0f, 0f));
            Assert.IsFalse(crate.Broken, "rolar não quebra");

            Move("pound", new Vector3(1.2f, 0f, 0f));
            Assert.IsTrue(crate.Broken);
            Assert.AreEqual(1, collected.Count);
            Assert.AreEqual("nut", collected[0].Kind);
            Assert.AreEqual(3, collected[0].Amount);
            Assert.AreEqual(3, _game.Inventory.Get("nut"));
            Assert.IsFalse(crate.GetComponent<BoxCollider>().enabled);

            Move("pound", Vector3.zero);
            Assert.AreEqual(1, collected.Count, "quebra uma vez só");
        }

        [UnityTest]
        public IEnumerator Crate_BreaksWithDashAndHonoursDropArguments()
        {
            var crate = Spawn<Crate>("crate", Vector3.zero, "drop=gear;amount=2");
            yield return null;
            Move("dash", new Vector3(0f, 0.5f, 1.5f));
            Assert.IsTrue(crate.Broken);
            Assert.AreEqual(2, _game.Inventory.Get("gear"));
        }

        [UnityTest]
        public IEnumerator Cracked_IgnoresDashAndBreaksWithPoundOnTop()
        {
            var floor = Spawn<CrackedFloor>("cracked", Vector3.zero, "w=3;d=3");
            yield return null;
            Move("dash", Vector3.zero);
            Assert.IsFalse(floor.Broken);
            Move("pound", new Vector3(8f, 0f, 0f));
            Assert.IsFalse(floor.Broken, "barrigada fora da laje");
            Move("pound", new Vector3(0.5f, 0f, -0.5f));
            Assert.IsTrue(floor.Broken);
            Assert.IsFalse(floor.GetComponent<BoxCollider>().enabled);
        }

        [UnityTest]
        public IEnumerator Heavy_PublishesSignalOnlyOnce()
        {
            var button = Spawn<HeavyButton>("heavy", Vector3.zero, "signal=porta");
            var signals = new List<string>();
            _game.Events.Subscribe<Signal>(s => signals.Add(s.Name));
            yield return null;
            Assert.IsTrue(button.Answers("signal:porta"));

            Move("dash", Vector3.zero);
            Move("pound", new Vector3(4f, 0f, 0f));
            Assert.IsFalse(button.Pressed);
            Assert.AreEqual(0, signals.Count);

            Move("pound", new Vector3(0.4f, 0f, 0f));
            Move("pound", Vector3.zero);
            Assert.IsTrue(button.Pressed);
            Assert.AreEqual(new[] { "porta" }, signals.ToArray());
            Assert.IsFalse(button.Answers("signal:porta"));
        }

        [UnityTest]
        public IEnumerator RealMotor_JumpThenActionPublishesPoundOnLanding()
        {
            var floor = TestKit.Floor();
            _extra.Add(floor);
            var motor = PlayerMotor.Create(_game, _game.LevelRoot);
            motor.Teleport(new Vector3(0f, 0.05f, 0f), 0f);
            for (var i = 0; i < 10; i++) yield return null;

            var moves = new List<ActionMove>();
            _game.Events.Subscribe<ActionMove>(m => moves.Add(m));

            _input.Held.JumpPressed = true;
            _input.Held.JumpHeld = true;
            yield return null;
            _input.Held.JumpPressed = false;
            var end = Time.time + 0.2f;
            while (Time.time < end) yield return null;

            _input.Held.JumpHeld = false;
            _input.Held.ActionPressed = true;
            yield return null;
            _input.Held.ActionPressed = false;

            end = Time.time + 3f;
            while (moves.Count == 0 && Time.time < end) yield return null;

            Assert.AreEqual(1, moves.Count);
            Assert.AreEqual("pound", moves[0].Kind);
            Assert.AreEqual(1f, moves[0].Power);
            Assert.IsTrue(motor.Grounded);
            Object.Destroy(motor.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator RealMotor_RollShrinksTheBodyAndStandsUpAfterwards()
        {
            var floor = TestKit.Floor();
            _extra.Add(floor);
            var motor = PlayerMotor.Create(_game, _game.LevelRoot);
            motor.Teleport(new Vector3(0f, 0.05f, 0f), 0f);
            for (var i = 0; i < 10; i++) yield return null;
            var controller = motor.GetComponent<CharacterController>();
            var rolled = 0;
            _game.Events.Subscribe<ActionMove>(m => { if (m.Kind == "roll") rolled++; });

            var startZ = motor.Body.position.z;
            _input.Held.ActionPressed = true;
            yield return null;
            _input.Held.ActionPressed = false;
            Assert.AreEqual(1, rolled);
            Assert.AreEqual(0.6f, controller.height, 0.01f);

            var end = Time.time + 1f;
            while (Time.time < end) yield return null;
            Assert.AreEqual(1.2f, controller.height, 0.01f);
            Assert.AreEqual(2.5f, motor.Body.position.z - startZ, 0.5f);
            Object.Destroy(motor.Body.gameObject);
        }
    }
}
