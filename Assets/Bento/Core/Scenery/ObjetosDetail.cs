using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Miudezas do chão de andar (cartão 98) numa malha só, sem colisor: tufos baixos de grama e pedrinhas da cor do
    /// próprio chão, longe das beiradas. Baixo contraste de propósito: nada aqui pode parecer coisa de pegar.
    /// </summary>
    public static class ObjetosDetail
    {
        /// <summary>Altura máxima de um tufo, em metros (mais baixo que os do pé da parede).</summary>
        public const float TuftMaxM = 0.2f;
        /// <summary>Altura máxima (m) do tufo junto de uma parede: só ali a grama cresce mais.</summary>
        public const float WallTuftMaxM = 0.4f;
        /// <summary>Altura máxima de uma pedrinha, em metros.</summary>
        public const float PebbleMaxM = 0.07f;
        /// <summary>O mais escuro e o mais claro que uma miudeza pode ser, em relação ao claro do chão do tema.</summary>
        public const float MinLuma = 0.66f, MaxLuma = 1.10f;
        private const float EdgeM = 0.55f;        // m longe da beirada da célula (a borda nova é arredondada)
        private const int TuftTriangles = 6, PebbleTriangles = 18;
        private const int WallSteps = 3;          // degraus acima da célula a partir dos quais o vizinho é parede
        private const int WallHeight = 9;         // degraus: parede de cenário, ninguém anda em cima

        /// <summary>Monta a malha com no máximo maxTriangles; null se não coube nada.</summary>
        public static Mesh Build(LevelDef level, int maxTriangles)
        {
            if (level == null || maxTriangles < PebbleTriangles) return null;
            var theme = LevelTheme.For(level.theme);
            Color.RGBToHSV(theme.Top, out var h, out var s, out _);
            var grassy = h > 0.18f && h < 0.45f && s > 0.3f;
            int cells = 0, walls = 0;
            for (var r = 0; r < level.Rows; r++)
                for (var c = 0; c < level.height[r].Length; c++)
                {
                    if (!Usable(level, r, c)) continue;
                    cells++;
                    if (!grassy) continue;
                    if (Wall(level, r, c, r + 1, c)) walls++;
                    if (Wall(level, r, c, r - 1, c)) walls++;
                    if (Wall(level, r, c, r, c + 1)) walls++;
                    if (Wall(level, r, c, r, c - 1)) walls++;
                }
            if (cells == 0) return null;
            // Por célula: grama tem dois tufos e meia pedrinha; os outros chãos, uma pedrinha.
            var perCell = grassy ? 2 * TuftTriangles + PebbleTriangles * 0.5f : PebbleTriangles;
            var keep = Mathf.Clamp01(maxTriangles * 0.95f / (cells * perCell + walls * 3 * TuftTriangles));
            var data = new TerrenoMeshData(false);
            var random = new System.Random(SceneryBuilder.StableSeed(level.id) ^ 0x0b98);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var reach = Mathf.Max(0f, level.cell * 0.5f - EdgeM);
            var stone = Color.Lerp(theme.Top, theme.Side, 0.2f);

            for (var r = 0; r < level.Rows; r++)
                for (var c = 0; c < level.height[r].Length; c++)
                {
                    if (!Usable(level, r, c)) continue;
                    var center = level.CellCenter(r, c);
                    center.y = TerrainMesher.TopY(level, r, c);
                    if (grassy)
                        for (var k = 0; k < 2; k++)
                            if (random.NextDouble() < keep)
                                Tuft(data, center + new Vector3(R(-reach, reach), 0f, R(-reach, reach)), R(0.09f, TuftMaxM), Tint(theme.Top, R(0.86f, 1.0f)), random);
                    // Junto de parede ninguém pisa: a grama cresce mais, encostada nela.
                    if (grassy)
                        for (var side = 0; side < 4; side++)
                        {
                            int nr = r + (side == 0 ? 1 : side == 1 ? -1 : 0), nc = c + (side == 2 ? 1 : side == 3 ? -1 : 0);
                            if (!Wall(level, r, c, nr, nc)) continue;
                            var away = level.CellCenter(nr, nc) - level.CellCenter(r, c);
                            away.y = 0f;
                            var along = new Vector3(-away.z, 0f, away.x) * 0.5f;
                            for (var k = 0; k < 3; k++)
                                if (random.NextDouble() < keep)
                                    Tuft(data, center + away * R(0.30f, 0.40f) + along * R(-0.9f, 0.9f), R(0.24f, WallTuftMaxM), Tint(theme.Top, R(0.80f, 0.96f)), random);
                        }
                    if (random.NextDouble() < keep * (grassy ? 0.5f : 1f))
                        Pebble(data, center + new Vector3(R(-reach, reach), 0f, R(-reach, reach)), R(0.07f, 0.15f), R(0.035f, PebbleMaxM), Tint(stone, R(0.90f, 1.06f)), R(0f, Mathf.PI));
                    if (data.Triangles + PebbleTriangles + 14 * TuftTriangles > maxTriangles) return data.ToMesh("ObjetosDetail");
                }
            return data.Triangles == 0 ? null : data.ToMesh("ObjetosDetail");
        }

        // Chão de andar livre: existe, não é água, não é o alto de parede de cenário e nada nasce nesta célula.
        private static bool Usable(LevelDef level, int r, int c)
        {
            var height = level.HeightAt(r, c);
            if (height < 0 || height == WallHeight || level.IsWater(r, c)) return false;
            return r >= level.things.Length || c >= level.things[r].Length || level.things[r][c] == '.';
        }

        // O vizinho é parede: fora da fase, parede de cenário ou degrau que a criança não sobe pulando.
        private static bool Wall(LevelDef level, int r, int c, int nr, int nc)
        {
            if (nr < 0 || nc < 0 || nr >= level.Rows || nc >= level.height[nr].Length) return false;
            var there = level.HeightAt(nr, nc);
            return there == WallHeight || there - level.HeightAt(r, c) >= WallSteps;
        }

        private static Color32 Tint(Color c, float k) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);

        // Tufo baixo: três folhas pontudas, dos dois lados, com a normal para cima (pega a luz do chão).
        private static void Tuft(TerrenoMeshData data, Vector3 at, float height, Color32 color, System.Random random)
        {
            const int blades = 3;
            var turn = (float)random.NextDouble() * Mathf.PI * 2f;
            var dark = new Color32((byte)(color.r * 0.86f), (byte)(color.g * 0.90f), (byte)(color.b * 0.86f), 255);
            for (var b = 0; b < blades; b++)
            {
                var a = turn + Mathf.PI * 2f * b / blades + (float)random.NextDouble() * 0.7f;
                var lean = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var across = new Vector3(-lean.z, 0f, lean.x) * (0.035f + height * 0.14f);
                var root = at + lean * 0.03f - Vector3.up * 0.02f;
                var tip = root + lean * (height * 0.5f) + Vector3.up * height;
                int p0 = data.Add(root - across, Vector3.up, dark), p1 = data.Add(root + across, Vector3.up, dark), p2 = data.Add(tip, Vector3.up, color);
                data.Tri(p0, p1, p2, lean);
                data.Tri(p0, p1, p2, -lean);
            }
        }

        // Pedrinha: seis lados, achatada, meio enterrada.
        private static void Pebble(TerrenoMeshData data, Vector3 at, float radius, float height, Color32 color, float turn)
        {
            const int around = 6;
            var low = new int[around];
            var high = new int[around];
            at -= Vector3.up * 0.015f;
            var shade = new Color32((byte)(color.r * 0.92f), (byte)(color.g * 0.92f), (byte)(color.b * 0.94f), 255);
            for (var k = 0; k < around; k++)
            {
                var a = turn + Mathf.PI * 2f * k / around;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.75f);
                low[k] = data.Add(at + dir * radius, (dir + Vector3.up * 0.5f).normalized, shade);
                high[k] = data.Add(at + dir * (radius * 0.6f) + Vector3.up * (height * 0.8f), (dir * 0.4f + Vector3.up).normalized, color);
            }
            var peak = data.Add(at + Vector3.up * height, Vector3.up, color);
            for (var k = 0; k < around; k++)
            {
                var n = (k + 1) % around;
                data.Quad(low[k], low[n], high[n], high[k], Vector3.up);
                data.Tri(high[k], high[n], peak, Vector3.up);
            }
        }
    }
}
