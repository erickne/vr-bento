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
            Assert.IsFalse(touch.Canvas.gameObject.activeSelf);
            touch.SetVisible(true);
            Assert.IsTrue(touch.Canvas.gameObject.activeSelf);

            touch.ShowInteract = true;
            Assert.IsTrue(touch.InteractButton.activeSelf);
            touch.ShowInteract = false;
            Assert.IsFalse(touch.InteractButton.activeSelf);

            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
        }
    }
}
