using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Mapa do chão de uma fase (cartão 98, segunda volta): uma textura pequena, vista de cima, com a trilha batida
    /// (vermelho) e a sombra macia embaixo das árvores (verde). O shader do chão lê pelo lugar no mundo.
    /// </summary>
    public static class ObjetosChao
    {
        /// <summary>Pontos da textura por célula da fase.</summary>
        public const int PixelsPerCell = 4;
        /// <summary>Tipos da legenda aonde a trilha chega, saindo de onde a criança nasce.</summary>
        public static readonly string[] Targets = { "checkpoint", "pen", "rocket" };

        private const int WallHeight = 9;        // degraus: parede de cenário, ninguém anda em cima
        private const int MaxClimb = 2;          // degraus que a trilha sobe de uma célula para a outra
        private const float WaterCost = 8f;      // a trilha só cruza água se não tiver outro jeito
        private const float PathHalfCells = 0.42f;   // meia largura da trilha, em células (o miolo é a metade disso)
        private const float WobbleCells = 0.16f;     // quanto a trilha sai do meio da célula
        private const float ShadeCore = 0.35f;       // fração do raio da sombra que é toda escura

        /// <summary>
        /// As células (linha, coluna) das trilhas: o caminho mais curto de onde a criança nasce até cada alvo.
        /// Vazio se a fase não tem nascimento ou alvo.
        /// </summary>
        public static List<Vector2Int> Route(LevelDef level)
        {
            var route = new List<Vector2Int>();
            if (level == null || level.Rows == 0) return route;
            int rows = level.Rows, columns = level.Columns;
            var keys = new HashSet<char>();
            foreach (var legend in level.legend)
                if (legend != null && !string.IsNullOrEmpty(legend.key) && System.Array.IndexOf(Targets, legend.type) >= 0) keys.Add(legend.key[0]);
            var start = -1;
            var goals = new List<int>();
            for (var r = 0; r < rows && r < level.things.Length; r++)
                for (var c = 0; c < columns && c < level.things[r].Length; c++)
                {
                    var thing = level.things[r][c];
                    if (thing == 'S') start = r * columns + c;
                    else if (keys.Contains(thing)) goals.Add(r * columns + c);
                }
            if (start < 0 || goals.Count == 0) return route;

            // Dijkstra de onde nasce para a fase toda.
            var cost = new float[rows * columns];
            var from = new int[rows * columns];
            for (var i = 0; i < cost.Length; i++) { cost[i] = float.MaxValue; from[i] = -1; }
            var open = new SortedSet<(float, int)>();
            cost[start] = 0f;
            open.Add((0f, start));
            var dr = new[] { 1, -1, 0, 0 };
            var dc = new[] { 0, 0, 1, -1 };
            while (open.Count > 0)
            {
                var (now, id) = open.Min;
                open.Remove(open.Min);
                if (now > cost[id]) continue;
                int r = id / columns, c = id % columns;
                var here = level.HeightAt(r, c);
                for (var k = 0; k < 4; k++)
                {
                    int nr = r + dr[k], nc = c + dc[k];
                    if (nr < 0 || nc < 0 || nr >= rows || nc >= level.height[nr].Length || nc >= columns) continue;
                    var there = level.HeightAt(nr, nc);
                    if (there < 0 || there == WallHeight || there - here > MaxClimb) continue;
                    var step = 1f + Mathf.Abs(there - here) * 0.5f + (level.IsWater(nr, nc) ? WaterCost : 0f);
                    var next = nr * columns + nc;
                    if (now + step >= cost[next]) continue;
                    cost[next] = now + step;
                    from[next] = id;
                    open.Add((cost[next], next));
                }
            }
            var seen = new HashSet<int>();
            foreach (var goal in goals)
                for (var id = goal; id >= 0 && cost[id] < float.MaxValue && seen.Add(id); id = from[id])
                    route.Add(new Vector2Int(id / columns, id % columns));
            return route;
        }

        /// <summary>
        /// A textura do mapa: vermelho = trilha, verde = sombra macia. shades são círculos no mundo (x, raio em m, z),
        /// relativos à raiz da fase. Quem chama destrói a textura.
        /// </summary>
        public static Texture2D Build(LevelDef level, IList<Vector3> shades)
        {
            if (level == null || level.Rows == 0 || level.Columns == 0) return null;
            int rows = level.Rows, columns = level.Columns, width = columns * PixelsPerCell, height = rows * PixelsPerCell;
            var path = new float[width * height];
            var shade = new float[width * height];

            // Trilha: um traço macio entre células vizinhas do caminho, meio torto.
            var route = Route(level);
            var on = new HashSet<int>();
            foreach (var cell in route) on.Add(cell.x * columns + cell.y);
            Vector2 Point(int r, int c)
            {
                var h = (uint)(r * 7919 + c * 104729 + 13);
                h = (h ^ (h >> 13)) * 1274126177u;
                float jx = ((h & 0xFF) / 255f - 0.5f) * 2f * WobbleCells, jz = (((h >> 8) & 0xFF) / 255f - 0.5f) * 2f * WobbleCells;
                return new Vector2(c + 0.5f + jx, r + 0.5f + jz);
            }
            foreach (var cell in route)
            {
                if (level.IsWater(cell.x, cell.y)) continue;
                for (var k = 0; k < 2; k++)
                {
                    int nr = cell.x + (k == 0 ? 1 : 0), nc = cell.y + (k == 0 ? 0 : 1);
                    if (nr >= rows || nc >= columns || !on.Contains(nr * columns + nc) || level.IsWater(nr, nc)) continue;
                    if (Mathf.Abs(level.HeightAt(nr, nc) - level.HeightAt(cell.x, cell.y)) > 1) continue;
                    Stroke(path, width, height, Point(cell.x, cell.y), Point(nr, nc));
                }
            }
            // Sombra: um círculo macio embaixo de cada árvore.
            if (shades != null)
                foreach (var s in shades)
                {
                    var center = new Vector2(s.x / level.cell + columns * 0.5f, rows * 0.5f - s.z / level.cell);
                    Disc(shade, width, height, center, s.y / level.cell);
                }

            var pixels = new Color32[width * height];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32((byte)(Mathf.Clamp01(path[i]) * 255f), (byte)(Mathf.Clamp01(shade[i]) * 255f), 0, 255);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, true)
            {
                name = "ObjetosChao", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, false);   // fica legível: é pequena, e o teste confere os pontos
            return texture;
        }

        /// <summary>Do lugar no mundo (x, z, relativo à raiz da fase) para a textura: uv = xz * (x, y) + (z, w).</summary>
        public static Vector4 Mapping(LevelDef level, Vector3 root)
        {
            float sx = 1f / (level.cell * level.Columns), sz = -1f / (level.cell * level.Rows);
            return new Vector4(sx, sz, 0.5f - root.x * sx, 0.5f - root.z * sz);
        }

        private static void Stroke(float[] map, int width, int height, Vector2 a, Vector2 b)
        {
            var reach = PathHalfCells * PixelsPerCell + 1f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) * PixelsPerCell - reach)), x1 = Mathf.Min(width - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) * PixelsPerCell + reach));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) * PixelsPerCell - reach)), y1 = Mathf.Min(height - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) * PixelsPerCell + reach));
            var ab = b - a;
            var length = Mathf.Max(1e-6f, ab.sqrMagnitude);
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    var p = new Vector2((x + 0.5f) / PixelsPerCell, (y + 0.5f) / PixelsPerCell);
                    var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / length);
                    var d = (p - (a + ab * t)).magnitude;
                    var v = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(PathHalfCells * 0.5f, PathHalfCells, d));
                    var i = y * width + x;
                    if (v > map[i]) map[i] = v;
                }
        }

        private static void Disc(float[] map, int width, int height, Vector2 center, float radius)
        {
            if (radius <= 0f) return;
            var reach = radius * PixelsPerCell + 1f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(center.x * PixelsPerCell - reach)), x1 = Mathf.Min(width - 1, Mathf.CeilToInt(center.x * PixelsPerCell + reach));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(center.y * PixelsPerCell - reach)), y1 = Mathf.Min(height - 1, Mathf.CeilToInt(center.y * PixelsPerCell + reach));
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    var d = (new Vector2((x + 0.5f) / PixelsPerCell, (y + 0.5f) / PixelsPerCell) - center).magnitude;
                    var v = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(radius * ShadeCore, radius, d));
                    var i = y * width + x;
                    if (v > map[i]) map[i] = v;
                }
        }
    }
}
