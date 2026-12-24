using System.Collections;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Primeira pessoa na tela: três vistas, HUD e botões de tela, olhar por toque, escolha no perfil e na pausa.</summary>
    public class CameraFirstPersonScreenPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input);
            _root = new GameObject("FirstPersonScreenRoot");
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator CameraSwitchesBetweenThreeViews()
        {
            var director = CameraDirector.Create(_game, _root.transform);
            yield return null;
            Assert.IsInstanceOf<ThirdPersonCamera>(_game.Camera);
            Assert.IsFalse(_game.Camera.FirstPerson);
            Assert.IsFalse(_game.Camera.Goggles);

            director.Switch(ViewMode.FirstPerson);
            yield return null;
            Assert.AreEqual(ViewMode.FirstPerson, director.Mode);
            Assert.IsInstanceOf<FirstPersonCamera>(_game.Camera);
            Assert.IsTrue(_game.Camera.FirstPerson);
            Assert.IsFalse(_game.Camera.Goggles);
            Assert.IsNull(((FirstPersonCamera)_game.Camera).Vignette);
            Assert.AreEqual(1, director.GetComponentsInChildren<Camera>().Length);

            director.Switch(ViewMode.Goggles);
            yield return null;
            Assert.IsTrue(_game.Camera.FirstPerson);
            Assert.IsTrue(_game.Camera.Goggles);
            Assert.IsNotNull(((FirstPersonCamera)_game.Camera).Vignette);
            Assert.AreEqual(1, director.GetComponentsInChildren<Camera>().Length);

            director.Switch(ViewMode.FirstPerson);
            yield return null;
            Assert.IsFalse(_game.Camera.Goggles);
            Assert.AreEqual(0, director.GetComponentsInChildren<ComfortVignette>().Length);

            director.Switch(ViewMode.Screen);
            yield return null;
            Assert.IsInstanceOf<ThirdPersonCamera>(_game.Camera);
            Assert.AreEqual(1, director.GetComponentsInChildren<Camera>().Length);
        }

        [UnityTest]
        public IEnumerator CameraFirstPersonScreenKeepsScreenHudAndTouch()
        {
            var hud = Hud.Create(_game, _root.transform);
            var touch = TouchInput.Create(_game, _root.transform);
            touch.SetVisible(true);
            var coach = TutorialCoach.Create(_game, _root.transform);
            var director = CameraDirector.Create(_game, _root.transform, ViewMode.FirstPerson);
            coach.Begin();
            _player.Velocity = new Vector3(4f, 0f, 0f);
            touch.Read();
            yield return null;
            yield return null;
            touch.Read();
            Assert.IsTrue(hud.ScreenVisible, "HUD de tela");
            Assert.IsNull(hud.Goggles, "sem painel do óculos");
            Assert.IsFalse(touch.GogglesMode);
            Assert.IsTrue(touch.Canvas.gameObject.activeInHierarchy, "botões de toque");
            Assert.IsTrue(coach.CanvasShown, "tutorial na tela");
            Assert.AreEqual(0, director.GetComponentsInChildren<ComfortVignette>().Length, "sem vinheta");

            // No óculos tudo isso troca, como antes.
            director.Switch(ViewMode.Goggles);
            yield return null;
            yield return null;
            touch.Read();
            Assert.IsFalse(hud.ScreenVisible);
            Assert.IsNotNull(hud.Goggles);
            Assert.IsTrue(touch.GogglesMode);
            Assert.IsFalse(touch.Canvas.gameObject.activeInHierarchy);
            Assert.IsFalse(coach.CanvasShown);
            coach.Skip();
        }

        [UnityTest]
        public IEnumerator CameraFirstPersonScreenLookTurnsAndClampsPitch()
        {
            var director = CameraDirector.Create(_game, _root.transform, ViewMode.FirstPerson);
            yield return null;
            var cam = (FirstPersonCamera)_game.Camera;
            var before = cam.PlanarForward;

            // Arrastar para o lado gira contínuo (sem degraus): meio segundo a 90 graus/s dá uns 45.
            _input.Held.Look = new Vector2(90f, 0f);
            yield return new WaitForSeconds(0.5f);
            _input.Held.Look = Vector2.zero;
            var turned = Mathf.Abs(Vector3.SignedAngle(before, cam.PlanarForward, Vector3.up));
            Assert.That(turned, Is.InRange(30f, 60f));

            // Para baixo até o limite de 70 graus, e não passa.
            _input.Held.Look = new Vector2(0f, -400f);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(FirstPersonCamera.MaxPitch, cam.Pitch, 0.01f);
            var down = Vector3.Angle(cam.AimDirection, cam.PlanarForward);
            Assert.AreEqual(70f, down, 1f);
            Assert.Less(cam.AimDirection.y, 0f);

            // Para cima até o limite.
            _input.Held.Look = new Vector2(0f, 400f);
            yield return new WaitForSeconds(0.8f);
            _input.Held.Look = Vector2.zero;
            Assert.AreEqual(-FirstPersonCamera.MaxPitch, cam.Pitch, 0.01f);
            Assert.Greater(cam.AimDirection.y, 0f);
            // Andar continua indo para onde a câmera olha (no plano).
            Assert.AreEqual(0f, cam.PlanarForward.y, 1e-4f);
            Assert.IsNotNull(director);
        }

        [UnityTest]
        public IEnumerator CameraViewChoiceOnTitleIsSavedPerProfile()
        {
            var store = new MemorySaveStore();
            var screen = TitleScreen.Create(_game, store, _root.transform);
            ViewMode? asked = null;
            screen.PlayRequested += (_, m) => asked = m;
            yield return null;
            Assert.IsTrue(screen.ViewButton.Button.gameObject.activeInHierarchy, "o botão de vista aparece sempre");
            Assert.AreEqual(ViewMode.Screen, screen.View);
            Assert.AreEqual("robot-back", screen.ViewButton.IconName);

            screen.ViewButton.Button.onClick.Invoke();
            Assert.AreEqual(ViewMode.FirstPerson, screen.View);
            Assert.AreEqual("eye", screen.ViewButton.IconName);
            screen.PlayButton.onClick.Invoke();
            Assert.AreEqual(ViewMode.FirstPerson, asked);

            // O óculos ligado vale no lugar da vista escolhida.
            screen.SetGoggles(true);
            screen.PlayButton.onClick.Invoke();
            Assert.AreEqual(ViewMode.Goggles, asked);
            screen.SetGoggles(false);

            // Outro perfil tem a sua própria escolha.
            screen.Select(1);
            Assert.AreEqual(ViewMode.Screen, screen.View);
            screen.Select(0);
            Assert.AreEqual(ViewMode.FirstPerson, screen.View);

            // Sem óculos (iPad) o botão de vista continua lá.
            screen.ShowGoggles = false;
            Assert.IsTrue(screen.ViewButton.Button.gameObject.activeInHierarchy);

            // Reabrir a abertura com o mesmo save traz a escolha de volta.
            Object.Destroy(screen.gameObject);
            yield return null;
            var again = TitleScreen.Create(_game, store, _root.transform);
            yield return null;
            Assert.AreEqual(0, again.Slot);
            Assert.AreEqual(ViewMode.FirstPerson, again.View);
            Assert.AreEqual("eye", again.ViewButton.IconName);
        }

        [UnityTest]
        public IEnumerator CameraViewChangesFromPauseRightAway()
        {
            var director = CameraDirector.Create(_game, _root.transform);
            var pause = PauseMenu.Create(_game, _root.transform);
            pause.ViewRequested += director.Switch;
            yield return null;
            pause.Open();
            Assert.AreEqual(ViewMode.Screen, pause.ViewButton.Shown);
            Assert.AreEqual("robot-back", pause.ViewButton.IconName);

            pause.ViewButton.Button.onClick.Invoke();
            yield return null;
            Assert.IsTrue(pause.IsOpen, "a pausa continua aberta");
            Assert.IsTrue(_game.Camera.FirstPerson);
            Assert.IsFalse(_game.Camera.Goggles);
            Assert.AreEqual("eye", pause.ViewButton.IconName);

            pause.ViewButton.Button.onClick.Invoke();
            yield return null;
            Assert.IsInstanceOf<ThirdPersonCamera>(_game.Camera);
            Assert.AreEqual("robot-back", pause.ViewButton.IconName);
            pause.Close();
        }

        [UnityTest]
        public IEnumerator CameraViewChangeFromPauseIsSavedInApp()
        {
            var store = new MemorySaveStore();
            var app = GameApp.Create(store);
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter("floresta-1");
            app.Story.Advance(999f);
            yield return null;
            var pause = app.GetComponentInChildren<PauseMenu>();
            pause.Open();
            pause.ViewButton.Button.onClick.Invoke();
            yield return null;
            Assert.IsTrue(app.Game.Camera.FirstPerson);
            Assert.IsFalse(app.Game.Camera.Goggles);
            Assert.AreEqual(ViewMode.FirstPerson, ViewChoice.Load(store, 0));
            // Um save do jogo depois da troca não apaga a escolha.
            app.Game.Events.Publish(new CheckpointReached { Position = app.Game.Player.Body.position });
            yield return null;
            Assert.AreEqual(ViewMode.FirstPerson, ViewChoice.Load(store, 0));
            pause.Close();
            Object.Destroy(app.gameObject);
            yield return null;
        }

        // ------------------------------------------------ toque de verdade atrás da abertura

        [UnityTest]
        public IEnumerator CameraTitleTapOnJumpSpotDoesNotPlay()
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
                app.Title.ShowGoggles = false; // como no iPad: o botão de vista fica no canto, onde mora o pulo
                var plays = 0;
                app.Title.PlayRequested += (_, __) => plays++;
                var touch = app.GetComponentInChildren<TouchInput>(true);
                yield return new WaitForSeconds(0.2f);
                Assert.IsTrue(app.Title.Visible);
                Assert.IsFalse(touch.Playing, "com a abertura na frente o toque não é jogo");

                var jumps = 0;
                // Toque no lugar do botão de pulo.
                yield return Tap(screen, 1, touch.JumpCenter, () => { if (app.Game.Input.Frame.JumpPressed) jumps++; });
                Assert.AreEqual(0, jumps, "o pulo escondido não pode valer");
                Assert.AreEqual(0, plays, "não pode começar a jogar");
                Assert.IsTrue(app.Title.Visible);

                // Toque no botão de vista, que fica na mesma região: troca a vista e só isso.
                var before = app.Title.View;
                var rect = app.Title.ViewButton.Rect;
                var at = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
                yield return Tap(screen, 2, at, () => { if (app.Game.Input.Frame.JumpPressed) jumps++; });
                Assert.AreEqual(0, jumps);
                Assert.AreEqual(0, plays);
                Assert.IsTrue(app.Title.Visible);
                Assert.AreNotEqual(before, app.Title.View, "o toque no botão de vista troca a vista");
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

        // Encosta, segura uns quadros e solta, conferindo o quadro de comandos a cada passo.
        private static IEnumerator Tap(Touchscreen screen, int id, Vector2 at, System.Action check)
        {
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = UnityEngine.InputSystem.TouchPhase.Began, position = at });
            for (var i = 0; i < 4; i++) { yield return null; check(); }
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = at });
            for (var i = 0; i < 4; i++) { yield return null; check(); }
        }
    }
}
