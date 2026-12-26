using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Corações no HUD e o seletor de dificuldade.</summary>
    public class PlayLivesHudTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _root = new GameObject("PlayLivesRoot");
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator HeartsFollowLives()
        {
            var hud = Hud.Create(_game, _root.transform);
            var lives = new Lives(_game, DifficultyLevel.Normal);
            yield return null;
            Assert.IsTrue(hud.HeartsVisible);
            Assert.AreEqual(4, hud.ShownHearts);
            Assert.AreEqual(4, hud.ShownHeartSlots);

            _player.Respawn();
            yield return null;
            Assert.AreEqual(3, hud.ShownHearts);
            Assert.IsTrue(hud.HeartsShaking);

            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(hud.HeartsShaking);

            _game.Events.Publish(new Collected { Kind = "heart", Amount = 1 });
            Assert.AreEqual(4, hud.ShownHearts);
            lives.Dispose();
        }

        [UnityTest]
        public IEnumerator EasyShowsFiveHearts()
        {
            // Cartão 119: o fácil também mostra e perde corações (antes eram infinitos e a fileira ficava escondida).
            var hud = Hud.Create(_game, _root.transform);
            var lives = new Lives(_game, DifficultyLevel.Easy);
            yield return null;
            Assert.IsTrue(hud.HeartsVisible);
            Assert.AreEqual(5, hud.ShownHearts);
            Assert.AreEqual(5, hud.ShownHeartSlots);
            _player.Respawn();
            yield return null;
            Assert.AreEqual(4, hud.ShownHearts);
            lives.Dispose();
        }

        [UnityTest]
        public IEnumerator HeartPickupRefillsTheRow()
        {
            var hud = Hud.Create(_game, _root.transform);
            var lives = new Lives(_game, DifficultyLevel.Hard);
            _player.Respawn();
            Assert.AreEqual(2, hud.ShownHearts);
            _game.Events.Publish(new Collected { Kind = "heart", Amount = 1 });
            yield return null;
            Assert.AreEqual(3, hud.ShownHearts);
            lives.Reset();
            Assert.AreEqual(3, hud.ShownHearts);
            lives.Dispose();
        }

        [UnityTest]
        public IEnumerator PickerSavesPerProfileAndFiresChanged()
        {
            var store = new MemorySaveStore();
            var picker = DifficultyPicker.Create(_root.transform, store, 0);
            var fired = DifficultyLevel.Easy;
            var count = 0;
            picker.Changed += l => { fired = l; count++; };
            yield return null;
            Assert.AreEqual(DifficultyLevel.Easy, picker.Level);
            Assert.AreEqual(3, picker.Buttons.Length);

            picker.Buttons[2].onClick.Invoke();
            Assert.AreEqual(DifficultyLevel.Hard, picker.Level);
            Assert.AreEqual(DifficultyLevel.Hard, fired);
            Assert.AreEqual(DifficultyLevel.Hard, Difficulty.Load(store, 0));
            picker.Buttons[2].onClick.Invoke();
            Assert.AreEqual(1, count, "o mesmo nível não avisa de novo");

            picker.SetSlot(1);
            Assert.AreEqual(DifficultyLevel.Easy, picker.Level);
            picker.Buttons[1].onClick.Invoke();
            Assert.AreEqual(DifficultyLevel.Normal, Difficulty.Load(store, 1));
            picker.SetSlot(0);
            Assert.AreEqual(DifficultyLevel.Hard, picker.Level);

            var again = DifficultyPicker.Create(_root.transform, store, 0);
            Assert.AreEqual(DifficultyLevel.Hard, again.Level);
        }
    }
}
