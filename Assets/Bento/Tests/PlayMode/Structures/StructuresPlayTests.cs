using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class StructuresPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input, new Vector3(30f, 0f, 30f));
            StructureMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private GameObject Spawn(string name, Vector3 at, string args = "") =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));

        private static bool Down(Vector3 from, out RaycastHit hit) => Physics.Raycast(from, Vector3.down, out hit, 100f);

        [UnityTest]
        public IEnumerator Deck_TopIsAtPieceHeightAndOnlyInsideFootprint()
        {
            Spawn("deck", new Vector3(0f, 2f, 0f), "w=4;d=4");
            yield return null;
            Assert.IsTrue(Down(new Vector3(0f, 10f, 0f), out var hit));
            Assert.AreEqual(2f, hit.point.y, 0.01f);
            Assert.IsFalse(Down(new Vector3(3f, 10f, 0f), out _));
            Assert.IsFalse(Down(new Vector3(0f, 10f, 3f), out _));
        }

        [UnityTest]
        public IEnumerator House_HasFourWallsAndOpenDoor()
        {
            Spawn("house", Vector3.zero, "w=6;d=6;h=3");
            yield return null;
            // Paredes: leste, oeste, norte e sul (fora da porta) são acertadas por raios vindos de fora.
            Assert.IsTrue(Physics.Raycast(new Vector3(10f, 1f, 0f), Vector3.left, out var east, 20f));
            Assert.AreEqual(3f, east.point.x, 0.01f);
            Assert.IsTrue(Physics.Raycast(new Vector3(-10f, 1f, 0f), Vector3.right, out var west, 20f));
            Assert.AreEqual(-3f, west.point.x, 0.01f);
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 1f, 10f), Vector3.back, out var north, 20f));
            Assert.AreEqual(3f, north.point.z, 0.01f);
            Assert.IsTrue(Physics.Raycast(new Vector3(2.5f, 1f, -10f), Vector3.forward, out var south, 20f));
            Assert.AreEqual(-3f, south.point.z, 0.01f);

            // Pelo meio da porta (sul) o raio atravessa e só para na parede do fundo.
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 1f, -10f), Vector3.forward, out var through, 30f));
            Assert.Greater(through.point.z, 2f);
        }

        [UnityTest]
        public IEnumerator House_RoofHidesWhilePlayerIsInside()
        {
            var house = Spawn("house", Vector3.zero, "w=6;d=6;h=3").GetComponent<House>();
            yield return null; yield return null;
            Assert.IsFalse(house.Inside);
            Assert.IsTrue(house.RoofVisible);

            _player.Teleport(Vector3.zero, 0f);
            var t = 0f;
            while (t < 0.5f && house.RoofVisible) { yield return null; t += Time.deltaTime; }
            Assert.IsTrue(house.Inside);
            Assert.IsFalse(house.RoofVisible);

            _player.Teleport(new Vector3(30f, 0f, 30f), 0f);
            t = 0f;
            while (t < 0.5f && !house.RoofVisible) { yield return null; t += Time.deltaTime; }
            Assert.IsFalse(house.Inside);
            Assert.IsTrue(house.RoofVisible);
        }

        [UnityTest]
        public IEnumerator House_TwoFloorsHaveUpperFloorAndLadder()
        {
            var house = Spawn("house", Vector3.zero, "w=6;d=6;h=3;floors=2");
            yield return null;
            Assert.IsTrue(Down(new Vector3(1f, 20f, 0f), out var hit));
            Assert.AreEqual(3f, hit.point.y, 0.01f);
            Assert.IsNotNull(house.GetComponentInChildren<Ladder>());
        }

        [UnityTest]
        public IEnumerator Tunnel_InsideFollowsPlayer()
        {
            var tunnel = Spawn("tunnel", Vector3.zero, "w=4;d=8;h=3").GetComponent<Tunnel>();
            yield return null; yield return null;
            Assert.IsFalse(tunnel.Inside);

            _player.Teleport(Vector3.zero, 0f);
            yield return null; yield return null;
            Assert.IsTrue(tunnel.Inside);

            _player.Teleport(new Vector3(30f, 0f, 30f), 0f);
            yield return null; yield return null;
            Assert.IsFalse(tunnel.Inside);
        }

        [UnityTest]
        public IEnumerator Ladder_ClimbsToTopAndReleases()
        {
            var ladder = Spawn("ladder", Vector3.zero, "h=4").GetComponent<Ladder>();
            _player.Teleport(new Vector3(0f, 0f, -0.3f), 0f);
            _input.Held.Move = new Vector2(0f, 1f);
            yield return null; yield return null;
            Assert.IsTrue(_player.Held);
            Assert.IsTrue(ladder.Climbing);

            var t = 0f;
            while (t < 2.5f) { yield return null; t += Time.deltaTime; }
            Assert.Greater(_player.Body.position.y, 4f);
            Assert.IsFalse(_player.Held);
            Assert.IsFalse(ladder.Climbing);
        }

        [UnityTest]
        public IEnumerator Ladder_JumpReleasesAtOnce()
        {
            var ladder = Spawn("ladder", Vector3.zero, "h=4").GetComponent<Ladder>();
            _player.Teleport(new Vector3(0f, 0f, -0.3f), 0f);
            _input.Held.Move = new Vector2(0f, 1f);
            var t = 0f;
            while (t < 0.6f) { yield return null; t += Time.deltaTime; }
            Assert.IsTrue(_player.Held);
            Assert.Greater(_player.Body.position.y, 0.5f);

            _input.Held.JumpPressed = true;
            yield return null;
            _input.Held.JumpPressed = false;
            Assert.IsFalse(_player.Held);
            Assert.IsFalse(ladder.Climbing);
            Assert.Less(_player.LastLaunch.z, 0f);
        }
    }
}
