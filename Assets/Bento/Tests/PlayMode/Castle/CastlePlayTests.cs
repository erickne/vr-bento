using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>As construções grandes com o corpo de verdade: subir a torre, cruzar a muralha, portão, elevador, passagem secreta.</summary>
    public class CastlePlayTests
    {
        private GameContext _game;
        private FakePlayer _fake;
        private ScriptedInput _input;
        private readonly List<GameObject> _extra = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _fake, out _input);
            CastleMechanics.Register(_game.Mechanics);
            _extra.Add(TestKit.Floor(120f));
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_fake.Body.gameObject);
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            _extra.Clear();
        }

        private T Spawn<T>(string name, Vector3 at, string args = "", float yaw = 0f) where T : Component =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args, yaw)).GetComponent<T>();

        private PlayerMotor Body(Vector3 at)
        {
            var motor = PlayerMotor.Create(_game, _game.LevelRoot);
            motor.Teleport(at, 0f);
            return motor;
        }

        private FakeCamera Cam => (FakeCamera)_game.Camera;

        [UnityTest]
        public IEnumerator Tower_ClimbsTheSpiralToTheRoof()
        {
            var tower = Spawn<CastleTower>("castletower", Vector3.zero, "floors=3;door=s");
            var route = tower.Site.Route;
            var motor = Body(route[0] + Vector3.up * 0.05f);
            yield return null;
            yield return CastlePilot.Walk(motor, Cam, _input, route, 9f);
            Assert.Greater(motor.Body.position.y, tower.TopY - 0.3f, "chegou ao teto: " + motor.Body.position);
            Assert.IsTrue(motor.Grounded);
        }

        [UnityTest]
        public IEnumerator Wall_CrossesTheWalkwayWithoutFallingEvenPushingSideways()
        {
            var wall = Spawn<CastleWall>("castlewall", Vector3.zero, "length=14;h=7");
            var motor = Body(new Vector3(-6f, wall.Height + 0.05f, 0f));
            yield return null;
            var end = Time.time + 4f;
            var lowest = motor.Body.position.y;
            var side = 1f;
            while (Time.time < end && motor.Body.position.x < 6f)
            {
                Cam.PlanarForward = Vector3.right;
                side = Mathf.Repeat(Time.time, 1f) < 0.5f ? 1f : -1f;   // empurra para um lado e para o outro
                _input.Held.Move = new Vector2(side, 1f).normalized;
                _input.Held.Run = true;
                lowest = Mathf.Min(lowest, motor.Body.position.y);
                yield return null;
            }
            _input.Held.Move = Vector2.zero;
            Assert.Greater(motor.Body.position.x, 4f, "atravessou");
            Assert.Greater(lowest, wall.Height - 0.3f, "não caiu pelas ameias");
        }

        [UnityTest]
        public IEnumerator Gate_LeverOpensPortcullisAndLowersTheDrawbridge()
        {
            var gate = Spawn<CastleGate>("castlegate", Vector3.zero, "length=8;h=7;moat=1;signal=gate");
            Spawn<CastleLever>("castlelever", new Vector3(3f, 0f, -14f), "signal=gate");
            _fake.Body.position = new Vector3(30f, 0f, 30f);
            yield return null;
            Assert.IsFalse(gate.IsOpen);
            Assert.IsNotNull(gate.Bridge);
            Assert.IsFalse(gate.Bridge.IsDown);
            _fake.Body.position = new Vector3(3f, 0f, -14.5f);
            yield return new WaitForSeconds(3.5f);
            Assert.IsTrue(gate.IsOpen, "grade subiu");
            Assert.IsTrue(gate.Bridge.IsDown, "ponte desceu");
        }

        [UnityTest]
        public IEnumerator Lift_CarriesTheChildFromTheGroundToTheTop()
        {
            var lift = Spawn<Lift>("lift", Vector3.zero, "h=7");
            var motor = Body(new Vector3(0f, 0.1f, 0f));
            var end = Time.time + 7.5f;
            while (Time.time < end && motor.Body.position.y < lift.Rise - 0.3f) yield return null;
            Assert.Greater(motor.Body.position.y, lift.Rise - 0.3f, "subiu junto: " + motor.Body.position);
            Assert.Less(Mathf.Abs(motor.Body.position.x), 1.2f, "continua em cima da plataforma");
        }

        [UnityTest]
        public IEnumerator SecretDoor_AndBookcase_OpenWhenTheChildLeansOnThem()
        {
            var wall = Spawn<SecretDoor>("secretdoor", Vector3.zero);
            var shelf = Spawn<Bookcase>("bookcase", new Vector3(20f, 0f, 0f));
            _fake.Body.position = new Vector3(0f, 0f, -0.7f);
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(wall.IsOpen, "parede falsa");
            Assert.IsFalse(shelf.IsOpen, "a estante longe fica fechada");
            _fake.Body.position = new Vector3(20f, 0f, -0.7f);
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(shelf.IsOpen, "estante girou");
        }

        [UnityTest]
        public IEnumerator Castle_EachSizeBuildsAndRunsWithoutErrors()
        {
            _fake.Body.position = new Vector3(0f, 0f, -60f);
            foreach (var size in new[] { "small", "medium", "large" })
            {
                var castle = Spawn<Castle>("castle", Vector3.zero, "size=" + size);
                for (var i = 0; i < 3; i++) yield return null;
                Assert.Greater(castle.Towers.Count, 3);
                Object.Destroy(castle.gameObject);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Mood_BlendsInsideNestedAndBackOutAndRespawnLandsInTheRightMood()
        {
            var dark = Shader.PropertyToID("_VrDark");
            Shader.SetGlobalFloat(dark, 0f);
            var outer = Spawn<MoodZone>("mood", Vector3.zero, "theme=cave;w=10;h=5;d=10;dark=0.6");
            var inner = Spawn<MoodZone>("mood", new Vector3(3f, 0f, 3f), "theme=ice;w=3;h=3;d=3;dark=0.2");
            var director = _game.LevelRoot.GetComponent<MoodDirector>();
            _fake.Body.position = new Vector3(30f, 0f, 0f);
            yield return null;
            yield return null;
            Assert.IsNull(director.Current);

            _fake.Body.position = Vector3.zero;
            yield return new WaitForSeconds(0.5f);
            var mid = Shader.GetGlobalFloat(dark);
            Assert.Greater(mid, 0.02f, "começou a escurecer");
            Assert.Less(mid, 0.58f, "aos poucos");
            yield return new WaitForSeconds(0.8f);
            Assert.AreSame(outer, director.Current);
            Assert.AreEqual(0.6f, Shader.GetGlobalFloat(dark), 0.02f);

            _fake.Body.position = new Vector3(3f, 0f, 3f);
            yield return new WaitForSeconds(1.2f);
            Assert.AreSame(inner, director.Current, "a de dentro ganha");
            Assert.AreEqual(0.2f, Shader.GetGlobalFloat(dark), 0.02f);

            _fake.Body.position = new Vector3(30f, 0f, 0f);
            yield return new WaitForSeconds(1.2f);
            Assert.IsNull(director.Current);
            Assert.AreEqual(0f, Shader.GetGlobalFloat(dark), 0.02f, "voltou tudo ao sair");

            _fake.RespawnPoint = Vector3.zero;
            _fake.Respawn();
            yield return null;
            yield return null;
            Assert.AreSame(outer, director.Current);
            Assert.AreEqual(0.6f, Shader.GetGlobalFloat(dark), 0.02f, "renascer dentro já começa no clima de dentro");
        }

        [UnityTest]
        public IEnumerator Factory_BeltCarriesTheChildForward()
        {
            Spawn<Factory>("factory", Vector3.zero, "size=small");
            var start = new Vector3(0f, 0.3f, -3.5f);
            _fake.Body.position = start;
            yield return new WaitForSeconds(1f);
            Assert.Greater(_fake.Body.position.z - start.z, 1f, "a esteira levou: " + _fake.Body.position);
        }

        [UnityTest]
        public IEnumerator Mine_CartLeavesWithTheChildOnBoard()
        {
            var mine = Spawn<Mine>("mine", Vector3.zero, "size=small");
            _fake.Body.position = new Vector3(0f, 0.3f, mine.OutsideStop);
            yield return new WaitForSeconds(2.5f);
            Assert.Greater(mine.CartZ, mine.OutsideStop + 1f, "o carrinho andou");
            Assert.AreEqual(mine.CartZ, _fake.Body.position.z, 0.3f, "e levou a criança junto");
        }
    }
}
