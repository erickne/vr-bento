using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Os 9 itens da Viagem ao espaço (3 por mundo: lua, marte, doces), desenhados por código.</summary>
    public static partial class CosmeticCatalog
    {
        /// <summary>A historinha que tem guarda-roupa próprio (os outros usam o da nave do Bipe).</summary>
        public const string SpaceStory = "espaco";

        private static readonly Color MoonGrey = new Color(0.78f, 0.8f, 0.86f);
        private static readonly Color MoonDark = new Color(0.42f, 0.44f, 0.5f);
        private static readonly Color Silver = new Color(0.86f, 0.88f, 0.93f);
        private static readonly Color Glow = new Color(0.25f, 0.95f, 0.85f);
        private static readonly Color MarsRed = new Color(0.85f, 0.35f, 0.18f);
        private static readonly Color MarsDust = new Color(0.9f, 0.5f, 0.28f);
        private static readonly Color Alien = new Color(0.45f, 0.95f, 0.35f);
        private static readonly Color Panel = new Color(0.2f, 0.35f, 0.85f);
        private static readonly Color Pink = new Color(1f, 0.45f, 0.7f);
        private static readonly Color Mint = new Color(0.55f, 0.95f, 0.75f);
        private static readonly Color Lemon = new Color(1f, 0.92f, 0.3f);
        private static readonly Color Grape = new Color(0.6f, 0.35f, 0.95f);
        private static readonly Color StarGold = new Color(1f, 0.82f, 0.2f);

        // Ids novos, sem prefixo de mundo da nave do Bipe: nunca colidem com os 39 de lá.
        private static readonly List<Cosmetic> SpaceItems = new List<Cosmetic>
        {
            // lua
            new Cosmetic("lua_aneis", CosmeticSlot.Head, CosmeticWorld.Moon, OrbitRing),
            new Cosmetic("lua_botas", CosmeticSlot.Feet, CosmeticWorld.Moon, MoonBoots),
            new Cosmetic("lua_prata", CosmeticSlot.Body, CosmeticWorld.Moon, null, Silver, Glow),
            // marte
            new Cosmetic("marte_antenas", CosmeticSlot.Head, CosmeticWorld.Mars, AlienAntennas),
            new Cosmetic("marte_paineis", CosmeticSlot.Back, CosmeticWorld.Mars, SolarPanels),
            new Cosmetic("marte_poeira", CosmeticSlot.Trail, CosmeticWorld.Mars, b => Trail(b, MarsDust, 7, PrimitiveType.Cube, 0.07f)),
            // doces
            new Cosmetic("doces_coroa", CosmeticSlot.Head, CosmeticWorld.Candy, CandyCrown),
            new Cosmetic("doces_estrela", CosmeticSlot.Back, CosmeticWorld.Candy, BigStar),
            new Cosmetic("doces_confeitos", CosmeticSlot.Trail, CosmeticWorld.Candy, Sprinkles),
        };

        // ---- lua ----
        private static void OrbitRing(Transform b)
        {
            // Anel de planeta inclinado em volta da cabeça, com duas luazinhas presas nele.
            P(b, PrimitiveType.Cylinder, 0, 0.12f, 0, 0.78f, 0.012f, 0.78f, MoonGrey, 14f, 0, 10f);
            P(b, PrimitiveType.Cylinder, 0, 0.12f, 0, 0.66f, 0.016f, 0.66f, Glow, 14f, 0, 10f);
            P(b, PrimitiveType.Sphere, 0.36f, 0.2f, 0.05f, 0.11f, 0.11f, 0.11f, MoonGrey);
            P(b, PrimitiveType.Sphere, -0.34f, 0.05f, -0.08f, 0.08f, 0.08f, 0.08f, StarGold);
        }

        private static void MoonBoots(Transform b)
        {
            // Botas gordas de astronauta: brancas, sola cinza grossa e faixa que brilha.
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Cube, s * 0.1f, 0.03f, 0.04f, 0.2f, 0.06f, 0.34f, MoonDark);
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.12f, 0.04f, 0.22f, 0.16f, 0.32f, Silver);
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0.22f, 0f, 0.21f, 0.06f, 0.21f, Silver);
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0.2f, 0f, 0.22f, 0.02f, 0.22f, Glow);
            }
        }

        // ---- marte ----
        private static void AlienAntennas(Transform b)
        {
            // Duas anteninhas tortas de marciano, cada uma com uma bola verde na ponta.
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0.32f, 0, 0.03f, 0.14f, 0.03f, MoonDark, 0, 0, -s * 18f);
                P(b, PrimitiveType.Sphere, s * 0.15f, 0.47f, 0, 0.11f, 0.11f, 0.11f, Alien);
            }
            P(b, PrimitiveType.Cylinder, 0, 0.2f, 0, 0.2f, 0.02f, 0.2f, MarsRed);
        }

        private static void SolarPanels(Transform b)
        {
            // Satélite nas costas: caixinha vermelha e um painel azul de cada lado, quadriculado.
            P(b, PrimitiveType.Cube, 0, 0.02f, -0.2f, 0.22f, 0.3f, 0.18f, MarsRed);
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Cylinder, s * 0.2f, 0.05f, -0.2f, 0.03f, 0.08f, 0.03f, Silver, 0, 0, 90f);
                P(b, PrimitiveType.Cube, s * 0.42f, 0.05f, -0.2f, 0.36f, 0.22f, 0.02f, Panel);
                P(b, PrimitiveType.Cube, s * 0.42f, 0.05f, -0.215f, 0.02f, 0.22f, 0.01f, Silver);
                P(b, PrimitiveType.Cube, s * 0.42f, 0.05f, -0.215f, 0.36f, 0.02f, 0.01f, Silver);
            }
            P(b, PrimitiveType.Sphere, 0, 0.22f, -0.2f, 0.08f, 0.08f, 0.08f, Alien);
        }

        // ---- doces ----
        private static void CandyCrown(Transform b)
        {
            // Aro cor-de-rosa com balas redondas de cores diferentes em volta.
            P(b, PrimitiveType.Cylinder, 0, 0.18f, 0, 0.46f, 0.05f, 0.46f, Pink);
            var colors = new[] { Lemon, Mint, Grape, StarGold, Mint, Lemon };
            for (var i = 0; i < colors.Length; i++)
            {
                var a = i * Mathf.PI * 2f / colors.Length;
                P(b, PrimitiveType.Sphere, Mathf.Cos(a) * 0.21f, 0.26f, Mathf.Sin(a) * 0.21f, 0.12f, 0.12f, 0.12f, colors[i]);
            }
        }

        private static void BigStar(Transform b)
        {
            // Estrela amarela grande nas costas: miolo redondo e cinco pontas.
            P(b, PrimitiveType.Sphere, 0, 0.04f, -0.18f, 0.24f, 0.24f, 0.1f, StarGold);
            for (var i = 0; i < 5; i++)
            {
                var angle = i * 72f;
                var dir = Quaternion.Euler(0, 0, angle) * Vector3.up;
                var at = new Vector3(0f, 0.04f, -0.18f) + dir * 0.2f;
                C(b, at.x, at.y, at.z, 0.14f, 0.2f, 0.08f, StarGold, 0, 0, angle);
            }
            P(b, PrimitiveType.Sphere, 0, 0.04f, -0.24f, 0.1f, 0.1f, 0.03f, Pink);
        }

        private static void Sprinkles(Transform b)
        {
            // Confeitos coloridos (palitinhos) subindo atrás dos pés.
            var colors = new[] { Pink, Lemon, Mint, Grape, StarGold, Pink, Mint };
            for (var i = 0; i < colors.Length; i++)
            {
                var k = i / (float)colors.Length;
                var side = i % 2 == 0 ? -0.09f : 0.09f;
                P(b, PrimitiveType.Cylinder, side, 0.1f + k * 0.3f, -0.3f - k * 0.6f, 0.04f, 0.06f, 0.04f, colors[i], k * 90f, 0f, i * 40f);
            }
        }
    }
}
