using System.Collections;
using NUnit.Framework;
using Bento.Core;
using Bento.Core.Testing;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Água com shader próprio (Bento/Lake desde o cartão 95), margens marcadas para a espuma e chão ajustado por tema.</summary>
    public class WaterPlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private LevelInstance _level;
        private GameObject _testRoot;

        [TearDown]
        public void Cleanup()
        {
            if (_level != null) LevelBuilder.Unload(_game, _level);
            if (_testRoot != null) Object.Destroy(_testRoot);
            if (_player != null) Object.Destroy(_player.Body.gameObject);
            _level = null; _player = null; _testRoot = null;
        }

        // Uma linha: terra, água, água, terra.
        private static LevelDef Pond(string theme) =>
            new LevelDef { id = "pond", theme = theme, cell = 2f, step = 1f, height = new[] { "1~~1" }, things = new[] { "S..." } };

        private Mesh BuildWater(string theme, out Material material)
        {
            _game = TestKit.Game(out _player, out _, new Vector3(0, 50, 0));
            _testRoot = _game.LevelRoot.gameObject;
            _level = LevelBuilder.Build(_game, Pond(theme), null);
            Transform water = null;
            foreach (Transform child in _level.Root) if (child.name == "Water") water = child;
            Assert.IsNotNull(water);
            material = water.GetComponent<MeshRenderer>().sharedMaterial;
            return water.GetComponent<MeshFilter>().sharedMesh;
        }

        [UnityTest]
        public IEnumerator Water_usa_o_shader_de_agua()
        {
            BuildWater("lake", out var material);
            yield return null;
            Assert.AreEqual("Bento/Lake", material.shader.name);
            Assert.IsTrue(material.shader.isSupported);
        }

        [UnityTest]
        public IEnumerator Water_marca_so_os_lados_que_dao_em_terra()
        {
            var mesh = BuildWater("lake", out _);
            yield return null;
            // Terra alta (1 m) nas pontas: sem faixa sobre a terra, só as duas células de água.
            Assert.AreEqual(8, mesh.vertexCount, "duas células de água");
            var vertices = mesh.vertices;
            var colors = mesh.colors32;
            var uvs = mesh.uv;
            var depths = new System.Collections.Generic.List<Vector2>();
            mesh.GetUVs(1, depths);
            for (var q = 0; q < 8; q += 4)
            {
                var center = (vertices[q] + vertices[q + 1] + vertices[q + 2] + vertices[q + 3]) * 0.25f;
                var west = center.x < 0f; // célula da esquerda tem terra a oeste; a da direita, a leste
                for (var k = q; k < q + 4; k++)
                {
                    // Bits: oeste 1, leste 2, sul 4, norte 8, diagonais 16..128 (fora do mapa conta como terra).
                    Assert.AreEqual(west ? 253 : 254, colors[k].r, "vizinhas de terra");
                    Assert.AreEqual(255, colors[k].g, "é água");
                    Assert.That(uvs[k].x, Is.InRange(-0.001f, 2.001f), "uv em metros dentro da célula");
                    Assert.That(uvs[k].y, Is.InRange(-0.001f, 2.001f));
                    Assert.AreEqual(0f, depths[k].x, 0.001f, "a linha toda encosta na terra");
                }
            }
        }

        [UnityTest]
        public IEnumerator Water_faixa_sobre_a_terra_baixa_e_fundo_longe_da_margem()
        {
            _game = TestKit.Game(out _player, out _, new Vector3(0, 50, 0));
            _testRoot = _game.LevelRoot.gameObject;
            var def = new LevelDef { id = "lago", theme = "lake", cell = 2f, step = 1f,
                height = new[] { "000000000", "0~~~~~~~0", "0~~~~~~~0", "0~~~~~~~0", "000000000" }, things = new[] { "S........", ".........", ".........", ".........", "........." } };
            _level = LevelBuilder.Build(_game, def, null);
            Transform water = null;
            foreach (Transform child in _level.Root) if (child.name == "Water") water = child;
            var mesh = water.GetComponent<MeshFilter>().sharedMesh;
            yield return null;
            // 21 células de água e as 24 de terra em volta (todas no nível 0).
            Assert.AreEqual((21 + 24) * 4, mesh.vertexCount);
            var colors = mesh.colors32;
            var vertices = mesh.vertices;
            var depths = new System.Collections.Generic.List<Vector2>();
            mesh.GetUVs(1, depths);
            var deepest = 0f;
            for (var k = 0; k < vertices.Length; k++)
            {
                if (colors[k].g == 0) Assert.AreEqual(WaterMesher.LandLift, vertices[k].y, 0.001f, "faixa colada no chão");
                else deepest = Mathf.Max(deepest, depths[k].x);
            }
            Assert.AreEqual(2f, deepest, 0.01f, "o miolo fica a 2 m da terra");
            Assert.AreEqual(WaterMirror.WaterLayer, water.gameObject.layer, "o espelho não desenha a própria água");
            Assert.IsNotNull(water.GetComponent<WaterMirror>());
        }

        [Test]
        public void Water_espelho_desliga_no_oculos()
        {
            Assert.AreEqual(WaterMirror.Tier.Sky, WaterMirror.Choose(true));
        }

        [UnityTest]
        public IEnumerator Water_lava_continua_com_o_shader_antigo()
        {
            _game = TestKit.Game(out _player, out _, new Vector3(0, 50, 0));
            _testRoot = _game.LevelRoot.gameObject;
            _level = LevelBuilder.Build(_game, Pond("volcano"), null);
            Transform water = null;
            foreach (Transform child in _level.Root) if (child.name == "Water") water = child;
            yield return null;
            Assert.AreEqual("VrBento/Water", water.GetComponent<MeshRenderer>().sharedMaterial.shader.name);
            Assert.IsNull(water.GetComponent<WaterMirror>());
        }

        [UnityTest]
        public IEnumerator Water_da_caverna_e_mais_verde_que_a_do_lago()
        {
            BuildWater("lake", out var lake);
            var lakeColor = lake.GetColor("_Shallow");
            Cleanup();
            yield return null;
            BuildWater("cave", out var cave);
            var caveColor = cave.GetColor("_Shallow");
            yield return null;
            Assert.AreNotSame(lake, cave);
            Assert.Greater(lakeColor.b, lakeColor.g, "lago é azul");
            Assert.Greater(caveColor.g, caveColor.b, "caverna é verde");
            Assert.Less(caveColor.grayscale, lakeColor.grayscale, "caverna é mais escura");
        }

        [Test]
        public void Water_neve_sem_cor_da_textura_e_floresta_com_manchas()
        {
            var snow = Art.Ground("mountain");
            var forest = Art.Ground("forest");
            Assert.AreEqual(1f, snow.GetFloat("_Snow"));
            Assert.AreEqual(0f, snow.GetFloat("_TexHue"), "neve usa só o claro e escuro da textura");
            Assert.AreEqual(0f, Art.Ground("cave").GetFloat("_TexHue"));
            Assert.AreEqual(0f, Art.Ground("lake").GetFloat("_TexHue"));
            Assert.Greater(forest.GetFloat("_Patches"), 0.5f);
            Assert.AreEqual(0f, forest.GetFloat("_Snow"));
            Assert.AreSame(forest, Art.Ground("Forest"), "um material por tema, reaproveitado");
        }
    }
}
