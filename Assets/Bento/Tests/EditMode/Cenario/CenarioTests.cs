using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 69: pedra facetada, pedras da parede e os modelos novos citados pelos temas.</summary>
    public sealed class CenarioTests
    {
        [Test]
        public void CenarioPedraCabeNaCaixaDeLadoUm()
        {
            for (var shape = 0; shape < Art.RockShapes; shape++)
            {
                var mesh = Art.RockMesh(shape);
                Assert.AreSame(mesh, Art.RockMesh(shape), "a malha é guardada");
                Assert.AreEqual(1f, mesh.bounds.size.x, 0.01f);
                Assert.AreEqual(1f, mesh.bounds.size.y, 0.01f);
                Assert.AreEqual(Vector3.zero.x, mesh.bounds.center.x, 0.01f);
                Assert.Less(Art.RockMesh(shape, true).triangles.Length, mesh.triangles.Length, "a versão grossa é mais leve");
            }
        }

        [Test]
        public void CenarioPedrasCobremAFaceDaParedeSemPassarDoLimite()
        {
            var def = new LevelDef { id = "cenario-teste", height = new[] { "9999", "9119", "9119", "9999" }, cell = 2f, step = 1f };
            var root = new GameObject("Root");
            try
            {
                var count = WallRocks.Build(def, root.transform, Color.gray, new System.Random(1));
                Assert.Greater(count, 0);
                // O vão do meio vai de -2 a 2 m; nenhuma pedra entra mais de 0,6 m nele (passa 0,3 m da face, mais a virada).
                foreach (var v in root.transform.Find("WallRocks").GetComponent<MeshFilter>().sharedMesh.vertices)
                    Assert.IsFalse(Mathf.Abs(v.x) < 1.4f && Mathf.Abs(v.z) < 1.4f, "pedra dentro do caminho em " + v);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void CenarioModelosCitadosExistem()
        {
            foreach (var theme in new[] { "forest", "swamp", "mountain", "cave" })
            {
                var set = ScenerySet.For(theme);
                foreach (var list in new[] { set.Trees, set.Rocks, set.Small, set.Under })
                    foreach (var name in list)
                        if (!name.StartsWith("@")) Assert.IsTrue(Art.HasModel(name), theme + ": " + name);
            }
        }
    }
}
