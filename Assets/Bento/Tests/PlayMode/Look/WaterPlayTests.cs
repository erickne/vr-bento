using System.Collections;
using NUnit.Framework;
using Bento.Core;
using Bento.Core.Testing;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Água com shader próprio, margens marcadas para a espuma e chão ajustado por tema.</summary>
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
            Assert.AreEqual("VrBento/Water", material.shader.name);
            Assert.IsTrue(material.shader.isSupported);
        }

        [UnityTest]
        public IEnumerator Water_marca_so_os_lados_que_dao_em_terra()
        {
            var mesh = BuildWater("lake", out _);
            yield return null;
            Assert.AreEqual(8, mesh.vertexCount, "duas células de água");
            var vertices = mesh.vertices;
            var colors = mesh.colors32;
            var uvs = mesh.uv;
            for (var q = 0; q < 8; q += 4)
            {
                var center = (vertices[q] + vertices[q + 1] + vertices[q + 2] + vertices[q + 3]) * 0.25f;
                var west = center.x < 0f; // célula da esquerda tem terra a oeste; a da direita, a leste
                for (var k = q; k < q + 4; k++)
                {
                    Assert.AreEqual(west ? 255 : 0, colors[k].r, "oeste");
                    Assert.AreEqual(west ? 0 : 255, colors[k].g, "leste");
                    Assert.AreEqual(255, colors[k].b, "sul fora do mapa conta como terra");
                    Assert.AreEqual(255, colors[k].a, "norte fora do mapa conta como terra");
                    Assert.That(uvs[k].x, Is.InRange(-0.001f, 1.001f));
                    Assert.That(uvs[k].y, Is.InRange(-0.001f, 1.001f));
                }
            }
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
