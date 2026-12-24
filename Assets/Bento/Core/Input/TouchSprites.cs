using UnityEngine;

namespace Bento.Core
{
    /// <summary>Sprites 128x128 desenhados por código (círculo, aro, triângulo, mão, barras, raio, setas de correr), com borda suave.</summary>
    internal static class TouchSprites
    {
        private const int Size = 128;
        private const float Edge = 1.5f; // largura da borda suavizada, em pixels

        // Cache estático de sprites é permitido (não é estado de jogo).
        private static Sprite _circle, _ring, _triangle, _hand, _bars, _bolt, _rim, _speed;

        public static Sprite Circle => _circle != null ? _circle : _circle = Make((x, y) => Disc(x, y, 62f));
        public static Sprite Ring => _ring != null ? _ring : _ring = Make((x, y) =>
            Mathf.Min(Disc(x, y, 50f), 1f - Disc(x, y, 30f)));
        public static Sprite TriangleUp => _triangle != null ? _triangle : _triangle = Make(Triangle);
        /// <summary>Ícone de interagir: um ponto grande dentro de um aro fino.</summary>
        public static Sprite Hand => _hand != null ? _hand : _hand = Make((x, y) =>
            Mathf.Max(Mathf.Min(Disc(x, y, 52f), 1f - Disc(x, y, 42f)), Disc(x, y, 22f)));
        /// <summary>Ícone de pausa: duas barras.</summary>
        public static Sprite Bars => _bars != null ? _bars : _bars = Make((x, y) =>
            Mathf.Max(Box(x, y, 40f, 64f, 12f, 40f), Box(x, y, 88f, 64f, 12f, 40f)));

        /// <summary>Ícone de ação: um raio.</summary>
        public static Sprite Bolt => _bolt != null ? _bolt : _bolt = Make((x, y) => Coverage(x, y, BoltShape));

        /// <summary>Aro fino na borda do botão: o anel que enche durante a recarga.</summary>
        public static Sprite Rim => _rim != null ? _rim : _rim = Make((x, y) => Mathf.Min(Disc(x, y, 63f), 1f - Disc(x, y, 53f)));

        /// <summary>Ícone de correr: duas setas para a frente (>>).</summary>
        public static Sprite Speed => _speed != null ? _speed : _speed = Make((x, y) =>
            Mathf.Max(Coverage(x, y, Chevron(30f)), Coverage(x, y, Chevron(66f))));

        // Uma seta ">" com a ponta esquerda em left.
        private static Vector2[] Chevron(float left) => new[]
        {
            new Vector2(left, 104f), new Vector2(left + 20f, 104f), new Vector2(left + 46f, 64f),
            new Vector2(left + 20f, 24f), new Vector2(left, 24f), new Vector2(left + 26f, 64f),
        };

        private static readonly Vector2[] BoltShape =
        {
            new Vector2(84f, 112f), new Vector2(36f, 60f), new Vector2(60f, 60f),
            new Vector2(50f, 14f), new Vector2(96f, 74f), new Vector2(72f, 74f),
        };

        private static float Disc(float x, float y, float radius) =>
            Mathf.Clamp01((radius - Vector2.Distance(new Vector2(x, y), new Vector2(Size / 2f, Size / 2f))) / Edge);

        private static float Box(float x, float y, float cx, float cy, float halfW, float halfH)
        {
            float dx = halfW - Mathf.Abs(x - cx), dy = halfH - Mathf.Abs(y - cy);
            return Mathf.Clamp01(Mathf.Min(dx, dy) / Edge);
        }

        // Cobertura de um polígono: 4x4 amostras por pixel dão a borda suave sem calcular distância.
        private static float Coverage(float x, float y, Vector2[] shape)
        {
            const int Samples = 4;
            int inside = 0;
            for (int i = 0; i < Samples; i++)
                for (int j = 0; j < Samples; j++)
                {
                    var p = new Vector2(x - 0.5f + (i + 0.5f) / Samples, y - 0.5f + (j + 0.5f) / Samples);
                    if (InPolygon(p, shape)) inside++;
                }
            return inside / (float)(Samples * Samples);
        }

        private static bool InPolygon(Vector2 p, Vector2[] poly)
        {
            bool result = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y)
                    && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    result = !result;
            }
            return result;
        }

        // Triângulo apontando para cima: base embaixo, ponta em cima.
        private static float Triangle(float x, float y)
        {
            float top = 108f, bottom = 28f, halfBase = 52f;
            float t = Mathf.InverseLerp(bottom, top, y);          // 0 na base, 1 na ponta
            float half = Mathf.Lerp(halfBase, 0f, t);
            float inside = Mathf.Min(half - Mathf.Abs(x - Size / 2f), Mathf.Min(y - bottom, top - y));
            return Mathf.Clamp01(inside / Edge);
        }

        private static Sprite Make(System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    pixels[y * Size + x] = new Color(1f, 1f, 1f, alpha(x + 0.5f, y + 0.5f));
            tex.SetPixels(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
