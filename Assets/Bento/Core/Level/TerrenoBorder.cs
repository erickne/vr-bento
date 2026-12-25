using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Malha de desenho do paredão da borda (cartão 96): rocha em camadas com degraus, normais lisas, picos em onda
    /// (montanha, não serrote) e bruma na fileira de trás. Só visual: o colisor continua sendo o do Border.
    /// </summary>
    public static class TerrenoBorder
    {
        /// <summary>Distância entre perfis ao longo da borda, em metros.</summary>
        public const float Spacing = 2.3f;
        /// <summary>Passos de leque em cada canto.</summary>
        public const int CornerSteps = 5;
        /// <summary>Altura de cada camada de rocha da face, em metros.</summary>
        public const float LayerHeight = 3.1f;
        /// <summary>Quanto cada camada recua ao subir, em metros (mínimo e máximo). Sempre para fora da fase.</summary>
        public const float LeanMin = 0.12f, LeanMax = 0.5f;
        /// <summary>Largura do degrau em cima de cada camada, em metros (mínimo e máximo).</summary>
        public const float LedgeMin = 0.3f, LedgeMax = 1.25f;
        /// <summary>Bruma máxima da fileira de trás (0 a 1; o shader ainda multiplica).</summary>
        public const float BackHaze = 1f;

        private struct Sample { public Vector3 At, Out, Along; }
        private struct Row { public float Out, Y, Slide; public bool Crease; }

        /// <summary>Monta a malha de desenho da borda da fase.</summary>
        public static Mesh Build(LevelDef def, string themeName)
        {
            var style = ThemeRegistry.Get(themeName).Border;
            var theme = LevelTheme.For(themeName);
            var columns = 0;
            foreach (var row in def.height) columns = Mathf.Max(columns, row.Length);
            float halfX = columns * def.cell * 0.5f + Border.Gap, halfZ = def.Rows * def.cell * 0.5f + Border.Gap;
            var top = Border.TopOf(def);
            var seed = (SceneryBuilder.StableSeed(def.id) & 0xFFFF) * 0.37f;
            var samples = Ring(halfX, halfZ);
            var n = samples.Count;
            var data = new TerrenoMeshData(true);
            var faceBase = top + Border.RiseAboveTop + style.Extra * 0.5f;
            var layers = Mathf.Clamp(Mathf.RoundToInt((faceBase + 1.5f) / LayerHeight), 2, 14);

            // Ruído que fecha a volta: anda num círculo do tamanho certo para "wave" perfis por onda.
            float N(int i, float wave, float offset)
            {
                var a = Mathf.PI * 2f * i / n;
                var radius = n / (Mathf.PI * 2f * wave);
                return Mathf.Clamp01(Mathf.PerlinNoise(seed + offset + Mathf.Cos(a) * radius + 300f, offset * 1.7f + Mathf.Sin(a) * radius + 300f));
            }
            float Ridge(float v) => 1f - Mathf.Abs(v * 2f - 1f);

            var rows = new List<Row>(40);
            var index = new List<int[]>(n);   // por perfil: índice de baixo e de cima de cada fileira (iguais sem vinco)
            var rowCount = 0;
            for (var i = 0; i < n; i++)
            {
                rows.Clear();
                var s = samples[i];
                var face = faceBase + 3f * N(i, 6f, 11f);
                rows.Add(new Row { Out = 0f, Y = Border.BottomY });
                rows.Add(new Row { Out = 0f, Y = 0f });
                var o = 0f;
                for (var j = 1; j <= layers; j++)
                {
                    var y = face * j / layers + (N(i, 5f, 40f + j * 17f) - 0.5f) * 0.9f;
                    o += Mathf.Lerp(LeanMin, LeanMax, N(i, 3f, 90f + j * 29f));
                    rows.Add(new Row { Out = o, Y = y, Crease = true });
                    o += Mathf.Lerp(LedgeMin, LedgeMax, N(i, 3.5f, 150f + j * 31f));
                    rows.Add(new Row { Out = o, Y = y + 0.14f });
                }
                var slide = (N(i, 2.5f, 7f) - 0.5f) * 0.6f * Spacing;
                float front, back;
                if (style.Mesa)
                {
                    // Chapadas: topos chatos em patamares, sem pontas.
                    back = top + Border.BackPeakMin - 4f + Mathf.Round(N(i, 12f, 210f) * 3f) * 4f;
                    front = Mathf.Max(face + 1f, back - 6f);
                }
                else
                {
                    front = face + Border.FrontPeakMin + (Border.FrontPeakMax - Border.FrontPeakMin + 2f) * Ridge(N(i, 4.5f, 230f)) + 1.5f * N(i, 2f, 250f);
                    back = top + Border.BackPeakMin - 3f + (Border.BackPeakMax - Border.BackPeakMin + 9f) * Ridge(N(i, 11f, 270f)) + 3.5f * N(i, 3f, 290f) + style.Extra;
                }
                var frontOut = Mathf.Max(o + 1.8f, Border.FrontDepth + (N(i, 4f, 310f) - 0.5f) * 3f);
                var backOut = Mathf.Max(frontOut + 5f, Border.BackDepth + (N(i, 5f, 330f) - 0.5f) * 4f);
                rows.Add(new Row { Out = Mathf.Lerp(o, frontOut, 0.5f), Y = Mathf.Lerp(face, front, 0.62f) + (N(i, 2f, 350f) - 0.5f) * 1.2f, Slide = slide * 0.5f });
                rows.Add(new Row { Out = frontOut, Y = front, Slide = slide, Crease = style.Mesa });
                var saddle = style.Mesa ? back - 0.4f : Mathf.Min(front, back) - 2.5f - 3f * N(i, 3f, 370f);
                rows.Add(new Row { Out = style.Mesa ? frontOut + 1.2f : (frontOut + backOut) * 0.5f, Y = style.Mesa ? front + 0.1f : saddle, Slide = 0f });
                if (style.Mesa) rows.Add(new Row { Out = frontOut + 2.2f, Y = back - 0.3f, Crease = true });
                else rows.Add(new Row { Out = Mathf.Lerp(frontOut, backOut, 0.8f), Y = Mathf.Lerp(saddle, back, 0.7f), Slide = -slide * 0.5f });
                rows.Add(new Row { Out = backOut, Y = back, Slide = -slide, Crease = style.Mesa });
                rows.Add(new Row { Out = Mathf.Lerp(backOut, Border.OuterDepth, 0.5f), Y = Mathf.Lerp(back, top + 4f, 0.55f) + (N(i, 3f, 390f) - 0.5f) * 2f });
                rows.Add(new Row { Out = Border.OuterDepth, Y = top + 4f });

                rowCount = rows.Count;
                var ids = new int[rowCount * 2];
                for (var k = 0; k < rowCount; k++)
                {
                    var row = rows[k];
                    var p = s.At + s.Out * row.Out + s.Along * row.Slide + Vector3.up * row.Y;
                    var uv0 = new Vector2(99f, row.Out);
                    ids[k * 2] = data.Add(p, Vector3.up, default, uv0, Vector4.zero);
                    ids[k * 2 + 1] = row.Crease ? data.Add(p, Vector3.up, default, uv0, Vector4.zero) : ids[k * 2];
                }
                index.Add(ids);
            }

            for (var i = 0; i < n; i++)
            {
                int[] a = index[i], b = index[(i + 1) % n];
                var outward = (samples[i].Out + samples[(i + 1) % n].Out).normalized;
                for (var k = 0; k + 1 < rowCount; k++)
                {
                    int a0 = a[k * 2 + 1], b0 = b[k * 2 + 1], a1 = a[(k + 1) * 2], b1 = b[(k + 1) * 2];
                    var up = (data.Position(a1) + data.Position(b1) - data.Position(a0) - data.Position(b0)) * 0.5f;
                    var facing = outward * -Vector3.Dot(up, Vector3.up) + Vector3.up * Vector3.Dot(up, outward);
                    data.Quad(a0, b0, b1, a1, facing);
                }
            }
            var rockEnd = data.Count;

            // Nuvens fofas e árvores do pântano, como no paredão antigo, agora lisas.
            var random = new System.Random(SceneryBuilder.StableSeed(def.id) ^ 0x5bd1);
            var extras = new List<(int from, int to, Color color)>();
            if (style.Puffy)
                for (var i = 0; i < n; i++)
                {
                    var ids = index[i];
                    if (i % 3 == 0) extras.Add(Blob(data, data.Position(ids[(rowCount - 6) * 2]), (float)(4.5 + random.NextDouble() * 3.0), 0.75f, style.High));
                    if (i % 4 == 0) extras.Add(Blob(data, data.Position(ids[(rowCount - 3) * 2]), (float)(6.0 + random.NextDouble() * 3.0), 0.7f, style.High));
                }
            if (style.Trees)
                for (var i = 0; i < n; i += 4)
                {
                    var foot = data.Position(index[i][(rowCount - 6) * 2]);
                    var height = (float)(10.0 + random.NextDouble() * 7.0);
                    extras.Add(Trunk(data, foot + Vector3.down * 3f, (float)(1.2 + random.NextDouble() * 0.7), height + 3f, style.Trunk));
                    extras.Add(Blob(data, foot + Vector3.up * height, (float)(4.0 + random.NextDouble() * 2.5), 0.8f, style.Leaves));
                }

            data.SmoothNormals();
            Paint(data, rockEnd, style, theme, themeName, top, seed);
            foreach (var (from, to, color) in extras)
                for (var v = from; v < to; v++)
                {
                    var shade = Mathf.Lerp(0.86f, 1.06f, Mathf.Clamp01(data.Normal(v).y * 0.5f + 0.5f));
                    var c = new Color(color.r * shade, color.g * shade, color.b * shade, 0.35f);
                    data.Set(v, data.Normal(v), c, new Vector4(c.r, c.g, c.b, 0.1f));
                }
            return data.ToMesh("TerrenoBorder");
        }

        // Cor de cada vértice da rocha, pela altura e por quanto a face deita: rocha no íngreme, chão ou neve no degrau.
        private static void Paint(TerrenoMeshData data, int count, BorderStyle s, LevelTheme theme, string themeName, float top, float seed)
        {
            var span = Border.BackPeakMax + s.Extra;
            Color.RGBToHSV(s.Low, out var h, out var sat, out _);
            var grassy = h > 0.18f && h < 0.45f && sat > 0.3f;
            var rockLow = grassy ? Color.Lerp(theme.Side, s.High, 0.6f) * 1.12f : s.Low;
            var rock = s.Puffy ? 0.12f : 1f;
            var glows = ThemeRegistry.Get(themeName).Ground.Veins > 0f;
            for (var v = 0; v < count; v++)
            {
                var p = data.Position(v);
                var normal = data.Normal(v);
                var t = (p.y - top) / span;
                var flat = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.8f, normal.y));
                Color steep, ledge;
                if (s.Mesa)
                {
                    var band = (p.y - top) / 3.5f;
                    var k = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(band, 1f) * 3f - 1f);
                    steep = Color.Lerp(s.Low, s.Band, k);
                    ledge = Color.Lerp(s.Band, theme.Top, 0.5f);
                }
                else
                {
                    steep = Color.Lerp(rockLow, s.High, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.RockFrom - 0.15f, s.RockFrom + 0.15f, t)));
                    ledge = Color.Lerp(s.Low, s.High, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.RockFrom + 0.2f, s.RockFrom + 0.55f, t)));
                }
                var noise = Mathf.PerlinNoise(p.x * 0.21f + seed, p.z * 0.21f + p.y * 0.13f);
                if (s.Cap.HasValue)
                {
                    // Neve: cobre os degraus do alto e desce um pouco pela rocha, com a linha torta.
                    var snow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.CapFrom - 0.12f, s.CapFrom + 0.1f, t + (noise - 0.5f) * 0.3f));
                    ledge = Color.Lerp(ledge, s.Cap.Value, snow);
                    steep = Color.Lerp(steep, s.Cap.Value, snow * Mathf.InverseLerp(0.15f, 0.55f, normal.y));
                }
                var color = Color.Lerp(steep, ledge, flat);
                var strength = rock * Mathf.Lerp(1f, 0.4f, flat);
                // No vulcão quem acende é a rachadura do shader; aqui só os veios dos outros temas, finos.
                if (s.Vein.HasValue && !glows && t > -0.2f && flat < 0.5f)
                {
                    var vein = Mathf.PerlinNoise(p.x * 0.33f + seed * 1.3f, p.y * 0.4f + p.z * 0.33f);
                    var line = 1f - Mathf.SmoothStep(0f, 0.02f + s.VeinChance * 0.1f, Mathf.Abs(vein - 0.5f));
                    color = Color.Lerp(color, s.Vein.Value, line);
                    strength *= 1f - line;
                }
                color *= Mathf.Lerp(0.93f, 1.07f, noise);
                if (s.FadeToFog)
                {
                    // Some no céu lá no alto, sem acender: a névoa não leva o ganho da rocha.
                    var fade = 0.8f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.1f, t));
                    color = Color.Lerp(color, theme.Fog * 0.8f, fade);
                    strength *= 1f - fade;
                }
                if (p.y < 0f) color *= Mathf.Lerp(0.4f, 1f, Mathf.InverseLerp(Border.BottomY, 0f, p.y));
                // Bruma: cresce da fileira da frente para a de trás (a distância para fora veio em uv0.y).
                color.a = BackHaze * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Border.FrontDepth + 3f, Border.BackDepth + 4f, data.Uv0(v).y));
                color.r = Mathf.Clamp01(color.r); color.g = Mathf.Clamp01(color.g); color.b = Mathf.Clamp01(color.b);
                data.Set(v, normal, color, new Vector4(ledge.r, ledge.g, ledge.b, strength));
            }
        }

        // Bola fofa achatada (nuvem ou copa), vértices divididos: fica lisa.
        private static (int, int, Color) Blob(TerrenoMeshData data, Vector3 center, float radius, float squash, Color color)
        {
            const int around = 9, rings = 5;
            var from = data.Count;
            var ids = new int[(rings + 1) * around];
            for (var ring = 0; ring <= rings; ring++)
                for (var k = 0; k < around; k++)
                {
                    var lat = Mathf.PI * ring / rings - Mathf.PI * 0.5f;
                    var lon = Mathf.PI * 2f * k / around;
                    var p = center + new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon) * radius, Mathf.Sin(lat) * radius * squash, Mathf.Cos(lat) * Mathf.Sin(lon) * radius);
                    ids[ring * around + k] = data.Add(p, Vector3.up, default, new Vector2(99f, 0f), Vector4.zero);
                }
            for (var ring = 0; ring < rings; ring++)
                for (var k = 0; k < around; k++)
                {
                    int a = ids[ring * around + k], b = ids[ring * around + (k + 1) % around];
                    int c = ids[(ring + 1) * around + (k + 1) % around], d = ids[(ring + 1) * around + k];
                    var facing = (data.Position(a) + data.Position(c)) * 0.5f - center;
                    data.Quad(a, b, c, d, facing);
                }
            return (from, data.Count, color);
        }

        // Tronco de oito lados, liso.
        private static (int, int, Color) Trunk(TerrenoMeshData data, Vector3 foot, float radius, float height, Color color)
        {
            const int sides = 8;
            var from = data.Count;
            var ids = new int[sides * 2];
            for (var k = 0; k < sides; k++)
            {
                var a = Mathf.PI * 2f * k / sides;
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ids[k * 2] = data.Add(foot + o * radius, o, default, new Vector2(99f, 0f), Vector4.zero);
                ids[k * 2 + 1] = data.Add(foot + o * radius * 0.75f + Vector3.up * height, o, default, new Vector2(99f, 0f), Vector4.zero);
            }
            for (var k = 0; k < sides; k++)
            {
                var j = (k + 1) % sides;
                data.Quad(ids[k * 2], ids[j * 2], ids[j * 2 + 1], ids[k * 2 + 1], data.Position(ids[k * 2]) + data.Position(ids[j * 2]) - foot * 2f);
            }
            return (from, data.Count, color);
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
                var count = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / Spacing));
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
    }
}
