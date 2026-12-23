using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Testes do corpo da criança com física de verdade.</summary>
    public class PlayerMotorPlayTests
    {
        private GameContext _game;
        private FakePlayer _fake;
        private ScriptedInput _input;
        private GameObject _floor;
        private PlayerMotor _motor;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _fake, out _input);
            _floor = TestKit.Floor();
            _motor = PlayerMotor.Create(_game, _game.LevelRoot);
            _motor.Teleport(new Vector3(0f, 0.05f, 0f), 0f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_motor.Body.gameObject);
            Object.Destroy(_fake.Body.gameObject);
            Object.Destroy(_floor);
            Object.Destroy(_game.LevelRoot.gameObject);
        }

        private IEnumerator Settle()
        {
            for (var i = 0; i < 10; i++) yield return null;
        }

        private IEnumerator WaitSeconds(float seconds)
        {
            var end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }

        [UnityTest]
        public IEnumerator WalkingForwardForOneSecondMovesAbout3Meters()
        {
            yield return Settle();
            var start = _motor.Body.position.z;
            _input.Held.Move = Vector2.up;
            yield return WaitSeconds(1f);
            _input.Held.Move = Vector2.zero;
            var moved = _motor.Body.position.z - start;
            Assert.That(moved, Is.InRange(2.5f, 3.6f));
        }

        [UnityTest]
        public IEnumerator JumpPublishesJumpedThenLandedAndEndsGrounded()
        {
            yield return Settle();
            var order = new System.Collections.Generic.List<string>();
            _game.Events.Subscribe<PlayerJumped>(_ => order.Add("jump"));
            _game.Events.Subscribe<PlayerLanded>(_ => order.Add("land"));

            _input.Held.JumpPressed = true;
            _input.Held.JumpHeld = true;
            yield return null;
            _input.Held.JumpPressed = false;
            yield return WaitSeconds(0.1f);
            _input.Held.JumpHeld = false;
            yield return WaitSeconds(2f);

            Assert.AreEqual(new[] { "jump", "land" }, order.ToArray());
            Assert.IsTrue(_motor.Grounded);
        }

        [UnityTest]
        public IEnumerator RespawnReturnsToPointAndPublishesEvent()
        {
            yield return Settle();
            var respawned = 0;
            _game.Events.Subscribe<PlayerRespawned>(_ => respawned++);
            _motor.Teleport(new Vector3(5f, 0.05f, 5f), 0f);
            _motor.Respawn();
            Assert.AreEqual(1, respawned);
            Assert.AreEqual(0f, _motor.Body.position.x, 0.01f);
            Assert.AreEqual(0f, _motor.Body.position.z, 0.01f);
        }

        [UnityTest]
        public IEnumerator LaunchUpwardRisesMoreThan2AndAHalfMeters()
        {
            yield return Settle();
            var start = _motor.Body.position.y;
            var peak = start;
            _motor.Launch(Vector3.up * 12f);
            var end = Time.time + 2f;
            while (Time.time < end)
            {
                yield return null;
                peak = Mathf.Max(peak, _motor.Body.position.y);
            }
            Assert.Greater(peak - start, 2.5f);
        }
    }
}
