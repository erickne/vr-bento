using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Os desenhos do <see cref="Estilo"/>: painel, pílula, disco e anel, nítidos em qualquer resolução (textura de 2 px por px de referência).</summary>
    public static partial class Estilo
    {
        private const float TexPerRef = 2f;                 // pixels de textura por pixel de referência
        private const float SpritePpu = 100f * TexPerRef;   // com a escala do canvas, 1 px de textura = 0,5 px de referência

        private enum Kind { Panel, Pill, Disc, Well, Ring, BarTrack, BarFill }

        private static readonly Dictionary<long, Sprite> Cache = new Dictionary<long, Sprite>();

        /// <summary>Painel fatiado: cantos redondos, contorno escuro, brilho no alto, sombra embaixo.</summary>
        public static Sprite SpritePanel(Color c) => Get(Kind.Panel, c, 0f);
        /// <summary>Pílula fatiada (cantos totalmente redondos), com brilho.</summary>
        public static Sprite SpritePill(Color c) => Get(Kind.Pill, c, 0f);
        /// <summary>Disco com contorno, brilho e sombra (botão redondo). Não é fatiado.</summary>
        public static Sprite SpriteDisc(Color c) => Get(Kind.Disc, c, 0f);
        /// <summary>Trilho fundo (sem brilho nem sombra), para barras: pílula escura com sombra interna.</summary>
        public static Sprite SpriteWell(Color c) => Get(Kind.Well, c, 0f);
        /// <summary>Aro branco de espessura px de referência, para anéis que enchem (Image.Filled, radial). Tinge com Image.color.</summary>
        public static Sprite SpriteRing(float thicknessPx) => Get(Kind.Ring, Color.white, thicknessPx);

        /// <summary>Trilho de barra de altura exata <paramref name="heightPx"/> (px de referência): cápsula escura com contorno fino. Fatiado só na horizontal.</summary>
        public static Sprite SpriteBarTrack(float heightPx) => Get(Kind.BarTrack, WellColor, heightPx);
        /// <summary>Enchimento de barra de altura exata <paramref name="heightPx"/>: cápsula da cor dada com fio de brilho. Fatiado só na horizontal.</summary>
        public static Sprite SpriteBarFill(Color c, float heightPx) => Get(Kind.BarFill, c, heightPx);

        private static Sprite Get(Kind kind, Color c, float arg)
        {
            var packed = (long)((Color32)c).r | ((long)((Color32)c).g << 8) | ((long)((Color32)c).b << 16) | ((long)((Color32)c).a << 24)
                         | ((long)kind << 32) | ((long)Mathf.RoundToInt(arg * 4f) << 40);
            if (Cache.TryGetValue(packed, out var sprite) && sprite != null) return sprite;
            sprite = Make(kind, c, arg);
            Cache[packed] = sprite;
            return sprite;
        }

        // Distância com sinal até um retângulo de cantos redondos (negativa dentro).
        private static float RoundBox(float x, float y, float cx, float cy, float hw, float hh, float r)
        {
            float qx = Mathf.Abs(x - cx) - (hw - r), qy = Mathf.Abs(y - cy) - (hh - r);
            var ox = Mathf.Max(qx, 0f); var oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        // Cobre dst com src (alpha comum).
        private static Color Over(Color dst, Color src, float a)
        {
            var sa = src.a * a;
            var oa = sa + dst.a * (1f - sa);
            if (oa <= 0f) return new Color(0f, 0f, 0f, 0f);
            var k = dst.a * (1f - sa);
            return new Color((src.r * sa + dst.r * k) / oa, (src.g * sa + dst.g * k) / oa, (src.b * sa + dst.b * k) / oa, oa);
        }

        // Barra: a textura tem a altura exata da barra (2 px de textura por px de referência) e as pontas são meios círculos
        // de raio = metade da altura, que o 9-fatias nunca estica (só o miolo cresce, na horizontal).
        private static Sprite MakeBar(bool track, Color c, float heightPx)
        {
            var th = Mathf.RoundToInt(heightPx * TexPerRef);
            var tw = th * 2 + 8;
            var px = new Color[tw * th];
            var r = th * 0.5f;
            var ink = Ink;
            var rim = track ? Color.Lerp(ink, new Color(0.55f, 0.45f, 0.8f), 0.35f) : Color.Lerp(ink, c, 0.25f);
            var stroke = track ? 2.5f : 2f;
            for (var y = 0; y < th; y++)
            for (var x = 0; x < tw; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                var d = RoundBox(fx, fy, tw * 0.5f, th * 0.5f, tw * 0.5f, th * 0.5f, r);
                var cover = Mathf.Clamp01(0.5f - d);
                if (cover <= 0f) continue;
                var t = -d;
                var v = fy / th;                                   // 0 embaixo, 1 em cima
                Color body;
                if (track)
                {
                    body = Color.Lerp(Lighter(c, 0.1f), Lighter(c, 0.32f), Mathf.SmoothStep(0f, 1f, 1f - v));
                    body = Color.Lerp(body, Color.black, 0.22f * Mathf.SmoothStep(0.7f, 1f, v));   // sombra interna no alto
                    body = Color.Lerp(body, Color.white, 0.10f * Mathf.Clamp01(1f - (fy - 1f) / 3f));   // fio claro embaixo
                }
                else
                {
                    body = Color.Lerp(Darker(c, 0.22f), Lighter(c, 0.12f), Mathf.SmoothStep(0.1f, 0.95f, v));
                    // Fio de brilho fino no alto, só no miolo reto (nas pontas ele sumiria torto).
                    var straight = Mathf.SmoothStep(r * 0.5f, r * 1.1f, Mathf.Min(fx, tw - fx));
                    var line = Mathf.Clamp01(1f - Mathf.Abs(fy - (th - stroke - r * 0.36f)) / (th * 0.07f + 0.8f));
                    body = Color.Lerp(body, Color.white, 0.38f * line * straight);
                }
                body = Color.Lerp(body, rim, Mathf.Clamp01(stroke - t + 0.5f));
                body.a = cover;
                px[y * tw + x] = body;
            }
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = (track ? "Estilo_BarTrack" : "Estilo_BarFill") + heightPx,
                hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels(px);
            tex.Apply(false, false);
            var sprite = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), SpritePpu, 0, SpriteMeshType.FullRect, new Vector4(r, 0f, r, 0f));
            sprite.name = tex.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite Make(Kind kind, Color baseColor, float arg)
        {
            if (kind == Kind.BarTrack || kind == Kind.BarFill) return MakeBar(kind == Kind.BarTrack, baseColor, arg);
            // Tamanho da textura, margens (sombra) e raio, tudo em pixels de textura.
            int size; float left, right, top, bottom, radius, stroke, border; bool gloss, shadow;
            switch (kind)
            {
                case Kind.Panel: size = 160; left = right = top = 8f; bottom = 18f; radius = 56f; stroke = StrokePanel * TexPerRef; border = 70f; gloss = true; shadow = true; break;
                case Kind.Pill: size = 128; left = right = top = 6f; bottom = 14f; radius = 54f; stroke = 6f; border = 64f; gloss = true; shadow = true; break;
                case Kind.Well: size = 128; left = right = top = bottom = 2f; radius = 62f; stroke = 5f; border = 64f; gloss = false; shadow = false; break;
                case Kind.Ring: size = 256; left = right = top = bottom = 3f; radius = 125f; stroke = 0f; border = 0f; gloss = false; shadow = false; break;
                default: size = 256; left = right = top = 10f; bottom = 20f; radius = 113f; stroke = 9f; border = 0f; gloss = true; shadow = true; break;
            }
            var px = new Color[size * size];
            float x0 = left, x1 = size - right, y0 = bottom, y1 = size - top;
            float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f, hw = (x1 - x0) * 0.5f, hh = (y1 - y0) * 0.5f;
            var ink = Ink;
            var outline = Color.Lerp(ink, baseColor, 0.2f);
            var topColor = Lighter(baseColor, 0.3f);
            var bottomColor = Darker(baseColor, 0.3f);
            var ringThick = arg * TexPerRef;

            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                if (kind == Kind.Ring)
                {
                    var d = Mathf.Abs(Mathf.Sqrt((fx - cx) * (fx - cx) + (fy - cy) * (fy - cy)) - (hw - ringThick * 0.5f)) - ringThick * 0.5f;
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                    continue;
                }
                var o = new Color(ink.r, ink.g, ink.b, 0f);
                if (shadow)
                {
                    var ds = RoundBox(fx, fy + 7f, cx, cy, hw, hh, radius);
                    o.a = 0.34f * (1f - Mathf.SmoothStep(-3f, 9f, ds));
                }
                var dist = RoundBox(fx, fy, cx, cy, hw, hh, radius);
                var cover = Mathf.Clamp01(0.5f - dist);
                if (cover > 0f)
                {
                    var t = -dist;                                  // fundo dentro da forma
                    var v = Mathf.InverseLerp(y0, y1, fy);          // 0 embaixo, 1 em cima
                    Color body;
                    if (kind == Kind.Well)
                    {
                        // Trilho: escuro, com sombra interna em cima (parece um buraco) e fio claro embaixo.
                        body = Color.Lerp(Darker(baseColor, 0.35f), baseColor, Mathf.SmoothStep(0f, 1f, 1f - v));
                        body = Color.Lerp(body, Color.black, 0.25f * (1f - Mathf.SmoothStep(0f, 10f, (y1 - fy))));
                        var rim = Mathf.Clamp01((stroke - t) + 0.5f);
                        body = Color.Lerp(body, Color.Lerp(ink, baseColor, 0.4f), rim);
                    }
                    else
                    {
                        body = Color.Lerp(bottomColor, topColor, Mathf.SmoothStep(0f, 1f, v));
                        var sk = Mathf.Clamp01((stroke - t) + 0.5f);
                        // Fio de luz logo dentro do contorno, no alto.
                        var inner = Mathf.Clamp01(1f - Mathf.Abs(t - stroke - 2f) / 2.5f) * Mathf.SmoothStep(0.4f, 0.8f, v);
                        body = Color.Lerp(body, Color.white, 0.45f * inner);
                        // Sombra de contato dentro, embaixo.
                        var lower = Mathf.Clamp01(1f - (t - stroke) / 10f) * (1f - Mathf.SmoothStep(0.05f, 0.35f, v));
                        body = Color.Lerp(body, ink, 0.25f * lower);
                        if (gloss && t > stroke + 5f)
                        {
                            // Faixa de brilho na metade de cima, mais forte no meio e sumindo para os lados.
                            var band = Mathf.SmoothStep(0.56f, 0.64f, v) * (1f - Mathf.SmoothStep(0.86f, 0.94f, v));
                            var side = 1f - Mathf.SmoothStep(0.7f, 1f, Mathf.Abs(fx - cx) / hw);
                            body = Color.Lerp(body, Color.white, 0.3f * band * side);
                        }
                        body = Color.Lerp(body, outline, sk);
                    }
                    body.a = 1f;
                    o = Over(o, body, cover);
                }
                px[y * size + x] = o;
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Estilo_" + kind,
                hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels(px);
            tex.Apply(false, false);
            var sprite = border > 0f
                ? Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), SpritePpu, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border))
                : Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), SpritePpu);
            sprite.name = tex.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
