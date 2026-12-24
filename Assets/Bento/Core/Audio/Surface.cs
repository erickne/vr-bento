using UnityEngine;

namespace Bento.Core
{
    /// <summary>O tipo de chão debaixo do pé, para escolher o som do passo.</summary>
    public enum Surface { Grass, Stone, Wood, Sand, Snow, Metal, Water }

    /// <summary>Adivinha o chão pela cor da peça (tudo é pintado por código) ou pelo lugar. Lógica pura.</summary>
    public static class SurfaceSense
    {
        /// <summary>O chão padrão de cada som de lugar (o terreno do nível).</summary>
        public static Surface ForPlace(string ambience)
        {
            switch (ambience)
            {
                case "cave": case "volcano": case "mountain": return Surface.Stone;
                case "desert": case "mars": return Surface.Sand;
                case "ice": return Surface.Snow;
                case "space": return Surface.Metal;
                case "swamp": return Surface.Water;
                default: return Surface.Grass;
            }
        }

        /// <summary>
        /// Pela cor: verde é grama, marrom é madeira, bege claro é areia, quase branco é neve, cinza é pedra
        /// (cinza azulado e brilhante é metal). fallback quando a cor não diz nada.
        /// </summary>
        public static Surface FromColor(Color c, Surface fallback)
        {
            Color.RGBToHSV(c, out var h, out var s, out var v);
            float hue = h * 360f;
            if (s < 0.12f)
            {
                if (v > 0.88f) return Surface.Snow;
                return Surface.Stone;
            }
            if (hue >= 75f && hue <= 170f && s > 0.25f) return Surface.Grass;
            if (hue >= 15f && hue <= 50f)
            {
                if (v > 0.72f && s < 0.55f) return Surface.Sand;
                if (v < 0.7f && s > 0.3f) return Surface.Wood;
            }
            if (hue >= 190f && hue <= 240f && s < 0.3f && v > 0.5f) return Surface.Metal;
            if (hue >= 180f && hue <= 220f && s > 0.4f) return Surface.Water;
            return fallback;
        }
    }
}
