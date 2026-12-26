using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>HUD, relógio de pulso e menu de pausa reagindo a eventos.</summary>
    public class HudPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _root = new GameObject("HudTestRoot");
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator NutCountFollowsCollected()
        {
            var hud = Hud.Create(_game, _root.transform);
            _game.Events.Publish(new Collected { Kind = "nut", Amount = 3 });
            yield return null;
            Assert.AreEqual(3, hud.ShownNuts);
            Assert.AreEqual(0, hud.ShownGears);
        }

        [UnityTest]
        public IEnumerator MissionDotsFollowSteps()
        {
            var hud = Hud.Create(_game, _root.transform);
            _game.Events.Publish(new MissionStepStarted { Mission = "m", Step = 0, Icon = "paw", Count = 3 });
            yield return null;
            Assert.AreEqual("paw", hud.MissionIcon);
            Assert.AreEqual(3, hud.MissionDots);
            Assert.AreEqual(0, hud.MissionDotsDone);
            _game.Events.Publish(new MissionProgressed { Mission = "m", Step = 0, Done = 2, Count = 3 });
            yield return null;
            Assert.AreEqual(2, hud.MissionDotsDone);
        }

        [UnityTest]
        public IEnumerator BuffIconAppearsAndDisappears()
        {
            var hud = Hud.Create(_game, _root.transform);
            _player.Abilities.AddBuff(Stat.Speed, 1.5f, 0.3f);
            yield return null;
            Assert.AreEqual(1, hud.ActiveEffects);
            yield return new WaitForSeconds(0.5f);
            _player.Abilities.Tick(0.5f); // quem move a criança é quem passa o tempo dos efeitos
            yield return null;
            Assert.AreEqual(0, hud.ActiveEffects);
        }

        [UnityTest]
        public IEnumerator PermanentAbilityGetsAnIcon()
        {
            var hud = Hud.Create(_game, _root.transform);
            _player.Abilities.Grant(Ability.Glide);
            yield return null;
            Assert.AreEqual(1, hud.AbilityIcons);
        }

        [UnityTest]
        public IEnumerator DoubleJumpHasNoIconBecauseItIsAlwaysUnlocked()
        {
            var hud = Hud.Create(_game, _root.transform);
            _player.Abilities.Grant(Ability.DoubleJump);
            yield return null;
            Assert.AreEqual(0, hud.AbilityIcons);
        }

        [UnityTest]
        public IEnumerator LevelCompletedShowsStars()
        {
            var hud = Hud.Create(_game, _root.transform);
            _game.Events.Publish(new LevelCompleted { Level = "l" });
            yield return null;
            Assert.IsTrue(hud.LevelStarsShown);
        }

        [UnityTest]
        public IEnumerator PauseOpensFreezesAndHomeFiresEvent()
        {
            var menu = PauseMenu.Create(_game, _root.transform);
            var homes = 0;
            menu.HomeRequested += () => homes++;
            Assert.IsFalse(menu.IsOpen);

            _input.Held.PausePressed = true;
            yield return null;
            yield return null;
            _input.Held.PausePressed = false;
            yield return null;
            Assert.IsTrue(menu.IsOpen);
            Assert.IsTrue(_player.Frozen);

            menu.Close();
            Assert.IsFalse(menu.IsOpen);
            Assert.IsFalse(_player.Frozen);

            menu.Open();
            menu.HomeButton.onClick.Invoke();
            Assert.AreEqual(1, homes);
        }

        [UnityTest]
        public IEnumerator PauseJoystickChoosesPlay()
        {
            var menu = PauseMenu.Create(_game, _root.transform);
            menu.Open();
            _input.Held.JumpPressed = true;
            yield return null;
            _input.Held.JumpPressed = false;
            yield return null;
            Assert.IsFalse(menu.IsOpen);
            Assert.IsFalse(_player.Frozen);
        }

        [UnityTest]
        public IEnumerator WristHudBuildsAndShowsNuts()
        {
            var head = new GameObject("Head").transform;
            head.SetParent(_root.transform, false);
            var wrist = WristHud.Create(_game, head);
            _game.Events.Publish(new Collected { Kind = "nut", Amount = 2 });
            yield return null;
            Assert.AreEqual(2, wrist.ShownNuts);
            _game.Events.Publish(new MissionStepStarted { Mission = "m", Step = 0, Icon = "paw", Count = 4 });
            _game.Events.Publish(new MissionProgressed { Mission = "m", Step = 0, Done = 1, Count = 4 });
            Assert.AreEqual("1/4", wrist.StepText);
        }

        [UnityTest]
        public IEnumerator RechargeRingFillsAndBubbleIconShowsOffTouch()
        {
            var hud = Hud.Create(_game, _root.transform);
            yield return null;
            Assert.IsFalse(hud.RechargeShown, "sem ferramenta, sem anel");
            _game.Events.Publish(new ToolRecharge { Tool = "bubbler", Left = 1f });
            yield return null;
            Assert.IsTrue(hud.RechargeShown, "no joystick a bolha com anel aparece");
            Assert.AreEqual(0f, hud.ShownRecharge, 0.001f);
            _game.Events.Publish(new ToolRecharge { Tool = "bubbler", Left = 0.25f });
            yield return null;
            Assert.AreEqual(0.75f, hud.ShownRecharge, 0.001f);
            _game.Events.Publish(new ToolRecharge { Tool = "bubbler", Left = 0f });
            yield return null;
            Assert.AreEqual(1f, hud.ShownRecharge, 0.001f);

            _input.Device = InputDeviceKind.Touch;
            yield return null;
            Assert.IsFalse(hud.RechargeShown, "no toque o anel fica no próprio botão");
        }

        [UnityTest]
        public IEnumerator StaminaBarShowsOnlyWhileNotFull()
        {
            var floor = TestKit.Floor();
            var motor = PlayerMotor.Create(_game, _game.LevelRoot);
            motor.Teleport(new Vector3(0f, 0.05f, 0f), 0f);
            var hud = Hud.Create(_game, _root.transform);
            for (var i = 0; i < 5; i++) yield return null;
            Assert.IsFalse(hud.StaminaShown, "cheio: sem barra");

            _input.Held.Run = true;
            yield return null;
            _input.Held.Run = false;
            _input.Held.Move = Vector2.up;
            var end = Time.time + 1f;
            while (Time.time < end) yield return null;
            Assert.IsTrue(motor.RunOn);
            Assert.IsTrue(hud.StaminaShown);
            // 1 s de corrida com 24 s de fôlego: perto de 0,96.
            Assert.Less(hud.ShownStamina, 0.985f);
            Assert.Greater(hud.ShownStamina, 0.92f);
            _input.Held.Move = Vector2.zero;
            Object.Destroy(motor.gameObject);
            Object.Destroy(floor);
        }
    }
}
