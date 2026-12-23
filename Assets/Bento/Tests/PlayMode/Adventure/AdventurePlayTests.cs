using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class AdventurePlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            AdventureMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private GameObject Spawn(string name, Vector3 at, string args = "") =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));

        [UnityTest]
        public IEnumerator Zipline_CarriesPlayerToTheEndAndLaunches()
        {
            var go = Spawn("zipline", Vector3.zero, "dx=8;dy=-2;speed=8");
            var zip = go.GetComponent<Zipline>();
            yield return null; yield return null;
            Assert.IsTrue(zip.Riding);
            Assert.IsTrue(_player.Held);

            yield return new WaitForSeconds(2f);
            Assert.IsFalse(_player.Held);
            Assert.IsFalse(zip.Riding);
            Assert.Less(Mathf.Abs(_player.Body.position.x - 8f), 1.5f);
            Assert.Greater(_player.LastLaunch.sqrMagnitude, 0.1f);
        }

        [UnityTest]
        public IEnumerator Zipline_JumpReleasesInTheMiddle()
        {
            var go = Spawn("zipline", Vector3.zero, "dx=8;dy=-2;speed=4");
            var zip = go.GetComponent<Zipline>();
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(_player.Held);
            Assert.IsTrue(zip.Riding);
            Assert.Less(zip.Progress, 1f);

            _input.Held.JumpPressed = true;
            yield return null;
            _input.Held.JumpPressed = false;
            yield return null;
            Assert.IsFalse(_player.Held);
            Assert.IsFalse(zip.Riding);
            Assert.Less(_player.Body.position.x, 7f);
        }

        [UnityTest]
        public IEnumerator RopeBridge_GapsRemovePlanks()
        {
            var go = Spawn("ropebridge", Vector3.zero, "length=8;gaps=2,3");
            var bridge = go.GetComponent<RopeBridge>();
            yield return null;
            Physics.SyncTransforms();
            Assert.AreEqual(10 - 2, bridge.PlankCount);

            // Tábua 0 existe (z centrado em 0,4); tábuas 2 e 3 faltam (z em 2,0 e 2,8).
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 2f, 0.4f), Vector3.down, 5f));
            Assert.IsFalse(Physics.Raycast(new Vector3(0f, 2f, 2.0f), Vector3.down, 5f));
            Assert.IsFalse(Physics.Raycast(new Vector3(0f, 2f, 2.8f), Vector3.down, 5f));
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 2f, 3.6f), Vector3.down, 5f));
        }

        [UnityTest]
        public IEnumerator Stumps_RiseStepsUp()
        {
            var go = Spawn("stumps", new Vector3(0f, 10f, 0f), "count=4;rise=0.5");
            yield return null;
            var colliders = go.GetComponentsInChildren<Collider>();
            Assert.AreEqual(4, colliders.Length);
            var first = colliders[0].bounds.max.y;
            var last = colliders[3].bounds.max.y;
            Assert.AreEqual(10f, first, 0.05f);
            Assert.AreEqual(1.5f, last - first, 0.05f);
        }

        [UnityTest]
        public IEnumerator Swing_GrabsInTheAirAndJumpReleasesUpward()
        {
            var go = Spawn("swing", new Vector3(0f, 10f, 0f), "length=4");
            var swing = go.GetComponent<SwingRope>();
            _player.Grounded = false;
            _player.Teleport(swing.TipPosition - Vector3.up * 0.6f, 0f);
            yield return null; yield return null;
            Assert.IsTrue(swing.Holding);
            Assert.IsTrue(_player.Held);

            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(swing.Holding);
            _input.Held.JumpPressed = true;
            yield return null;
            _input.Held.JumpPressed = false;
            yield return null;
            Assert.IsFalse(swing.Holding);
            Assert.IsFalse(_player.Held);
            Assert.Greater(_player.LastLaunch.y, 0f);
        }

        [UnityTest]
        public IEnumerator Swing_DestroyingWhileHoldingFreesPlayer()
        {
            var go = Spawn("swing", new Vector3(0f, 10f, 0f), "length=4");
            var swing = go.GetComponent<SwingRope>();
            _player.Grounded = false;
            _player.Teleport(swing.TipPosition - Vector3.up * 0.6f, 0f);
            yield return null; yield return null;
            Assert.IsTrue(_player.Held);
            Object.Destroy(go);
            yield return null;
            Assert.IsFalse(_player.Held);
        }

        [UnityTest]
        public IEnumerator Zipline_DestroyingWhileRidingFreesPlayer()
        {
            var go = Spawn("zipline", Vector3.zero);
            yield return null; yield return null;
            Assert.IsTrue(_player.Held);
            Object.Destroy(go);
            yield return null;
            Assert.IsFalse(_player.Held);
        }
    }
}
