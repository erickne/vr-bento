using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os 6 itens do começo da jornada (cartão 105, segunda leva): escondidos nas 12 primeiras fases da nave do Bipe,
    /// para a criança achar roupa nova logo cedo. Formas macias e com vida parada: antena que treme, asa que bate,
    /// vaga-lume que pisca.
    /// </summary>
    public static partial class CosmeticCatalog
    {
        private static readonly Color BootRed = new Color(0.9f, 0.22f, 0.25f);
        private static readonly Color FireflyGlow = new Color(0.85f, 1f, 0.35f);

        /// <summary>Ids dos 6 itens do começo da jornada, na ordem do catálogo (entram depois dos 9 de Ids105).</summary>
        public static readonly string[] Ids105Inicio =
        {
            "floresta_abelha", "lago_pirata", "pantano_vagalume", "lago_galochas", "floresta_borboleta", "deserto_estrela",
        };

        private static Cosmetic[] EarlyItems() => new[]
        {
            new Cosmetic("floresta_abelha", CosmeticSlot.Head, CosmeticWorld.Forest, BeeAntennae),
            new Cosmetic("lago_pirata", CosmeticSlot.Head, CosmeticWorld.Lake, PirateHat),
            new Cosmetic("pantano_vagalume", CosmeticSlot.Trail, CosmeticWorld.Swamp, FireflyTrail),
            new Cosmetic("lago_galochas", CosmeticSlot.Feet, CosmeticWorld.Lake, RainBoots),
            new Cosmetic("floresta_borboleta", CosmeticSlot.Back, CosmeticWorld.Forest, ButterflyWings),
            new Cosmetic("deserto_estrela", CosmeticSlot.Head, CosmeticWorld.Desert, StarGlasses),
        };

        private static void BeeAntennae(Transform b)
        {
            // Tiara de abelha: faixas amarela e preta e duas antenas de bolinha que tremem.
            S(b, RoundMesh.Torus(0.255f, 0.035f, 14, 6), 0, 0.09f, 0, Yellow);
            S(b, RoundMesh.Torus(0.235f, 0.035f, 14, 6), 0, 0.15f, 0, Black);
            S(b, RoundMesh.Torus(0.2f, 0.035f, 14, 6), 0, 0.205f, 0, Yellow);
            for (var s = -1; s <= 1; s += 2)
            {
                var stem = S(b, RoundMesh.Capsule(0.014f, 0.24f), s * 0.1f, 0.24f, 0.02f, Black, 0, 0, -s * 22f);
                Vida.Mark(stem, Vida.Kind.Wobble, 0.03f, 1.7f);
                var tip = Ball(b, 0.05f, s * 0.19f, 0.48f, 0.02f, Yellow);
                Vida.Mark(tip, Vida.Kind.SpinBob, 0.02f, 1.7f);
            }
        }

        // Disco fino de torno (asa, aba de chapéu): raio e meia espessura em metros, deitado no plano xz.
        private static Mesh Disc(float radius, float half) => RoundMesh.Lathe(new[]
        {
            new Vector2(0f, -half), new Vector2(radius * 0.92f, -half), new Vector2(radius, 0f),
            new Vector2(radius * 0.92f, half), new Vector2(0f, half),
        });

        private static void PirateHat(Transform b)
        {
            // Chapéu de pirata: aba redonda, copa preta, frente levantada com a caveira e uma pena vermelha que balança.
            S(b, Disc(0.4f, 0.02f), 0, 0.13f, 0, Black);
            S(b, RoundMesh.Torus(0.39f, 0.02f, 16, 6), 0, 0.13f, 0, Yellow);
            S(b, RoundMesh.Dome(0.25f, 0.22f), 0, 0.13f, 0, Black);
            S(b, RoundMesh.SoftBox(new Vector3(0.44f, 0.24f, 0.05f), 0.025f), 0, 0.27f, 0.24f, Black, -18f);
            Ball(b, 0.055f, 0, 0.3f, 0.275f, White);
            S(b, RoundMesh.SoftBox(new Vector3(0.2f, 0.028f, 0.02f), 0.008f), 0, 0.225f, 0.295f, White, -18f, 0, 28f);
            S(b, RoundMesh.SoftBox(new Vector3(0.2f, 0.028f, 0.02f), 0.008f), 0, 0.225f, 0.295f, White, -18f, 0, -28f);
            var feather = S(b, RoundMesh.Capsule(0.035f, 0.3f), 0.2f, 0.3f, -0.05f, Red, 0, 0, -24f);
            Vida.Mark(feather, Vida.Kind.Sway, 0.04f, 1.2f);
        }

        private static void FireflyTrail(Transform b)
        {
            // Vaga-lumes que seguem atrás dos pés: bolinhas de luz que piscam e sobem e descem, cada uma no seu tempo.
            for (var i = 0; i < 5; i++)
            {
                var k = i / 5f;
                var side = i % 2 == 0 ? -0.12f : 0.12f;
                var y = 0.2f + k * 0.4f + (i % 2) * 0.1f;
                var z = -0.3f - k * 0.6f;
                var light = Ball(b, 0.055f - k * 0.02f, side, y, z, FireflyGlow);
                Vida.Mark(light, i % 2 == 0 ? Vida.Kind.Breathe : Vida.Kind.SpinBob, i % 2 == 0 ? 0.3f : 0.05f, 1.4f + i * 0.4f);
                Ball(b, 0.022f, side, y + 0.045f, z + 0.03f, Black);
            }
        }

        private static void RainBoots(Transform b)
        {
            // Galochas vermelhas de cano alto, com sola e barra brancas e um pingo d'água pulando na ponta.
            for (var s = -1; s <= 1; s += 2)
            {
                S(b, RoundMesh.SoftBox(new Vector3(0.2f, 0.03f, 0.34f), 0.012f), s * 0.1f, 0.015f, 0.04f, White);
                S(b, RoundMesh.SoftBox(new Vector3(0.185f, 0.13f, 0.32f), 0.055f), s * 0.1f, 0.09f, 0.04f, BootRed);
                S(b, RoundMesh.Capsule(0.09f, 0.26f), s * 0.1f, 0.06f, -0.03f, BootRed);
                S(b, RoundMesh.Torus(0.09f, 0.026f, 12, 6), s * 0.1f, 0.31f, -0.03f, White);
                var drop = Ball(b, 0.028f, s * 0.1f, 0.24f, 0.17f, Cyan);
                Vida.Mark(drop, Vida.Kind.SpinBob, 0.04f, 1.5f + s * 0.3f);
            }
        }

        private static void ButterflyWings(Transform b)
        {
            // Asas de borboleta que pulsam devagar: duas grandes laranja em cima, duas amarelas embaixo, pintas claras.
            S(b, RoundMesh.Capsule(0.04f, 0.4f), 0, -0.18f, -0.2f, Black);
            for (var s = -1; s <= 1; s += 2)
            {
                var upper = S(b, Disc(0.21f, 0.014f), s * 0.25f, 0.16f, -0.21f, Orange, 90f, 0, s * 20f);
                upper.transform.localScale = new Vector3(1.25f, 1f, 1f);
                Vida.Mark(upper, Vida.Kind.Breathe, 0.07f, 1.6f);
                var lower = S(b, Disc(0.15f, 0.014f), s * 0.2f, -0.12f, -0.21f, Yellow, 90f, 0, -s * 20f);
                Vida.Mark(lower, Vida.Kind.Breathe, 0.07f, 1.6f);
                S(b, Disc(0.08f, 0.01f), s * 0.3f, 0.19f, -0.228f, Cream, 90f);
                S(b, Disc(0.05f, 0.01f), s * 0.22f, -0.13f, -0.228f, Orange, 90f);
                Ball(b, 0.03f, s * 0.05f, 0.25f, -0.2f, Black);
            }
        }

        private static void StarGlasses(Transform b)
        {
            // Óculos de estrela: duas estrelas douradas de quatro pontas que piscam, ponte e tira cor-de-rosa.
            S(b, RoundMesh.Torus(0.25f, 0.024f, 14, 6), 0, 0.04f, 0, Pink);
            for (var s = -1; s <= 1; s += 2)
            {
                for (var turn = 0; turn < 2; turn++)
                {
                    var star = S(b, Twinkle(0.075f), s * 0.115f, 0.04f, 0.25f, StarGold, 0, 0, turn * 90f);
                    star.transform.localScale = new Vector3(1f, 1f, 0.4f);
                    Vida.Mark(star, Vida.Kind.Breathe, 0.1f, 1.8f + s * 0.3f);
                }
                Ball(b, 0.035f, s * 0.115f, 0.04f, 0.265f, Black);
            }
            S(b, RoundMesh.SoftBox(new Vector3(0.07f, 0.03f, 0.03f), 0.012f), 0, 0.04f, 0.255f, Pink);
        }
    }
}
