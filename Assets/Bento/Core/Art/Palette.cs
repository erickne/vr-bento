using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Cores do estilo (cartão 70): três cores com significado fixo, iguais em todo bioma, e a paleta curta
    /// de cada bioma (cinco cores e uma de destaque) com a luz que combina com ela.
    /// </summary>
    public static class Palette
    {
        /// <summary>Perigo (lava, espinho, fogo): sempre vermelho-laranja.</summary>
        public static readonly Color Danger = new Color(0.95f, 0.33f, 0.12f);
        /// <summary>O que dá para mexer (alavanca, mola, botão, caixa de empurrar): sempre amarelo.</summary>
        public static readonly Color Interactive = new Color(1.00f, 0.80f, 0.16f);
        /// <summary>Coletável (porca, engrenagem, moeda): sempre dourado.</summary>
        public static readonly Color Collectible = new Color(1.00f, 0.66f, 0.10f);

        /// <summary>Paleta e luz de um bioma.</summary>
        public sealed class Biome
        {
            /// <summary>Chão claro, chão escuro, folha, madeira, pedra.</summary>
            public Color Ground, GroundDark, Leaf, Wood, Stone;
            /// <summary>Cor de destaque do bioma (flor, cristal, bandeira).</summary>
            public Color Accent;
            /// <summary>Cor do sol (luz quente principal).</summary>
            public Color Sun;
            /// <summary>Cor da sombra própria das peças (fria e colorida, nunca cinza).</summary>
            public Color Shadow;
            /// <summary>Luz de preenchimento (fria, de trás do sol).</summary>
            public Color Fill;
            /// <summary>Altura do sol, em graus acima do horizonte, e rumo (graus, 0 = norte).</summary>
            public float SunPitch = 40f, SunYaw = 35f;
            /// <summary>Subsolo (caverna, mina): o shader troca a sombra azul por breu quente e acende as poças de luz.</summary>
            public bool Underground;
            /// <summary>Cinco cores da paleta, na ordem acima.</summary>
            public Color[] Colors => new[] { Ground, GroundDark, Leaf, Wood, Stone };
        }

        private static readonly Dictionary<string, Biome> Biomes = new Dictionary<string, Biome>
        {
            ["forest"] = new Biome
            {
                Ground = new Color(0.55f, 0.78f, 0.33f), GroundDark = new Color(0.30f, 0.55f, 0.24f), Leaf = new Color(0.34f, 0.62f, 0.30f),
                Wood = new Color(0.66f, 0.42f, 0.24f), Stone = new Color(0.62f, 0.64f, 0.70f), Accent = new Color(0.98f, 0.45f, 0.62f),
                Sun = new Color(1.18f, 1.02f, 0.82f), Shadow = new Color(0.66f, 0.68f, 0.88f), Fill = new Color(0.10f, 0.14f, 0.28f),
            },
            ["volcano"] = new Biome
            {
                Ground = new Color(0.46f, 0.36f, 0.36f), GroundDark = new Color(0.26f, 0.20f, 0.24f), Leaf = new Color(0.55f, 0.50f, 0.32f),
                Wood = new Color(0.48f, 0.30f, 0.20f), Stone = new Color(0.40f, 0.36f, 0.40f), Accent = new Color(1.00f, 0.55f, 0.15f),
                Sun = new Color(1.08f, 0.97f, 0.86f), Shadow = new Color(0.72f, 0.64f, 0.66f), Fill = new Color(0.30f, 0.12f, 0.06f),
                SunPitch = 35f,
            },
            ["ice"] = new Biome
            {
                Ground = new Color(0.90f, 0.95f, 1.00f), GroundDark = new Color(0.62f, 0.76f, 0.90f), Leaf = new Color(0.36f, 0.62f, 0.56f),
                Wood = new Color(0.58f, 0.40f, 0.30f), Stone = new Color(0.60f, 0.70f, 0.82f), Accent = new Color(0.45f, 0.82f, 1.00f),
                Sun = new Color(1.02f, 0.98f, 0.92f), Shadow = new Color(0.66f, 0.74f, 0.98f), Fill = new Color(0.14f, 0.18f, 0.30f),
            },
            ["cave"] = new Biome
            {
                Ground = new Color(0.46f, 0.42f, 0.56f), GroundDark = new Color(0.28f, 0.26f, 0.40f), Leaf = new Color(0.40f, 0.62f, 0.52f),
                Wood = new Color(0.55f, 0.38f, 0.28f), Stone = new Color(0.50f, 0.48f, 0.62f), Accent = new Color(0.55f, 0.90f, 1.00f),
                Sun = new Color(0.90f, 0.88f, 1.00f), Shadow = new Color(0.62f, 0.62f, 0.78f), Fill = new Color(0.12f, 0.12f, 0.24f),
                Underground = true,
            },
        };

        /// <summary>
        /// Bioma de um tema já montado (o LookSetup só recebe as cores): caverna sem céu, vulcão pela lava,
        /// gelo pelo chão claro e frio; o resto é floresta.
        /// </summary>
        public static Biome For(LevelTheme theme)
        {
            if (theme == null) return Biomes["forest"];
            if (!theme.HasSky || theme.Hour == SkyHour.Underground) return Biomes["cave"];
            Color.RGBToHSV(theme.Water, out var wh, out var ws, out var wv);
            if ((wh < 0.1f || wh > 0.95f) && ws > 0.6f && wv > 0.6f) return Biomes["volcano"];
            Color.RGBToHSV(theme.Top, out var th, out var ts, out var tv);
            if (tv > 0.75f && ts < 0.25f) return Biomes["ice"];
            return Biomes["forest"];
        }

        /// <summary>Paleta do bioma pelo nome do tema; tema sem paleta própria usa a da floresta.</summary>
        public static Biome For(string theme)
        {
            var key = (theme ?? "").Trim().ToLowerInvariant();
            return Biomes.TryGetValue(key, out var biome) ? biome : Biomes["forest"];
        }

        /// <summary>
        /// Puxa uma cor de cenário para a paleta do bioma: acha a cor mais parecida (matiz e saturação) e mistura
        /// amount dela, mantendo o claro e escuro da original (folhas diferentes continuam diferentes).
        /// </summary>
        public static Color Snap(Color color, Biome biome, float amount)
        {
            var best = color;
            var bestD = float.MaxValue;
            Color.RGBToHSV(color, out var h, out var s, out var v);
            foreach (var c in biome.Colors)
            {
                Color.RGBToHSV(c, out var ch, out var cs, out _);
                var dh = Mathf.Abs(Mathf.DeltaAngle(h * 360f, ch * 360f)) / 180f;
                var d = dh * Mathf.Min(s, cs) * 2f + Mathf.Abs(s - cs);
                if (d < bestD) { bestD = d; best = c; }
            }
            Color.RGBToHSV(best, out var bh, out var bs, out var bv);
            var target = Color.HSVToRGB(bh, bs, Mathf.Lerp(v, bv, 0.6f));
            var mixed = Color.Lerp(color, target, amount);
            mixed.a = color.a;
            return mixed;
        }

        /// <summary>
        /// Puxa uma cor qualquer para o jeito do estilo: um pouco mais saturada e sem pretos nem brancos chapados.
        /// Mantém o matiz: quem já escolheu a cor de uma peça continua reconhecendo a peça.
        /// </summary>
        public static Color Toyify(Color color)
        {
            Color.RGBToHSV(color, out var h, out var s, out var v);
            s = Mathf.Clamp01(s * 1.04f);
            v = Mathf.Lerp(0.12f, 0.95f, v);
            var c = Color.HSVToRGB(h, s, v);
            c.a = color.a;
            return c;
        }
    }
}
