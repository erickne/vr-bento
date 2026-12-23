using UnityEngine;

namespace Bento.Core
{
    /// <summary>Sprites 128x128 desenhados por código (círculo, aro, triângulo, mão, barras), com borda suave.</summary>
    internal static class TouchSprites
    {
        private const int Size = 128;
        private const float Edge = 1.5f; // largura da borda suavizada, em pixels

        // Cache estático de sprites é permitido (não é estado de jogo).
        private static Sprite _circle, _ring, _triangle, _hand, _bars;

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

        private static float Disc(float x, float y, float radius) =>
            Mathf.Clamp01((radius - Vector2.Distance(new Vector2(x, y), new Vector2(Size / 2f, Size / 2f))) / Edge);

        private static float Box(float x, float y, float cx, float cy, float halfW, float halfH)
        {
            float dx = halfW - Mathf.Abs(x - cx), dy = halfH - Mathf.Abs(y - cy);
            return Mathf.Clamp01(Mathf.Min(dx, dy) / Edge);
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
