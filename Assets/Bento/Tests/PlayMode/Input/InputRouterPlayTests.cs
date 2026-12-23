using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Testes do roteador de comandos com duas fontes de mentira.</summary>
    public class InputRouterPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _a, _b, _unused;
        private InputRouter _router;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _unused, Vector3.zero);
            _a = new ScriptedInput { Device = InputDeviceKind.Touch };
            _b = new ScriptedInput { Device = InputDeviceKind.Keyboard };
            _router = InputRouter.Create(_game, _game.LevelRoot, _a, _b);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_router.gameObject);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator IdleUsesFirstSource()
        {
            _a.Held = new InputFrame();
            yield return null;
            Assert.AreEqual(InputDeviceKind.Touch, _router.Device);
            Assert.AreSame(_router, _game.Input);
            Assert.AreEqual(Vector2.zero, _router.Frame.Move);
        }

        [UnityTest]
        public IEnumerator ActivityOnSecondSwitchesAndPublishesOnce()
        {
            int changes = 0;
            InputDeviceKind last = InputDeviceKind.Touch;
            using var sub = _game.Events.Subscribe<InputDeviceChanged>(e => { changes++; last = e.Device; });
            _b.Held = new InputFrame { Move = Vector2.right };
            yield return null;
            yield return null;
            yield return null;
            Assert.AreEqual(InputDeviceKind.Keyboard, _router.Device);
            Assert.AreEqual(1, changes);
            Assert.AreEqual(InputDeviceKind.Keyboard, last);
            Assert.AreEqual(Vector2.right, _router.Frame.Move);
        }

        [UnityTest]
        public IEnumerator JumpPressedOfActiveSourceReachesFrameSameFrame()
        {
            _b.Held = new InputFrame { JumpPressed = true };
            yield return null;
            Assert.IsTrue(_router.Frame.JumpPressed);
            Assert.AreEqual(InputDeviceKind.Keyboard, _router.Device);
        }
    }
}
