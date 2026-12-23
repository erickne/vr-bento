using UnityEngine;

namespace Bento.Core
{
    /// <summary>Cores e neblina de um tema de nível.</summary>
    public sealed class LevelTheme
    {
        public Color Top, Side, Water, Sky, Fog;
        /// <summary>Distância (m) onde a neblina começa.</summary>
        public float FogStart = 40f;
        /// <summary>Distância (m) onde a neblina cobre tudo.</summary>
        public float FogEnd = 110f;
        /// <summary>Escuro do tema: 0 = dia, 1 = breu. No escuro só a lanterna e as luzes quentes iluminam.</summary>
        public float Dark;

        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        /// <summary>Tema pelo nome; nome desconhecido vira "playground".</summary>
        public static LevelTheme For(string name)
        {
            switch ((name ?? "").ToLowerInvariant())
            {
                case "forest":
                    return new LevelTheme { Top = C(0.36f, 0.68f, 0.30f), Side = C(0.26f, 0.56f, 0.32f), Water = C(0.30f, 0.60f, 0.70f), Sky = C(0.62f, 0.82f, 0.78f), Fog = C(0.62f, 0.82f, 0.78f) };
                case "cave":
                    return new LevelTheme { Top = C(0.50f, 0.42f, 0.68f), Side = C(0.36f, 0.30f, 0.56f), Water = C(0.20f, 0.35f, 0.70f), Sky = C(0.08f, 0.07f, 0.16f), Fog = C(0.08f, 0.07f, 0.16f), FogStart = 26f, FogEnd = 80f, Dark = 0.45f };
                case "night":
                    return new LevelTheme { Top = C(0.30f, 0.58f, 0.30f), Side = C(0.24f, 0.44f, 0.30f), Water = C(0.16f, 0.30f, 0.55f), Sky = C(0.05f, 0.07f, 0.18f), Fog = C(0.05f, 0.07f, 0.18f), FogStart = 18f, FogEnd = 60f, Dark = 0.85f };
                case "lake":
                    return new LevelTheme { Top = C(0.85f, 0.80f, 0.55f), Side = C(0.60f, 0.50f, 0.35f), Water = C(0.25f, 0.60f, 0.90f), Sky = C(0.65f, 0.85f, 0.95f), Fog = C(0.65f, 0.85f, 0.95f) };
                case "mountain":
                    return new LevelTheme { Top = C(0.95f, 0.97f, 1.00f), Side = C(0.55f, 0.65f, 0.80f), Water = C(0.55f, 0.75f, 0.95f), Sky = C(0.72f, 0.84f, 0.98f), Fog = C(0.80f, 0.88f, 0.98f) };
                default:
                    return new LevelTheme { Top = C(0.55f, 0.82f, 0.38f), Side = C(0.55f, 0.38f, 0.24f), Water = C(0.35f, 0.70f, 0.95f), Sky = C(0.60f, 0.82f, 0.98f), Fog = C(0.60f, 0.82f, 0.98f) };
            }
        }
    }
}
