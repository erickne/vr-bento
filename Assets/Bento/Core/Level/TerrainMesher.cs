using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>Transforma os mapas de altura em malhas: tampos, laterais e água.</summary>
    public static class TerrainMesher
    {
        /// <summary>Fundo das colunas, em metros.</summary>
        public const float BottomY = -2f;
        /// <summary>Altura do chão sob a água, em metros.</summary>
        public const float WaterFloorY = -0.5f;
        /// <summary>Altura da superfície da água, em metros.</summary>
        public const float WaterSurfaceY = -0.1f;

        /// <summary>Topo do chão da célula em metros; BottomY para buraco ou fora do mapa.</summary>
        public static float TopY(LevelDef level, int row, int column)
        {
            if (level.IsWater(row, column)) return WaterFloorY;
            var h = level.HeightAt(row, column);
            return h < 0 ? BottomY : h * level.step;
        }

        /// <summary>Devolve [0] tampos, [1] laterais, [2] água.</summary>
        public static Mesh[] Build(LevelDef level)
        {
            var tops = new MeshData();
            var sides = new MeshData();
            var water = new MeshData();
            var half = level.cell * 0.5f;

            for (var r = 0; r < level.Rows; r++)
            {
                for (var c = 0; c < level.height[r].Length; c++)
                {
                    if (level.HeightAt(r, c) < 0) continue;
                    var center = level.CellCenter(r, c);
                    var top = TopY(level, r, c);
                    float x0 = center.x - half, x1 = center.x + half, z0 = center.z - half, z1 = center.z + half;

                    tops.Quad(new Vector3(x0, top, z0), new Vector3(x0, top, z1), new Vector3(x1, top, z1), new Vector3(x1, top, z0), Vector3.up);
                    if (level.IsWater(r, c))
                    {
                        var y = WaterSurfaceY;
                        water.Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), Vector3.up);
                    }

                    // Norte (linha - 1, z maior), sul, oeste, leste.
                    Side(level, sides, r, c, r - 1, c, top, new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), Vector3.forward);
                    Side(level, sides, r, c, r + 1, c, top, new Vector3(x1, 0, z0), new Vector3(x0, 0, z0), Vector3.back);
                    Side(level, sides, r, c, r, c - 1, top, new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), Vector3.left);
                    Side(level, sides, r, c, r, c + 1, top, new Vector3(x1, 0, z1), new Vector3(x1, 0, z0), Vector3.right);
                }
            }
            return new[] { tops.ToMesh("Tops"), sides.ToMesh("Sides"), water.ToMesh("Water") };
        }

        // Face exposta: só se a vizinha é mais baixa; desce até o topo dela.
        private static void Side(LevelDef level, MeshData data, int r, int c, int nr, int nc, float top,
            Vector3 a, Vector3 b, Vector3 outward)
        {
            var low = TopY(level, nr, nc);
            if (low >= top) return;
            data.Quad(new Vector3(a.x, top, a.z), new Vector3(b.x, top, b.z), new Vector3(b.x, low, b.z), new Vector3(a.x, low, a.z), outward);
        }

        private sealed class MeshData
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<int> _triangles = new List<int>();

            // Quatro vértices próprios por face (normais chapadas); gira o sentido se a face olhar para dentro.
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) { var t = b; b = d; d = t; }
                var i = _vertices.Count;
                _vertices.Add(a); _vertices.Add(b); _vertices.Add(c); _vertices.Add(d);
                _triangles.Add(i); _triangles.Add(i + 1); _triangles.Add(i + 2);
                _triangles.Add(i); _triangles.Add(i + 2); _triangles.Add(i + 3);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(_vertices);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
