using UnityEngine;

namespace Bento.Core
{
    /// <summary>Os desenhos das transições, feitos por código uma vez só (regra 1: nada de asset binário).</summary>
    public static class TransitionSprites
    {
        /// <summary>Do centro do furo até onde o furo é limpo, em fração do lado.</summary>
        public const float HoleClear = 0.20f;
        /// <summary>A partir daqui o desenho é sólido (a borda macia vai de HoleClear a HoleSolid).</summary>
        public const float HoleSolid = 0.30f;
        /// <summary>O raio onde o furo vale meio: lado = 4 x raio.</summary>
        public const float HoleHalfRadius = 0.25f;

        private const int HolePx = 256;
        private const int SoftW = 128, JagW = 64, JagH = 256;
        private const int JagTeeth = 8;
        private const float JagDepth = 0.55f;   // quanto do desenho o dente come

        private static Sprite _hole, _soft, _jag;

        /// <summary>Quadrado com furo redondo transparente no meio e borda macia; fora do furo é sólido (cor vem do Image).</summary>
        public static Sprite Hole => _hole != null ? _hole : _hole = Build("TransicaoFuro", HolePx, HolePx, (x, y) =>
        {
            var r = Mathf.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f));
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HoleClear, HoleSolid, r));
        });

        /// <summary>Borda macia da cortina: sólido na esquerda, some na direita.</summary>
        public static Sprite Soft => _soft != null ? _soft : _soft = Build("TransicaoMacia", SoftW, 4, (x, y) => 1f - Mathf.SmoothStep(0f, 1f, x));

        /// <summary>Borda em dentes de serra: sólido na esquerda, a ponta dos dentes vai até a direita.</summary>
        public static Sprite Jag => _jag != null ? _jag : _jag = Build("TransicaoDentes", JagW, JagH, (x, y) =>
        {
            var tooth = Mathf.Abs(Mathf.Repeat(y * JagTeeth, 1f) * 2f - 1f);     // 0..1..0 em cada dente
            var edge = 1f - JagDepth * tooth;                                    // onde acaba o sólido nesta altura
            return Mathf.Clamp01((edge - x) * JagW * 0.5f + 0.5f);
        });

        // Textura branca com o alfa dado por f(x, y), x e y em 0..1; o Image pinta com a cor.
        private static Sprite Build(string name, int w, int h, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var a = alpha((x + 0.5f) / w, (y + 0.5f) / h);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
