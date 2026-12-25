using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Barra de vida do chefão no HUD (cartão 109): aparece com o evento e some quando a luta acaba.</summary>
    public class Hud109ChefePlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _root = new GameObject("Hud109ChefeRoot");
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator Hud109_barra_do_chefe_aparece_e_some()
        {
            var game = _game;
            var hud = Hud.Create(game, _root.transform);
            yield return null;
            Assert.IsFalse(hud.BossBarShown);
            game.Events.Publish(new BossHealthChanged { Id = "a", Current = 4, Max = 8, Visible = true });
            Assert.IsTrue(hud.BossBarShown);
            Assert.AreEqual(0.5f, hud.BossFraction, 0.001f);
            game.Events.Publish(new BossHealthChanged { Id = "a", Current = 0, Max = 8, Visible = false });
            Assert.IsFalse(hud.BossBarShown);
        }
    }
}
