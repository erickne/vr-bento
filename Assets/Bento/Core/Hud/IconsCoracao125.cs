using UnityEngine;

namespace Bento.Core
{
    // O coração do jogo (vidas, balões, pausa, dificuldade): um desenho só, por distância exata, com supersample
    // 4x4 para a borda ficar lisa no tamanho em que aparece. "heart" é o cheio; "heart-empty" é a vida perdida.
    public static partial class Icons
    {
        private const int HeartSamples = 4;
        private const float HeartScalePx = 88f;      // 1 unidade do desenho = 88 px (largura total ~106 px)
        private const float HeartBaseYPx = 18f;      // y da ponta de baixo
        private const float HeartOutlinePx = 3.6f;   // contorno escuro por fora (mesmo roxo dos outros ícones)
        private const float HeartRimPx = 4.5f;       // aro mais escuro por dentro
        private static readonly Color HeartRed = new Color(0.97f, 0.27f, 0.36f);
        private static readonly Color HeartRim = new Color(0.78f, 0.12f, 0.24f);
        private static readonly Color EmptyFill = new Color(0.14f, 0.09f, 0.24f, 0.55f);
        private static readonly Color EmptyRim = new Color(0.62f, 0.55f, 0.78f, 0.95f);

        private static void Heart(Raster r) => PaintHeart(r, false);

        private static void HeartEmpty(Raster r) => PaintHeart(r, true);

        // Distância com sinal até o coração (iq): negativa dentro, em unidades do desenho (ponta embaixo em 0,0).
        private static float HeartDistance(float x, float y)
        {
            x = Mathf.Abs(x);
            if (y + x > 1f)
            {
                var dx = x - 0.25f;
                var dy = y - 0.75f;
                return Mathf.Sqrt(dx * dx + dy * dy) - 0.35355339f;
            }
            var ax = x;
            var ay = y - 1f;
            var m = 0.5f * Mathf.Max(x + y, 0f);
            var bx = x - m;
            var by = y - m;
            var d = Mathf.Sqrt(Mathf.Min(ax * ax + ay * ay, bx * bx + by * by));
            return x > y ? d : -d;
        }

        private static void PaintHeart(Raster r, bool empty)
        {
            var n = r.Size;
            var px = r.Pixels;
            var count = HeartSamples * HeartSamples;
            var rim = empty ? EmptyRim : HeartRim;
            var fill = empty ? EmptyFill : HeartRed;
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                float sr = 0f, sg = 0f, sb = 0f, sa = 0f;
                for (var j = 0; j < HeartSamples; j++)
                for (var i = 0; i < HeartSamples; i++)
                {
                    var fx = x + (i + 0.5f) / HeartSamples;
                    var fy = y + (j + 0.5f) / HeartSamples;
                    var d = HeartDistance((fx - n * 0.5f) / HeartScalePx, (fy - HeartBaseYPx) / HeartScalePx) * HeartScalePx;
                    if (d > HeartOutlinePx) continue;
                    Color c;
                    if (d > 0f) c = OutlineColor;
                    else if (d > -HeartRimPx) c = rim;
                    else
                    {
                        c = fill;
                        if (!empty)
                        {
                            // Um brilho pequeno e macio no gomo de cima à esquerda (elipse girada, borda em degradê).
                            const float cx = 38f, cy = 93f, cos = 0.82f, sin = -0.57f;
                            float ex = fx - cx, ey = fy - cy;
                            var u = (ex * cos + ey * sin) / 10f;
                            var v = (-ex * sin + ey * cos) / 5.5f;
                            var k = Mathf.Clamp01(1.4f - Mathf.Sqrt(u * u + v * v) * 1.4f) * 0.7f;
                            c = Color.Lerp(c, Color.white, k);
                        }
                    }
                    sr += c.r * c.a; sg += c.g * c.a; sb += c.b * c.a; sa += c.a;
                }
                if (sa <= 0f) continue;
                px[y * n + x] = new Color(sr / sa, sg / sa, sb / sa, sa / count);
            }
        }
    }
}
