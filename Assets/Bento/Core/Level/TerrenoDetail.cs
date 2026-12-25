using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Miudezas do chão novo (cartão 96) numa malha só, sem colisor: montinhos de neve ou areia, pedrinhas e tufos de
    /// grama no pé das paredes (escondem a quina reta entre chão e parede) e tufos na beirada dos barrancos.
    /// </summary>
    public static class TerrenoDetail
    {
        /// <summary>Teto de triângulos da malha inteira: sobra folga no iPad.</summary>
        public const int MaxTriangles = 22000;
        /// <summary>Altura máxima de um montinho, em metros (baixo: não parece degrau).</summary>
        public const float MoundMaxM = 0.3f;
        /// <summary>Altura máxima de um tufo de grama, em metros.</summary>
        public const float TuftMaxM = 0.34f;

        private static readonly int[] Dx = { 0, 0, -1, 1 };
        private static readonly int[] Dz = { 1, -1, 0, 0 };

        /// <summary>Monta a malha; null se a fase não tem onde pôr nada.</summary>
        public static Mesh Build(LevelDef level)
        {
            var theme = LevelTheme.For(level.theme);
            Color.RGBToHSV(theme.Top, out var h, out var s, out var v);
            var grassy = h > 0.18f && h < 0.45f && s > 0.3f;
            var soft = !grassy && v > 0.7f;   // neve, areia, nuvem: montinho da cor do chão
            var data = new TerrenoMeshData(false);
            var random = new System.Random(SceneryBuilder.StableSeed(level.id) ^ 0x7e44);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var half = level.cell * 0.5f;

            // Conta os lugares primeiro: o teto reparte igual pela fase inteira.
            var feet = 0;
            for (var r = 0; r < level.Rows; r++)
                for (var c = 0; c < level.height[r].Length; c++)
                    if (Usable(level, r, c))
                        for (var e = 0; e < 4; e++)
                            if (Rises(level, r, c, e)) feet++;
            if (feet == 0) return null;
            var perFoot = grassy ? 44 : soft ? 26 : 40;
            var keep = Mathf.Clamp01(MaxTriangles * 0.8f / (feet * perFoot));

            for (var r = 0; r < level.Rows; r++)
                for (var c = 0; c < level.height[r].Length; c++)
                {
                    if (!Usable(level, r, c)) continue;
                    var center = level.CellCenter(r, c);
                    var top = TerrainMesher.TopY(level, r, c);
                    center.y = top;
                    for (var e = 0; e < 4; e++)
                    {
                        var outward = new Vector3(Dx[e], 0f, Dz[e]);
                        var along = new Vector3(outward.z, 0f, -outward.x);
                        if (Rises(level, r, c, e))
                        {
                            if (random.NextDouble() > keep) continue;
                            var foot = center + outward * half;
                            var topColor = Tint(theme.Top, R(0.94f, 1.04f));
                            var rockColor = Tint(Color.Lerp(theme.Side, theme.Top, 0.25f), R(0.9f, 1.15f));
                            if (soft)
                                Mound(data, foot + along * R(-0.3f, 0.3f), outward, along, R(0.75f, 1.05f) * half, R(0.4f, 0.75f), R(0.16f, MoundMaxM), topColor);
                            else
                            {
                                Mound(data, foot + along * R(-0.6f, 0.6f) - outward * R(0.05f, 0.25f), outward, along, R(0.22f, 0.42f), R(0.2f, 0.36f), R(0.14f, 0.26f), rockColor);
                                if (!grassy) Mound(data, foot + along * R(-0.8f, 0.8f) - outward * R(0.1f, 0.4f), outward, along, R(0.14f, 0.26f), R(0.14f, 0.24f), R(0.08f, 0.16f), Tint(rockColor, 0.9f));
                                else
                                    for (var k = 0; k < 3; k++)
                                        Tuft(data, foot + along * R(-0.95f, 0.95f) - outward * R(0.06f, 0.3f), R(0.2f, TuftMaxM), Tint(theme.Top, R(0.78f, 1.0f)), random);
                            }
                        }
                        else if (grassy && Falls(level, r, c, e) && random.NextDouble() < 0.4 * keep)
                        {
                            // Beirada do barranco: tufo logo antes da borda arredondada.
                            Tuft(data, center + outward * (half - TerrenoMesher.Inset - R(0f, 0.2f)) + along * R(-0.9f, 0.9f), R(0.16f, 0.28f), Tint(theme.Top, R(0.8f, 0.98f)), random);
                        }
                        if (data.Triangles > MaxTriangles) return data.ToMesh("TerrenoDetail");
                    }
                }
            return data.Triangles == 0 ? null : data.ToMesh("TerrenoDetail");
        }

        // Chão de andar: existe, não é água e nada nasce nesta célula (peça, ponto de partida).
        private static bool Usable(LevelDef level, int r, int c)
        {
            if (level.HeightAt(r, c) < 0 || level.IsWater(r, c)) return false;
            return r >= level.things.Length || c >= level.things[r].Length || level.things[r][c] == '.';
        }

        private static bool Rises(LevelDef level, int r, int c, int e)
        {
            int nr = r - Dz[e], nc = c + Dx[e];
            return level.HeightAt(nr, nc) >= 0 && !level.IsWater(nr, nc)
                   && TerrainMesher.TopY(level, nr, nc) >= TerrainMesher.TopY(level, r, c) + level.step * 0.99f;
        }

        private static bool Falls(LevelDef level, int r, int c, int e) =>
            TerrainMesher.TopY(level, r - Dz[e], c + Dx[e]) < TerrainMesher.TopY(level, r, c) - 0.01f;

        private static Color32 Tint(Color c, float k) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);

        // Meia bola achatada encostada na parede (outward aponta para a parede): 5 gomos, 2 anéis e o cume.
        private static void Mound(TerrenoMeshData data, Vector3 at, Vector3 outward, Vector3 along, float width, float depth, float height, Color32 color)
        {
            const int around = 6, rings = 2;
            var ids = new int[rings * (around + 1)];
            at -= Vector3.up * 0.03f;
            for (var ring = 0; ring < rings; ring++)
            {
                var lat = Mathf.PI * 0.5f * ring / rings;
                for (var k = 0; k <= around; k++)
                {
                    // Meia volta do lado de cá da parede, mais um pouco para dentro dela (sem fresta).
                    var lon = Mathf.PI * (k / (float)around) * 1.2f - Mathf.PI * 0.1f;
                    var dir = along * Mathf.Cos(lon) - outward * Mathf.Sin(lon);
                    var flat = dir * Mathf.Cos(lat);
                    var p = at + along * (Vector3.Dot(flat, along) * width) + outward * (Vector3.Dot(flat, outward) * depth) + Vector3.up * (Mathf.Sin(lat) * height);
                    var n = (dir * Mathf.Cos(lat) * 0.6f + Vector3.up * (0.5f + Mathf.Sin(lat))).normalized;
                    ids[ring * (around + 1) + k] = data.Add(p, n, color);
                }
            }
            var peak = data.Add(at + Vector3.up * height, Vector3.up, color);
            for (var k = 0; k < around; k++)
            {
                data.Quad(ids[k], ids[k + 1], ids[around + 1 + k + 1], ids[around + 1 + k], Vector3.up - outward);
                data.Tri(ids[around + 1 + k], ids[around + 1 + k + 1], peak, Vector3.up);
            }
        }

        // Tufo: quatro folhas pontudas em leque, dos dois lados (o shader do chão esconde a face de trás).
        private static void Tuft(TerrenoMeshData data, Vector3 at, float height, Color32 color, System.Random random)
        {
            const int blades = 4;
            var turn = (float)random.NextDouble() * Mathf.PI;
            var dark = new Color32((byte)(color.r * 0.72f), (byte)(color.g * 0.78f), (byte)(color.b * 0.72f), 255);
            for (var b = 0; b < blades; b++)
            {
                var a = turn + Mathf.PI * 2f * b / blades + (float)random.NextDouble() * 0.6f;
                var lean = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var across = new Vector3(-lean.z, 0f, lean.x) * (0.05f + height * 0.12f);
                var root = at + lean * 0.04f - Vector3.up * 0.02f;
                var tip = root + lean * (height * 0.45f) + Vector3.up * (height * (0.75f + (float)random.NextDouble() * 0.25f));
                // Normal para cima: a folha pega a luz do chão, sem piscar de um lado para o outro.
                int p0 = data.Add(root - across, Vector3.up, dark), p1 = data.Add(root + across, Vector3.up, dark), p2 = data.Add(tip, Vector3.up, color);
                data.Tri(p0, p1, p2, lean);
                data.Tri(p0, p1, p2, -lean);
            }
        }
    }
}
