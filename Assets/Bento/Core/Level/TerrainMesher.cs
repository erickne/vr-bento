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
        /// <summary>Variação de brilho do gramado por ruído, em fração (0,08 = ±8%).</summary>
        public const float TopVariation = 0.08f;
        /// <summary>Altura da faixa de grama no alto das laterais, em metros.</summary>
        public const float GrassBandHeight = 0.35f;
        /// <summary>Quanto a faixa de grama escurece o topo, em fração.</summary>
        public const float GrassBandDarken = 0.15f;
        /// <summary>Quanto a base da lateral escurece, em fração.</summary>
        public const float SideBaseDarken = 0.35f;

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
            var theme = LevelTheme.For(level.theme);
            var white = new Color32(255, 255, 255, 255);

            for (var r = 0; r < level.Rows; r++)
            {
                for (var c = 0; c < level.height[r].Length; c++)
                {
                    if (level.HeightAt(r, c) < 0) continue;
                    var center = level.CellCenter(r, c);
                    var top = TopY(level, r, c);
                    float x0 = center.x - half, x1 = center.x + half, z0 = center.z - half, z1 = center.z + half;

                    // Cor do tema variada pelo ruído do canto: vizinhas dividem o valor, sem costura.
                    tops.Quad(new Vector3(x0, top, z0), new Vector3(x0, top, z1), new Vector3(x1, top, z1), new Vector3(x1, top, z0), Vector3.up,
                        TopColor(theme, x0, z0), TopColor(theme, x0, z1), TopColor(theme, x1, z1), TopColor(theme, x1, z0));
                    if (level.IsWater(r, c))
                    {
                        var y = WaterSurfaceY;
                        water.Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), Vector3.up, white, white, white, white);
                    }

                    // Norte (linha - 1, z maior), sul, oeste, leste.
                    Side(level, sides, theme, r, c, r - 1, c, top, new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), Vector3.forward);
                    Side(level, sides, theme, r, c, r + 1, c, top, new Vector3(x1, 0, z0), new Vector3(x0, 0, z0), Vector3.back);
                    Side(level, sides, theme, r, c, r, c - 1, top, new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), Vector3.left);
                    Side(level, sides, theme, r, c, r, c + 1, top, new Vector3(x1, 0, z1), new Vector3(x1, 0, z0), Vector3.right);
                }
            }
            return new[] { tops.ToMesh("Tops"), sides.ToMesh("Sides"), water.ToMesh("Water") };
        }

        // Face exposta: só se a vizinha é mais baixa; desce até o topo dela.
        // Dois quads: a faixa de grama no alto e o resto, que escurece até a base.
        private static void Side(LevelDef level, MeshData data, LevelTheme theme, int r, int c, int nr, int nc, float top,
            Vector3 a, Vector3 b, Vector3 outward)
        {
            var low = TopY(level, nr, nc);
            if (low >= top) return;
            var split = Mathf.Max(low, top - GrassBandHeight);
            var bandA = BandColor(theme, a.x, a.z);
            var bandB = BandColor(theme, b.x, b.z);
            data.Quad(new Vector3(a.x, top, a.z), new Vector3(b.x, top, b.z), new Vector3(b.x, split, b.z), new Vector3(a.x, split, a.z), outward,
                bandA, bandB, bandB, bandA);
            if (split <= low) return;
            var upper = (Color32)theme.Side;
            var bottom = (Color32)Darken(theme.Side, SideBaseDarken);
            // A cor desce por interpolação entre o início do resto e a base.
            data.Quad(new Vector3(a.x, split, a.z), new Vector3(b.x, split, b.z), new Vector3(b.x, low, b.z), new Vector3(a.x, low, a.z), outward,
                upper, upper, bottom, bottom);
        }

        // Ruído estável em duas escalas; depende só de x e z do mundo.
        private static float Shade(float x, float z)
        {
            var n = 0.6f * Mathf.PerlinNoise(x * 0.35f + 100f, z * 0.35f + 100f) + 0.4f * Mathf.PerlinNoise(x * 1.3f + 37.5f, z * 1.3f + 51.5f);
            return 1f + (n - 0.5f) * 2f * TopVariation;
        }

        private static Color Darken(Color c, float amount) => new Color(c.r * (1f - amount), c.g * (1f - amount), c.b * (1f - amount), 1f);

        private static Color32 TopColor(LevelTheme theme, float x, float z)
        {
            var k = Shade(x, z);
            return new Color(Mathf.Clamp01(theme.Top.r * k), Mathf.Clamp01(theme.Top.g * k), Mathf.Clamp01(theme.Top.b * k), 1f);
        }

        // Faixa de grama: cor do topo (com o mesmo ruído) escurecida.
        private static Color32 BandColor(LevelTheme theme, float x, float z)
        {
            var top = (Color)TopColor(theme, x, z);
            return Darken(top, GrassBandDarken);
        }

        private sealed class MeshData
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Color32> _colors = new List<Color32>();
            private readonly List<int> _triangles = new List<int>();

            // Quatro vértices próprios por face (normais chapadas); gira o sentido se a face olhar para dentro.
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color32 ca, Color32 cb, Color32 cc, Color32 cd)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f)
                {
                    var t = b; b = d; d = t;
                    var tc = cb; cb = cd; cd = tc;
                }
                var i = _vertices.Count;
                _vertices.Add(a); _vertices.Add(b); _vertices.Add(c); _vertices.Add(d);
                _colors.Add(ca); _colors.Add(cb); _colors.Add(cc); _colors.Add(cd);
                _triangles.Add(i); _triangles.Add(i + 1); _triangles.Add(i + 2);
                _triangles.Add(i); _triangles.Add(i + 2); _triangles.Add(i + 3);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(_vertices);
                mesh.colors32 = _colors.ToArray();
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
