using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class StructuresPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _input, new Vector3(30f, 0f, 30f));
            StructureMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private GameObject Spawn(string name, Vector3 at, string args = "") =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));

        private static bool Down(Vector3 from, out RaycastHit hit) => Physics.Raycast(from, Vector3.down, out hit, 100f);

        [UnityTest]
        public IEnumerator Deck_TopIsAtPieceHeightAndOnlyInsideFootprint()
        {
            Spawn("deck", new Vector3(0f, 2f, 0f), "w=4;d=4");
            yield return null;
            Assert.IsTrue(Down(new Vector3(0f, 10f, 0f), out var hit));
            Assert.AreEqual(2f + 0.035f, hit.point.y, 0.01f);   // cartão 114: o tampo sobe 3,5 cm (desenho e colisor)
            Assert.IsFalse(Down(new Vector3(3f, 10f, 0f), out _));
            Assert.IsFalse(Down(new Vector3(0f, 10f, 3f), out _));
        }

        [UnityTest]
        public IEnumerator House_HasFourWallsAndOpenDoor()
        {
            Spawn("house", Vector3.zero, "w=6;d=6;h=3");
            yield return null;
            // Paredes: leste, oeste, norte e sul (fora da porta) são acertadas por raios vindos de fora.
            Assert.IsTrue(Physics.Raycast(new Vector3(10f, 1f, 0f), Vector3.left, out var east, 20f));
            Assert.AreEqual(3f, east.point.x, 0.01f);
            Assert.IsTrue(Physics.Raycast(new Vector3(-10f, 1f, 0f), Vector3.right, out var west, 20f));
            Assert.AreEqual(-3f, west.point.x, 0.01f);
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 1f, 10f), Vector3.back, out var north, 20f));
            Assert.AreEqual(3f, north.point.z, 0.01f);
            Assert.IsTrue(Physics.Raycast(new Vector3(2.5f, 1f, -10f), Vector3.forward, out var south, 20f));
            Assert.AreEqual(-3f, south.point.z, 0.01f);

            // Pelo meio da porta (sul) o raio atravessa e só para na parede do fundo.
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 1f, -10f), Vector3.forward, out var through, 30f));
            Assert.Greater(through.point.z, 2f);
        }

        private static bool SeeThrough(House house, string part)
        {
            foreach (var r in house.GetComponentsInChildren<Renderer>(true))
                if (r.name == part) return r.sharedMaterial != null && r.sharedMaterial.name == "HouseSeeThrough";
            Assert.Fail("peça não encontrada: " + part);
            return false;
        }

        // Antes: o telhado sumia de uma vez com a criança dentro. Agora fica transparente, junto com a parede
        // entre a câmera e ela; nada some e tudo volta ao sair.
        [UnityTest]
        public IEnumerator House_InsideRoofAndCameraWallTurnSeeThroughAndComeBack()
        {
            var eye = new GameObject("TestEye").AddComponent<Camera>();
            eye.transform.position = new Vector3(6f, 3f, -8f); // fora, atrás da parede sul, longe da porta
            ((FakeCamera)_game.Camera).Camera = eye;
            var house = Spawn("house", Vector3.zero, "w=6;d=6;h=3").GetComponent<House>();
            yield return null; yield return null;
            Assert.IsFalse(house.Inside);
            Assert.AreEqual(1f, house.RoofAlpha, 0.001f);
            Assert.AreEqual(0, house.ClearWalls);

            _player.Teleport(Vector3.zero, 0f);
            // Sem pulo: a cada quadro a opacidade anda no máximo o que 0,25 s pedem.
            var before = house.RoofAlpha;
            var t = 0f;
            while (t < 0.45f)
            {
                yield return null;
                t += Time.deltaTime;
                Assert.LessOrEqual(before - house.RoofAlpha, 0.75f * Time.deltaTime / 0.25f + 0.01f, "o telhado pulou de uma vez");
                Assert.IsTrue(house.RoofVisible, "o telhado não some");
                before = house.RoofAlpha;
            }
            Assert.IsTrue(house.Inside);
            Assert.AreEqual(0.25f, house.RoofAlpha, 0.01f);
            Assert.IsTrue(house.RoofVisible);
            Assert.GreaterOrEqual(house.ClearWalls, 1, "a parede sul, entre a câmera e a criança");
            Assert.IsTrue(SeeThrough(house, "Wall_s_b"));
            Assert.IsFalse(SeeThrough(house, "Wall_n"), "a parede do fundo continua inteira");
            Assert.IsFalse(SeeThrough(house, "Wall_o"));
            // A câmera atravessa o que está transparente: um raio de câmera passa pelo telhado.
            Assert.IsFalse(Physics.SphereCast(new Vector3(0f, 0.6f, 0f), 0.25f, Vector3.up, out _, 10f, Physics.DefaultRaycastLayers));

            _player.Teleport(new Vector3(30f, 0f, 30f), 0f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(house.Inside);
            Assert.AreEqual(1f, house.RoofAlpha, 0.001f);
            Assert.AreEqual(0, house.ClearWalls);
            Assert.IsFalse(SeeThrough(house, "Wall_s_b"));
            Object.Destroy(eye.gameObject);
        }

        [UnityTest]
        public IEnumerator House_FirstPersonInsideKeepsTheRoof()
        {
            var eye = new GameObject("TestEye").AddComponent<Camera>();
            eye.transform.position = new Vector3(0f, 1.2f, 0f);
            var rig = (FakeCamera)_game.Camera;
            rig.Camera = eye;
            rig.FirstPerson = true;
            var house = Spawn("house", Vector3.zero, "w=6;d=6;h=3").GetComponent<House>();
            _player.Teleport(Vector3.zero, 0f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(house.Inside);
            Assert.AreEqual(1f, house.RoofAlpha, 0.001f);
            Assert.AreEqual(0, house.ClearWalls);
            Object.Destroy(eye.gameObject);
        }

        [UnityTest]
        public IEnumerator House_RobotOnTheRoofStaysOnTopAndRoofStaysSolid()
        {
            var floor = TestKit.Floor();
            var house = Spawn("house", Vector3.zero, "w=6;d=6;h=3").GetComponent<House>();
            var motor = PlayerMotor.Create(_game, _game.LevelRoot);
            try
            {
                // Cai do alto sobre o telhado, perto da cumeeira.
                motor.Teleport(new Vector3(0.5f, 7f, 0f), 0f);
                var end = Time.time + 1.5f;
                while (Time.time < end) yield return null;
                Assert.Greater(motor.Body.position.y, 3.5f, "ficou em cima do telhado, não caiu dentro nem atravessou");
                Assert.IsFalse(house.Inside);
                Assert.AreEqual(1f, house.RoofAlpha, 0.001f, "no telhado, o telhado fica inteiro");
                Assert.IsTrue(house.RoofVisible);
                // E por cima do telhado o robô está à vista: nada do telhado acima dos pés dele.
                Assert.IsFalse(Physics.Raycast(motor.Body.position + Vector3.up * 0.3f, Vector3.up, 10f));
            }
            finally
            {
                Object.Destroy(motor.gameObject);
                Object.Destroy(floor);
            }
        }

        [UnityTest]
        public IEnumerator House_TwoFloorsHaveUpperFloorAndLadder()
        {
            var house = Spawn("house", Vector3.zero, "w=6;d=6;h=3;floors=2");
            yield return null;
            // De dentro, abaixo do telhado (que agora é firme).
            Assert.IsTrue(Down(new Vector3(1f, 5.5f, 0f), out var hit));
            Assert.AreEqual(3f, hit.point.y, 0.01f);
            Assert.IsNotNull(house.GetComponentInChildren<Ladder>());
        }

        [UnityTest]
        public IEnumerator Tunnel_InsideFollowsPlayer()
        {
            var tunnel = Spawn("tunnel", Vector3.zero, "w=4;d=8;h=3").GetComponent<Tunnel>();
            yield return null; yield return null;
            Assert.IsFalse(tunnel.Inside);

            _player.Teleport(Vector3.zero, 0f);
            yield return null; yield return null;
            Assert.IsTrue(tunnel.Inside);

            _player.Teleport(new Vector3(30f, 0f, 30f), 0f);
            yield return null; yield return null;
            Assert.IsFalse(tunnel.Inside);
        }

        [UnityTest]
        public IEnumerator Ladder_ClimbsToTopAndReleases()
        {
            var ladder = Spawn("ladder", Vector3.zero, "h=4").GetComponent<Ladder>();
            _player.Teleport(new Vector3(0f, 0f, -0.3f), 0f);
            _input.Held.Move = new Vector2(0f, 1f);
            yield return null; yield return null;
            Assert.IsTrue(_player.Held);
            Assert.IsTrue(ladder.Climbing);

            var t = 0f;
            while (t < 2.5f) { yield return null; t += Time.deltaTime; }
            Assert.Greater(_player.Body.position.y, 4f);
            Assert.IsFalse(_player.Held);
            Assert.IsFalse(ladder.Climbing);
        }

        [UnityTest]
        public IEnumerator Ladder_JumpReleasesAtOnce()
        {
            var ladder = Spawn("ladder", Vector3.zero, "h=4").GetComponent<Ladder>();
            _player.Teleport(new Vector3(0f, 0f, -0.3f), 0f);
            _input.Held.Move = new Vector2(0f, 1f);
            var t = 0f;
            while (t < 0.6f) { yield return null; t += Time.deltaTime; }
            Assert.IsTrue(_player.Held);
            Assert.Greater(_player.Body.position.y, 0.5f);

            _input.Held.Move = new Vector2(0f, -1f); // cartão 84: o pulo vai para onde o direcional manda; para trás solta
            _input.Held.JumpPressed = true;
            yield return null;
            _input.Held.JumpPressed = false;
            Assert.IsFalse(_player.Held);
            Assert.IsFalse(ladder.Climbing);
            Assert.Less(_player.LastLaunch.z, 0f);
        }
    }
}
