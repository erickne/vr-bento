using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Malha de desenho do chão novo (cartão 96): beirada arredondada, quina cortada e parede com normal lisa.
    /// Só visual: o colisor continua sendo a malha do TerrainMesher, ponto por ponto.
    /// </summary>
    public static class TerrenoMesher
    {
        /// <summary>Largura da beirada arredondada, em metros, para dentro da célula.</summary>
        public const float Inset = 0.26f;
        /// <summary>Quanto a beirada desce na borda, em metros (menos que o degrau que a criança sobe andando).</summary>
        public const float Drop = 0.14f;
        /// <summary>Quanto a quina de fora entra na célula, em metros.</summary>
        public const float CornerCut = 0.16f;
        /// <summary>Altura da parede, abaixo da beirada, em que a normal ainda vira, em metros.</summary>
        public const float RoundBelow = 0.34f;
        /// <summary>Quanto a parede entra abaixo do chão vizinho, em metros: fecha a fresta da beirada dele.</summary>
        public const float Sink = 0.2f;
        /// <summary>Quanto a normal da beirada deita para fora (0 = para cima).</summary>
        public const float EdgeLean = 0.95f;
        /// <summary>Quanto a beirada escurece, em fração.</summary>
        public const float EdgeDarken = 0.07f;

        private static readonly int[] Dx = { 0, 0, -1, 1 };   // norte, sul, oeste, leste
        private static readonly int[] Dz = { 1, -1, 0, 0 };

        /// <summary>Devolve [0] tampos e [1] laterais do chão novo.</summary>
        public static Mesh[] Build(LevelDef level)
        {
            var tops = new TerrenoMeshData(false);
            var sides = new TerrenoMeshData(true);
            var theme = LevelTheme.For(level.theme);
            var half = level.cell * 0.5f;
            int rows = level.Rows;
            var patched = new bool[rows][];
            for (var r = 0; r < rows; r++)
            {
                patched[r] = new bool[level.height[r].Length];
                for (var c = 0; c < patched[r].Length; c++)
                {
                    if (level.HeightAt(r, c) < 0) continue;
                    var h = TerrainMesher.TopY(level, r, c);
                    for (var sx = -1; sx <= 1 && !patched[r][c]; sx += 2)
                        for (var sz = -1; sz <= 1; sz += 2)
                            if (CornerDir(level, r, c, h, sx, sz, out _)) { patched[r][c] = true; break; }
                }
            }

            var grid = new int[16];
            var xs = new float[4];
            var zs = new float[4];
            var edgeLow = new bool[4];
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < level.height[r].Length; c++)
                {
                    if (level.HeightAt(r, c) < 0) continue;
                    var center = level.CellCenter(r, c);
                    var top = TerrainMesher.TopY(level, r, c);
                    float x0 = center.x - half, x1 = center.x + half, z0 = center.z - half, z1 = center.z + half;
                    xs[0] = x0; xs[1] = x0 + Inset; xs[2] = x1 - Inset; xs[3] = x1;
                    zs[0] = z0; zs[1] = z0 + Inset; zs[2] = z1 - Inset; zs[3] = z1;
                    for (var e = 0; e < 4; e++) edgeLow[e] = Top(level, r, c, Dx[e], Dz[e]) < top;

                    if (!patched[r][c])
                    {
                        Plain(level, tops, theme, patched, r, c, top, xs, zs);
                        continue;
                    }
                    // Grade 4 x 4: o anel de fora desce e deita onde há queda ao lado.
                    for (var j = 0; j < 4; j++)
                        for (var i = 0; i < 4; i++)
                        {
                            var p = new Vector3(xs[i], top, zs[j]);
                            var n = Vector3.up;
                            var dropped = false;
                            bool ex = i == 0 || i == 3, ez = j == 0 || j == 3;
                            if (ex && ez)
                            {
                                int sx = i == 0 ? -1 : 1, sz = j == 0 ? -1 : 1;
                                if (CornerDir(level, r, c, top, sx, sz, out var dir))
                                {
                                    dropped = true;
                                    n = (Vector3.up + dir * EdgeLean).normalized;
                                    if (edgeLow[sx < 0 ? 2 : 3] && edgeLow[sz < 0 ? 1 : 0]) { p.x -= sx * CornerCut; p.z -= sz * CornerCut; }
                                }
                            }
                            else if (ex || ez)
                            {
                                var e = ex ? (i == 0 ? 2 : 3) : (j == 0 ? 1 : 0);
                                if (edgeLow[e]) { dropped = true; n = (Vector3.up + new Vector3(Dx[e], 0f, Dz[e]) * EdgeLean).normalized; }
                            }
                            if (dropped) p.y -= Drop;
                            var color = TopColor(theme, xs[i], zs[j]);
                            if (dropped) color = Darken(color, EdgeDarken);
                            grid[j * 4 + i] = tops.Add(p, n, color);
                        }
                    for (var j = 0; j < 3; j++)
                        for (var i = 0; i < 3; i++)
                        {
                            int a = grid[j * 4 + i], b = grid[j * 4 + i + 1], d = grid[(j + 1) * 4 + i], e2 = grid[(j + 1) * 4 + i + 1];
                            // A diagonal sai da quina de fora: a quina cortada dobra por igual dos dois lados.
                            if ((i == 0) == (j == 0)) { tops.Tri(a, b, e2, Vector3.up); tops.Tri(a, e2, d, Vector3.up); }
                            else { tops.Tri(a, b, d, Vector3.up); tops.Tri(b, e2, d, Vector3.up); }
                        }
                    for (var e = 0; e < 4; e++)
                        if (edgeLow[e]) Wall(level, sides, tops, theme, r, c, e, top, grid, edgeLow);
                }
            return new[] { tops.ToMesh("TerrenoTops"), sides.ToMesh("TerrenoSides") };
        }

        // Célula sem queda em volta: um quadrado só, ou um leque quando a vizinha da mesma altura tem pontos na divisa.
        private static void Plain(LevelDef level, TerrenoMeshData tops, LevelTheme theme, bool[][] patched, int r, int c, float top, float[] xs, float[] zs)
        {
            bool Mid(int e)
            {
                int nr = r - Dz[e], nc = c + Dx[e];
                return nr >= 0 && nr < patched.Length && nc >= 0 && nc < patched[nr].Length && patched[nr][nc]
                       && Mathf.Approximately(TerrainMesher.TopY(level, nr, nc), top);
            }
            int V(float x, float z) => tops.Add(new Vector3(x, top, z), Vector3.up, TopColor(theme, x, z));
            bool n = Mid(0), s = Mid(1), w = Mid(2), ea = Mid(3);
            if (!n && !s && !w && !ea)
            {
                int a = V(xs[0], zs[0]), b = V(xs[3], zs[0]), cc = V(xs[3], zs[3]), d = V(xs[0], zs[3]);
                tops.Tri(a, b, cc, Vector3.up); tops.Tri(a, cc, d, Vector3.up);
                return;
            }
            var ring = new List<int>(12) { V(xs[0], zs[0]) };
            if (s) { ring.Add(V(xs[1], zs[0])); ring.Add(V(xs[2], zs[0])); }
            ring.Add(V(xs[3], zs[0]));
            if (ea) { ring.Add(V(xs[3], zs[1])); ring.Add(V(xs[3], zs[2])); }
            ring.Add(V(xs[3], zs[3]));
            if (n) { ring.Add(V(xs[2], zs[3])); ring.Add(V(xs[1], zs[3])); }
            ring.Add(V(xs[0], zs[3]));
            if (w) { ring.Add(V(xs[0], zs[2])); ring.Add(V(xs[0], zs[1])); }
            var mid = V((xs[0] + xs[3]) * 0.5f, (zs[0] + zs[3]) * 0.5f);
            for (var k = 0; k < ring.Count; k++) tops.Tri(mid, ring[k], ring[(k + 1) % ring.Count], Vector3.up);
        }

        // Parede da aresta e: começa na beirada (mesmos pontos do tampo), arredonda e desce até dentro do chão vizinho.
        private static void Wall(LevelDef level, TerrenoMeshData sides, TerrenoMeshData tops, LevelTheme theme, int r, int c, int e, float top,
            int[] grid, bool[] edgeLow)
        {
            var low = Top(level, r, c, Dx[e], Dz[e]);
            var outward = new Vector3(Dx[e], 0f, Dz[e]);
            // Alfa é a bruma do paredão: zero nas laterais do chão.
            var side = (Color32)new Color(theme.Side.r, theme.Side.g, theme.Side.b, 0f);
            var y1 = top - Drop - RoundBelow;
            var round = y1 > low + 0.25f;
            int prevTop = -1, prevMid = -1, prevBottom = -1;
            for (var k = 0; k < 4; k++)
            {
                // Índice na grade do tampo: norte j=3, sul j=0, oeste i=0, leste i=3.
                int gi = e == 2 ? 0 : e == 3 ? 3 : k, gj = e == 0 ? 3 : e == 1 ? 0 : k;
                var at = tops.Position(grid[gj * 4 + gi]);
                var topNormal = tops.Normal(grid[gj * 4 + gi]);
                var wallNormal = outward;
                var basePoint = at;
                if (k == 0 || k == 3)
                {
                    // Quina de fora: as duas paredes dividem a normal (quina redonda) e o pé fica no canto da célula.
                    var other = e < 2 ? (k == 0 ? 2 : 3) : (k == 0 ? 1 : 0);
                    if (edgeLow[other])
                    {
                        var o2 = new Vector3(Dx[other], 0f, Dz[other]);
                        wallNormal = (outward + o2).normalized;
                        basePoint += (outward + o2) * CornerCut;
                    }
                }
                var lip = (Color)TopColor(theme, basePoint.x, basePoint.z);
                var uv1 = new Vector4(lip.r, lip.g, lip.b, 1f);
                var t = sides.Add(at, topNormal, side, new Vector2(top - at.y, at.y - low), uv1);
                var m = -1;
                if (round) m = sides.Add(new Vector3(at.x, y1, at.z), wallNormal, side, new Vector2(top - y1, y1 - low), uv1);
                var bottomY = low - Sink;
                var b = sides.Add(new Vector3(basePoint.x, bottomY, basePoint.z), wallNormal, side, new Vector2(top - bottomY, 0f), uv1);
                if (k > 0)
                {
                    if (round)
                    {
                        sides.Quad(prevTop, t, m, prevMid, outward);
                        sides.Quad(prevMid, m, b, prevBottom, outward);
                    }
                    else sides.Quad(prevTop, t, b, prevBottom, outward);
                }
                prevTop = t; prevMid = m; prevBottom = b;
            }
        }

        private static float Top(LevelDef level, int r, int c, int dx, int dz) => TerrainMesher.TopY(level, r - dz, c + dx);

        // A quina desce se alguma das outras três células em volta dela é mais baixa; dir aponta para as mais baixas.
        // Depende só das quatro células e da altura: células iguais que dividem a quina chegam à mesma conta.
        private static bool CornerDir(LevelDef level, int r, int c, float top, int sx, int sz, out Vector3 dir)
        {
            dir = Vector3.zero;
            var any = false;
            if (Top(level, r, c, sx, 0) < top) { dir += new Vector3(sx, 0f, -sz); any = true; }
            if (Top(level, r, c, 0, sz) < top) { dir += new Vector3(-sx, 0f, sz); any = true; }
            if (Top(level, r, c, sx, sz) < top) { dir += new Vector3(sx, 0f, sz); any = true; }
            if (dir.sqrMagnitude > 0.01f) dir.Normalize(); else dir = Vector3.zero;
            return any;
        }

        // O mesmo ruído de cor do TerrainMesher: o tampo novo tem o tom do antigo.
        private static Color32 TopColor(LevelTheme theme, float x, float z)
        {
            var n = 0.6f * Mathf.PerlinNoise(x * 0.35f + 100f, z * 0.35f + 100f) + 0.4f * Mathf.PerlinNoise(x * 1.3f + 37.5f, z * 1.3f + 51.5f);
            var k = 1f + (n - 0.5f) * 2f * TerrainMesher.TopVariation;
            return new Color(Mathf.Clamp01(theme.Top.r * k), Mathf.Clamp01(theme.Top.g * k), Mathf.Clamp01(theme.Top.b * k), 1f);
        }

        private static Color32 Darken(Color32 c, float amount)
        {
            var k = 1f - amount;
            return new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);
        }
    }

    /// <summary>Junta vértices com normal própria (lisa onde se divide o vértice) e triângulos virados para onde se pede.</summary>
    public sealed class TerrenoMeshData
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color32> _colors = new List<Color32>();
        private readonly List<Vector2> _uv0;
        private readonly List<Vector4> _uv1;
        private readonly List<int> _triangles = new List<int>();

        /// <summary>withUvs: guarda uv0 e uv1 (paredão).</summary>
        public TerrenoMeshData(bool withUvs)
        {
            if (!withUvs) return;
            _uv0 = new List<Vector2>();
            _uv1 = new List<Vector4>();
        }

        /// <summary>Quantos vértices já entraram.</summary>
        public int Count => _vertices.Count;
        /// <summary>Quantos triângulos já entraram.</summary>
        public int Triangles => _triangles.Count / 3;
        /// <summary>Lugar do vértice.</summary>
        public Vector3 Position(int index) => _vertices[index];
        /// <summary>Normal do vértice.</summary>
        public Vector3 Normal(int index) => _normals[index];

        /// <summary>uv0 do vértice (zero sem uvs).</summary>
        public Vector2 Uv0(int index) => _uv0 != null ? _uv0[index] : Vector2.zero;

        /// <summary>Vértice novo; devolve o índice.</summary>
        public int Add(Vector3 position, Vector3 normal, Color32 color) => Add(position, normal, color, Vector2.zero, Vector4.zero);

        /// <summary>Vértice novo com uv0 e uv1; devolve o índice.</summary>
        public int Add(Vector3 position, Vector3 normal, Color32 color, Vector2 uv0, Vector4 uv1)
        {
            _vertices.Add(position); _normals.Add(normal); _colors.Add(color);
            if (_uv0 != null) { _uv0.Add(uv0); _uv1.Add(uv1); }
            return _vertices.Count - 1;
        }

        /// <summary>Troca a normal e a cor depois (borda: a cor depende da normal já alisada).</summary>
        public void Set(int index, Vector3 normal, Color32 color, Vector4 uv1)
        {
            _normals[index] = normal; _colors[index] = color;
            if (_uv1 != null) _uv1[index] = uv1;
        }

        /// <summary>Triângulo com a frente para o lado de facing; sem área, não entra.</summary>
        public void Tri(int a, int b, int c, Vector3 facing)
        {
            var normal = Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]);
            if (normal.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(normal, facing) < 0f) { var t = b; b = c; c = t; }
            _triangles.Add(a); _triangles.Add(b); _triangles.Add(c);
        }

        /// <summary>Quadrilátero a, b, c, d em volta, com a frente para facing.</summary>
        public void Quad(int a, int b, int c, int d, Vector3 facing) { Tri(a, b, c, facing); Tri(a, c, d, facing); }

        /// <summary>Normais lisas pela média das faces (vértices divididos ficam lisos; os repetidos fazem vinco).</summary>
        public void SmoothNormals()
        {
            for (var i = 0; i < _normals.Count; i++) _normals[i] = Vector3.zero;
            for (var t = 0; t < _triangles.Count; t += 3)
            {
                int a = _triangles[t], b = _triangles[t + 1], c = _triangles[t + 2];
                var n = Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]);
                _normals[a] += n; _normals[b] += n; _normals[c] += n;
            }
            for (var i = 0; i < _normals.Count; i++) _normals[i] = _normals[i].sqrMagnitude > 1e-12f ? _normals[i].normalized : Vector3.up;
        }

        /// <summary>Fecha a malha.</summary>
        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            if (_uv0 != null) { mesh.SetUVs(0, _uv0); mesh.SetUVs(1, _uv1); }
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
