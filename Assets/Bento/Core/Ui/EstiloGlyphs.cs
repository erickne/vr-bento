using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Desenhos que só a interface nova usa (som, música, recomeçar, cadeado, controle, mapa e um por bioma),
    /// feitos com o <see cref="Raster"/> no mesmo estilo dos ícones. <c>Estilo.Glyph</c> cai nos ícones do jogo quando o nome não é daqui.
    /// </summary>
    public static partial class Estilo
    {
        private const int GlyphSize = 128;
        private static readonly Dictionary<string, Sprite> GlyphCache = new Dictionary<string, Sprite>();

        private static readonly Dictionary<string, Action<Raster>> GlyphPainters = new Dictionary<string, Action<Raster>>
        {
            ["sound"] = r => Speaker(r, false), ["sound-off"] = r => Speaker(r, true),
            ["music"] = r => Note(r, false), ["music-off"] = r => Note(r, true),
            ["restart"] = Restart, ["lock"] = Lock, ["pad"] = Pad, ["map"] = MapGlyph,
            ["tree"] = Tree, ["peak"] = Peak, ["snow"] = Snow, ["sun"] = Sun, ["wave"] = Wave, ["flame"] = Flame,
            ["cloud"] = Cloud, ["moon-glyph"] = MoonGlyph, ["rock"] = Rock, ["planet"] = Planet, ["pin"] = Pin,
            ["swipe"] = Swipe, ["tick"] = Tick,
            // Cartão 112: controle com o ombro/gatilho aceso, dedo que toca, interruptor e gaveta (ferramenta guardada).
            ["bumper-l"] = r => Controller(r, 0), ["bumper-r"] = r => Controller(r, 1), ["trigger-r"] = r => Controller(r, 2),
            ["button-n"] = r => Controller(r, 3), ["finger"] = Finger, ["switch-on"] = r => Switch(r, true), ["switch-off"] = r => Switch(r, false),
            ["shop"] = Shop, ["hat"] = Hat, ["boot"] = Boot, ["shirt"] = Shirt, ["comet"] = Comet, ["drawer"] = Drawer, ["no"] = NoMark, ["minus"] = Minus, ["sparkle"] = Sparkle, ["question"] = Question, ["infinity"] = Infinity,
        };

        /// <summary>Verdadeiro se o desenho é daqui (não dos ícones do jogo).</summary>
        public static bool HasGlyph(string name) => name != null && GlyphPainters.ContainsKey(name);

        /// <summary>O desenho pedido: os daqui primeiro, depois os ícones do jogo (<see cref="Icons.Get"/>).</summary>
        public static Sprite Glyph(string name)
        {
            if (!HasGlyph(name)) return Icons.Get(name);
            if (GlyphCache.TryGetValue(name, out var cached) && cached != null) return cached;
            // A mão do toque é desenhada em 256 (nítida em qualquer tamanho); o contorno cresce junto.
            var size = name == "finger" ? 256 : GlyphSize;
            var r = new Raster(size);
            GlyphPainters[name](r);
            r.Stylize(new Color(0.16f, 0.09f, 0.24f), 4.5f * size / GlyphSize, 0.4f, 0.2f);
            var tex = r.ToTexture();
            tex.name = "Glyph_" + name;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f * size / GlyphSize);
            sprite.name = tex.name;
            GlyphCache[name] = sprite;
            return sprite;
        }

        /// <summary>Qual desenho mostra o tema (bioma) de uma fase.</summary>
        public static string BiomeGlyph(string theme)
        {
            switch (theme)
            {
                case "forest": return "tree";
                case "cave": case "oculta": return "rock";
                case "lake": case "swamp": return "wave";
                case "mountain": return "peak";
                case "desert": return "sun";
                case "volcano": return "flame";
                case "ice": return "snow";
                case "clouds": return "cloud";
                case "moon": case "night": return "moon-glyph";
                case "mars": return "planet";
                case "candy": return "candy";
                default: return "flag";
            }
        }

        /// <summary>A cor de fundo do selo do bioma.</summary>
        public static Color BiomeColor(string theme)
        {
            switch (theme)
            {
                case "forest": return new Color32(76, 175, 80, 255);
                case "cave": case "oculta": return new Color32(140, 110, 90, 255);
                case "lake": return new Color32(64, 170, 230, 255);
                case "swamp": return new Color32(110, 160, 70, 255);
                case "mountain": return new Color32(120, 140, 200, 255);
                case "desert": return new Color32(240, 170, 70, 255);
                case "volcano": return new Color32(235, 90, 60, 255);
                case "ice": return new Color32(120, 200, 240, 255);
                case "clouds": return new Color32(130, 190, 255, 255);
                case "moon": case "night": return new Color32(110, 100, 190, 255);
                case "mars": return new Color32(210, 100, 70, 255);
                case "candy": return new Color32(245, 130, 190, 255);
                default: return Primary;
            }
        }

        // ---- pinturas (origem embaixo à esquerda, 128 x 128) ----

        private static readonly Color Cream_ = new Color(1f, 0.96f, 0.86f);
        private static readonly Color Gray_ = new Color(0.78f, 0.78f, 0.88f);

        // Arco de círculo feito de cápsulas curtas (ângulos em graus, 0 = direita).
        private static void Arc(Raster r, float cx, float cy, float radius, float from, float to, float half, Color c)
        {
            const int steps = 10;
            for (var k = 0; k < steps; k++)
            {
                var a = Mathf.Lerp(from, to, k / (float)steps) * Mathf.Deg2Rad;
                var b = Mathf.Lerp(from, to, (k + 1) / (float)steps) * Mathf.Deg2Rad;
                r.Capsule(new Vector2(cx + Mathf.Cos(a) * radius, cy + Mathf.Sin(a) * radius),
                    new Vector2(cx + Mathf.Cos(b) * radius, cy + Mathf.Sin(b) * radius), half, c);
            }
        }

        private static void Speaker(Raster r, bool off)
        {
            r.Box(30, 64, 14, 17, 4, 0, Gray_);
            r.Poly(new[] { new Vector2(36, 82), new Vector2(70, 106), new Vector2(70, 22), new Vector2(36, 46) }, Gray_);
            if (!off)
            {
                Arc(r, 70, 64, 26, -48, 48, 5.5f, Cream_);
                Arc(r, 70, 64, 44, -48, 48, 5.5f, Cream_);
            }
            else
            {
                r.Capsule(new Vector2(88, 80), new Vector2(116, 48), 7, new Color(1f, 0.3f, 0.4f));
                r.Capsule(new Vector2(116, 80), new Vector2(88, 48), 7, new Color(1f, 0.3f, 0.4f));
            }
        }

        private static void Note(Raster r, bool off)
        {
            var c = off ? new Color(0.7f, 0.68f, 0.8f) : new Color(1f, 0.85f, 0.25f);
            r.Circle(42, 36, 18, c);
            r.Circle(92, 28, 16, c);
            r.Capsule(new Vector2(56, 40), new Vector2(56, 104), 6, c);
            r.Capsule(new Vector2(104, 32), new Vector2(104, 96), 6, c);
            r.Poly(new[] { new Vector2(52, 108), new Vector2(108, 94), new Vector2(108, 74), new Vector2(52, 88) }, c);
            if (off)
            {
                r.Capsule(new Vector2(18, 108), new Vector2(110, 18), 7, new Color(1f, 0.3f, 0.4f));
            }
        }

        private static void Restart(Raster r)
        {
            var c = new Color(1f, 0.62f, 0.2f);
            r.Ring(64, 62, 36, 16, c);
            // Abre uma boca em cima à direita e põe a ponta da seta.
            r.Poly(new[] { new Vector2(64, 62), new Vector2(110, 62), new Vector2(110, 130), new Vector2(64, 130) }, Color.white, true);
            r.Poly(new[] { new Vector2(50, 112), new Vector2(92, 112), new Vector2(71, 80) }, c);
            r.Poly(new[] { new Vector2(56, 118), new Vector2(98, 118), new Vector2(77, 86) }, c);
        }

        private static void Lock(Raster r)
        {
            var c = new Color(0.85f, 0.85f, 0.95f);
            r.Ring(64, 74, 22, 12, c);
            r.Box(64, 74 - 40, 70, 40, 0, 0, Color.white, true);
            r.Box(64, 46, 36, 28, 10, 0, new Color(1f, 0.82f, 0.25f));
            r.Circle(64, 50, 7, new Color(0.25f, 0.15f, 0.3f));
            r.Box(64, 38, 3.5f, 8, 1.5f, 0, new Color(0.25f, 0.15f, 0.3f));
        }

        // Barraquinha de loja: toldo listrado, balcão e uma moeda em cima.
        private static void Shop(Raster r)
        {
            var red = new Color(0.95f, 0.3f, 0.35f);
            r.Box(64, 38, 40, 26, 6, 0, new Color(0.85f, 0.6f, 0.35f));
            r.Box(64, 50, 46, 7, 3, 0, new Color(0.65f, 0.4f, 0.22f));
            r.Box(64, 86, 52, 20, 8, 0, red);
            for (var i = -2; i <= 2; i += 2) r.Box(64 + i * 20, 86, 10, 20, 3, 0, Color.white);
            r.Circle(64, 70, 11, new Color(1f, 0.82f, 0.2f));
            r.Ring(64, 70, 7, 3, new Color(0.8f, 0.55f, 0.1f));
        }

        // Abas da lojinha: chapéu, bota, camiseta e cometa (a mochila vem dos ícones do jogo).
        private static void Hat(Raster r)
        {
            r.Box(64, 40, 52, 8, 6, 0, new Color(0.35f, 0.3f, 0.6f));
            r.Box(64, 66, 32, 26, 14, 0, new Color(0.45f, 0.4f, 0.8f));
            r.Box(64, 52, 33, 6, 2, 0, new Color(1f, 0.82f, 0.2f));
        }

        private static void Boot(Raster r)
        {
            r.Box(50, 74, 20, 36, 8, 0, new Color(0.95f, 0.45f, 0.3f));
            r.Box(68, 40, 38, 16, 10, 0, new Color(0.95f, 0.45f, 0.3f));
            r.Box(68, 26, 40, 6, 3, 0, Color.white);
            r.Box(50, 100, 22, 6, 3, 0, Color.white);
        }

        private static void Shirt(Raster r)
        {
            var c = new Color(0.3f, 0.75f, 0.45f);
            r.Box(64, 52, 30, 34, 8, 0, c);
            r.Box(30, 84, 20, 12, 6, 30, c);
            r.Box(98, 84, 20, 12, 6, -30, c);
            r.Box(64, 90, 30, 14, 8, 0, c);
            r.Circle(64, 92, 12, new Color(0.18f, 0.4f, 0.25f));
        }

        private static void Comet(Raster r)
        {
            r.Circle(88, 86, 22, new Color(1f, 0.82f, 0.2f));
            r.Circle(62, 62, 15, new Color(1f, 0.6f, 0.3f));
            r.Circle(44, 46, 10, new Color(1f, 0.45f, 0.5f));
            r.Circle(32, 34, 6, new Color(0.7f, 0.5f, 0.95f));
        }

        private static void Pad(Raster r)
        {
            r.Box(64, 62, 54, 32, 22, 0, new Color(0.55f, 0.6f, 0.95f));
            r.Box(40, 62, 6, 17, 2, 0, Color.white);
            r.Box(40, 62, 17, 6, 2, 0, Color.white);
            r.Circle(92, 52, 8, new Color(1f, 0.4f, 0.45f));
            r.Circle(106, 70, 8, new Color(1f, 0.85f, 0.25f));
        }

        private static void MapGlyph(Raster r)
        {
            var a = new Color(0.5f, 0.85f, 0.5f); var b = new Color(0.95f, 0.9f, 0.6f);
            r.Poly(new[] { new Vector2(14, 34), new Vector2(46, 26), new Vector2(46, 100), new Vector2(14, 108) }, a);
            r.Poly(new[] { new Vector2(46, 26), new Vector2(82, 36), new Vector2(82, 110), new Vector2(46, 100) }, b);
            r.Poly(new[] { new Vector2(82, 36), new Vector2(114, 28), new Vector2(114, 102), new Vector2(82, 110) }, a);
            r.Circle(66, 78, 14, new Color(1f, 0.35f, 0.4f));
            r.Circle(66, 78, 5, Color.white);
        }

        private static void Tree(Raster r)
        {
            r.Box(64, 28, 9, 22, 3, 0, new Color(0.6f, 0.4f, 0.25f));
            r.Circle(64, 82, 30, new Color(0.3f, 0.72f, 0.35f));
            r.Circle(40, 62, 24, new Color(0.34f, 0.78f, 0.4f));
            r.Circle(88, 62, 24, new Color(0.34f, 0.78f, 0.4f));
            r.Circle(56, 90, 10, new Color(0.55f, 0.9f, 0.55f));
        }

        private static void Peak(Raster r)
        {
            r.Poly(new[] { new Vector2(8, 24), new Vector2(56, 108), new Vector2(104, 24) }, new Color(0.55f, 0.62f, 0.85f));
            r.Poly(new[] { new Vector2(72, 24), new Vector2(98, 70), new Vector2(122, 24) }, new Color(0.45f, 0.52f, 0.78f));
            r.Poly(new[] { new Vector2(40, 82), new Vector2(56, 108), new Vector2(72, 82), new Vector2(62, 88), new Vector2(56, 80), new Vector2(48, 88) }, Color.white);
        }

        private static void Snow(Raster r)
        {
            var c = new Color(0.75f, 0.92f, 1f);
            for (var i = 0; i < 3; i++)
            {
                var a = (90f + i * 60f) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 46f;
                r.Capsule(new Vector2(64, 64) - d, new Vector2(64, 64) + d, 6, c);
            }
            r.Circle(64, 64, 11, Color.white);
        }

        private static void Sun(Raster r)
        {
            for (var i = 0; i < 8; i++)
            {
                var a = i * 45f * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                r.Capsule(new Vector2(64, 64) + d * 38f, new Vector2(64, 64) + d * 56f, 6, new Color(1f, 0.8f, 0.2f));
            }
            r.Circle(64, 64, 30, new Color(1f, 0.85f, 0.25f));
        }

        private static void Wave(Raster r)
        {
            var c = new Color(0.4f, 0.8f, 1f);
            for (var row = 0; row < 3; row++)
            {
                var y = 94f - row * 30f;
                for (var x = 14f; x < 108f; x += 4f)
                {
                    var a = new Vector2(x, y + Mathf.Sin(x * 0.12f) * 9f);
                    var b = new Vector2(x + 4f, y + Mathf.Sin((x + 4f) * 0.12f) * 9f);
                    r.Capsule(a, b, 6.5f, c);
                }
            }
        }

        private static void Flame(Raster r)
        {
            r.SmoothPoly(new[] { new Vector2(64, 118), new Vector2(98, 70), new Vector2(104, 38), new Vector2(64, 12), new Vector2(24, 38), new Vector2(32, 72), new Vector2(50, 84) }, 4, new Color(1f, 0.45f, 0.2f));
            r.SmoothPoly(new[] { new Vector2(64, 84), new Vector2(84, 52), new Vector2(64, 28), new Vector2(44, 52) }, 4, new Color(1f, 0.85f, 0.3f));
        }

        private static void Cloud(Raster r)
        {
            var c = new Color(1f, 1f, 1f);
            r.Circle(40, 58, 22, c); r.Circle(66, 74, 30, c); r.Circle(94, 58, 22, c);
            r.Box(66, 48, 44, 16, 14, 0, c);
        }

        private static void MoonGlyph(Raster r)
        {
            r.Circle(60, 64, 44, new Color(1f, 0.9f, 0.5f));
            r.Circle(82, 76, 36, Color.white, true);
            r.Circle(100, 100, 5, new Color(1f, 0.95f, 0.7f));
        }

        private static void Rock(Raster r)
        {
            r.SmoothPoly(new[] { new Vector2(14, 28), new Vector2(34, 84), new Vector2(66, 108), new Vector2(100, 86), new Vector2(116, 28) }, 3, new Color(0.62f, 0.55f, 0.5f));
            r.Poly(new[] { new Vector2(66, 108), new Vector2(100, 86), new Vector2(116, 28), new Vector2(76, 28) }, new Color(0.52f, 0.45f, 0.42f));
        }

        private static void Planet(Raster r)
        {
            r.Circle(64, 64, 34, new Color(0.95f, 0.5f, 0.35f));
            r.Capsule(new Vector2(12, 46), new Vector2(116, 82), 6, new Color(1f, 0.9f, 0.7f));
            r.Circle(52, 72, 7, new Color(0.8f, 0.35f, 0.25f));
        }

        private static void Pin(Raster r)
        {
            r.Poly(new[] { new Vector2(64, 14), new Vector2(92, 62), new Vector2(36, 62) }, new Color(1f, 0.3f, 0.4f));
            r.Circle(64, 76, 28, new Color(1f, 0.3f, 0.4f));
            r.Circle(64, 76, 11, Color.white);
        }

        private static void Swipe(Raster r)
        {
            var c = new Color(0.9f, 0.9f, 1f);
            r.Capsule(new Vector2(20, 64), new Vector2(100, 64), 8, c);
            r.Poly(new[] { new Vector2(86, 92), new Vector2(122, 64), new Vector2(86, 36) }, c);
        }

        private static void Tick(Raster r)
        {
            var c = new Color(0.3f, 0.85f, 0.45f);
            r.Capsule(new Vector2(26, 62), new Vector2(54, 34), 11, c);
            r.Capsule(new Vector2(54, 34), new Vector2(104, 96), 11, c);
        }
    }
}
