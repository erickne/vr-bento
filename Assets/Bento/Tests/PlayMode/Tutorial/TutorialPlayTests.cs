using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>O tutorial sem texto: passos em ordem, cada um termina quando a criança faz a coisa.</summary>
    public class TutorialPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;
        private GameObject _camGo;
        private TutorialCoach _coach;
        private int _completed;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _camGo = new GameObject("TutorialCam");
            _camGo.AddComponent<Camera>();
            ((FakeCamera)_game.Camera).Camera = _camGo.GetComponent<Camera>();
            _root = new GameObject("TutorialTestRoot");
            _coach = TutorialCoach.Create(_game, _root.transform);
            _completed = 0;
            _coach.Completed += () => _completed++;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_camGo);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private IEnumerator Walk(float meters)
        {
            _player.Body.position += Vector3.forward * meters;
            yield return null;
        }

        private IEnumerator PressJump()
        {
            _input.Held.JumpPressed = true;
            yield return null;
            _input.Held.JumpPressed = false;
            yield return null;
        }

        private IEnumerator ToStep(int step)
        {
            _coach.Begin();
            yield return null;
            if (step > 0) { yield return Walk(1.5f); yield return Walk(1.6f); }
            if (step > 1) yield return PressJump();
            if (step > 2) { _camGo.transform.rotation = Quaternion.Euler(0f, 45f, 0f); yield return null; yield return null; }
            if (step > 3) { _game.Events.Publish(new ActionMove { Kind = "belly" }); yield return null; }
            Assert.AreEqual(step, _coach.StepIndex);
        }

        [UnityTest]
        public IEnumerator StaysIdleUntilBegin()
        {
            yield return Walk(5f);
            Assert.IsFalse(_coach.Running);
            _coach.Begin();
            yield return null;
            Assert.IsTrue(_coach.Running);
            Assert.AreEqual(0, _coach.StepIndex);
        }

        [UnityTest]
        public IEnumerator WalkingThreeMetersMovesToJump()
        {
            _coach.Begin();
            yield return null;
            yield return Walk(1.5f);
            Assert.AreEqual(0, _coach.StepIndex);
            yield return Walk(1.6f);
            Assert.AreEqual(1, _coach.StepIndex);
        }

        [UnityTest]
        public IEnumerator JumpMovesToLookAndEarlyJumpDoesNot()
        {
            _coach.Begin();
            yield return null;
            yield return PressJump();
            _game.Events.Publish(new PlayerJumped());
            yield return null;
            Assert.AreEqual(0, _coach.StepIndex, "pulo antes da hora não conta");
            yield return Walk(1.6f);
            yield return Walk(1.6f);
            Assert.AreEqual(1, _coach.StepIndex);
            _game.Events.Publish(new PlayerJumped());
            yield return null;
            Assert.AreEqual(2, _coach.StepIndex);
        }

        [UnityTest]
        public IEnumerator CameraTurnMovesToAction()
        {
            yield return ToStep(2);
            _camGo.transform.rotation = Quaternion.Euler(0f, 20f, 0f);
            yield return null;
            Assert.AreEqual(2, _coach.StepIndex);
            _camGo.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            yield return null;
            Assert.AreEqual(3, _coach.StepIndex);
        }

        [UnityTest]
        public IEnumerator ActionMoveOnlyCountsAtItsStep()
        {
            _coach.Begin();
            yield return null;
            _game.Events.Publish(new ActionMove { Kind = "belly" });
            yield return null;
            Assert.AreEqual(0, _coach.StepIndex);
            yield return ToStep(3);
            _game.Events.Publish(new ActionMove { Kind = "belly" });
            yield return null;
            Assert.AreEqual(4, _coach.StepIndex);
        }

        [UnityTest]
        public IEnumerator LastStepFinishesAndCompletesOnce()
        {
            yield return ToStep(4);
            _input.Held.InteractPressed = true;
            yield return null;
            _input.Held.InteractPressed = false;
            yield return null;
            Assert.IsTrue(_coach.Finished);
            Assert.IsFalse(_coach.Running);
            Assert.AreEqual(1, _completed);
            _coach.Skip();
            yield return null;
            Assert.AreEqual(1, _completed);
        }

        [UnityTest]
        public IEnumerator SkipFinishesAtOnce()
        {
            _coach.Begin();
            yield return null;
            _coach.Skip();
            Assert.IsTrue(_coach.Finished);
            Assert.AreEqual(1, _completed);
        }

        [UnityTest]
        public IEnumerator HintHidesThenReturns()
        {
            _coach.HideAfterSeconds = 0.3f;
            _coach.ReturnAfterSeconds = 0.3f;
            _coach.Begin();
            yield return null;
            Assert.IsTrue(_coach.HintVisible);
            yield return new WaitForSeconds(0.45f);
            Assert.IsFalse(_coach.HintVisible);
            Assert.IsTrue(_coach.Running, "esconder a dica não trava nem termina o tutorial");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(_coach.HintVisible);
            Assert.AreEqual(0, _coach.StepIndex);
        }

        [UnityTest]
        public IEnumerator TouchShowsHandAndOthersShowIcon()
        {
            _input.Device = InputDeviceKind.Touch;
            _coach.Begin();
            yield return null;
            Assert.IsTrue(_coach.TouchHints);
            _input.Device = InputDeviceKind.Keyboard;
            yield return null;
            Assert.IsFalse(_coach.TouchHints);
            Assert.IsTrue(_coach.HintVisible);
        }
    }
}
