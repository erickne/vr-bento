using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Paleta de uma construção pelo argumento look: a mesma classe vira pedra clara, escura, madeira, gelo, areia...</summary>
    public sealed class CastleStyle
    {
        public string Name;
        public Color Wall, Trim, Floor, Roof, Wood, Metal, Flag, Window, Water, Glow;

        /// <summary>Estilos conhecidos: light, dark, wood, ice, sand, red, metal, rock, jungle.</summary>
        public static readonly string[] Names = { "light", "dark", "wood", "ice", "sand", "red", "metal", "rock", "jungle" };

        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        /// <summary>A paleta do nome; nome desconhecido (ou vazio) cai em fallback.</summary>
        public static CastleStyle For(string look, string fallback = "light")
        {
            var key = string.IsNullOrWhiteSpace(look) ? fallback : look.Trim().ToLowerInvariant();
            var s = new CastleStyle
            {
                Name = key,
                Wood = C(0.58f, 0.40f, 0.22f), Metal = C(0.45f, 0.47f, 0.52f), Flag = C(0.90f, 0.22f, 0.25f),
                Window = C(0.16f, 0.14f, 0.22f), Water = C(0.20f, 0.48f, 0.78f), Glow = C(1f, 0.78f, 0.35f)
            };
            switch (key)
            {
                case "dark":
                    s.Wall = C(0.38f, 0.37f, 0.44f); s.Trim = C(0.28f, 0.27f, 0.33f); s.Floor = C(0.46f, 0.42f, 0.40f);
                    s.Roof = C(0.30f, 0.22f, 0.40f); s.Flag = C(0.55f, 0.25f, 0.80f); break;
                case "wood":
                    s.Wall = C(0.62f, 0.44f, 0.26f); s.Trim = C(0.45f, 0.30f, 0.17f); s.Floor = C(0.70f, 0.52f, 0.32f);
                    s.Roof = C(0.55f, 0.28f, 0.18f); s.Flag = C(0.25f, 0.60f, 0.30f); break;
                case "ice":
                    s.Wall = C(0.72f, 0.86f, 0.96f); s.Trim = C(0.55f, 0.72f, 0.90f); s.Floor = C(0.86f, 0.93f, 1f);
                    s.Roof = C(0.45f, 0.62f, 0.92f); s.Flag = C(0.35f, 0.75f, 1f); s.Glow = C(0.55f, 0.85f, 1f); break;
                case "sand":
                    s.Wall = C(0.90f, 0.76f, 0.52f); s.Trim = C(0.78f, 0.62f, 0.40f); s.Floor = C(0.94f, 0.84f, 0.62f);
                    s.Roof = C(0.82f, 0.48f, 0.28f); s.Flag = C(0.20f, 0.55f, 0.75f); break;
                case "red":
                    s.Wall = C(0.95f, 0.95f, 0.93f); s.Trim = C(0.86f, 0.22f, 0.22f); s.Floor = C(0.66f, 0.60f, 0.56f);
                    s.Roof = C(0.86f, 0.22f, 0.22f); s.Glow = C(1f, 0.92f, 0.55f); break;
                case "metal":
                    s.Wall = C(0.56f, 0.60f, 0.66f); s.Trim = C(0.95f, 0.70f, 0.20f); s.Floor = C(0.44f, 0.46f, 0.50f);
                    s.Roof = C(0.36f, 0.40f, 0.48f); s.Flag = C(0.95f, 0.70f, 0.20f); s.Glow = C(0.55f, 1f, 0.75f); break;
                case "rock":
                    // Cartão 69: cinza-castanho de pedra (o roxo de antes parecia nuvem).
                    s.Wall = C(0.52f, 0.48f, 0.44f); s.Trim = C(0.38f, 0.35f, 0.33f); s.Floor = C(0.44f, 0.40f, 0.37f);
                    s.Roof = C(0.32f, 0.30f, 0.29f); s.Glow = C(0.55f, 0.95f, 1f); s.Water = C(0.14f, 0.40f, 0.48f); break;
                case "jungle":
                    s.Wall = C(0.55f, 0.62f, 0.48f); s.Trim = C(0.38f, 0.48f, 0.34f); s.Floor = C(0.62f, 0.64f, 0.52f);
                    s.Roof = C(0.30f, 0.55f, 0.28f); s.Flag = C(0.95f, 0.75f, 0.20f); break;
                default:
                    s.Name = "light";
                    s.Wall = C(0.80f, 0.78f, 0.74f); s.Trim = C(0.64f, 0.62f, 0.60f); s.Floor = C(0.70f, 0.64f, 0.56f);
                    s.Roof = C(0.30f, 0.42f, 0.75f); break;
            }
            return s;
        }

        /// <summary>Um tom da parede um pouco variado, para as pedras não parecerem uma folha lisa.</summary>
        public Color Vary(Color c, float t) => Color.Lerp(c, c * 0.86f, t);
    }
}
