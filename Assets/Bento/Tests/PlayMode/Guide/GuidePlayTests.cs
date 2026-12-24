using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class GuidePlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private GoalGuide _guide;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _);
            BasicMechanics.Register(_game.Mechanics);
            ItemMechanics.Register(_game.Mechanics);
            _guide = GoalGuide.Create(_game, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_guide.gameObject);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private GameObject Spawn(string name, Vector3 at, string args = "") =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));

        private void Step(string goal) =>
            _game.Events.Publish(new MissionStepStarted { Mission = "m", Icon = "nut", Count = 1, Goal = goal });

        [UnityTest]
        public IEnumerator PointsAtTheNearestPieceOfTheGoal()
        {
            Spawn("nut", new Vector3(30f, 0f, 0f));
            var near = Spawn("nut", new Vector3(12f, 0f, 0f));
            Spawn("gear", new Vector3(6f, 0f, 0f));
            Step("collect:nut");
            yield return null;
            yield return null;
            Assert.AreSame(near, _guide.Target.gameObject);
        }

        [UnityTest]
        public IEnumerator NoGoalNoTarget()
        {
            Spawn("nut", new Vector3(12f, 0f, 0f));
            yield return null;
            yield return null;
            Assert.IsNull(_guide.Target);
        }

        [UnityTest]
        public IEnumerator WorkshopWithoutNutsSendsToTheNutsFirst()
        {
            var nut = Spawn("nut", new Vector3(15f, 0f, 0f));
            var shop = Spawn("workshop", new Vector3(25f, 0f, 0f), "ability=double_jump;cost=5");
            Step("ability:double_jump");
            yield return null;
            yield return null;
            Assert.AreEqual("collect:nut", _guide.ActiveGoal);
            Assert.AreSame(nut, _guide.Target.gameObject);

            _game.Inventory.Set("nut", 5);
            yield return new WaitForSeconds(0.6f);
            Assert.AreSame(shop, _guide.Target.gameObject);
        }

        [UnityTest]
        public IEnumerator LevelEndClearsTheTarget()
        {
            Spawn("nut", new Vector3(12f, 0f, 0f));
            Step("collect:nut");
            yield return null;
            yield return null;
            Assert.IsNotNull(_guide.Target);
            _game.Events.Publish(new LevelCompleted { Level = "x" });
            yield return null;
            yield return null;
            Assert.IsNull(_guide.Target);
        }

        [UnityTest]
        public IEnumerator CollectedTargetIsReplacedRightAwayNotAfterTheScan()
        {
            var far = Spawn("nut", new Vector3(30f, 0f, 0f));
            var near = Spawn("nut", new Vector3(12f, 0f, 0f));
            Step("collect:nut");
            yield return null; yield return null;
            Assert.AreSame(near, _guide.Target.gameObject);
            Object.Destroy(near);
            yield return null; yield return null;
            Assert.AreSame(far, _guide.Target.gameObject, "a seta não espera a próxima volta para achar outra");
            Assert.IsTrue(_guide.BeaconShown);
        }

        [UnityTest]
        public IEnumerator NobodyAnswersPointsAtTheNextCheckpoint()
        {
            var flag = Spawn("checkpoint", new Vector3(20f, 0f, 0f), "id=a");
            Step("signal:ninguem");
            yield return null; yield return null;
            Assert.AreSame(flag, _guide.Target.gameObject);
            Assert.IsTrue(_guide.UsingFallback);
            Assert.IsTrue(_guide.BeaconShown);
            Assert.IsTrue(_guide.CompassShown);
        }

        [UnityTest]
        public IEnumerator WithoutCheckpointPointsAtAZone()
        {
            var exit = Spawn("zone", new Vector3(0f, 0f, 25f), "id=nave;radius=2");
            Step("signal:ninguem");
            yield return null; yield return null;
            Assert.AreSame(exit, _guide.Target.gameObject);
            Assert.IsTrue(_guide.BeaconShown);
        }

        [UnityTest]
        public IEnumerator FarAwayTargetStillShowsBothArrows()
        {
            Spawn("nut", new Vector3(400f, 30f, -250f));
            Step("collect:nut");
            yield return null; yield return null;
            Assert.IsNotNull(_guide.Target);
            Assert.IsTrue(_guide.BeaconShown);
            Assert.IsTrue(_guide.CompassShown);
        }

        [UnityTest]
        public IEnumerator RespawnAndNextMissionKeepTheArrow()
        {
            Spawn("nut", new Vector3(12f, 0f, 0f));
            var flag = Spawn("checkpoint", new Vector3(-15f, 0f, 0f), "id=b");
            Step("collect:nut");
            yield return null; yield return null;
            _player.Teleport(new Vector3(5f, 0f, 5f), 0f);
            _player.Respawn();
            yield return null; yield return null;
            Assert.IsTrue(_guide.BeaconShown, "depois de voltar ao ponto seguro");

            _game.Events.Publish(new MissionCompleted { Mission = "m" });
            Step("checkpoint:*");
            yield return null; yield return null;
            Assert.AreSame(flag, _guide.Target.gameObject, "entre missões");
            Assert.IsTrue(_guide.BeaconShown);
        }

        [UnityTest]
        public IEnumerator FirstPersonAndGogglesShowTheArrows()
        {
            var rig = (FakeCamera)_game.Camera;
            rig.FirstPerson = true;
            Spawn("nut", new Vector3(12f, 0f, 0f));
            Step("collect:nut");
            yield return null; yield return null;
            Assert.IsTrue(_guide.BeaconShown);
            Assert.IsTrue(_guide.CompassShown);
            rig.Goggles = true;
            yield return null;
            Assert.IsTrue(_guide.BeaconShown);
            Assert.IsTrue(_guide.CompassShown);
        }
    }
}
