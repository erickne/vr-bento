using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Abismos melhores (cartão 95): antes o barranco acabava 2 m abaixo do chão e embaixo era a cor do céu. Agora a
    /// parede continua para baixo escurecendo até sumir, duas camadas de bruma andam dentro do buraco (paralaxe),
    /// pontinhos de poeira sobem, e lá no fundo há um chão escuro de neblina que ninguém alcança. Cair continua
    /// sendo só cair: o FallGuard devolve a criança bem antes do fundo.
    /// </summary>
    public static class AbyssBuilder
    {
        /// <summary>Até onde a parede do abismo desce, em metros.</summary>
        public const float WallBottomY = -18f;
        /// <summary>Fundo escuro do abismo, em metros (logo acima do pé da parede, sem fresta).</summary>
        public const float FloorY = -17.5f;
        /// <summary>Altura das camadas de bruma, em metros (de cima para baixo).</summary>
        public static readonly float[] MistY = { -4.5f, -9.5f };
        /// <summary>Força (alfa) de cada camada de bruma.</summary>
        public static readonly float[] MistAlpha = { 0.42f, 0.6f };
        /// <summary>Quanto o fundo e o pé da parede escurecem a neblina do tema, em fração (nas nuvens clareia).</summary>
        public const float DeepDarken = 0.55f, CloudLighten = 0.35f;
        /// <summary>Quanto a camada de cima da bruma clareia a neblina do tema, em fração.</summary>
        public const float MistLighten = 0.3f;
        /// <summary>Um pontinho de poeira a cada tantas células de buraco, e no máximo quantos.</summary>
        public const int CellsPerMote = 3, MaxMotes = 260;
        /// <summary>Lado do pontinho, em metros.</summary>
        public const float MoteSize = 0.09f;
        /// <summary>Onde a parede do abismo começa, em metros: um pouco acima do pé do barranco, escondida atrás dele.</summary>
        public const float WallTopY = TerrainMesher.BottomY + 0.1f;
        /// <summary>
        /// Quanto a parede do abismo fica para dentro da terra, em metros: atrás da parede do barranco (a antiga acaba
        /// em BottomY, a do terreno novo afunda TerrenoMesher.Sink a mais) e sem brigar com ela no mesmo plano.
        /// </summary>
        public const float WallSetback = 0.03f;
        /// <summary>Quanto o topo da parede escurece a lateral do tema, em fração (casa com o pé das duas paredes de cima).</summary>
        public const float WallTopDarken = 0.25f;

        /// <summary>Cria as malhas sob parent; nada se a fase não tem buraco.</summary>
        public static void Build(LevelDef def, LevelTheme theme, string themeName, Transform parent)
        {
            var holes = new List<Vector3>();
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.Columns; c++)
                if (def.HeightAt(r, c) < 0) holes.Add(def.CellCenter(r, c));
            if (holes.Count == 0) return;

            var cloudy = themeName == "clouds";
            var deep = cloudy ? Color.Lerp(theme.Fog, Color.white, CloudLighten) : Color.Lerp(theme.Fog, Color.black, DeepDarken);
            deep.a = 1f;
            Walls(def, theme, themeName, deep, parent);
            Mist(def, holes, theme.Fog, deep, parent);
        }

        // Parede que desce do pé do barranco (BottomY) até o fundo, da cor da lateral até o escuro do fundo, e o fundo.
        private static void Walls(LevelDef def, LevelTheme theme, string themeName, Color deep, Transform parent)
        {
            var v = new List<Vector3>();
            var col = new List<Color32>();
            var tri = new List<int>();
            var half = def.cell * 0.5f;
            // Alfa zero: no paredão de rocha (Bento/Cliff) o alfa é bruma de montanha longe.
            var topColor = Color.Lerp(theme.Side, Color.black, WallTopDarken); topColor.a = 0f;
            var deepColor = deep; deepColor.a = 0f;
            var top = (Color32)topColor;
            var bottom = (Color32)deepColor;
            var uv0 = new List<Vector2>();
            var uv1 = new List<Vector4>();
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.Columns; c++)
            {
                var p = def.CellCenter(r, c);
                if (def.HeightAt(r, c) < 0)
                {
                    var i0 = v.Count;
                    Quad(v, col, tri, new Vector3(p.x - half, FloorY, p.z - half), new Vector3(p.x - half, FloorY, p.z + half),
                        new Vector3(p.x + half, FloorY, p.z + half), new Vector3(p.x + half, FloorY, p.z - half), Vector3.up, bottom, bottom, false);
                    Uvs(uv0, uv1, v, i0, 0f, Color.black);
                    continue;
                }
                // Lado que dá em buraco (dentro do mapa): a parede continua para baixo.
                var landTop = TerrainMesher.TopY(def, r, c);
                var lip = (Color)theme.Side;
                for (var e = 0; e < 4; e++)
                {
                    var (dr, dc) = Sides[e];
                    var nr = r + dr; var nc = c + dc;
                    if (nr < 0 || nr >= def.Rows || nc < 0 || nc >= def.Columns || def.HeightAt(nr, nc) >= 0) continue;
                    var outward = new Vector3(dc, 0f, -dr);
                    var along = new Vector3(-outward.z, 0f, outward.x);
                    // Aresta da célula, recuada para dentro da terra e esticada nas pontas (sem fresta nos cantos).
                    var mid = p + outward * (half - WallSetback);
                    var reach = half + WallSetback;
                    var i0 = v.Count;
                    Face(v, col, tri, mid - along * reach, mid + along * reach, outward, top, bottom);
                    Uvs(uv0, uv1, v, i0, landTop, lip);
                }
            }
            var mesh = new Mesh { name = "AbyssWalls" };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetColors(col);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv1);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            var go = new GameObject("AbyssWalls", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Art.Ground(themeName);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Vizinhas: norte, sul, oeste, leste (linha cresce para o sul).
        private static readonly (int dr, int dc)[] Sides = { (-1, 0), (1, 0), (0, -1), (0, 1) };

        // Dados que o paredão de rocha (Bento/Cliff) lê: uv0 = (m abaixo do topo da terra, m acima do pé), uv1 = beirada.
        private static void Uvs(List<Vector2> uv0, List<Vector4> uv1, List<Vector3> v, int from, float landTop, Color lip)
        {
            for (var k = from; k < v.Count; k++)
            {
                uv0.Add(new Vector2(landTop - v[k].y, v[k].y - WallBottomY));
                uv1.Add(new Vector4(lip.r, lip.g, lip.b, 1f));
            }
        }

        // Face vertical da borda a-b, virada para outward (o buraco), de logo acima do pé do barranco até o fundo.
        private static void Face(List<Vector3> v, List<Color32> col, List<int> tri, Vector3 a, Vector3 b, Vector3 outward, Color32 top, Color32 bottom)
        {
            var y0 = WallTopY;
            Quad(v, col, tri, new Vector3(a.x, y0, a.z), new Vector3(b.x, y0, b.z), new Vector3(b.x, WallBottomY, b.z), new Vector3(a.x, WallBottomY, a.z),
                outward, top, bottom, true);
        }

        // Mesmo sentido do TerrainMesher: gira a face se ela olhar para dentro.
        private static void Quad(List<Vector3> v, List<Color32> col, List<int> tri, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector3 outward, Color32 first, Color32 second, bool vertical)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f)
            {
                var t = b; b = d; d = t;
                if (vertical) { var i0 = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); col.Add(first); col.Add(second); col.Add(second); col.Add(first); Tris(tri, i0); return; }
            }
            var i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            if (vertical) { col.Add(first); col.Add(first); col.Add(second); col.Add(second); }
            else { col.Add(first); col.Add(first); col.Add(first); col.Add(first); }
            Tris(tri, i);
        }

        private static void Tris(List<int> tri, int i)
        {
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
        }

        // Camadas de bruma sobre cada célula de buraco e os pontinhos de poeira.
        private static void Mist(LevelDef def, List<Vector3> holes, Color fog, Color deep, Transform parent)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color32>();
            var tri = new List<int>();
            var half = def.cell * 0.5f;
            for (var layer = 0; layer < MistY.Length; layer++)
            {
                // A de cima clara (bruma que se vê), a de baixo puxando para o escuro do fundo.
                var tint = layer == 0 ? Color.Lerp(fog, Color.white, MistLighten) : Color.Lerp(fog, deep, 0.5f);
                tint.a = MistAlpha[layer];
                var y = MistY[layer];
                foreach (var p in holes)
                {
                    var i = v.Count;
                    v.Add(new Vector3(p.x - half, y, p.z - half)); v.Add(new Vector3(p.x - half, y, p.z + half));
                    v.Add(new Vector3(p.x + half, y, p.z + half)); v.Add(new Vector3(p.x + half, y, p.z - half));
                    for (var k = 0; k < 4; k++) { uv.Add(new Vector2(layer, 0f)); col.Add(tint); }
                    tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
                    tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
                }
            }
            // Pontinhos: posição e fase estáveis por fase (mesmo sorteio sempre).
            var random = new System.Random(SceneryBuilder.StableSeed(def.id) ^ 0x2b7);
            var motes = Mathf.Min(MaxMotes, holes.Count / CellsPerMote);
            var dust = Color.Lerp(fog, Color.white, 0.5f);
            dust.a = 0.8f;
            for (var m = 0; m < motes; m++)
            {
                var p = holes[random.Next(holes.Count)];
                var at = new Vector3(p.x + (float)(random.NextDouble() - 0.5) * def.cell, -2.5f - (float)random.NextDouble() * 6f,
                    p.z + (float)(random.NextDouble() - 0.5) * def.cell);
                var phase = (float)random.NextDouble();
                var s = MoteSize;
                var i = v.Count;
                // Cruz de dois quadradinhos: vê-se de qualquer lado sem virar para a câmera.
                v.Add(at + new Vector3(-s, -s, 0)); v.Add(at + new Vector3(-s, s, 0)); v.Add(at + new Vector3(s, s, 0)); v.Add(at + new Vector3(s, -s, 0));
                v.Add(at + new Vector3(0, -s, -s)); v.Add(at + new Vector3(0, s, -s)); v.Add(at + new Vector3(0, s, s)); v.Add(at + new Vector3(0, -s, s));
                for (var k = 0; k < 8; k++) { uv.Add(new Vector2(-1f, phase)); col.Add(dust); }
                for (var q = 0; q < 2; q++)
                {
                    var b = i + q * 4;
                    tri.Add(b); tri.Add(b + 1); tri.Add(b + 2);
                    tri.Add(b); tri.Add(b + 2); tri.Add(b + 3);
                }
            }
            var mesh = new Mesh { name = "AbyssMist" };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            // Os pontinhos sobem: a caixa cresce para cima, senão somem antes da hora.
            var bounds = mesh.bounds;
            bounds.Encapsulate(bounds.max + Vector3.up * 4f);
            mesh.bounds = bounds;
            var go = new GameObject("AbyssMist", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Art.Mist();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
