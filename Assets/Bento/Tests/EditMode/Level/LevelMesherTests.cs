using System.Linq;
using NUnit.Framework;
using Bento.Core;
using UnityEngine;

namespace Bento.Tests
{
    public class LevelMesherTests
    {
        private static LevelDef Def(params string[] height) =>
            new LevelDef { id = "t", cell = 2f, step = 1f, height = height, things = height.Select(h => new string('.', h.Length)).ToArray() };

        [Test]
        public void SingleCell_HasTopAndFourSides()
        {
            var meshes = TerrainMesher.Build(Def("1"));
            Assert.AreEqual(4, meshes[0].vertexCount);
            Assert.IsTrue(meshes[0].vertices.All(v => Mathf.Approximately(v.y, 1f)));
            Assert.AreEqual(4 * 12, meshes[1].triangles.Length); // cada face são 2 quads (faixa de grama + resto)
            Assert.AreEqual(0, meshes[2].vertexCount);
        }

        [Test]
        public void TwoEqualCells_HaveNoSideBetweenThem()
        {
            var meshes = TerrainMesher.Build(Def("11"));
            Assert.AreEqual(6 * 12, meshes[1].triangles.Length); // 6 faces, 2 quads cada
        }

        [Test]
        public void Hole_GeneratesNothing()
        {
            var meshes = TerrainMesher.Build(Def("1."));
            Assert.AreEqual(4, meshes[0].vertexCount);
            Assert.AreEqual(4 * 12, meshes[1].triangles.Length); // cada face são 2 quads (faixa de grama + resto)
        }

        [Test]
        public void TopsFaceUp_SidesFaceOutward()
        {
            var meshes = TerrainMesher.Build(Def("1"));
            Assert.IsTrue(meshes[0].normals.All(n => n.y > 0.99f));
            var sides = meshes[1];
            for (var i = 0; i < sides.vertexCount; i++)
                Assert.Greater(Vector3.Dot(sides.normals[i], new Vector3(sides.vertices[i].x, 0, sides.vertices[i].z)), 0f);
        }

        [Test]
        public void Water_HasSurfaceAndLowerFloor()
        {
            var meshes = TerrainMesher.Build(Def("1~"));
            Assert.AreEqual(4, meshes[2].vertexCount);
            Assert.IsTrue(meshes[2].vertices.All(v => Mathf.Approximately(v.y, TerrainMesher.WaterSurfaceY)));
            Assert.IsTrue(meshes[0].vertices.Any(v => Mathf.Approximately(v.y, TerrainMesher.WaterFloorY)));
        }

        [Test]
        public void Parquinho_LoadsWithOneSpawnAndMatchingMaps()
        {
            var def = LevelLoader.Load("playground", "parquinho");
            Assert.IsNotNull(def);
            Assert.AreEqual(def.height.Length, def.things.Length);
            for (var r = 0; r < def.height.Length; r++) Assert.AreEqual(def.height[r].Length, def.things[r].Length);
            Assert.AreEqual(1, def.things.Sum(line => line.Count(ch => ch == 'S')));
            Assert.AreEqual(16, def.Columns);
            Assert.AreEqual(12, def.Rows);
        }

        [Test]
        public void UnknownTheme_FallsBackToPlayground()
        {
            Assert.AreEqual(LevelTheme.For("playground").Top, LevelTheme.For("xyz").Top);
            Assert.AreEqual(26f, LevelTheme.For("cave").FogStart);
        }
    }
}
