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
    public class MoversPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _);
            BasicMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private GameObject Spawn(string name, Vector3 at, string args = "") =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));

        private static IEnumerator Wait(float seconds)
        {
            var t = 0f;
            while (t < seconds) { yield return null; t += Time.deltaTime; }
        }

        [UnityTest]
        public IEnumerator Platform_GoesAndComesBack()
        {
            _player.Teleport(new Vector3(0f, 0f, 30f), 0f);
            var go = Spawn("platform", Vector3.zero, "dx=4;seconds=1;wait=0.2");
            yield return Wait(1.1f);
            Assert.Greater(go.transform.position.x, 3.5f);
            yield return Wait(1.4f);
            Assert.Less(go.transform.position.x, 0.5f);
        }

        [UnityTest]
        public IEnumerator Platform_CarriesPlayerStandingOnIt()
        {
            var go = Spawn("platform", Vector3.zero, "dx=4;seconds=1;wait=0.2");
            _player.Teleport(Vector3.zero, 0f);
            yield return Wait(0.8f);
            Assert.Greater(_player.Body.position.x, 1.5f);
            Assert.IsTrue(go.GetComponent<MovingPlatform>().Carrying);
        }

        [UnityTest]
        public IEnumerator Platform_WaitsForSignal()
        {
            _player.Teleport(new Vector3(0f, 0f, 30f), 0f);
            var go = Spawn("platform", Vector3.zero, "dx=4;seconds=1;signal=go");
            yield return Wait(0.5f);
            Assert.AreEqual(0f, go.transform.position.x, 0.001f);
            Assert.IsFalse(go.GetComponent<MovingPlatform>().Running);

            _game.Events.Publish(new Signal { Name = "go" });
            yield return Wait(0.5f);
            Assert.Greater(go.transform.position.x, 0.5f);
            Assert.IsTrue(go.GetComponent<MovingPlatform>().Running);
        }

        [UnityTest]
        public IEnumerator Plate_PublishesSignalOnlyOnce()
        {
            var count = 0;
            _game.Events.Subscribe<Signal>(s => { if (s.Name == "x") count++; });
            _player.Teleport(new Vector3(10f, 0f, 0f), 0f);
            var go = Spawn("plate", Vector3.zero, "signal=x");
            var plate = go.GetComponent<PressurePlate>();
            yield return Wait(0.3f);
            Assert.IsFalse(plate.Pressed);
            Assert.AreEqual(0, count);

            _player.Teleport(Vector3.zero, 0f);
            yield return Wait(0.5f);
            Assert.IsTrue(plate.Pressed);
            Assert.AreEqual(1, count);
        }

        [UnityTest]
        public IEnumerator Bridge_OpensOnSignal()
        {
            _player.Teleport(new Vector3(10f, 0f, 0f), 0f);
            var go = Spawn("bridge", Vector3.zero, "signal=b;length=4");
            var bridge = go.GetComponent<Bridge>();
            yield return null;
            Assert.IsFalse(bridge.Open);
            Assert.IsNull(EnabledBox(go));

            _game.Events.Publish(new Signal { Name = "b" });
            yield return Wait(1f);
            Assert.IsTrue(bridge.Open);
            Assert.IsNotNull(EnabledBox(go));
        }

        private static BoxCollider EnabledBox(GameObject go)
        {
            foreach (var box in go.GetComponentsInChildren<BoxCollider>()) if (box.enabled) return box;
            return null;
        }

        [UnityTest]
        public IEnumerator Plate_AnswersGoalUntilPressed()
        {
            _player.Teleport(new Vector3(10f, 0f, 0f), 0f);
            var plate = Spawn("plate", Vector3.zero, "signal=x").GetComponent<PressurePlate>();
            yield return null;
            Assert.IsTrue(plate.Answers("signal:x"));
            Assert.IsFalse(plate.Answers("signal:y"));

            _player.Teleport(Vector3.zero, 0f);
            yield return Wait(0.2f);
            Assert.IsTrue(plate.Pressed);
            Assert.IsFalse(plate.Answers("signal:x"));
        }
    }
}
