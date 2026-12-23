using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Bento.Core;
using Bento.Core.Testing;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cores de vértice do relevo, domo do céu e luz de hemisfério.</summary>
    public class LookPlayTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void Cleanup()
        {
            foreach (var go in _created) if (go != null) Object.Destroy(go);
            _created.Clear();
        }

        private static Mesh[] ParquinhoMeshes()
        {
            var def = LevelLoader.Load("playground", "parquinho");
            Assert.IsNotNull(def);
            return TerrainMesher.Build(def);
        }

        [Test]
        public void Topos_tem_cores_de_vertice_variadas()
        {
            var tops = ParquinhoMeshes()[0];
            Assert.AreEqual(tops.vertexCount, tops.colors32.Length);
            var distinct = tops.colors32.Select(c => (c.r, c.g, c.b)).Distinct().Count();
            Assert.GreaterOrEqual(distinct, 5);
        }

        [Test]
        public void Laterais_escurecem_da_borda_ate_a_base()
        {
            var sides = ParquinhoMeshes()[1];
            var vertices = sides.vertices;
            var colors = sides.colors32;
            var minY = vertices.Min(v => v.y);
            var maxY = vertices.Max(v => v.y);
            Assert.Less(minY, maxY - 1f, "o parquinho deve ter ao menos uma lateral alta");
            // Brilho do vértice mais baixo contra o do mais alto.
            int Bright(Color32 c) => c.r + c.g + c.b;
            var baseIndex = System.Array.FindIndex(vertices, v => Mathf.Approximately(v.y, minY));
            var topIndex = System.Array.FindIndex(vertices, v => Mathf.Approximately(v.y, maxY));
            Assert.Less(Bright(colors[baseIndex]), Bright(colors[topIndex]));
        }

        [Test]
        public void Cantos_compartilhados_tem_a_mesma_cor()
        {
            var tops = ParquinhoMeshes()[0];
            var vertices = tops.vertices;
            var colors = tops.colors32;
            var byPosition = new Dictionary<(int, int, int), Color32>();
            var shared = 0;
            for (var i = 0; i < vertices.Length; i++)
            {
                var key = (Mathf.RoundToInt(vertices[i].x * 100f), Mathf.RoundToInt(vertices[i].y * 100f), Mathf.RoundToInt(vertices[i].z * 100f));
                if (byPosition.TryGetValue(key, out var seen))
                {
                    shared++;
                    Assert.AreEqual(seen, colors[i], $"canto em {vertices[i]}");
                }
                else byPosition[key] = colors[i];
            }
            Assert.Greater(shared, 0, "deve haver cantos compartilhados entre células vizinhas");
        }

        [UnityTest]
        public IEnumerator Domo_tem_normais_para_dentro_e_segue_o_alvo()
        {
            var parent = new GameObject("DomeParent");
            _created.Add(parent);
            var target = new GameObject("Target").transform;
            _created.Add(target.gameObject);

            var dome = SkyDome.Create(parent.transform, Color.white, Color.blue);
            dome.Follow(target);
            var mesh = dome.GetComponent<MeshFilter>().sharedMesh;
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            Assert.Greater(vertices.Length, 0);
            for (var i = 0; i < vertices.Length; i++)
                Assert.Less(Vector3.Dot(normals[i], vertices[i]), 0f);

            target.position = new Vector3(12f, 3f, -7f);
            target.rotation = Quaternion.Euler(0f, 90f, 0f);
            yield return null;
            Assert.AreEqual(target.position, dome.transform.position);
            Assert.AreEqual(Quaternion.identity, dome.transform.rotation);
        }

        [Test]
        public void Apply_define_o_tom_do_ceu()
        {
            Shader.SetGlobalColor("_VrSkyTint", Color.black);
            var game = TestKit.Game(out var player, out _);
            _created.Add(player.Body.gameObject);
            _created.Add(game.LevelRoot.gameObject);
            LookSetup.Apply(game, LevelTheme.For("playground"), game.LevelRoot);
            var tint = Shader.GetGlobalColor("_VrSkyTint");
            Assert.Greater(tint.r + tint.g + tint.b, 0.1f);
            Assert.IsNotNull(game.LevelRoot.GetComponentInChildren<SkyDome>());
        }
    }
}
