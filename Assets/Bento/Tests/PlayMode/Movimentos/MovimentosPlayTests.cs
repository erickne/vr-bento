using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Combinações e dancinhas com o corpo de verdade, joystick e toque de mentira (cartão 65).</summary>
    public class MovimentosPlayTests
    {
        private GameContext _game;
        private FakePlayer _fake;
        private ScriptedInput _input;
        private GameObject _floor;
        private PlayerMotor _motor;
        private readonly List<GameObject> _extra = new List<GameObject>();
        private readonly List<ActionMove> _moves = new List<ActionMove>();
        // Longe da origem: outros testes podem deixar peças lá, e o robô tropeça nelas.
        private static readonly Vector3 Origin = new Vector3(400f, 0f, 400f);
        private static Vector3 At(float x, float y, float z) => Origin + new Vector3(x, y, z);

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _fake, out _input);
            _floor = TestKit.Floor();
            _floor.transform.position = At(0f, -0.5f, 0f);
            _motor = PlayerMotor.Create(_game, _game.LevelRoot);
            _motor.Teleport(At(0f, 0.05f, 0f), 0f);
            _moves.Clear();
            _game.Events.Subscribe<ActionMove>(m => _moves.Add(m));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            _extra.Clear();
            Object.Destroy(_fake.Body.gameObject);
            Object.Destroy(_floor);
            Object.Destroy(_game.LevelRoot.gameObject);
        }

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        private static IEnumerator Seconds(float s)
        {
            var end = Time.time + s;
            while (Time.time < end) yield return null;
        }

        // Um aperto de um quadro no comando de mentira.
        private IEnumerator Press(System.Action<bool> set)
        {
            set(true);
            yield return null;
            set(false);
        }

        private IEnumerator RunForward(float seconds)
        {
            _input.Held.Move = Vector2.up;
            yield return Press(v => _input.Held.Run = v);
            yield return Seconds(seconds);
            Assert.IsTrue(_motor.RunOn);
        }

        private bool Saw(string kind) => _moves.Exists(m => m.Kind == kind);

        [UnityTest]
        public IEnumerator MovimentosRunningJumpDivesWithPoseTrailAndEvent()
        {
            yield return Frames(10);
            yield return RunForward(0.5f);
            _input.Held.JumpHeld = true;
            yield return Press(v => _input.Held.JumpPressed = v);
            yield return Frames(3);
            Assert.IsTrue(_motor.Diving);
            Assert.IsTrue(Saw("dive"));
            Assert.AreEqual("dive", _motor.Avatar.Move);
            Assert.IsTrue(_motor.Avatar.TrailOn, "rastro no mergulho");
            yield return Seconds(1f);
            Assert.IsTrue(_motor.Grounded);
            Assert.IsFalse(_motor.Diving);
            Assert.AreEqual("", _motor.Avatar.Move);
        }

        [UnityTest]
        public IEnumerator MovimentosRunningTowardAWallKeepsTheHighJumpAndThenWallJumps()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = At(0f, 2.5f, 3f);
            wall.transform.localScale = new Vector3(6f, 5f, 0.5f);
            _extra.Add(wall);
            yield return Frames(10);
            yield return RunForward(0.2f);
            _input.Held.JumpHeld = true;
            yield return Press(v => _input.Held.JumpPressed = v);
            yield return Frames(2);
            Assert.IsFalse(_motor.Diving, "parede na frente: pulo alto, não mergulho");
            // Tempo de jogo, não quadros: em lote os quadros são curtíssimos.
            var end = Time.time + 1.2f;
            while (Time.time < end && !Saw("walljump"))
            {
                yield return Press(v => _input.Held.JumpPressed = v);
                yield return Seconds(0.05f);
            }
            Assert.IsTrue(Saw("walljump"), "encostado na parede, correndo, o pulo empurra para longe");
            yield return Frames(5);
            Assert.Less(_motor.Velocity.z, 0f);
        }

        [UnityTest]
        public IEnumerator MovimentosSlideBreaksACrateInThePath()
        {
            MoveMechanics.Register(_game.Mechanics);
            var crate = _game.Mechanics.Spawn("crate", TestKit.At(_game, At(0.8f, 0f, 5.5f))).GetComponent<Crate>();
            yield return Frames(10);
            yield return RunForward(0.3f);
            yield return Press(v => _input.Held.ActionPressed = v);
            yield return Frames(3);
            Assert.IsTrue(_motor.Sliding);
            Assert.AreEqual("slide", _motor.Avatar.Move);
            yield return Seconds(0.7f);
            Assert.GreaterOrEqual(_moves.FindAll(m => m.Kind == "slide").Count, 3, "avisa ao longo do caminho");
            Assert.IsTrue(crate.Broken, "a caixa no caminho quebra");
        }

        [UnityTest]
        public IEnumerator MovimentosSpinInTheAirFlipsTheAvatar()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); // degrau longe: pulo alto, para ter tempo no ar
            wall.transform.position = At(0f, 0.5f, 2.9f);
            _extra.Add(wall);
            yield return Frames(10);
            yield return RunForward(0.1f);
            _input.Held.JumpHeld = true;
            yield return Press(v => _input.Held.JumpPressed = v);
            yield return Frames(10);
            yield return Press(v => _input.Held.JumpPressed = v);
            Assert.IsTrue(Saw("spin"));
            Assert.IsTrue(_motor.Avatar.Spinning);
        }

        [UnityTest]
        public IEnumerator MovimentosDanceLoopsFacesTheCameraAndStopsWhenWalking()
        {
            yield return Seconds(0.2f);
            yield return Press(v => _input.Held.Dance = v ? 3 : 0);
            var why = "";
            var end = Time.time + 0.5f;
            while (Time.time < end)
            {
                yield return null;
                if (!_motor.Dancing && why.Length == 0) why = $"parou em t={Time.time - end + 0.5f:F3} g={_motor.Grounded} v={_motor.Velocity} p={_motor.Body.position}";
            }
            Assert.IsTrue(_motor.Dancing, why);
            Assert.AreEqual(3, _motor.Avatar.DanceIndex);
            Assert.Greater(Vector3.Dot(_motor.Body.forward, Vector3.back), 0.5f, "vira de frente para a câmera");
            var at = _motor.Body.position;
            yield return Seconds(1.8f);
            Assert.IsTrue(_motor.Dancing, "em laço");
            Assert.Less(Vector3.Distance(at, _motor.Body.position), 0.05f, "dança parado");
            _input.Held.Move = Vector2.right;
            yield return Frames(3);
            Assert.IsFalse(_motor.Dancing);
            Assert.AreEqual(0, _motor.Avatar.DanceIndex);
        }

        [UnityTest]
        public IEnumerator MovimentosDpadMoveOnAnAnalogPadDoesNotWalk()
        {
            yield return Frames(10);
            var at = _motor.Body.position;
            _input.Held.Move = Vector2.up;
            _input.Held.MoveIsDpad = true;
            yield return Seconds(0.5f);
            Assert.Less(Vector3.Distance(at, _motor.Body.position), 0.05f);
            _input.Held.MoveIsDpad = false;
            yield return Seconds(0.3f);
            Assert.Greater(Vector3.Distance(at, _motor.Body.position), 0.5f);
        }

        [UnityTest]
        public IEnumerator MovimentosBipeCreatureAndWristDanceAlong()
        {
            CaptureMechanics.Register(_game.Mechanics);
            var bipe = Bipe.Attach(_game, _game.LevelRoot);
            var creature = _game.Mechanics.Spawn("creature", TestKit.At(_game, At(3f, 0f, 0f), "species=fox;behavior=sleepy")).GetComponent<Creature>();
            var far = _game.Mechanics.Spawn("creature", TestKit.At(_game, At(20f, 0f, 0f), "species=bunny;behavior=sleepy")).GetComponent<Creature>();
            var head = new GameObject("Head");
            _extra.Add(head);
            var wrist = WristHud.Create(_game, head.transform);
            yield return Frames(10);
            Assert.IsFalse(bipe.Dancing);
            yield return Press(v => _input.Held.Dance = v ? 1 : 0);
            yield return Seconds(0.3f);
            Assert.IsTrue(bipe.Dancing, "o Bipe dança junto");
            Assert.IsTrue(creature.WatchingDance, "bicho perto olha e pula");
            Assert.IsFalse(far.WatchingDance, "bicho longe nem liga");
            Assert.IsTrue(wrist.Swaying);
            yield return Press(v => _input.Held.JumpPressed = v);
            yield return Frames(2);
            Assert.IsFalse(bipe.Dancing);
            Assert.IsFalse(creature.WatchingDance);
        }

        [UnityTest]
        public IEnumerator MovimentosGamepadDpadDancesOnlyAfterTheStickWasUsed()
        {
            var settings = InputSystem.settings;
            var keepEditor = settings.editorInputBehaviorInPlayMode;
            var keepBackground = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var pad = InputSystem.AddDevice<Gamepad>();
            pad.MakeCurrent();
            var source = new GamepadInput();
            try
            {
                // Controle só de direcional (o analógico nunca mexeu): o direcional anda.
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.DpadUp));
                InputSystem.Update();
                var f = source.Read();
                Assert.AreEqual(0, f.Dance);
                Assert.IsFalse(f.MoveIsDpad);
                Assert.Greater(f.Move.y, 0.5f);
                InputSystem.QueueStateEvent(pad, new GamepadState());
                InputSystem.Update();
                source.Read();

                // O analógico mexeu: a partir daí o direcional dança.
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0f, 1f) });
                InputSystem.Update();
                source.Read();
                Assert.IsTrue(source.DpadDances);
                InputSystem.QueueStateEvent(pad, new GamepadState());
                InputSystem.Update();
                source.Read();

                var dances = new[] { GamepadButton.DpadUp, GamepadButton.DpadRight, GamepadButton.DpadDown, GamepadButton.DpadLeft };
                for (var i = 0; i < 4; i++)
                {
                    InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(dances[i]));
                    InputSystem.Update();
                    f = source.Read();
                    Assert.AreEqual(i + 1, f.Dance, dances[i].ToString());
                    Assert.IsTrue(f.MoveIsDpad, "os menus ainda recebem o direcional, mas o robô não anda");
                    InputSystem.QueueStateEvent(pad, new GamepadState());
                    InputSystem.Update();
                    source.Read();
                }

                // O botão de cima (trocar item, cartão 62) não é o direcional: não dança.
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.North));
                InputSystem.Update();
                f = source.Read();
                Assert.AreEqual(0, f.Dance);
                Assert.IsTrue(f.SwitchToolPressed);
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
                settings.editorInputBehaviorInPlayMode = keepEditor;
                settings.backgroundBehavior = keepBackground;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator MovimentosGamepadRunPlusJumpDivesThroughTheRouter()
        {
            var settings = InputSystem.settings;
            var keepEditor = settings.editorInputBehaviorInPlayMode;
            var keepBackground = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var pad = InputSystem.AddDevice<Gamepad>();
            pad.MakeCurrent();
            try
            {
                InputRouter.Create(_game, _game.LevelRoot, new GamepadInput());
                yield return Frames(10);
                var forward = new GamepadState { leftStick = new Vector2(0f, 1f) };
                InputSystem.QueueStateEvent(pad, forward);
                yield return Frames(20);
                // Ombro esquerdo (correr) e A (pulo) quase juntos: mergulho.
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0f, 1f) }.WithButton(GamepadButton.LeftShoulder));
                yield return Frames(3);
                InputSystem.QueueStateEvent(pad, forward);
                yield return Frames(3);
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0f, 1f) }.WithButton(GamepadButton.South));
                yield return Frames(3);
                Assert.IsTrue(Saw("dive"));
                Assert.IsTrue(_motor.RunOn);
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return Seconds(1f);

                // Direcional dança (o analógico já mexeu).
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.DpadLeft));
                yield return Frames(3);
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return Frames(3);
                Assert.AreEqual(4, _motor.DanceIndex);
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
                settings.editorInputBehaviorInPlayMode = keepEditor;
                settings.backgroundBehavior = keepBackground;
            }
        }

        [UnityTest]
        public IEnumerator MovimentosTouchHoldOnTheRobotDancesAndHintBlinksWhileRunning()
        {
            var settings = InputSystem.settings;
            var keepEditor = settings.editorInputBehaviorInPlayMode;
            var keepBackground = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var screen = InputSystem.AddDevice<Touchscreen>();
            var camGo = new GameObject("TestCamera");
            _extra.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            camGo.transform.position = At(0f, 2.5f, -5f);
            camGo.transform.LookAt(At(0f, 0.6f, 0f));
            ((FakeCamera)_game.Camera).Camera = cam;
            try
            {
                var touch = TouchInput.Create(_game, _game.LevelRoot);
                InputRouter.Create(_game, _game.LevelRoot, touch);
                yield return Frames(10);

                var robot = (Vector2)cam.WorldToScreenPoint(_motor.Center);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 5, phase = UnityEngine.InputSystem.TouchPhase.Began, position = robot });
                yield return Frames(2);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 5, phase = UnityEngine.InputSystem.TouchPhase.Stationary, position = robot });
                yield return Seconds(0.6f);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 5, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = robot });
                yield return Frames(3);
                Assert.IsTrue(_motor.Dancing, "segurar o dedo no robô faz dançar");
                Assert.AreEqual(1, _motor.DanceIndex);

                // Correr pelo botão e andar pelo direcional: a dica pisca.
                Assert.IsFalse(touch.ComboHintShowing);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 6, phase = UnityEngine.InputSystem.TouchPhase.Began, position = touch.RunCenter });
                yield return Frames(2);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 6, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = touch.RunCenter });
                yield return Frames(2);
                var stick = new Vector2(Screen.width * 0.2f, Screen.height * 0.3f);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 7, phase = UnityEngine.InputSystem.TouchPhase.Began, position = stick });
                yield return Frames(2);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 7, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = stick + new Vector2(0f, Screen.height * 0.2f) });
                yield return Seconds(0.6f);
                Assert.IsTrue(_motor.RunOn);
                Assert.IsTrue(touch.ComboHintShowing, "Pular e Correr piscam juntos");

                // Pulo correndo (mergulho): a dica some de vez.
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 8, phase = UnityEngine.InputSystem.TouchPhase.Began, position = touch.JumpCenter });
                yield return Frames(2);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 8, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = touch.JumpCenter });
                yield return Seconds(1f);
                Assert.IsTrue(Saw("dive"));
                Assert.IsFalse(touch.ComboHintShowing);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 7, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = stick });
                yield return null;
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
                settings.editorInputBehaviorInPlayMode = keepEditor;
                settings.backgroundBehavior = keepBackground;
            }
        }
    }
}
