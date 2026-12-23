using System.Collections;
using NUnit.Framework;
using Bento.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class BorderPlayTests
    {
        private GameObject _root;

        // Fase pequena: 6 x 4 células de 2 m, com um morro de 3 m, água e buraco na borda.
        private static LevelDef Def(string theme = "forest") => new LevelDef
        {
            id = "borda", theme = theme, cell = 2f, step = 1f,
            height = new[] { "000000", "003300", "~~0000", "00000." },
            things = new[] { "......", "......", "......", "......" },
        };

        [SetUp]
        public void Make() => _root = new GameObject("BorderTest");

        [TearDown]
        public void Cleanup() { if (_root != null) Object.Destroy(_root); }

        [UnityTest]
        public IEnumerator Border_HasColliderOnAllFourSides()
        {
            Border.Build(Def(), "forest", _root.transform);
            yield return new WaitForFixedUpdate();
            // A grade vai de x = -6..6 e z = -4..4; de dentro, olhando para cada lado, bate no paredão.
            var from = new Vector3(0f, 1f, 0f);
            foreach (var dir in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                Assert.IsTrue(Physics.Raycast(from, dir, out var hit, 30f), $"sem parede para {dir}");
                StringAssert.StartsWith("Border", hit.collider.name);
                Assert.LessOrEqual(hit.distance, (dir.x != 0f ? 6f : 4f) + Border.Gap + Border.FaceLean);
            }
            // Na água e no buraco da borda, o paredão desce até o fundo: sem fresta por baixo.
            Assert.IsTrue(Physics.Raycast(new Vector3(-5f, -10f, -1f), Vector3.left, out var low, 10f), "fresta na água");
            Assert.IsTrue(Physics.Raycast(new Vector3(5f, -10f, -3f), Vector3.back, out low, 10f), "fresta no buraco");
        }

        [UnityTest]
        public IEnumerator Border_StopsABodyPushedAgainstIt()
        {
            Border.Build(Def(), "mountain", _root.transform);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(12f, 1f, 8f);
            var body = new GameObject("Body");
            body.transform.SetParent(_root.transform);
            body.transform.position = new Vector3(3f, 1f, 0f);
            var controller = body.AddComponent<CharacterController>();
            controller.height = 1.2f; controller.radius = 0.35f; controller.center = Vector3.zero;
            controller.slopeLimit = 50f; controller.stepOffset = 0.4f;
            yield return null;
            var vy = 0f;
            for (var t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                // Corre para a parede leste e pula sem parar.
                vy = controller.isGrounded ? 8f : vy - 20f * Time.deltaTime;
                controller.Move((Vector3.right * 8f + Vector3.up * vy) * Time.deltaTime);
                yield return null;
            }
            Assert.Less(body.transform.position.x, 6f + Border.Gap, "atravessou a borda");
            Assert.Less(body.transform.position.y, 6f, "subiu na borda");
        }

        [UnityTest]
        public IEnumerator Border_IsTallAndMadeOfFewObjects()
        {
            var def = Def("clouds");
            var border = Border.Build(def, "clouds", _root.transform);
            yield return null;
            var bounds = border.GetComponent<Renderer>().bounds;
            Assert.GreaterOrEqual(bounds.max.y, Border.TopOf(def) + Border.RiseAboveTop);
            Assert.AreEqual(3f, Border.TopOf(def), 0.001f);
            // Dois objetos: o paredão e o chão do vão, cada um com malha e colisor.
            Assert.LessOrEqual(border.GetComponentsInChildren<Transform>().Length, 2);
            Assert.IsNotNull(border.GetComponent<MeshCollider>());
        }

        [UnityTest]
        public IEnumerator Border_EveryThemeBuildsWithoutError()
        {
            foreach (var theme in new[] { "forest", "dusk", "night", "cave", "lake", "mountain", "ice", "desert", "volcano", "swamp", "clouds", "xyz" })
            {
                var border = Border.Build(Def(theme), theme, _root.transform);
                Assert.Greater(border.GetComponent<MeshFilter>().sharedMesh.vertexCount, 100, theme);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Border_LevelBuilderAddsIt()
        {
            var game = Bento.Core.Testing.TestKit.Game(out var player, out _);
            game.LevelRoot.SetParent(_root.transform);
            var def = Def();
            def.things = new[] { "S.....", "......", "......", "......" };
            var level = LevelBuilder.Build(game, def, _root.transform);
            yield return null;
            Assert.IsNotNull(level.Root.Find("Border"));
            LevelBuilder.Unload(game, level);
            Object.Destroy(player.Body.gameObject);
        }
    }
}
