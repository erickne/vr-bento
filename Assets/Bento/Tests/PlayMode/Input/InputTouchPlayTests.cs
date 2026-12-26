using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Testes da montagem dos controles de toque.</summary>
    public class InputTouchPlayTests
    {
        [UnityTest]
        public IEnumerator CreateBuildsCanvasAndToggles()
        {
            var game = TestKit.Game(out var player, out _);
            TouchInput touch = null;
            Assert.DoesNotThrow(() => touch = TouchInput.Create(game, game.LevelRoot));
            yield return null;

            Assert.IsNotNull(touch.Canvas);
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, touch.Canvas.renderMode);
            Assert.AreEqual(100, touch.Canvas.sortingOrder);
            Assert.AreEqual(InputDeviceKind.Touch, touch.Device);
            Assert.DoesNotThrow(() => touch.Read());

            touch.SetVisible(false);
            Assert.IsFalse(touch.ControlsShown);
            Assert.IsTrue(touch.Canvas.transform.Find("Pause").gameObject.activeInHierarchy, "a pausa fica à vista com o joystick");
            Assert.IsFalse(touch.Canvas.transform.Find("Jump").gameObject.activeSelf);
            touch.SetVisible(true);
            Assert.IsTrue(touch.Canvas.gameObject.activeSelf);

            touch.ShowInteract = true;
            Assert.IsTrue(touch.InteractButton.activeSelf);
            touch.ShowInteract = false;
            Assert.IsFalse(touch.InteractButton.activeSelf);

            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator UseButtonRingFillsAndIconDimsWhileRecharging()
        {
            var game = TestKit.Game(out var player, out _);
            var touch = TouchInput.Create(game, game.LevelRoot);
            yield return null;
            touch.Read();
            Assert.AreEqual(1f, touch.RechargeFill, 0.001f);
            var ready = touch.UseIconAlpha;

            game.Events.Publish(new ToolRecharge { Tool = "bubbler", Left = 0.6f });
            touch.Read();
            Assert.AreEqual(0.4f, touch.RechargeFill, 0.001f);
            Assert.Less(touch.UseIconAlpha, ready, "apagado até poder disparar");

            game.Events.Publish(new ToolRecharge { Tool = "bubbler", Left = 0f });
            touch.Read();
            Assert.AreEqual(1f, touch.RechargeFill, 0.001f);
            Assert.AreEqual(ready, touch.UseIconAlpha, 0.001f);
            Assert.Greater(touch.RunCenter.x, Screen.width * 0.5f, "o botão de correr fica junto dos outros botões, longe da lista de missões");
            Assert.Less(touch.RunCenter.x, touch.UseCenter.x, "e à esquerda do botão de usar");

            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
        }
    }
}
