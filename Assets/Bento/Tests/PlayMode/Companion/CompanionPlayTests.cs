using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>O Bipe: segue a criança e mostra o balão certo para cada evento.</summary>
    public class CompanionPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private FakeCamera _camera;
        private Bipe _bipe;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _);
            _camera = (FakeCamera)_game.Camera;
            _bipe = Bipe.Attach(_game, _game.LevelRoot);
        }

        [TearDown]
        public void TearDown()
        {
            if (_bipe != null) Object.Destroy(_bipe.gameObject);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private float DistanceToChild() => Vector3.Distance(_bipe.transform.position, _player.Center);

        [UnityTest]
        public IEnumerator FollowsChildAndCatchesUpAfterTeleport()
        {
            yield return new WaitForSeconds(1.5f);
            Assert.That(DistanceToChild(), Is.InRange(1f, 2.5f));
            _player.Teleport(new Vector3(12f, 0f, 0f), 0f);
            yield return new WaitForSeconds(2f);
            Assert.That(DistanceToChild(), Is.InRange(1f, 2.5f));
        }

        [UnityTest]
        public IEnumerator StepStartedShowsIcon()
        {
            _game.Events.Publish(new MissionStepStarted { Mission = "m", Step = 0, Icon = "nut", Count = 3 });
            yield return null;
            Assert.IsTrue(_bipe.BalloonVisible);
            Assert.AreEqual("nut", _bipe.BalloonIcon);
        }

        [UnityTest]
        public IEnumerator ProgressMakesBipeSpin()
        {
            var before = _bipe.Spins;
            _game.Events.Publish(new MissionProgressed { Mission = "m", Step = 0, Done = 1, Count = 3 });
            yield return null;
            Assert.Greater(_bipe.Spins, before);
        }

        [UnityTest]
        public IEnumerator CompletedShowsStar()
        {
            _game.Events.Publish(new MissionStepStarted { Mission = "m", Step = 0, Icon = "nut", Count = 1 });
            yield return null;
            _game.Events.Publish(new MissionCompleted { Mission = "m" });
            yield return null;
            Assert.AreEqual("star", _bipe.BalloonIcon);
        }

        [UnityTest]
        public IEnumerator WorkshopNeedShowsNut()
        {
            _game.Events.Publish(new Signal { Name = "workshop_need" });
            yield return null;
            Assert.AreEqual("nut", _bipe.BalloonIcon);
        }

        [UnityTest]
        public IEnumerator FirstPersonPutsBipeAhead()
        {
            _camera.FirstPerson = true;
            _camera.PlanarForward = Vector3.right;
            yield return new WaitForSeconds(1.5f);
            var to = (_bipe.transform.position - _player.Body.position).normalized;
            Assert.Greater(Vector3.Dot(to, _camera.PlanarForward), 0.5f);
        }
    }
}
