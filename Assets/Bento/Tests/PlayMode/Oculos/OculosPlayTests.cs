using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Modo óculos forçado no editor: HUD no mundo, vinheta de conforto e controles de toque escondidos.</summary>
    public class OculosPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _root = new GameObject("OculosTestRoot");
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator OculosHudSwapsWithViewMode()
        {
            var hud = Hud.Create(_game, _root.transform);
            var director = CameraDirector.Create(_game, _root.transform, ViewMode.Goggles);
            yield return null;
            yield return null;
            Assert.IsFalse(hud.ScreenVisible);
            Assert.IsNotNull(hud.Goggles);
            Assert.IsTrue(hud.Goggles.Visible);

            hud.SetVisible(false);
            yield return null;
            Assert.IsFalse(hud.Goggles.Visible);
            hud.SetVisible(true);

            director.Switch(ViewMode.Screen);
            yield return null;
            yield return null;
            Assert.IsTrue(hud.ScreenVisible);
            Assert.IsNull(hud.Goggles);

            director.Switch(ViewMode.Goggles);
            yield return null;
            yield return null;
            Assert.IsFalse(hud.ScreenVisible);
            Assert.IsNotNull(hud.Goggles);
        }

        [UnityTest]
        public IEnumerator OculosPanelShowsSameDataAsScreenHud()
        {
            var hud = Hud.Create(_game, _root.transform);
            CameraDirector.Create(_game, _root.transform, ViewMode.Goggles);
            hud.SetChecklist(new[] { "paw", "nut", "star" }, 1);
            _game.Events.Publish(new Collected { Kind = "nut", Amount = 4 });
            _game.Events.Publish(new LivesChanged { Left = 2, Max = 3 });
            _game.Events.Publish(new MissionProgressed { Mission = "m", Step = 0, Done = 1, Count = 2 });
            yield return null;
            yield return null;
            var panel = hud.Goggles;
            Assert.IsNotNull(panel);
            Assert.AreEqual(hud.ChecklistCount, panel.ChecklistCount);
            Assert.AreEqual(3, panel.ChecklistCount);
            Assert.AreEqual(hud.ChecklistBars, panel.ChecklistBars);
            Assert.AreEqual(4, panel.ShownNuts);
            Assert.AreEqual(2, panel.ShownHearts);
            Assert.AreEqual(3, panel.ShownHeartSlots);

            // Preso ao corpo, abaixo da linha do olhar: uns 35 graus para baixo e 0,8 m à frente.
            var pivot = ((FirstPersonCamera)_game.Camera).transform;
            var eye = pivot.position + Vector3.up * FirstPersonCamera.EyeHeight;
            var toPanel = panel.transform.position - eye;
            Assert.AreEqual(0.8f, toPanel.magnitude, 0.02f);
            Assert.AreEqual(35f, Vector3.Angle(pivot.forward, toPanel), 1f);
            Assert.Less(toPanel.y, 0f);
            Assert.AreEqual(pivot, panel.transform.parent);
        }

        [UnityTest]
        public IEnumerator OculosVignetteOpensStillAndClosesWalking()
        {
            var director = CameraDirector.Create(_game, _root.transform, ViewMode.Goggles);
            var vignette = ((FirstPersonCamera)_game.Camera).Vignette;
            Assert.IsNotNull(vignette);
            _player.Velocity = Vector3.zero;
            yield return new WaitForSeconds(0.4f);
            Assert.Less(vignette.Closure, 0.05f);
            Assert.IsFalse(vignette.Drawn);

            _player.Velocity = new Vector3(4f, 0f, 0f);
            yield return new WaitForSeconds(0.7f);
            Assert.Greater(vignette.Closure, 0.9f);
            Assert.IsTrue(vignette.Drawn);

            _player.Velocity = Vector3.zero;
            yield return new WaitForSeconds(0.8f);
            Assert.Less(vignette.Closure, 0.1f);

            // Na tela não há vinheta.
            director.Switch(ViewMode.Screen);
            yield return null;
            Assert.AreEqual(0, director.GetComponentsInChildren<ComfortVignette>().Length);
        }

        [UnityTest]
        public IEnumerator OculosTouchButtonsHiddenInGoggles()
        {
            var camera = (FakeCamera)_game.Camera;
            camera.FirstPerson = true;
            var touch = TouchInput.Create(_game, _root.transform);
            touch.SetVisible(true);
            touch.Read();
            yield return null;
            Assert.IsTrue(touch.GogglesMode);
            Assert.IsFalse(touch.Canvas.gameObject.activeInHierarchy);

            camera.FirstPerson = false;
            touch.Read();
            yield return null;
            Assert.IsTrue(touch.Canvas.gameObject.activeInHierarchy);
        }
    }
}
