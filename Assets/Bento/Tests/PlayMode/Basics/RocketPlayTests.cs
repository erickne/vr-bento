using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class RocketPlayTests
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

        private Rocket Spawn(string args) =>
            _game.Mechanics.Spawn("rocket", TestKit.At(_game, new Vector3(20f, 0f, 20f), args)).GetComponent<Rocket>();

        [UnityTest]
        public IEnumerator Rocket_TakesOffWhenTheLevelEnds()
        {
            var rocket = Spawn("launch=true");
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(rocket.Launched);
            _game.Events.Publish(new LevelCompleted { Level = "x" });
            yield return new WaitForSeconds(2.5f);
            Assert.IsTrue(rocket.Launched);
            Assert.Greater(rocket.Climbed, 2f);
        }

        [UnityTest]
        public IEnumerator Rocket_CrashedOneStaysPut()
        {
            var rocket = Spawn("tilt=75");
            _game.Events.Publish(new LevelCompleted { Level = "x" });
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(rocket.Launched);
            Assert.AreEqual(0f, rocket.Climbed, 0.001f);
        }
    }
}
