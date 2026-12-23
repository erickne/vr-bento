using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Anel de paredões gigantes em volta da grade: fecha a fase com algo que se vê e que ninguém atravessa.
    /// Uma malha só (cor nos vértices), com colisor; o visual muda pelo tema.
    /// </summary>
    public static class Border
    {
        /// <summary>Quanto o paredão passa, no mínimo, do chão mais alto da fase, em metros.</summary>
        public const float RiseAboveTop = 12f;
        /// <summary>
        /// Distância entre a última célula e o paredão, em metros, preenchida com chão da cor da fase.
        /// Sem ela, a câmera (que chega a no mínimo 1,2 m da criança) atravessa a parede quando a criança encosta.
        /// </summary>
        public const float Gap = 1.5f;
        /// <summary>Fundo do paredão, em metros: bem abaixo de onde a queda vira respawn, sem fresta.</summary>
        public const float BottomY = TerrainMesher.BottomY - 22f;
        /// <summary>Distância entre picos ao longo da borda, em metros.</summary>
        public const float PeakSpacing = 3.4f;
        /// <summary>Recuo máximo de cada faixa da face, em metros: só para fora, nunca sobre a fase.</summary>
        public const float FaceLean = 1.2f;
        /// <summary>
        /// Altura mínima de cada faixa da face, em metros. Com FaceLean de recuo, a inclinação fica acima de 70 graus,
        /// bem mais que os 50 graus que a criança consegue subir.
        /// </summary>
        public const float MinBandHeight = 3.5f;
        /// <summary>Profundidade da fileira da frente, da fileira de trás e da descida, em metros.</summary>
        public const float FrontDepth = 6f, BackDepth = 15f, OuterDepth = 25f;
        /// <summary>Altura extra dos picos da frente sobre a face, em metros (mínimo e máximo).</summary>
        public const float FrontPeakMin = 2f, FrontPeakMax = 9f;
        /// <summary>Altura da fileira de trás acima do chão mais alto, em metros (mínimo e máximo).</summary>
        public const float BackPeakMin = 20f, BackPeakMax = 30f;
        /// <summary>Passos de leque em cada canto, para o anel dobrar redondo.</summary>
        public const int CornerSteps = 3;
        /// <summary>Variação de brilho de cada triângulo, em fração.</summary>
        public const float FacetJitter = 0.1f;

        /// <summary>Visual de um tema: cores de baixo e de cima, neve, veios, mesas, nuvens, árvores.</summary>
        private sealed class Style
        {
            public Color Low, High;
            public Color? Cap;               // neve ou topo: triângulos altos e virados para cima
            public float CapFrom = 0.72f;    // fração da altura onde a neve começa
            public float RockFrom = 0.45f;   // fração da altura onde Low vira High
            public Color? Vein;              // veios (lava)
            public float VeinChance;         // fração dos triângulos com veio
            public bool Mesa;                // topos chatos em grupos e faixas de cor
            public Color Band;               // segunda cor das faixas da mesa
            public bool Puffy;               // nuvens: bolas fofas por cima
            public bool Trees;               // pântano: troncos grossos e copas
            public Color Trunk, Leaves;
            public float Extra;              // altura a mais (caverna: até sumir no teto)
            public bool FadeToFog;           // o alto some na cor da neblina
        }

        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        private static Style StyleFor(string theme)
        {
            switch ((theme ?? "").ToLowerInvariant())
            {
                case "forest":
                case "dusk":
                    return new Style { Low = C(0.36f, 0.64f, 0.32f), High = C(0.62f, 0.60f, 0.56f) };
                case "night":
                    return new Style { Low = C(0.13f, 0.27f, 0.17f), High = C(0.24f, 0.25f, 0.30f) };
                case "cave":
                    return new Style { Low = C(0.34f, 0.27f, 0.50f), High = C(0.22f, 0.17f, 0.36f), RockFrom = 0.3f, Extra = 22f, FadeToFog = true };
                case "lake":
                    return new Style { Low = C(0.86f, 0.76f, 0.52f), High = C(0.58f, 0.52f, 0.46f), RockFrom = -0.1f };
                case "mountain":
                case "ice":
                    return new Style { Low = C(0.48f, 0.55f, 0.66f), High = C(0.66f, 0.71f, 0.80f), Cap = C(0.96f, 0.98f, 1f), CapFrom = 0.55f };
                case "desert":
                    return new Style { Low = C(0.86f, 0.52f, 0.26f), High = C(0.78f, 0.42f, 0.22f), Band = C(0.93f, 0.66f, 0.38f), Mesa = true };
                case "volcano":
                    return new Style { Low = C(0.16f, 0.13f, 0.13f), High = C(0.24f, 0.21f, 0.21f), Vein = C(1f, 0.48f, 0.10f), VeinChance = 0.1f };
                case "swamp":
                    return new Style { Low = C(0.22f, 0.20f, 0.13f), High = C(0.18f, 0.24f, 0.14f), Trees = true, Trunk = C(0.30f, 0.22f, 0.14f), Leaves = C(0.20f, 0.34f, 0.16f) };
                case "clouds":
                    return new Style { Low = C(0.80f, 0.86f, 0.96f), High = C(0.98f, 0.98f, 1f), RockFrom = 0.25f, Puffy = true };
                default:
                    return new Style { Low = C(0.50f, 0.50f, 0.52f), High = C(0.64f, 0.64f, 0.66f) };
            }
        }

        // Um ponto da borda: onde a face fica, para onde é "fora" e a direção ao longo da borda.
        private struct Sample { public Vector3 At, Out, Along; }

        /// <summary>Cria o anel sob parent e devolve o objeto (um só, com malha e colisor).</summary>
        public static GameObject Build(LevelDef def, string theme, Transform parent)
        {
            var style = StyleFor(theme);
            var columns = 0;
            foreach (var row in def.height) columns = Mathf.Max(columns, row.Length);
            float halfX = columns * def.cell * 0.5f + Gap, halfZ = def.Rows * def.cell * 0.5f + Gap;
            var top = TopOf(def);
            var random = new System.Random(SceneryBuilder.StableSeed(def.id) ^ 0x5bd1);

            var samples = Ring(halfX, halfZ);
            var mesh = new Builder(style, top, style.FadeToFog ? LevelTheme.For(theme).Fog : (Color?)null, random);
            var groupHeight = 0f;
            var profiles = new List<Vector3[]>(samples.Count);
            // O mesmo número de faixas em todos os pontos, para os perfis vizinhos se ligarem ponto a ponto.
            var bands = Mathf.Max(1, Mathf.FloorToInt((top + RiseAboveTop + style.Extra * 0.5f) / MinBandHeight));
            for (var i = 0; i < samples.Count; i++)
            {
                var s = samples[i];
                float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
                var face = top + RiseAboveTop + R(0f, 3f) + style.Extra * 0.5f;
                var front = face + R(FrontPeakMin, FrontPeakMax) + (i % 2 == 0 ? 3f : 0f);
                var back = top + R(BackPeakMin, BackPeakMax) + style.Extra;
                if (style.Mesa)
                {
                    // Chapadas: o mesmo topo por vários picos seguidos, sem pontas.
                    if (i % 4 == 0) groupHeight = top + R(BackPeakMin - 4f, BackPeakMax - 4f);
                    front = Mathf.Max(face + 1f, groupHeight - 6f);
                    back = groupHeight;
                }
                var slide = s.Along * R(-0.35f, 0.35f) * PeakSpacing;
                var profile = new List<Vector3> { s.At + Vector3.up * BottomY, s.At };
                // A face sobe em faixas que entram e saem um pouco: parece rocha, nunca avança sobre a fase
                // e nenhuma faixa deita (cada uma tem mais de MinBandHeight de altura para FaceLean de recuo).
                for (var band = 1; band <= bands; band++)
                    profile.Add(s.At + s.Out * R(0f, FaceLean) + Vector3.up * (face * band / bands));
                profile.Add(s.At + s.Out * R(FrontDepth - 1.5f, FrontDepth + 1.5f) + slide + Vector3.up * front);
                profile.Add(s.At + s.Out * R(BackDepth - 2f, BackDepth + 2f) - slide + Vector3.up * back);
                profile.Add(s.At + s.Out * OuterDepth + Vector3.up * (top + 4f));
                profiles.Add(profile.ToArray());
            }

            for (var i = 0; i < profiles.Count; i++)
            {
                var a = profiles[i];
                var b = profiles[(i + 1) % profiles.Count];
                var outward = (samples[i].Out + samples[(i + 1) % samples.Count].Out).normalized;
                for (var k = 0; k + 1 < a.Length; k++)
                    mesh.Strip(a[k], b[k], b[k + 1], a[k + 1], outward);
            }

            if (style.Puffy)
                for (var i = 0; i < profiles.Count; i++)
                {
                    var p = profiles[i];
                    if (i % 2 == 0) mesh.Blob(p[p.Length - 3], (float)(4.5 + random.NextDouble() * 3.0), 0.75f, style.High);
                    if (i % 3 == 0) mesh.Blob(p[p.Length - 2], (float)(6.0 + random.NextDouble() * 3.0), 0.7f, style.High);
                }
            if (style.Trees)
                for (var i = 0; i < profiles.Count; i += 3)
                {
                    var foot = profiles[i][profiles[i].Length - 3];
                    var height = (float)(10.0 + random.NextDouble() * 7.0);
                    mesh.Trunk(foot + Vector3.down * 3f, (float)(1.2 + random.NextDouble() * 0.7), height + 3f, style.Trunk);
                    mesh.Blob(foot + Vector3.up * height, (float)(4.0 + random.NextDouble() * 2.5), 0.8f, style.Leaves);
                }

            var go = new GameObject("Border");
            go.transform.SetParent(parent, false);
            var built = mesh.ToMesh();
            go.AddComponent<MeshFilter>().sharedMesh = built;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Art.Paint(Color.white); // a cor vem dos vértices
            // Sombra de um paredão deste tamanho escureceria meia fase; e é mais barato sem.
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.AddComponent<MeshCollider>().sharedMesh = built;
            if (Gap > 0f) Floor(def, theme, go.transform, halfX - Gap, halfZ - Gap);
            return go;
        }

        // Chão no vão entre a grade e o paredão: um bloco por célula da beirada, na altura dela.
        private static void Floor(LevelDef def, string themeName, Transform parent, float gridX, float gridZ)
        {
            var theme = LevelTheme.For(themeName);
            var top = (Color32)theme.Top;
            var side = (Color32)theme.Side;
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, Color32 color)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f) { var t = b; b = d; d = t; }
                vertices.AddRange(new[] { a, b, c, a, c, d });
                for (var i = 0; i < 6; i++) colors.Add(color);
            }
            void Block(float x0, float x1, float z0, float z1, int row, int column)
            {
                var h = def.HeightAt(row, column);
                if (h < 0) return; // buraco continua buraco: o paredão desce até o fundo
                var y = def.IsWater(row, column) ? 0f : TerrainMesher.TopY(def, row, column);
                const float low = TerrainMesher.BottomY;
                Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), Vector3.up, top);
                // Os quatro lados descem até o fundo; onde o vizinho é igual, ficam escondidos dentro.
                Quad(new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, low, z0), new Vector3(x0, low, z0), Vector3.back, side);
                Quad(new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, low, z1), new Vector3(x0, low, z1), Vector3.forward, side);
                Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x0, low, z1), new Vector3(x0, low, z0), Vector3.left, side);
                Quad(new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x1, low, z1), new Vector3(x1, low, z0), Vector3.right, side);
            }
            int rows = def.Rows, columns = Mathf.RoundToInt(gridX * 2f / def.cell);
            float gx = gridX + Gap, gz = gridZ + Gap;
            for (var c = 0; c < columns; c++)
            {
                float x0 = -gridX + c * def.cell, x1 = x0 + def.cell;
                Block(x0, x1, gridZ, gz, 0, c);
                Block(x0, x1, -gz, -gridZ, rows - 1, c);
            }
            for (var r = 0; r < rows; r++)
            {
                float z1 = gridZ - r * def.cell, z0 = z1 - def.cell;
                Block(-gx, -gridX, z0, z1, r, 0);
                Block(gridX, gx, z0, z1, r, def.height[r].Length - 1);
            }
            Block(-gx, -gridX, gridZ, gz, 0, 0);
            Block(gridX, gx, gridZ, gz, 0, def.height[0].Length - 1);
            Block(-gx, -gridX, -gz, -gridZ, rows - 1, 0);
            Block(gridX, gx, -gz, -gridZ, rows - 1, def.height[rows - 1].Length - 1);

            var mesh = new Mesh { name = "BorderFloor" };
            if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            var triangles = new int[vertices.Count];
            for (var i = 0; i < triangles.Length; i++) triangles[i] = i;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject("BorderFloor");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Art.Ground(themeName); // mesma textura do chão da fase
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>O chão mais alto da fase (inclusive paredes '#'), em metros.</summary>
        public static float TopOf(LevelDef def)
        {
            var top = 0f;
            for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.height[r].Length; c++)
                    if (def.HeightAt(r, c) >= 0) top = Mathf.Max(top, TerrainMesher.TopY(def, r, c));
            return top;
        }

        // Volta pelo retângulo no sentido anti-horário visto de cima, com leque nos cantos.
        private static List<Sample> Ring(float halfX, float halfZ)
        {
            var corners = new[] { new Vector3(-halfX, 0, -halfZ), new Vector3(halfX, 0, -halfZ), new Vector3(halfX, 0, halfZ), new Vector3(-halfX, 0, halfZ) };
            var outs = new[] { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
            var list = new List<Sample>();
            for (var side = 0; side < 4; side++)
            {
                var from = corners[side];
                var to = corners[(side + 1) % 4];
                var along = (to - from).normalized;
                var count = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / PeakSpacing));
                for (var k = 0; k < count; k++)
                    list.Add(new Sample { At = Vector3.Lerp(from, to, k / (float)count), Out = outs[side], Along = along });
                var next = outs[(side + 1) % 4];
                for (var k = 1; k <= CornerSteps; k++)
                {
                    var o = Vector3.Slerp(outs[side], next, k / (CornerSteps + 1f)).normalized;
                    list.Add(new Sample { At = to, Out = o, Along = Vector3.Cross(Vector3.up, o) });
                }
            }
            return list;
        }

        // Junta triângulos chapados (três vértices próprios cada) com a cor decidida por triângulo.
        private sealed class Builder
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Color32> _colors = new List<Color32>();
            private readonly Style _style;
            private readonly float _base, _span;
            private readonly Color? _fog;
            private readonly System.Random _random;

            public Builder(Style style, float top, Color? fog, System.Random random)
            {
                _style = style;
                _base = top;
                _span = BackPeakMax + style.Extra;
                _fog = fog;
                _random = random;
            }

            // Quadrilátero do perfil: a frente olha para "fora do maciço" (para a fase, ou para o céu).
            public void Strip(Vector3 a0, Vector3 b0, Vector3 b1, Vector3 a1, Vector3 outward)
            {
                var up = ((a1 + b1) - (a0 + b0)) * 0.5f;
                var rise = Vector3.Dot(up, Vector3.up);
                var run = Vector3.Dot(up, outward);
                var face = outward * -rise + Vector3.up * run; // esquerda do perfil, em 3D
                // O mesmo brilho nos dois triângulos: faces largas, em vez de listras finas.
                var k = 1f + ((float)_random.NextDouble() * 2f - 1f) * FacetJitter;
                Triangle(a0, b0, b1, face, null, k);
                Triangle(a0, b1, a1, face, null, k);
            }

            // Bola fofa achatada (nuvem ou copa), de faces para fora.
            public void Blob(Vector3 center, float radius, float squash, Color color)
            {
                const int around = 8, rings = 4;
                Vector3 P(int ring, int k)
                {
                    var lat = Mathf.PI * ring / rings - Mathf.PI * 0.5f;
                    var lon = Mathf.PI * 2f * k / around + ring * 0.4f;
                    return center + new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon) * radius, Mathf.Sin(lat) * radius * squash, Mathf.Cos(lat) * Mathf.Sin(lon) * radius);
                }
                for (var ring = 0; ring < rings; ring++)
                    for (var k = 0; k < around; k++)
                    {
                        Vector3 a = P(ring, k), b = P(ring, k + 1), c = P(ring + 1, k + 1), d = P(ring + 1, k);
                        if (ring > 0) Triangle(a, b, c, (a + b + c) / 3f - center, color);
                        if (ring < rings - 1) Triangle(a, c, d, (a + c + d) / 3f - center, color);
                    }
            }

            // Tronco de seis lados.
            public void Trunk(Vector3 foot, float radius, float height, Color color)
            {
                const int sides = 6;
                for (var k = 0; k < sides; k++)
                {
                    var a = Mathf.PI * 2f * k / sides;
                    var b = Mathf.PI * 2f * (k + 1) / sides;
                    var oa = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    var ob = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                    Vector3 p0 = foot + oa * radius, p1 = foot + ob * radius;
                    Vector3 q0 = foot + oa * radius * 0.75f + Vector3.up * height, q1 = foot + ob * radius * 0.75f + Vector3.up * height;
                    var outward = oa + ob;
                    Triangle(p0, p1, q1, outward, color);
                    Triangle(p0, q1, q0, outward, color);
                }
            }

            private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 facing, Color? fixedColor, float k = -1f)
            {
                var normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-6f) return; // canto do leque: sem área
                if (Vector3.Dot(normal, facing) < 0f) { var t = b; b = c; c = t; normal = -normal; }
                var color = fixedColor ?? Shade((a.y + b.y + c.y) / 3f, normal.normalized);
                if (k < 0f) k = 1f + ((float)_random.NextDouble() * 2f - 1f) * FacetJitter;
                Color32 c32 = new Color(Mathf.Clamp01(color.r * k), Mathf.Clamp01(color.g * k), Mathf.Clamp01(color.b * k), 1f);
                _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
                _colors.Add(c32); _colors.Add(c32); _colors.Add(c32);
            }

            // Cor pelo alto do triângulo: baixo, rocha, neve, veio; o fundo escurece.
            private Color Shade(float y, Vector3 normal)
            {
                var t = (y - _base) / _span;
                var s = _style;
                Color color;
                if (s.Mesa)
                    color = Mathf.FloorToInt((y - _base) / 3.5f) % 2 == 0 ? s.Low : s.Band;
                else
                    color = Color.Lerp(s.Low, s.High, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.RockFrom - 0.15f, s.RockFrom + 0.15f, t)));
                if (s.Cap.HasValue && t > s.CapFrom && normal.y > 0.35f) color = s.Cap.Value;
                if (s.Vein.HasValue && t > 0f && _random.NextDouble() < s.VeinChance) color = s.Vein.Value;
                if (_fog.HasValue) color = Color.Lerp(color, _fog.Value, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.05f, t)));
                if (y < 0f) color *= Mathf.Lerp(0.4f, 1f, Mathf.InverseLerp(BottomY, 0f, y)); // fundo do buraco: escuro
                return color;
            }

            public Mesh ToMesh()
            {
                var mesh = new Mesh { name = "Border" };
                if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(_vertices);
                mesh.SetColors(_colors);
                var triangles = new int[_vertices.Count];
                for (var i = 0; i < triangles.Length; i++) triangles[i] = i;
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
