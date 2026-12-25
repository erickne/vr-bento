using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Pausa nova: sair pede confirmação, recomeçar avisa sem perder coração, som e música ligam e desligam, joystick navega.</summary>
    public class Hud109PausaPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;
        private PauseMenu _menu;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _root = new GameObject("Hud109Root");
            _menu = PauseMenu.Create(_game, _root.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private IEnumerator Press(System.Action<bool> set)
        {
            set(true); yield return null; yield return null; set(false); yield return null;
        }

        [Test]
        public void ExitAsksFirstAndOnlyYesLeaves()
        {
            var homes = 0;
            _menu.HomeRequested += () => homes++;
            _menu.Open();
            _menu.ExitButton.onClick.Invoke();
            Assert.IsTrue(_menu.ConfirmShown);
            Assert.AreEqual(0, homes);
            _menu.HomeButton.onClick.Invoke();
            Assert.AreEqual(1, homes);
        }

        [Test]
        public void RestartClosesAndAnnouncesWithoutHome()
        {
            var restarts = 0; var homes = 0;
            _menu.RestartRequested += () => restarts++;
            _menu.HomeRequested += () => homes++;
            _menu.Open();
            _menu.RestartButton.onClick.Invoke();
            Assert.AreEqual(1, restarts);
            Assert.AreEqual(0, homes);
            Assert.IsFalse(_menu.IsOpen);
            Assert.IsFalse(_player.Frozen);
        }

        [Test]
        public void SoundAndMusicTogglesFlipAndAnnounce()
        {
            bool? sound = null, music = null;
            _menu.SoundToggled += on => sound = on;
            _menu.MusicToggled += on => music = on;
            _menu.Open();
            _menu.SoundButton.onClick.Invoke();
            _menu.MusicButton.onClick.Invoke();
            Assert.AreEqual(false, sound);
            Assert.AreEqual(false, music);
            Assert.IsFalse(_menu.SoundOn);
            _menu.SoundButton.onClick.Invoke();
            Assert.AreEqual(true, sound);
        }

        [Test]
        public void HelpOpensAndCloses()
        {
            _menu.Open();
            _menu.HelpButton.onClick.Invoke();
            Assert.IsTrue(_menu.HelpShown);
            _menu.Close();
            _menu.Open();
            Assert.IsFalse(_menu.HelpShown);
        }

        [UnityTest]
        public IEnumerator StickMovesFocusAndJumpActivates()
        {
            _menu.Open();
            var start = _menu.FocusIndex;
            _input.Held.Move = new Vector2(1f, 0f);
            yield return null;
            _input.Held.Move = Vector2.zero;
            yield return null;
            Assert.AreEqual(start + 1, _menu.FocusIndex);
            // Foco no som: o pulo liga/desliga sem fechar a pausa.
            yield return Press(v => _input.Held.JumpPressed = v);
            Assert.IsFalse(_menu.SoundOn);
            Assert.IsTrue(_menu.IsOpen);
        }

        [UnityTest]
        public IEnumerator InteractAsksAndJumpOnDefaultKeepsPlaying()
        {
            var homes = 0;
            _menu.HomeRequested += () => homes++;
            _menu.Open();
            yield return Press(v => _input.Held.InteractPressed = v);
            Assert.IsTrue(_menu.ConfirmShown);
            // O foco da pergunta começa no "não".
            yield return Press(v => _input.Held.JumpPressed = v);
            Assert.IsFalse(_menu.ConfirmShown);
            Assert.AreEqual(0, homes);
        }

        [Test]
        public void StageFitsFourByThree()
        {
            _menu.Open();
            Assert.LessOrEqual(_menu.StageScale, 1f);
            Assert.Greater(_menu.StageScale, 0.5f);
        }
    }
}
