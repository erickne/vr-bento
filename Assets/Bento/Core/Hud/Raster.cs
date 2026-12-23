using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Rasterizador mínimo: formas por distância com borda suavizada de 1 pixel. Usado pelos ícones.</summary>
    internal sealed class Raster
    {
        private readonly Color[] _px;

        public Raster(int size)
        {
            Size = size;
            _px = new Color[size * size];
            for (var i = 0; i < _px.Length; i++) _px[i] = new Color(1f, 1f, 1f, 0f);
        }

        public int Size { get; }

        /// <summary>Os pixels, linha de baixo primeiro (mesma ordem de Texture2D.SetPixels).</summary>
        public Color[] Pixels => _px;

        /// <summary>Pinta (ou apaga) onde a distância com sinal é negativa; a meia-faixa de 1 px vira transparência.</summary>
        public void Fill(Func<float, float, float> sdf, Color color, bool erase = false)
        {
            for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                var k = Mathf.Clamp01(0.5f - sdf(x + 0.5f, y + 0.5f));
                if (k <= 0f) continue;
                var i = y * Size + x;
                var dst = _px[i];
                if (erase) { dst.a *= 1f - k; _px[i] = dst; continue; }
                var sa = color.a * k;
                var oa = sa + dst.a * (1f - sa);
                if (oa <= 0f) continue;
                var keep = dst.a * (1f - sa);
                _px[i] = new Color(
                    (color.r * sa + dst.r * keep) / oa,
                    (color.g * sa + dst.g * keep) / oa,
                    (color.b * sa + dst.b * keep) / oa, oa);
            }
        }

        public void Circle(float cx, float cy, float r, Color c, bool erase = false) =>
            Fill((x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r, c, erase);

        public void Ring(float cx, float cy, float r, float thick, Color c, bool erase = false) =>
            Fill((x, y) => Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - thick * 0.5f, c, erase);

        /// <summary>Retângulo de cantos arredondados (meia-largura hw, meia-altura hh), girado por angleDeg.</summary>
        public void Box(float cx, float cy, float hw, float hh, float radius, float angleDeg, Color c, bool erase = false)
        {
            var a = angleDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            Fill((x, y) =>
            {
                float dx = x - cx, dy = y - cy;
                float lx = dx * cos + dy * sin, ly = -dx * sin + dy * cos;
                float qx = Mathf.Abs(lx) - (hw - radius), qy = Mathf.Abs(ly) - (hh - radius);
                var outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
            }, c, erase);
        }

        /// <summary>Traço grosso de a até b com pontas redondas.</summary>
        public void Capsule(Vector2 a, Vector2 b, float r, Color c, bool erase = false) =>
            Fill((x, y) => SegmentDistance(new Vector2(x, y), a, b) - r, c, erase);

        public void Poly(Vector2[] pts, Color c, bool erase = false) =>
            Fill((x, y) => PolygonDistance(new Vector2(x, y), pts), c, erase);

        /// <summary>Troca a cor de todos os pixels por branco, mantendo a transparência.</summary>
        public void Whiten()
        {
            for (var i = 0; i < _px.Length; i++) _px[i] = new Color(1f, 1f, 1f, _px[i].a);
        }

        /// <summary>Polígono com cantos arredondados: suaviza o campo de distância (borrão de caixa) antes de recortar.</summary>
        public void SmoothPoly(Vector2[] pts, int blur, Color c, bool erase = false)
        {
            var field = new float[Size * Size];
            for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
                field[y * Size + x] = PolygonDistance(new Vector2(x + 0.5f, y + 0.5f), pts);
            BoxBlur(field, blur);
            BoxBlur(field, blur);
            Fill((x, y) => field[(int)y * Size + (int)x], c, erase);
        }

        /// <summary>
        /// Estilo comum dos ícones: um toque de luz no canto de cima à esquerda, sombra suave embaixo à direita
        /// e contorno escuro arredondado por fora. Só olha o canal alfa, então vale para qualquer desenho.
        /// </summary>
        public void Stylize(Color outline, float thickness, float light, float shade)
        {
            var n = Size;
            var a = new float[n * n];
            for (var i = 0; i < a.Length; i++) a[i] = _px[i].a;
            float A(int x, int y) => x < 0 || y < 0 || x >= n || y >= n ? 0f : a[y * n + x];

            var dark = new Color(0.12f, 0.05f, 0.2f);
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var i = y * n + x;
                if (a[i] <= 0f) continue;
                // Quanto o caminho em direção à luz (cima/esquerda) sai do desenho: borda iluminada.
                var lit = 1f - 0.5f * (A(x - 2, y + 2) + A(x - 5, y + 5));
                var shadow = 1f - 0.5f * (A(x + 3, y - 3) + A(x + 7, y - 7));
                var c = _px[i];
                var rgb = Color.Lerp(c, Color.white, light * lit);
                rgb = Color.Lerp(rgb, dark, shade * shadow * (1f - lit));
                _px[i] = new Color(rgb.r, rgb.g, rgb.b, c.a);
            }

            // Contorno: distância aproximada até a borda do desenho (a cobertura do pixel desloca a borda).
            var reach = Mathf.CeilToInt(thickness + 1.5f);
            var offsets = new System.Collections.Generic.List<Vector3>();
            for (var dy = -reach; dy <= reach; dy++)
            for (var dx = -reach; dx <= reach; dx++)
            {
                var len = Mathf.Sqrt(dx * dx + dy * dy);
                if (len <= reach) offsets.Add(new Vector3(dx, dy, len));
            }
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var i = y * n + x;
                var body = _px[i];
                if (body.a >= 0.999f) continue;
                var best = float.MaxValue;
                foreach (var o in offsets)
                {
                    var cover = A(x + (int)o.x, y + (int)o.y);
                    if (cover <= 0f) continue;
                    var d = o.z + 0.5f - cover;
                    if (d < best) best = d;
                }
                var k = Mathf.Clamp01(0.5f - (best - thickness)) * outline.a;
                var oa = body.a + k * (1f - body.a);
                if (oa <= 0f) { _px[i] = new Color(outline.r, outline.g, outline.b, 0f); continue; }
                var under = k * (1f - body.a);
                _px[i] = new Color(
                    (body.r * body.a + outline.r * under) / oa,
                    (body.g * body.a + outline.g * under) / oa,
                    (body.b * body.a + outline.b * under) / oa, oa);
            }
        }

        private void BoxBlur(float[] f, int radius)
        {
            var n = Size;
            var tmp = new float[f.Length];
            var span = radius * 2 + 1;
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var sum = 0f;
                for (var k = -radius; k <= radius; k++) sum += f[y * n + Mathf.Clamp(x + k, 0, n - 1)];
                tmp[y * n + x] = sum / span;
            }
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var sum = 0f;
                for (var k = -radius; k <= radius; k++) sum += tmp[Mathf.Clamp(y + k, 0, n - 1) * n + x];
                f[y * n + x] = sum / span;
            }
        }

        /// <summary>Polígono regular de n lados.</summary>
        public static Vector2[] Regular(float cx, float cy, float r, int n, float rotDeg)
        {
            var pts = new Vector2[n];
            for (var i = 0; i < n; i++)
            {
                var a = (rotDeg + 360f * i / n) * Mathf.Deg2Rad;
                pts[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            return pts;
        }

        /// <summary>Estrela de n pontas, uma ponta para cima.</summary>
        public static Vector2[] Star(float cx, float cy, float outer, float inner, int n)
        {
            var pts = new Vector2[n * 2];
            for (var i = 0; i < n * 2; i++)
            {
                var a = (90f + 180f * i / n) * Mathf.Deg2Rad;
                var r = i % 2 == 0 ? outer : inner;
                pts[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            return pts;
        }

        public Texture2D ToTexture()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(_px);
            tex.Apply(false, false);
            return tex;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return (p - (a + ab * t)).magnitude;
        }

        private static float PolygonDistance(Vector2 p, Vector2[] pts)
        {
            var best = float.MaxValue;
            var inside = false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                best = Mathf.Min(best, SegmentDistance(p, pts[j], pts[i]));
                // Par-ímpar: conta cruzamentos de um raio horizontal.
                if ((pts[i].y > p.y) != (pts[j].y > p.y) &&
                    p.x < (pts[j].x - pts[i].x) * (p.y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                    inside = !inside;
            }
            return inside ? -best : best;
        }
    }
}
