using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bento.Tests
{
    /// <summary>Palco 3D da tela de título: some ao esconder, pedestais por perfil e o lugar livre.</summary>
    public class MenuTitleStagePlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private MemorySaveStore _store;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _store = new MemorySaveStore();
            _root = new GameObject("TitleStageTestRoot");
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator StageTurnsOffWhenTitleHides()
        {
            var screen = TitleScreen.Create(_game, _store, _root.transform);
            yield return null;
            Assert.IsTrue(screen.Stage.gameObject.activeSelf);
            Assert.IsNull(screen.Stage.Camera.targetTexture, "o palco desenha direto na tela (cartão 117)");
            screen.Hide();
            Assert.IsFalse(screen.Stage.gameObject.activeSelf);
            screen.Show();
            Assert.IsTrue(screen.Stage.gameObject.activeSelf);
            Assert.IsTrue(screen.Stage.Intro);
            yield return new WaitForSeconds(TitleStage.IntroSeconds + 0.4f);   // + os quadros de aquecimento do IntroClock
            Assert.IsFalse(screen.Stage.Intro, "a entrada termina em menos de 2 s");
        }

        [UnityTest]
        public IEnumerator TappingPedestalSelectsAndLightsIt()
        {
            var screen = TitleScreen.Create(_game, _store, _root.transform);
            yield return null;
            screen.ProfileButtons[2].onClick.Invoke();
            Assert.AreEqual(2, screen.Slot);
            Assert.AreEqual(2, screen.Stage.Selected);
            yield return null;

            // Os botões seguem os pedestais: o da esquerda fica à esquerda do da direita.
            var left = ((RectTransform)screen.ProfileButtons[0].transform).anchoredPosition.x;
            var right = ((RectTransform)screen.ProfileButtons[2].transform).anchoredPosition.x;
            Assert.Less(left, right);
        }

        [UnityTest]
        public IEnumerator BadgeShowsLevelsDoneOrPlus()
        {
            _store.Save(1, new SaveData { completedLevels = new[] { "floresta-1", "floresta-2" } });
            var screen = TitleScreen.Create(_game, _store, _root.transform);
            yield return null;
            var badge1 = screen.ProfileButtons[1].transform.GetChild(0);
            var count = badge1.GetComponentInChildren<Text>();
            Assert.AreEqual("2", count.text);
            Assert.IsTrue(count.enabled);
            var badge0 = screen.ProfileButtons[0].transform.GetChild(0);
            Assert.IsFalse(badge0.GetComponentInChildren<Text>(true).enabled);
        }

        [UnityTest]
        public IEnumerator ExtraSlotIsFreeBelowPedestals()
        {
            var screen = TitleScreen.Create(_game, _store, _root.transform);
            yield return null;
            Assert.IsNotNull(screen.ExtraSlot);
            Assert.AreEqual(new Vector2(600f, 180f), screen.ExtraSlot.sizeDelta);
            Assert.AreEqual(0, screen.ExtraSlot.childCount);
            Assert.AreEqual(screen.transform, screen.ExtraSlot.parent);
        }
    }
}
