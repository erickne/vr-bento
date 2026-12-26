using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Bento.Tests
{
    /// <summary>O diretor de cenas: toca uma vez, só pula depois de 2 s, pausa o mundo, devolve a câmera e não tira a cabeça do óculos.</summary>
    public class CutscenePlayTests
    {
        private const float MaxWaitSeconds = 8f;
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private GameObject _root;
        private CutsceneDirector _director;
        private readonly HashSet<string> _seen = new HashSet<string>();
        private readonly List<Vector3?> _staged = new List<Vector3?>();
        private readonly List<Object> _made = new List<Object>();

        private static CutsceneBook Book(float seconds, string shotTarget = "hero:0,0,8", string actor = "prop:g") => new CutsceneBook
        {
            story = "teste",
            scenes = new[]
            {
                new CutsceneDef
                {
                    id = "s1", level = "t", trigger = Cutscene.MissionEnd, mission = "m", seconds = seconds,
                    shots = new[]
                    {
                        new CutsceneShot { type = Cutscene.ShotHero, target = "hero", seconds = 1f },
                        new CutsceneShot { type = Cutscene.ShotLook, target = shotTarget, seconds = 2f },
                    },
                    actions = new[]
                    {
                        new CutsceneAction { at = 0f, act = Cutscene.ActSpawn, prop = "x", target = "hero", offset = new Vector3(0f, 0f, 4f), name = "g" },
                        new CutsceneAction { at = 0.5f, act = Cutscene.ActWave, actor = actor, seconds = 1f },
                    }
                }
            }
        };

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input, new Vector3(0f, 0f, 0f));
            _root = new GameObject("CutsceneTest");
            _seen.Clear();
            _staged.Clear();
            _director = MakeDirector(Book(3f));
        }

        private CutsceneDirector MakeDirector(CutsceneBook book)
        {
            var d = CutsceneDirector.Create(_game, _root.transform);
            d.TextLoader = _ => null;
            d.ClipLoader = _ => null;
            d.IsSeen = id => _seen.Contains(id);
            d.MarkSeen = id => _seen.Add(id);
            d.StageBipe = (at, look) => _staged.Add(at);
            d.UseBook(book, "teste");
            d.UseLevel("t", null);
            return d;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            if (_game.LevelRoot != null) Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private IEnumerator UntilPlaying()
        {
            for (var t = 0f; !_director.Playing && t < MaxWaitSeconds; t += Time.deltaTime) yield return null;
            Assert.IsTrue(_director.Playing, "a cena não começou");
        }

        private IEnumerator UntilIdle()
        {
            for (var t = 0f; _director.Busy && t < MaxWaitSeconds; t += Time.deltaTime) yield return null;
            Assert.IsFalse(_director.Busy, "a cena não acabou");
        }

        private void Trigger() => _game.Events.Publish(new MissionCompleted { Mission = "m" });

        [UnityTest]
        public IEnumerator PlaysOnceNotTwice()
        {
            _director.ClockSpeed = 4f;
            Trigger();
            yield return UntilPlaying();
            CollectionAssert.DoesNotContain(_seen, "s1", "só conta como vista quando acaba (cartão 117)");
            yield return UntilIdle();
            CollectionAssert.Contains(_seen, "s1", "acabou: vista");
            Assert.AreEqual(1, _director.PlayedCount);

            Trigger();
            for (var i = 0; i < 30; i++) yield return null;
            Assert.IsFalse(_director.Busy);
            Assert.AreEqual(1, _director.PlayedCount, "na segunda vez não toca");

            // Outra partida com o mesmo save: também não toca.
            var other = MakeDirector(Book(3f));
            Assert.IsFalse(other.Play("s1"));
            other.ClockSpeed = 4f;
            Trigger();
            for (var i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(0, other.PlayedCount);
        }

        [UnityTest]
        public IEnumerator SkipsOnlyAfterTwoSeconds()
        {
            Object.Destroy(_director.gameObject);
            _director = MakeDirector(Book(8f));
            Assert.IsTrue(_director.Play("s1"));
            yield return UntilPlaying();
            yield return Press();
            Assert.Less(_director.Elapsed, CutsceneDirector.SkipAfterSeconds);
            Assert.IsTrue(_director.Playing && !_director.Returning, "antes de 2 s o botão não pula");

            while (_director.Elapsed < CutsceneDirector.SkipAfterSeconds + 0.1f) yield return null;
            yield return Press();
            Assert.IsTrue(_director.Returning, "depois de 2 s qualquer botão pula");
            yield return UntilIdle();
            Assert.Less(_director.Elapsed, 4f);
        }

        private IEnumerator Press()
        {
            _input.Held.UsePressed = true;
            yield return null;
            yield return null;
            _input.Held.UsePressed = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator WorldPausesAndChildIsSafeThenAllResumes()
        {
            var hazard = MechanicBehaviour.Create<CutsceneTestHazard>(new SpawnContext
            {
                Game = _game, Parent = _game.LevelRoot, Position = new Vector3(3f, 0f, 0f), Args = Params.Empty
            }, "Hazard");
            var shot = new GameObject("Shot");
            shot.transform.SetParent(_game.LevelRoot, false);
            shot.AddComponent<CutsceneTestShot>();
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.SetParent(_game.LevelRoot, false);
            ball.transform.position = new Vector3(-5f, 20f, 0f);
            var body = ball.AddComponent<Rigidbody>();
            var lives = new Lives(_game, DifficultyLevel.Normal);
            _player.Grounded = false;
            yield return null;
            yield return null;
            Assert.Greater(_player.Respawns, 0, "o perigo pega a criança fora da cena");

            Assert.IsTrue(_director.Play("s1"));
            yield return UntilPlaying();
            Assert.IsTrue(_game.Pause.Active);
            Assert.IsTrue(_player.Frozen, "a criança não anda durante a cena");
            Assert.IsTrue(_player.Held, "no ar a criança não cai durante a cena");
            var respawns = _player.Respawns;
            var hazardAt = hazard.transform.position;
            var shotAt = shot.transform.position;
            var ballAt = ball.transform.position;
            var hearts = lives.Left;
            _game.Events.Publish(new PlayerRespawned { Position = Vector3.zero });
            for (var i = 0; i < 20; i++) yield return null;
            Assert.AreEqual(respawns, _player.Respawns, "ninguém pega a criança durante a cena");
            Assert.AreEqual(hearts, lives.Left, "coração não cai durante a cena");
            Assert.AreEqual(hazardAt, hazard.transform.position, "o vilão não anda");
            Assert.AreEqual(shotAt, shot.transform.position, "o projétil não anda");
            Assert.Less(Vector3.Distance(ballAt, ball.transform.position), 0.01f, "a física não anda");

            yield return UntilIdle();
            Assert.IsFalse(_game.Pause.Active);
            Assert.IsFalse(_player.Frozen, "a criança volta a andar");
            Assert.IsFalse(_player.Held);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(hazard.transform.position.x, hazardAt.x, "o vilão volta a andar");
            Assert.Greater(shot.transform.position.z, shotAt.z, "o projétil volta a andar");
            Assert.Less(ball.transform.position.y, ballAt.y, "a física volta");
            Assert.IsFalse(body.isKinematic);
            Assert.Greater(_player.Respawns, respawns);
            lives.Dispose();
        }

        [UnityTest]
        public IEnumerator CameraGoesAwayAndComesBackBehindTheHero()
        {
            _player.Body.rotation = Quaternion.Euler(0f, 30f, 0f);
            var rig = ThirdPersonCamera.Create(_game, null);
            _made.Add(rig.gameObject);
            _game.Camera = rig;
            rig.Follow(_player);
            rig.Snap();
            for (var i = 0; i < 5; i++) yield return null;
            var startPos = rig.transform.position;
            var startRot = rig.transform.rotation;

            _director.ClockSpeed = 2f;
            Assert.IsTrue(_director.Play("s1"));
            yield return UntilPlaying();
            while (_director.Elapsed < 1.5f) yield return null;
            Assert.Greater(Vector3.Distance(rig.transform.position, startPos), 1f, "a câmera sai da criança");
            Assert.IsTrue(_director.DrivesCamera);
            Assert.IsNotNull(_director.Frame, "faixas de cinema na tela");

            yield return UntilIdle();
            yield return null;
            Assert.Less(Vector3.Distance(rig.transform.position, startPos), 0.3f, "volta para trás da criança");
            Assert.Less(Quaternion.Angle(rig.transform.rotation, startRot), 5f);
        }

        [UnityTest]
        public IEnumerator GogglesNeverMoveTheHead()
        {
            var head = new GameObject("Head").AddComponent<Camera>();
            _made.Add(head.gameObject);
            head.transform.SetPositionAndRotation(new Vector3(0f, 1.05f, 0f), Quaternion.Euler(10f, 45f, 0f));
            _game.Camera = new FakeCamera { FirstPerson = true, Goggles = true, Camera = head };
            var pos = head.transform.position;
            var rot = head.transform.rotation;

            Assert.IsTrue(_director.Play("s1"));
            yield return UntilPlaying();
            Assert.IsFalse(_director.DrivesCamera);
            Assert.IsNull(_director.Frame, "sem faixas no óculos");
            for (var i = 0; i < 20; i++)
            {
                yield return null;
                Assert.AreEqual(pos, head.transform.position, "a cabeça fica onde a criança pôs");
                Assert.AreEqual(rot, head.transform.rotation);
            }
            Assert.IsTrue(_director.Spotlight != null && _director.Spotlight.Visible, "luz no que importa");
            Assert.IsTrue(_staged.Exists(p => p.HasValue), "o Bipe vai apontar");
            _director.ClockSpeed = 4f;
            yield return UntilIdle();
            Assert.IsFalse(_staged[_staged.Count - 1].HasValue, "o Bipe volta para a criança");
        }

        [UnityTest]
        public IEnumerator MissingTargetFramesHeroAndBipe()
        {
            Object.Destroy(_director.gameObject);
            _director = MakeDirector(Book(3f, "kind:nao-existe", "prop:nao-existe"));
            _director.ClockSpeed = 4f;
            Assert.IsTrue(_director.Play("s1"));
            yield return UntilPlaying();
            while (_director.Elapsed < 1.2f) yield return null;
            Assert.Greater(_director.Fallbacks, 0);
            Assert.Less(Vector3.Distance(_director.CameraPose.position, _player.Center), 8f, "câmera perto da criança");
            yield return UntilIdle();
        }

        [UnityTest]
        public IEnumerator SceneLastsTheVoiceOrItsSeconds()
        {
            var clip = AudioClip.Create("voz", 44100 * 4, 1, 44100, false);
            _made.Add(clip);
            _director.ClipLoader = path => path.EndsWith("/s1") ? clip : null;
            Assert.IsTrue(_director.Play("s1"));
            yield return UntilPlaying();
            Assert.Greater(_director.Duration, 4f, "a cena nunca acaba antes da fala");
            _director.ClockSpeed = 8f;
            yield return UntilIdle();

            Object.Destroy(_director.gameObject);
            _seen.Clear();
            _director = MakeDirector(Book(3f));
            Assert.IsTrue(_director.Play("s1"));
            yield return UntilPlaying();
            Assert.AreEqual(3f, _director.Duration, 0.01f, "sem áudio a cena dura seus segundos");
            _director.ClockSpeed = 8f;
            yield return UntilIdle();
        }

        [Test]
        public void IdleDirectorAllocatesNothing()
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var update = (Action)typeof(CutsceneDirector).GetMethod("Update", flags).CreateDelegate(typeof(Action), _director);
            var late = (Action)typeof(CutsceneDirector).GetMethod("LateUpdate", flags).CreateDelegate(typeof(Action), _director);
            for (var i = 0; i < 10; i++) { update(); late(); }
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++) { update(); late(); }
            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before, "parado, o diretor não aloca nada por quadro");
        }
    }
}
