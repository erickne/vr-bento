using UnityEngine;

namespace Bento.Core
{
    /// <summary>Que chão o pé pisa, para escolher poeira e pegada (o som usa Surface; aqui há mais detalhe).</summary>
    public enum Ground { None, Grass, Sand, Snow, Mud, Ash, Candy, Moon, Hard, Water }

    /// <summary>
    /// Conta pura do rastro do pé (cartão 110): o chão do terreno de cada tema, o que deixa pegada, e as cores da
    /// poeira e da marca. O raio que acha a peça é o mesmo do som do passo (SurfaceSense.Probe).
    /// </summary>
    public static class FootGround
    {
        /// <summary>O chão do terreno do tema (pelo nome; tema novo cai no chão do som de fundo dele).</summary>
        public static Ground ForTheme(string theme)
        {
            switch ((theme ?? "").Trim().ToLowerInvariant())
            {
                case "forest": case "night": case "dusk": case "playground": return Ground.Grass;
                case "lake": case "desert": case "mars": return Ground.Sand;
                case "mountain": case "ice": return Ground.Snow;
                case "swamp": return Ground.Mud;
                case "volcano": return Ground.Ash;
                case "candy": case "clouds": return Ground.Candy;
                case "moon": return Ground.Moon;
                case "cave": return Ground.Hard;
            }
            if (!ThemeRegistry.TryGet(theme, out var def)) return Ground.Grass;
            switch (SurfaceSense.ForPlace(def.Ambience))
            {
                case Surface.Sand: return Ground.Sand;
                case Surface.Snow: return Ground.Snow;
                case Surface.Water: return Ground.Mud;
                case Surface.Stone: case Surface.Metal: case Surface.Wood: return Ground.Hard;
                default: return Ground.Grass;
            }
        }

        /// <summary>O chão sob o pé: líquido vira água, o terreno é o chão do tema, outras peças valem pela cor.</summary>
        public static Ground Resolve(SurfaceSense.Footing f, Ground terrain)
        {
            if (!f.Hit) return Ground.None;
            if (f.Kind.Liquid) return Ground.Water;
            if (f.Kind.Terrain) return terrain;
            switch (f.Kind.Surface)
            {
                case Surface.Snow: return Ground.Snow;
                case Surface.Sand: return Ground.Sand;
                case Surface.Grass: return Ground.Grass;
                case Surface.Water: return Ground.Mud;     // peça de cor azulada num lugar de lama: não é água de verdade
                default: return Ground.Hard;
            }
        }

        /// <summary>Esse chão marca pegada? Só no terreno (peça móvel, ponte e plataforma nunca marcam).</summary>
        public static bool Prints(Ground g, bool terrain) =>
            terrain && (g == Ground.Sand || g == Ground.Snow || g == Ground.Mud || g == Ground.Ash || g == Ground.Candy || g == Ground.Moon || g == Ground.Grass);

        /// <summary>Opacidade máxima da pegada neste chão (neve e lama marcam fundo; grama só um leve amassado).</summary>
        public static float PrintAlpha(Ground g)
        {
            switch (g)
            {
                case Ground.Mud: return 0.8f;
                case Ground.Snow: return 0.7f;
                case Ground.Sand: return 0.62f;
                case Ground.Ash: return 0.6f;
                case Ground.Candy: return 0.55f;
                case Ground.Moon: return 0.6f;
                case Ground.Grass: return 0.42f;
                default: return 0f;
            }
        }

        /// <summary>Quanto dura a pegada, em s (grama volta logo; neve e areia ficam).</summary>
        public static float PrintSeconds(Ground g) => g == Ground.Grass ? 4.5f : g == Ground.Mud ? 9f : 8f;

        /// <summary>Cor da marca: tom do chão, mais escuro e mais frio (a pegada é sombra no chão).</summary>
        public static Color PrintColor(Ground g, Color top)
        {
            switch (g)
            {
                case Ground.Mud: return new Color(0.16f, 0.12f, 0.08f);
                case Ground.Snow: return new Color(0.34f, 0.44f, 0.66f);
                case Ground.Grass: return new Color(top.r * 0.38f, top.g * 0.52f, top.b * 0.32f);
            }
            return new Color(top.r * 0.42f, top.g * 0.44f, top.b * 0.52f);
        }

        /// <summary>Cor da poeira, da neve solta ou da lama que o pé levanta (alfa já escolhido).</summary>
        public static Color PuffColor(Ground g, Color top)
        {
            switch (g)
            {
                case Ground.Snow: return new Color(0.96f, 0.98f, 1f, 0.55f);
                case Ground.Mud: return new Color(0.40f, 0.30f, 0.20f, 0.6f);
                case Ground.Ash: return new Color(0.36f, 0.33f, 0.34f, 0.65f);
                case Ground.Grass: return new Color(0.62f, 0.72f, 0.40f, 0.5f);
                case Ground.Candy: return new Color(1f, 0.88f, 0.94f, 0.7f);
                case Ground.Moon: return new Color(0.78f, 0.80f, 0.86f, 0.65f);
                case Ground.Water: return new Color(0.9f, 0.96f, 1f, 0.6f);
                case Ground.Hard: return new Color(0.78f, 0.74f, 0.68f, 0.45f);
                default:
                    var c = Color.Lerp(top, Color.white, 0.2f);   // areia e terra: o tom do chão, um pouco mais claro
                    c.a = 0.7f;
                    return c;
            }
        }
    }
}
