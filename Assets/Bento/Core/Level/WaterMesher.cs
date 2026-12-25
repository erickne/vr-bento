using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Malha da água para o shader Bento/Lake (cartão 95): um quadrado por célula de água e, em volta, um quadrado
    /// colado no chão de cada célula de terra baixa vizinha, onde a margem orgânica pode entrar. Cada vértice leva
    /// quais vizinhas são do outro tipo e a distância até a terra; o desenho da margem é feito no pixel.
    /// </summary>
    public static class WaterMesher
    {
        /// <summary>Altura da faixa sobre a terra, acima do chão, em metros (fica por cima sem brigar com ele).</summary>
        public const float LandLift = 0.02f;
        /// <summary>
        /// Com o terreno novo (beirada que desce TerrenoMesher.Drop), a faixa na beirada fica nesta folga acima da
        /// água, em metros: encosta na superfície sem degrau e sem fresta por baixo.
        /// </summary>
        public const float BevelAboveWater = 0.01f;
        /// <summary>Marca em uv2.y das células de água ao pé de barranco alto, na malha do terreno novo: margem redonda.</summary>
        public const float RoundBank = 1f;
        /// <summary>Até onde a distância até a terra é procurada, em metros (depois disso é "sem fundo" de qualquer jeito).</summary>
        public const float MaxDepthM = 14f;

        // Vizinhas na ordem dos bits do shader: oeste, leste, sul, norte, sudoeste, sudeste, noroeste, nordeste.
        // Linha cresce para o sul (z menor), coluna para o leste.
        private static readonly (int dr, int dc)[] Around =
            { (0, -1), (0, 1), (1, 0), (-1, 0), (1, -1), (1, 1), (-1, -1), (-1, 1) };

        /// <summary>
        /// Monta a malha (vazia se a fase não tem água). bevel = terreno novo ligado: a faixa sobre a terra vira uma
        /// grade 4 x 4 que acompanha a beirada arredondada do TerrenoMesher e desce até a água na borda.
        /// </summary>
        public static Mesh Build(LevelDef def, bool bevel = false)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var depths = new List<Vector2>();
            var colors = new List<Color32>();
            var triangles = new List<int>();
            var half = def.cell * 0.5f;
            var reach = Mathf.CeilToInt(MaxDepthM / def.cell);
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.height[r].Length; c++)
            {
                var water = def.IsWater(r, c);
                if (!water && !LowLandByWater(def, r, c)) continue;
                var mask = 0;
                for (var k = 0; k < Around.Length; k++)
                {
                    var (nr, nc) = (r + Around[k].dr, c + Around[k].dc);
                    if (def.IsWater(nr, nc) != water) mask |= 1 << k;
                }
                var center = def.CellCenter(r, c);
                var y = water ? TerrainMesher.WaterSurfaceY : LandLift;
                var high = water && HighBank(def, r, c);
                var color = new Color32((byte)mask, water ? (byte)255 : (byte)0, high ? (byte)255 : (byte)0, 255);
                // Terreno novo: ao pé de barranco alto a margem é redonda (o shader lê em uv2.y), como a beirada dele.
                var round = bevel && high ? RoundBank : 0f;
                if (bevel && !water)
                {
                    BevelStrip(def, r, c, center, color, vertices, uvs, depths, colors, triangles);
                    continue;
                }
                var i = vertices.Count;
                // Cantos: sudoeste, noroeste, nordeste, sudeste (vista de cima, sentido horário).
                foreach (var (u, v) in new[] { (0f, 0f), (0f, 1f), (1f, 1f), (1f, 0f) })
                {
                    var at = new Vector3(center.x - half + u * def.cell, y, center.z - half + v * def.cell);
                    vertices.Add(at);
                    uvs.Add(new Vector2(u * def.cell, v * def.cell));
                    depths.Add(new Vector2(water ? LandDistance(def, at, r, c, reach) : 0f, round));
                    colors.Add(color);
                }
                triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
                triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
            }
            var mesh = new Mesh { name = "Water" };
            if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, depths);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.SetNormals(Enumerable(vertices.Count, Vector3.up));
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Malha de um lago retangular solto (gruta, fosso), centrada na origem, na altura y: grade de células de
        /// lado perto de cell, com a margem em volta toda. cellUsed é o lado de verdade (vai no _Cell do material).
        /// </summary>
        public static Mesh Rect(float width, float depth, float y, float cell, out float cellUsed)
        {
            var nx = Mathf.Max(1, Mathf.RoundToInt(width / cell));
            var nz = Mathf.Max(1, Mathf.RoundToInt(depth / cell));
            // Células quadradas: o lado menor manda, o outro lado estica o retângulo por igual.
            cellUsed = Mathf.Min(width / nx, depth / nz);
            nx = Mathf.Max(1, Mathf.RoundToInt(width / cellUsed));
            nz = Mathf.Max(1, Mathf.RoundToInt(depth / cellUsed));
            float sx = width / nx, sz = depth / nz;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var depths = new List<Vector2>();
            var colors = new List<Color32>();
            var triangles = new List<int>();
            for (var i = 0; i < nx; i++)
            for (var k = 0; k < nz; k++)
            {
                var mask = 0;
                // Linha cresce para o sul: aqui k cresce para o norte, então sul é k - 1.
                for (var b = 0; b < Around.Length; b++)
                {
                    var (dr, dc) = Around[b];
                    var ni = i + dc; var nk = k - dr;
                    if (ni < 0 || ni >= nx || nk < 0 || nk >= nz) mask |= 1 << b;
                }
                var color = new Color32((byte)mask, 255, 0, 255);
                var start = vertices.Count;
                foreach (var (u, v) in new[] { (0f, 0f), (0f, 1f), (1f, 1f), (1f, 0f) })
                {
                    var x = -width * 0.5f + (i + u) * sx;
                    var z = -depth * 0.5f + (k + v) * sz;
                    vertices.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u * cellUsed, v * cellUsed));
                    var edge = Mathf.Min(Mathf.Min(x + width * 0.5f, width * 0.5f - x), Mathf.Min(z + depth * 0.5f, depth * 0.5f - z));
                    depths.Add(new Vector2(Mathf.Max(0f, edge), 0f));
                    colors.Add(color);
                }
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
            }
            var mesh = new Mesh { name = "LakeRect" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, depths);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.SetNormals(Enumerable(vertices.Count, Vector3.up));
            mesh.RecalculateBounds();
            return mesh;
        }

        // Faixa de terra com o terreno novo: grade 4 x 4 nos mesmos pontos da beirada do TerrenoMesher. Dentro fica
        // LandLift acima do chão; o anel de fora, onde o chão desce para uma vizinha mais baixa, encosta na água.
        private static void BevelStrip(LevelDef def, int r, int c, Vector3 center, Color32 color, List<Vector3> vertices,
            List<Vector2> uvs, List<Vector2> depths, List<Color32> colors, List<int> triangles)
        {
            var half = def.cell * 0.5f;
            var top = TerrainMesher.TopY(def, r, c);
            var low = Mathf.Max(top - TerrenoMesher.Drop + LandLift, TerrainMesher.WaterSurfaceY + BevelAboveWater);
            var at = new[] { 0f, TerrenoMesher.Inset, def.cell - TerrenoMesher.Inset, def.cell };
            // Linha cresce para o sul: z maior é a linha de cima (r - 1).
            bool Lower(int dr, int dc) => TerrainMesher.TopY(def, r + dr, c + dc) < top;
            var start = vertices.Count;
            for (var j = 0; j < 4; j++)
            for (var i = 0; i < 4; i++)
            {
                var sx = i == 0 ? -1 : i == 3 ? 1 : 0;
                var sz = j == 0 ? -1 : j == 3 ? 1 : 0;
                bool dropped;
                if (sx != 0 && sz != 0) dropped = Lower(0, sx) || Lower(-sz, 0) || Lower(-sz, sx);
                else if (sx != 0) dropped = Lower(0, sx);
                else if (sz != 0) dropped = Lower(-sz, 0);
                else dropped = false;
                var p = new Vector3(center.x - half + at[i], dropped ? low : top + LandLift, center.z - half + at[j]);
                vertices.Add(p);
                uvs.Add(new Vector2(at[i], at[j]));
                depths.Add(Vector2.zero);
                colors.Add(color);
            }
            for (var j = 0; j < 3; j++)
            for (var i = 0; i < 3; i++)
            {
                int a = start + j * 4 + i, b = a + 1, d = a + 4, e = d + 1;
                triangles.Add(a); triangles.Add(d); triangles.Add(e);
                triangles.Add(a); triangles.Add(e); triangles.Add(b);
            }
        }

        // Água encostada em terra mais alta que o nível 0 (barranco): ali não há faixa sobre a terra.
        private static bool HighBank(LevelDef def, int r, int c)
        {
            foreach (var (dr, dc) in Around)
            {
                var h = def.HeightAt(r + dr, c + dc);
                if (h > 0 && !def.IsWater(r + dr, c + dc)) return true;
            }
            return false;
        }

        // Terra no nível da água (topo em 0) encostada em água: só ali a faixa aparece; mais alta, ela ficaria
        // escondida dentro do barranco.
        private static bool LowLandByWater(LevelDef def, int r, int c)
        {
            if (def.HeightAt(r, c) != 0 || def.IsWater(r, c)) return false;
            foreach (var (dr, dc) in Around) if (def.IsWater(r + dr, c + dc)) return true;
            return false;
        }

        // Distância no plano de um canto até a célula de terra mais perto (qualquer célula que não é água), em metros.
        private static float LandDistance(LevelDef def, Vector3 at, int r0, int c0, int reach)
        {
            var best = MaxDepthM;
            var half = def.cell * 0.5f;
            for (var r = r0 - reach; r <= r0 + reach; r++)
            for (var c = c0 - reach; c <= c0 + reach; c++)
            {
                if (def.IsWater(r, c)) continue;
                var p = def.CellCenter(r, c);
                var dx = Mathf.Max(Mathf.Abs(at.x - p.x) - half, 0f);
                var dz = Mathf.Max(Mathf.Abs(at.z - p.z) - half, 0f);
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
            }
            return best;
        }

        private static List<Vector3> Enumerable(int count, Vector3 value)
        {
            var list = new List<Vector3>(count);
            for (var i = 0; i < count; i++) list.Add(value);
            return list;
        }
    }
}
