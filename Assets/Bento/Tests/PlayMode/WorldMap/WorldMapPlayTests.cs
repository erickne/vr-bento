using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Mapa dos mundos: nós abertos e fechados, escolha por toque e por comando.</summary>
    public class WorldMapPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;
        private WorldMap _map;
        private string _chosen;
        private int _chosenCount;
        private int _backCount;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _root = new GameObject("WorldMapTestRoot");
            _map = WorldMap.Create(_game, _root.transform);
            _chosen = null;
            _chosenCount = 0;
            _backCount = 0;
            _map.LevelChosen += id => { _chosen = id; _chosenCount++; };
            _map.BackRequested += () => _backCount++;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator OnlyFirstIsOpenAtStart()
        {
            _map.Show(new[] { "a", "b", "c" }, new string[0], null);
            yield return null;
            CollectionAssert.AreEqual(new[] { "a" }, _map.Open);
            _map.NodeButton(0).onClick.Invoke();
            Assert.AreEqual(1, _chosenCount);
            Assert.AreEqual("a", _chosen);
            _map.NodeButton(1).onClick.Invoke();
            Assert.AreEqual(1, _chosenCount);
        }

        [UnityTest]
        public IEnumerator NextAfterCompletedIsOpenAndSelected()
        {
            _map.Show(new[] { "a", "b", "c" }, new[] { "a" }, null);
            yield return null;
            CollectionAssert.AreEqual(new[] { "a", "b" }, _map.Open);
            Assert.AreEqual(1, _map.Selected);
        }

        [UnityTest]
        public IEnumerator ExplicitCurrentKeepsNextOpen()
        {
            _map.Show(new[] { "a", "b", "c" }, new[] { "a" }, "a");
            yield return null;
            Assert.AreEqual(0, _map.Selected);
            CollectionAssert.AreEqual(new[] { "a", "b" }, _map.Open);
        }

        [UnityTest]
        public IEnumerator PushMovesOncePerPushAndStopsAtEnds()
        {
            _map.Show(new[] { "a", "b", "c" }, new[] { "a", "b" }, "a");
            yield return null;
            Assert.AreEqual(0, _map.Selected);
            _input.Held.Move = new Vector2(1f, 0f);
            yield return null;
            _input.Held.Move = Vector2.zero;
            yield return null;
            Assert.AreEqual(1, _map.Selected);

            // Segurar por vários quadros anda só uma vez.
            _input.Held.Move = new Vector2(1f, 0f);
            for (var i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(2, _map.Selected);
            _input.Held.Move = Vector2.zero;
            yield return null;

            // No último aberto, empurrar de novo não passa.
            _input.Held.Move = new Vector2(1f, 0f);
            yield return null;
            Assert.AreEqual(2, _map.Selected);
        }

        [UnityTest]
        public IEnumerator JumpChoosesAndInteractGoesBack()
        {
            _map.Show(new[] { "a", "b", "c" }, new[] { "a" }, null);
            yield return null;
            _input.Held.JumpPressed = true;
            yield return null;
            _input.Held.JumpPressed = false;
            yield return null;
            Assert.AreEqual(1, _chosenCount);
            Assert.AreEqual("b", _chosen);

            _input.Held.InteractPressed = true;
            yield return null;
            _input.Held.InteractPressed = false;
            yield return null;
            Assert.AreEqual(1, _backCount);
        }

        [UnityTest]
        public IEnumerator HideAndShowAgainRebuildsNodes()
        {
            _map.Show(new[] { "a", "b", "c" }, new string[0], null);
            yield return null;
            Assert.IsTrue(_map.Visible);
            _map.Hide();
            Assert.IsFalse(_map.Visible);

            _map.Show(new[] { "x", "y" }, new[] { "x" }, null);
            yield return null;
            Assert.IsTrue(_map.Visible);
            CollectionAssert.AreEqual(new[] { "x", "y" }, _map.Open);
            Assert.IsNotNull(_map.NodeButton(1));
            Assert.IsNull(_map.NodeButton(2));
            var count = 0;
            foreach (var b in _root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                if (b != _map.BackButton && b != _map.AlbumButton && b != _map.WardrobeButton && b != _map.HubButton && b != _map.FriendsButton && b != _map.PrevButton && b != _map.NextButton) count++;
            Assert.AreEqual(2, count);
        }

        [UnityTest]
        public IEnumerator BackButtonRequestsBack()
        {
            _map.Show(new[] { "a" }, new string[0], null);
            yield return null;
            _map.BackButton.onClick.Invoke();
            Assert.AreEqual(1, _backCount);
        }
    }
}
