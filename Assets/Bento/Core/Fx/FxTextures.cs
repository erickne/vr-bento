using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// O atlas das partículas, desenhado por código (sem arquivo): 4x4 quadros de 128 px. Quatro nuvens fofas
    /// diferentes (a fumaça sorteia uma, como um flipbook), ponto macio, estrela, folha, anel, papel de confete,
    /// língua de fogo e gota.
    /// </summary>
    public static class FxTextures
    {
        /// <summary>Quadros por lado do atlas.</summary>
        public const int Tiles = 4;
        /// <summary>Lado de cada quadro, em px.</summary>
        public const int Cell = 128;
        /// <summary>Primeira nuvem (as quatro nuvens são os quadros 0 a 3).</summary>
        public const int Puff = 0, PuffCount = 4;
        /// <summary>Quadros de uma figura só.</summary>
        public const int Dot = 4, Star = 5, Leaf = 6, Ring = 7, Paper = 8, Flame = 9, Drop = 10, Flake = 11, Streak = 12;
        /// <summary>Pegada de bota com sulcos e dois riscos de derrapada (os rastros do chão; cartão 110).</summary>
        public const int Foot = 13, Skid = 14;

        private const int EdgePx = 8;      // borda vazia de cada quadro (px): sobra 1 px vazio no último mipmap
        private const int MipLevels = 4;   // 128 → 16 px por quadro; abaixo disso os quadros vizinhos se misturam
        private static Texture2D _atlas;

        /// <summary>O atlas (feito na primeira vez, em cache).</summary>
        public static Texture2D Atlas
        {
            get
            {
                if (_atlas != null) return _atlas;
                var size = Tiles * Cell;
                var px = new Color32[size * size];
                for (var i = 0; i < PuffCount; i++) Draw(px, Puff + i, (x, y) => PuffAt(x, y, i));
                Draw(px, Dot, DotAt);
                Draw(px, Star, StarAt);
                Draw(px, Leaf, LeafAt);
                Draw(px, Ring, RingAt);
                Draw(px, Paper, PaperAt);
                Draw(px, Flame, FlameAt);
                Draw(px, Drop, DropAt);
                Draw(px, Flake, FlakeAt);
                Draw(px, Streak, StreakAt);
                Draw(px, Foot, FootAt);
                Draw(px, Skid, SkidAt);
                _atlas = new Texture2D(size, size, TextureFormat.RGBA32, MipLevels, false)
                {
                    name = "FxAtlas", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 0,
                };
                _atlas.SetPixels32(px);
                _atlas.Apply(true, true);
                return _atlas;
            }
        }

        // Pinta um quadro: f recebe x, y de -0,5 a 0,5 (y para cima) e devolve cor com alfa.
        private static void Draw(Color32[] px, int cell, System.Func<float, float, Color> f)
        {
            var size = Tiles * Cell;
            var cx = cell % Tiles * Cell;
            // Linha 0 do atlas é a de baixo; o quadro 0 fica em cima à esquerda, como o Unity conta os quadros.
            var cy = (Tiles - 1 - cell / Tiles) * Cell;
            for (var j = 0; j < Cell; j++)
            for (var i = 0; i < Cell; i++)
            {
                var c = f((i + 0.5f) / Cell - 0.5f, (j + 0.5f) / Cell - 0.5f);
                // Borda do quadro sempre vazia: nada vaza para o vizinho nos mipmaps.
                var edge = Mathf.Min(Mathf.Min(i, j), Mathf.Min(Cell - 1 - i, Cell - 1 - j));
                if (edge < EdgePx) c.a = 0f;
                px[(cy + j) * size + cx + i] = c;
            }
        }

        // ---- figuras ----

        private static float Hash(int x, int y, int s)
        {
            var h = (uint)(x * 374761393 + y * 668265263 + s * 982451653);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h ^ (h >> 16)) / 4294967295f;
        }

        // Ruído de valor macio (0 a 1).
        private static float Noise(float x, float y, int s)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            var a = Mathf.Lerp(Hash(xi, yi, s), Hash(xi + 1, yi, s), fx);
            var b = Mathf.Lerp(Hash(xi, yi + 1, s), Hash(xi + 1, yi + 1, s), fx);
            return Mathf.Lerp(a, b, fy);
        }

        private static float Fbm(float x, float y, int s) =>
            Noise(x, y, s) * 0.55f + Noise(x * 2.1f, y * 2.1f, s + 7) * 0.3f + Noise(x * 4.3f, y * 4.3f, s + 13) * 0.15f;

        // Densidade de uma nuvem: várias bolas de tamanhos diferentes, comidas na borda pelo ruído (couve-flor).
        private static float PuffDensity(float x, float y, int v)
        {
            var d = 0f;
            const int blobs = 7;
            for (var b = 0; b < blobs; b++)
            {
                var a = Hash(b, v, 1) * Mathf.PI * 2f;
                var r = b == 0 ? 0f : 0.1f + 0.13f * Hash(b, v, 2);
                var bx = Mathf.Cos(a) * r;
                var by = Mathf.Sin(a) * r * 0.85f + (b == 0 ? -0.02f : 0.02f);
                var s = b == 0 ? 0.2f : 0.11f + 0.07f * Hash(b, v, 3);
                var dx = x - bx; var dy = y - by;
                d += Mathf.Exp(-(dx * dx + dy * dy) / (s * s));
            }
            d *= 0.75f + 0.5f * Fbm(x * 9f + v * 3.1f, y * 9f, v);
            // Nada passa da borda do quadro.
            var rr = Mathf.Sqrt(x * x + y * y);
            return d * Mathf.Clamp01((0.43f - rr) / 0.12f);
        }

        // smoothstep do shader: 0 abaixo de e0, 1 acima de e1, curva suave no meio.
        private static float Smooth(float e0, float e1, float x)
        {
            var t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static Color PuffAt(float x, float y, int v)
        {
            var d = PuffDensity(x, y, v);
            // Limiar de verdade (Mathf.SmoothStep é outra coisa: devolvia 0,18 fora da nuvem e o quadro inteiro aparecia).
            var a = Smooth(0.18f, 0.95f, d);
            // Luz de cima: onde a nuvem acaba logo acima, clareia; embaixo e no miolo, sombra suave.
            var above = PuffDensity(x - 0.03f, y + 0.07f, v);
            var lit = Mathf.Clamp01(0.62f + (d - above) * 0.9f + y * 0.35f);
            var shade = Mathf.Lerp(0.7f, 1f, lit);
            return new Color(shade, shade, shade * 1.01f, a);
        }

        private static Color DotAt(float x, float y)
        {
            var r2 = (x * x + y * y) / 0.045f;
            return new Color(1f, 1f, 1f, Mathf.Exp(-r2 * 2.2f));
        }

        private static Color StarAt(float x, float y)
        {
            var ax = Mathf.Abs(x); var ay = Mathf.Abs(y);
            var core = Mathf.Exp(-(x * x + y * y) / 0.004f);
            var rays = Mathf.Exp(-ax * 60f) * Mathf.Clamp01(1f - ay / 0.42f) + Mathf.Exp(-ay * 60f) * Mathf.Clamp01(1f - ax / 0.42f);
            var halo = Mathf.Exp(-(x * x + y * y) / 0.02f) * 0.35f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(core + rays * 0.9f + halo));
        }

        // Folha: oval de pontas finas, nervura do meio mais escura, um lado mais claro.
        private static Color LeafAt(float x, float y)
        {
            var u = y / 0.4f;
            var w = 0.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)) * (1f - 0.25f * u);
            var inside = Mathf.Clamp01((w - Mathf.Abs(x)) / 0.02f) * Mathf.Clamp01((0.4f - Mathf.Abs(y)) / 0.02f);
            var rib = Mathf.Exp(-x * x / 0.00012f) * (Mathf.Abs(u) < 0.95f ? 1f : 0f);
            var shade = (x > 0f ? 1f : 0.85f) * (1f - 0.35f * rib);
            var stem = Mathf.Clamp01((0.012f - Mathf.Abs(x)) / 0.006f) * (y < -0.36f && y > -0.43f ? 1f : 0f);
            return new Color(shade, shade, shade, Mathf.Max(inside, stem));
        }

        private static Color RingAt(float x, float y)
        {
            var r = Mathf.Sqrt(x * x + y * y);
            var a = Mathf.Exp(-Mathf.Pow((r - 0.34f) / 0.045f, 2f)) + 0.25f * Mathf.Exp(-Mathf.Pow((r - 0.3f) / 0.08f, 2f));
            return new Color(1f, 1f, 1f, Mathf.Clamp01(a * Mathf.Clamp01((0.43f - r) / 0.04f)));
        }

        // Papel de confete: retângulo de cantos redondos, um lado mais escuro (parece que vira no ar).
        private static Color PaperAt(float x, float y)
        {
            const float hw = 0.18f, hh = 0.3f, round = 0.06f;
            var qx = Mathf.Max(Mathf.Abs(x) - (hw - round), 0f);
            var qy = Mathf.Max(Mathf.Abs(y) - (hh - round), 0f);
            var dist = Mathf.Sqrt(qx * qx + qy * qy) - round;
            var a = Mathf.Clamp01(-dist / 0.015f);
            var shade = 0.8f + 0.2f * (x / hw);
            return new Color(shade, shade, shade, a);
        }

        // Língua de fogo: gota de ponta para cima, mais clara (e opaca) embaixo, ruído na borda.
        private static Color FlameAt(float x, float y)
        {
            var t = Mathf.Clamp01((y + 0.4f) / 0.8f);                // 0 base, 1 ponta
            var w = 0.24f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f)) * (1f - 0.6f * t);
            var n = Fbm(x * 8f, y * 5f, 77);
            var inside = Mathf.Clamp01((w * (0.8f + 0.4f * n) - Mathf.Abs(x)) / 0.05f);
            var a = inside * Mathf.Clamp01(1.15f - t * 0.9f);
            var hot = Mathf.Clamp01(1f - Mathf.Abs(x) / Mathf.Max(0.02f, w)) * (1f - t);
            return new Color(1f, 0.85f + 0.15f * hot, 0.6f + 0.4f * hot, a);
        }

        // Floco de neve: miolo claro e borda macia mais escura (cinza-azulado vem da cor): aparece no céu e no chão branco.
        private static Color FlakeAt(float x, float y)
        {
            var r = Mathf.Sqrt(x * x + y * y) / 0.36f;
            var a = Mathf.Clamp01(1f - Smooth(0.7f, 1f, r));
            var shade = Mathf.Lerp(1f, 0.42f, Smooth(0.25f, 0.85f, r));
            return new Color(shade, shade, shade * 1.04f, a);
        }

        // Risco de chuva: fino e comprido, com o miolo um pouco escuro para aparecer no céu claro.
        // O miolo ocupa um terço do quadro (era um sétimo: a 5 m não enchia um pixel).
        private static Color StreakAt(float x, float y)
        {
            const float half = StreakHalf;
            var t = Mathf.Abs(x) / half;
            var a = Mathf.Clamp01(1f - t * t) * Mathf.Clamp01((0.42f - Mathf.Abs(y)) / 0.12f);
            var shade = Mathf.Lerp(0.5f, 1f, Smooth(0f, 0.8f, t));
            return new Color(shade, shade, shade * 1.05f, a);
        }

        /// <summary>Meia largura do miolo do risco de chuva, em fração do quadro.</summary>
        public const float StreakHalf = 0.16f;

        // Pegada: sola de bota que enche o quadro (0,52 de largura por 0,8 de comprimento, ponta mais larga que o calcanhar)
        // com três sulcos que deixam passar o chão claro.
        private static Color FootAt(float x, float y)
        {
            const float halfLength = 0.4f, halfWidth = 0.26f;
            var u = Mathf.Clamp(y / halfLength, -1f, 1f);
            var width = halfWidth * (0.78f + 0.22f * (u + 1f) * 0.5f) * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u * u * u));
            var inside = Mathf.Clamp01((width - Mathf.Abs(x)) / 0.03f) * Mathf.Clamp01((halfLength - Mathf.Abs(y)) / 0.03f);
            var groove = 0f;
            for (var k = 0; k < 3; k++) groove = Mathf.Max(groove, Mathf.Exp(-Mathf.Pow((y - (-0.04f + k * 0.14f)) / 0.018f, 2f)));
            var plain = Smooth(-0.2f, -0.26f, y) + Smooth(0.3f, 0.34f, y);       // calcanhar e ponta lisos
            var a = inside * (1f - 0.55f * groove * (1f - Mathf.Clamp01(plain)));
            return new Color(1f, 1f, 1f, a);
        }

        // Derrapada: dois riscos compridos (um por pé) que somem nas pontas, com falhas de ruído (chão arrastado).
        private static Color SkidAt(float x, float y)
        {
            var track = Mathf.Max(Mathf.Exp(-Mathf.Pow((x - 0.2f) / 0.05f, 2f)), Mathf.Exp(-Mathf.Pow((x + 0.2f) / 0.05f, 2f)));
            var ends = Smooth(0.42f, 0.2f, Mathf.Abs(y));
            var broken = Mathf.Lerp(0.55f, 1f, Noise(x * 14f + 3f, y * 9f, 91));
            return new Color(1f, 1f, 1f, Mathf.Clamp01(track * ends * broken));
        }

        private static Color DropAt(float x, float y)
        {
            var w = 0.07f * Mathf.Clamp01(1f - Mathf.Abs(y) / 0.4f);
            var a = Mathf.Exp(-x * x / Mathf.Max(0.0002f, w * w)) * Mathf.Clamp01((0.4f - Mathf.Abs(y)) / 0.1f);
            return new Color(1f, 1f, 1f, a);
        }
    }
}
