using System.Collections;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>O botão de disparo na tela dispara toda vez que é tocado, não só na primeira.</summary>
    public sealed class InputFirePlayTests
    {
        [UnityTest]
        public IEnumerator InputFireButtonFiresOnEveryTap([Values(ViewMode.Screen, ViewMode.FirstPerson)] ViewMode view)
        {
            var settings = InputSystem.settings;
            var keepEditor = settings.editorInputBehaviorInPlayMode;
            var keepBackground = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var screen = InputSystem.AddDevice<Touchscreen>();
            var app = GameApp.Create(new MemorySaveStore());
            try
            {
                yield return null;
                app.Play(0, view);
                app.Enter("floresta-1");
                // Perfil novo: a historinha de abertura passa antes; adianta até o fim dela.
                var card = app.GetComponentInChildren<StoryCard>(true);
                for (var i = 0; i < 40 && app.Game.Player.Frozen; i++) { card.Advance(5f); yield return null; }
                yield return new WaitForSeconds(1.5f);
                Assert.IsFalse(app.Game.Player.Frozen, "a fase começou");
                var touch = app.GetComponentInChildren<TouchInput>(true);
                var shots = 0;
                app.Game.Events.Subscribe<ToolUsed>(_ => shots++);

                // Como a criança joga: o polegar esquerdo fica no direcional enquanto o direito dispara.
                var stick = new Vector2(Screen.width * 0.2f, Screen.height * 0.3f);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 90, phase = UnityEngine.InputSystem.TouchPhase.Began, position = stick });
                yield return null;
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 90, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = stick + new Vector2(30f, 0f) });
                yield return null;

                for (var i = 1; i <= 4; i++)
                {
                    InputSystem.QueueStateEvent(screen, new TouchState { touchId = i, phase = UnityEngine.InputSystem.TouchPhase.Began, position = touch.UseCenter });
                    for (var f = 0; f < 4; f++) yield return null;
                    InputSystem.QueueStateEvent(screen, new TouchState { touchId = i, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = touch.UseCenter });
                    yield return new WaitForSeconds(0.8f);
                    Assert.AreEqual(i, shots, "toque " + i + " no botão de disparo");
                }

                // Dois toques rápidos, o segundo ainda na recarga: os dois viram tiro.
                for (var i = 5; i <= 6; i++)
                {
                    InputSystem.QueueStateEvent(screen, new TouchState { touchId = i, phase = UnityEngine.InputSystem.TouchPhase.Began, position = touch.UseCenter });
                    yield return null; yield return null;
                    InputSystem.QueueStateEvent(screen, new TouchState { touchId = i, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = touch.UseCenter });
                    yield return new WaitForSeconds(0.1f);
                }
                yield return new WaitForSeconds(0.8f);
                Assert.AreEqual(6, shots, "toque dado durante a recarga não se perde");
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
                settings.editorInputBehaviorInPlayMode = keepEditor;
                settings.backgroundBehavior = keepBackground;
                Object.Destroy(app.gameObject);
            }
            yield return null;
        }
    }
}
