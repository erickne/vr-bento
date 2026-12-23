using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Testes de quadro das câmeras de terceira e primeira pessoa e do diretor.</summary>
    public class CameraPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _floor;
        private GameObject _extra;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _floor = TestKit.Floor();
        }

        [TearDown]
        public void TearDown()
        {
            if (_extra != null) Object.Destroy(_extra);
            Object.Destroy(_floor);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private ThirdPersonCamera ThirdPerson()
        {
            var root = new GameObject("CamRoot");
            _extra = root;
            var cam = ThirdPersonCamera.Create(_game, root.transform);
            _game.Camera = cam;
            cam.Follow(_player);
            cam.Snap();
            return cam;
        }

        [UnityTest]
        public IEnumerator CameraThirdPersonStartsBehindAndAbove()
        {
            var cam = ThirdPerson();
            yield return null;
            var d = Vector3.Distance(cam.transform.position, _player.Center);
            Assert.That(d, Is.InRange(5f, 8f));
            Assert.Greater(cam.transform.position.y, _player.Center.y);
            Assert.IsFalse(cam.FirstPerson);
        }

        [UnityTest]
        public IEnumerator CameraThirdPersonFollowsTeleport()
        {
            var cam = ThirdPerson();
            yield return null;
            _player.Teleport(new Vector3(10f, 0f, 0f), 0f);
            yield return new WaitForSeconds(1f);
            Assert.That(Vector3.Distance(cam.transform.position, _player.Center), Is.InRange(5f, 8f));
        }

        [UnityTest]
        public IEnumerator CameraThirdPersonStopsBeforeWall()
        {
            var cam = ThirdPerson();
            var back = cam.transform.position - _player.Center;
            var wallPos = _player.Center + back.normalized * 3f;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = wallPos;
            wall.transform.localScale = new Vector3(20f, 20f, 0.5f);
            wall.transform.rotation = Quaternion.LookRotation(new Vector3(back.x, 0f, back.z));
            // O colisor novo só entra nas consultas depois de sincronizar os transforms.
            Physics.SyncTransforms();
            cam.Snap();
            yield return null;
            var d = Vector3.Distance(cam.transform.position, _player.Center);
            Object.Destroy(wall);
            Assert.Less(d, 3f);
        }

        [UnityTest]
        public IEnumerator CameraLookTurnsPlanarForward()
        {
            var cam = ThirdPerson();
            yield return null;
            var before = cam.PlanarForward;
            _input.Held.Look = new Vector2(90f, 0f);
            yield return new WaitForSeconds(1f);
            _input.Held.Look = Vector2.zero;
            Assert.That(Mathf.Abs(Vector3.SignedAngle(before, cam.PlanarForward, Vector3.up)), Is.InRange(70f, 110f));
        }

        [UnityTest]
        public IEnumerator CameraFirstPersonAimsFromHeadHeight()
        {
            var root = new GameObject("CamRoot");
            _extra = root;
            var cam = FirstPersonCamera.Create(_game, root.transform);
            cam.Follow(_player);
            cam.Snap();
            yield return null;
            Assert.IsTrue(cam.FirstPerson);
            Assert.That(cam.AimOrigin.y - _player.Body.position.y, Is.InRange(0.9f, 1.2f));
        }

        [UnityTest]
        public IEnumerator CameraDirectorSwitchKeepsOneCamera()
        {
            var root = new GameObject("CamRoot");
            _extra = root;
            var director = CameraDirector.Create(_game, root.transform);
            yield return null;
            Assert.IsInstanceOf<ThirdPersonCamera>(_game.Camera);
            director.Switch(ViewMode.Goggles);
            yield return null;
            Assert.IsInstanceOf<FirstPersonCamera>(_game.Camera);
            Assert.AreEqual(1, director.GetComponentsInChildren<Camera>().Length);
            director.Switch(ViewMode.Screen);
            yield return null;
            Assert.IsInstanceOf<ThirdPersonCamera>(_game.Camera);
            Assert.AreEqual(1, director.GetComponentsInChildren<Camera>().Length);
        }
    }
}
