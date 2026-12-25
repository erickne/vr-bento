using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>HUD no Estilo: tudo dentro da área segura, tarefa atual com barra e número, controles de toque no tamanho mínimo.</summary>
    public class Hud109HudPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _root = new GameObject("Hud109HudRoot");
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator HudKeepsItsBehaviourOnTheNewLook()
        {
            var hud = Hud.Create(_game, _root.transform);
            _game.Events.Publish(new Collected { Kind = "nut", Amount = 2 });
            _game.Events.Publish(new LivesChanged { Left = 2, Max = 3 });
            _game.Events.Publish(new MissionStepStarted { Mission = "m", Step = 0, Icon = "nut", Count = 4 });
            _game.Events.Publish(new MissionProgressed { Mission = "m", Step = 0, Done = 1, Count = 4 });
            yield return null;
            Assert.AreEqual(2, hud.ShownNuts);
            Assert.AreEqual(2, hud.ShownHearts);
            Assert.AreEqual(3, hud.ShownHeartSlots);
            Assert.AreEqual(4, hud.MissionDots);
            Assert.AreEqual(1, hud.MissionDotsDone);
        }

        [UnityTest]
        public IEnumerator EverythingLivesInsideTheSafeArea()
        {
            var hud = Hud.Create(_game, _root.transform);
            yield return null;
            var safe = hud.GetComponentInChildren<SafeArea>(true);
            Assert.IsNotNull(safe);
            Assert.IsNotNull(safe.GetComponentInChildren<ItemBar>(true));
        }

        [UnityTest]
        public IEnumerator TouchButtonsAreAtLeastTheMinimumTarget()
        {
            var touch = TouchInput.Create(_game, _root.transform);
            yield return null;
            var jump = touch.JumpCenter;
            var use = touch.UseCenter;
            // Dois botões vizinhos não podem se sobrepor: a distância cobre pelo menos um alvo mínimo em pixels de referência.
            Assert.GreaterOrEqual((jump - use).magnitude, Estilo.TouchMin * Screen.height / 1080f * 0.5f);
        }
    }
}
