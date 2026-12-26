using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Tela de título (perfis, jogar, óculos) e área dos pais.</summary>
    public class MenuPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private MemorySaveStore _store;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(ParentsPanel.MusicKey);
            PlayerPrefs.DeleteKey(ParentsPanel.SfxKey);
            _game = TestKit.Game(out _player, out _input);
            _store = new MemorySaveStore();
            _root = new GameObject("MenuTestRoot");
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(ParentsPanel.MusicKey);
            PlayerPrefs.DeleteKey(ParentsPanel.SfxKey);
            Object.Destroy(_root);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator StartsOnFirstSavedProfile()
        {
            var empty = TitleScreen.Create(_game, _store, _root.transform);
            Assert.AreEqual(0, empty.Slot);
            Object.Destroy(empty.gameObject);
            yield return null;

            _store.Save(2, new SaveData());
            var screen = TitleScreen.Create(_game, _store, _root.transform);
            yield return null;
            Assert.AreEqual(2, screen.Slot);
        }

        [UnityTest]
        public IEnumerator PushSwitchesProfileOncePerPush()
        {
            var screen = TitleScreen.Create(_game, _store, _root.transform);
            yield return null;
            _input.Held.Move = new Vector2(1f, 0f);
            yield return null;
            _input.Held.Move = Vector2.zero;
            yield return null;
            Assert.AreEqual(1, screen.Slot);

            // Segurar por vários quadros não troca de novo.
            _input.Held.Move = new Vector2(-1f, 0f);
            for (var i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(0, screen.Slot);
        }

        [UnityTest]
        public IEnumerator JumpRequestsPlayWithSlotAndMode()
        {
            _store.Save(1, new SaveData());
            var screen = TitleScreen.Create(_game, _store, _root.transform);
            int slot = -1;
            var mode = ViewMode.Goggles;
            var calls = 0;
            screen.PlayRequested += (s, m) => { slot = s; mode = m; calls++; };
            yield return null;

            _input.Held.JumpPressed = true;
            for (var i = 0; i < 3; i++) yield return null;
            _input.Held.JumpPressed = false;
            yield return null;
            Assert.AreEqual(1, calls);
            Assert.AreEqual(1, slot);
            Assert.AreEqual(ViewMode.Screen, mode);

            screen.SetGoggles(true);
            Assert.IsTrue(screen.Goggles);
            _input.Held.JumpPressed = true;
            yield return null;
            Assert.AreEqual(2, calls);
            Assert.AreEqual(ViewMode.Goggles, mode);
        }

        [UnityTest]
        public IEnumerator GogglesButtonFollowsShowGoggles()
        {
            // Cartão 127: o óculos se liga na área dos pais (terceira opção de câmera).
            var screen = TitleScreen.Create(_game, _store, _root.transform);
            yield return null;
            screen.Parents.Open();
            Assert.IsTrue(screen.Parents.ViewButtons[2].gameObject.activeSelf);
            screen.Parents.ViewButtons[2].onClick.Invoke();
            Assert.IsTrue(screen.Goggles);
            screen.Parents.Close();

            screen.ShowGoggles = false;
            screen.Parents.Open();
            Assert.IsFalse(screen.Parents.ViewButtons[2].gameObject.activeSelf);
            Assert.IsFalse(screen.Goggles);
            screen.Parents.Close();

            _input.Held.SwitchToolPressed = true;
            yield return null;
            Assert.IsFalse(screen.Goggles);
        }

        [UnityTest]
        public IEnumerator ParentsPanelSavesVolumeAndDeletesWithConfirmation()
        {
            _store.Save(1, new SaveData());
            var panel = ParentsPanel.Create(_store, _root.transform);
            yield return null;
            Assert.AreEqual(0.35f, ParentsPanel.SavedMusic, 0.001f);
            Assert.AreEqual(1f, ParentsPanel.SavedSfx, 0.001f);

            panel.Open();
            Assert.IsTrue(panel.IsOpen);
            var heard = -1f;
            panel.MusicChanged += v => heard = v;
            panel.MusicSlider.value = 0.8f;
            Assert.AreEqual(0.8f, heard, 0.001f);
            Assert.AreEqual(0.8f, ParentsPanel.SavedMusic, 0.001f);

            Assert.IsFalse(panel.DeleteButton(0).gameObject.activeSelf);
            Assert.IsTrue(panel.DeleteButton(1).gameObject.activeSelf);
            panel.DeleteButton(1).onClick.Invoke();
            Assert.IsTrue(_store.Exists(1));
            panel.DeleteButton(1).onClick.Invoke();
            Assert.IsFalse(_store.Exists(1));

            panel.Close();
            Assert.IsFalse(panel.IsOpen);
        }

        [UnityTest]
        public IEnumerator ParentsPanelShowsMinutesAndStepsLimit()
        {
            var day = new System.DateTime(2031, 3, 4);
            var clock = new SessionClock(() => day);
            PlayerPrefs.DeleteKey(SessionClock.LimitKey);
            PlayerPrefs.DeleteKey(SessionClock.DayKey(day));
            clock = new SessionClock(() => day);
            try
            {
                clock.Playing = true;
                clock.Tick(185f);
                var panel = ParentsPanel.Create(_store, _root.transform);
                panel.Bind(clock);
                panel.Open();
                yield return null;

                Assert.AreEqual("3", panel.MinutesLabel.text);
                Assert.AreEqual("-", panel.LimitLabel.text);
                panel.LimitPlusButton.onClick.Invoke();
                panel.LimitPlusButton.onClick.Invoke();
                Assert.AreEqual(20, clock.LimitMinutes);
                Assert.AreEqual("20", panel.LimitLabel.text);
                for (var i = 0; i < 5; i++) panel.LimitMinusButton.onClick.Invoke();
                Assert.AreEqual(0, clock.LimitMinutes);
                Assert.AreEqual("-", panel.LimitLabel.text);
            }
            finally
            {
                PlayerPrefs.DeleteKey(SessionClock.LimitKey);
                PlayerPrefs.DeleteKey(SessionClock.DayKey(day));
            }
        }

        [UnityTest]
        public IEnumerator HoldingGearOpensParentsPanelAfterTwoSeconds()
        {
            var screen = TitleScreen.Create(_game, _store, _root.transform);
            yield return null;
            var gear = screen.transform.Find("GearButton").gameObject;
            var handler = gear.GetComponent<UnityEngine.EventSystems.EventTrigger>();
            var down = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            handler.OnPointerDown(down);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(screen.Parents.IsOpen);
            Assert.Greater(screen.GearProgress, 0f);
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(screen.Parents.IsOpen);
        }
    }
}
