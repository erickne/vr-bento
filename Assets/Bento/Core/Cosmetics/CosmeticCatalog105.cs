using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os 15 itens do cartão 105 (9 na nave do Bipe, um por mundo; 6 na Viagem ao espaço, dois por mundo), de formas
    /// macias e com vida parada: hélice que gira, pano que ondula, antena que treme, balão que flutua.
    /// </summary>
    public static partial class CosmeticCatalog
    {
        private static readonly Color Jelly = new Color(0.55f, 0.95f, 0.75f, 0.85f);
        private static readonly Color Rust = new Color(0.72f, 0.33f, 0.2f);
        private static readonly Color Ember = new Color(1f, 0.45f, 0.1f);

        // Entram no fim das listas: os quadrinhos que a criança já conhece continuam no mesmo lugar do guarda-roupa.
        static CosmeticCatalog()
        {
            Items.AddRange(new[]
            {
                new Cosmetic("floresta_helice", CosmeticSlot.Head, CosmeticWorld.Forest, PropellerCap),
                new Cosmetic("caverna_cristais", CosmeticSlot.Back, CosmeticWorld.Cave, CrystalPack),
                new Cosmetic("lago_snorkel", CosmeticSlot.Head, CosmeticWorld.Lake, SnorkelMask),
                new Cosmetic("montanha_bandeira", CosmeticSlot.Back, CosmeticWorld.Mountain, SummitFlag),
                new Cosmetic("deserto_oculos", CosmeticSlot.Head, CosmeticWorld.Desert, AviatorGoggles),
                new Cosmetic("vulcao_brasas", CosmeticSlot.Trail, CosmeticWorld.Volcano, EmberTrail),
                new Cosmetic("gelo_abafador", CosmeticSlot.Head, CosmeticWorld.Ice, EarMuffs),
                new Cosmetic("pantano_sapo", CosmeticSlot.Back, CosmeticWorld.Swamp, FrogPack),
                new Cosmetic("nuvens_baloes", CosmeticSlot.Back, CosmeticWorld.Clouds, Balloons),
            });
            // Depois dos 9: os do começo da jornada (fases 1 a 12), na ordem em que a criança os encontra.
            Items.AddRange(EarlyItems());
            SpaceItems.AddRange(new[]
            {
                new Cosmetic("lua_capacete", CosmeticSlot.Head, CosmeticWorld.Moon, BubbleHelmet),
                new Cosmetic("lua_estrelas", CosmeticSlot.Trail, CosmeticWorld.Moon, StarTrail),
                new Cosmetic("marte_ovni", CosmeticSlot.Head, CosmeticWorld.Mars, MiniUfo),
                new Cosmetic("marte_ferrugem", CosmeticSlot.Body, CosmeticWorld.Mars, null, Rust, Glow),
                new Cosmetic("doces_pirulito", CosmeticSlot.Back, CosmeticWorld.Candy, Lollipop),
                new Cosmetic("doces_geleia", CosmeticSlot.Feet, CosmeticWorld.Candy, JellyShoes),
            });
        }

        /// <summary>Ids dos itens do cartão 105, na ordem do catálogo (nave do Bipe e depois espaço).</summary>
        public static readonly string[] Ids105 =
        {
            "floresta_helice", "caverna_cristais", "lago_snorkel", "montanha_bandeira", "deserto_oculos", "vulcao_brasas",
            "gelo_abafador", "pantano_sapo", "nuvens_baloes",
            "lua_capacete", "lua_estrelas", "marte_ovni", "marte_ferrugem", "doces_pirulito", "doces_geleia",
        };

        // Peça macia (já em metros), girada se precisar.
        private static GameObject S(Transform t, Mesh mesh, float x, float y, float z, Color c, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            var go = Art.Soft(mesh, t, new Vector3(x, y, z), c);
            go.transform.localRotation = Quaternion.Euler(rx, ry, rz);
            return go;
        }

        // Bola macia de raio r com o centro em (x, y, z).
        private static GameObject Ball(Transform t, float r, float x, float y, float z, Color c) =>
            S(t, RoundMesh.Capsule(r, r * 2f), x, y - r, z, c);

        // ---- nave do Bipe ----
        private static void PropellerCap(Transform b)
        {
            // Boné vermelho de aba amarela com uma hélice que não para de girar.
            S(b, RoundMesh.Dome(0.28f, 0.2f), 0, 0.07f, 0, Red);
            S(b, RoundMesh.SoftBox(new Vector3(0.3f, 0.03f, 0.2f), 0.012f), 0, 0.085f, 0.3f, Yellow);
            S(b, RoundMesh.Torus(0.275f, 0.018f, 14, 6), 0, 0.08f, 0, Yellow);
            S(b, RoundMesh.Capsule(0.02f, 0.12f), 0, 0.26f, 0, Metal);
            var blades = S(b, RoundMesh.SoftBox(new Vector3(0.5f, 0.02f, 0.09f), 0.008f), 0, 0.39f, 0, Yellow);
            Vida.Mark(blades, Vida.Kind.SpinBob, 0.004f, 6f);
            var cross = S(b, RoundMesh.SoftBox(new Vector3(0.09f, 0.02f, 0.5f), 0.008f), 0, 0.39f, 0, Cyan);
            Vida.Mark(cross, Vida.Kind.SpinBob, 0.004f, 6f);
            Ball(b, 0.04f, 0, 0.4f, 0, Red);
        }

        private static void CrystalPack(Transform b)
        {
            // Saco de minerador nas costas com três cristais que pulsam saindo de cima.
            S(b, RoundMesh.SoftBox(new Vector3(0.34f, 0.3f, 0.18f), 0.07f), 0, -0.04f, -0.2f, Brown);
            S(b, RoundMesh.SoftBox(new Vector3(0.36f, 0.05f, 0.2f), 0.02f), 0, 0.08f, -0.2f, Tan);
            var tall = S(b, Crystal(0.07f, 0.34f), 0.01f, 0.1f, -0.2f, Ice);
            var left = S(b, Crystal(0.055f, 0.24f), -0.1f, 0.09f, -0.2f, Cyan, 0, 0, 20f);
            var right = S(b, Crystal(0.05f, 0.2f), 0.11f, 0.09f, -0.2f, Purple, 0, 0, -22f);
            Vida.Mark(tall, Vida.Kind.Breathe, 0.06f, 1.2f);
            Vida.Mark(left, Vida.Kind.Breathe, 0.06f, 0.9f);
            Vida.Mark(right, Vida.Kind.Breathe, 0.06f, 1.5f);
        }

        // Cristal de torno: pé fino, barriga e ponta.
        private static Mesh Crystal(float radius, float height) => RoundMesh.Lathe(new[]
        {
            new Vector2(0f, 0f), new Vector2(radius * 0.6f, 0f), new Vector2(radius, height * 0.55f),
            new Vector2(radius, height * 0.55f), new Vector2(0f, height),
        }, 6);

        private static void SnorkelMask(Transform b)
        {
            // Máscara de mergulho por cima do visor e um tubo laranja com uma bolha saindo.
            S(b, RoundMesh.Torus(0.25f, 0.022f, 14, 6), 0, 0.03f, 0, Black);
            S(b, RoundMesh.SoftBox(new Vector3(0.42f, 0.2f, 0.06f), 0.05f), 0, 0.03f, 0.215f, Orange);
            S(b, RoundMesh.SoftBox(new Vector3(0.34f, 0.13f, 0.06f), 0.04f), 0, 0.03f, 0.235f, Cyan);
            S(b, RoundMesh.Capsule(0.028f, 0.42f), 0.27f, -0.06f, 0.04f, Orange);
            S(b, RoundMesh.Capsule(0.032f, 0.09f), 0.27f, 0.33f, 0.04f, Yellow);
            var bubble = Ball(b, 0.045f, 0.27f, 0.5f, 0.04f, White);
            Vida.Mark(bubble, Vida.Kind.SpinBob, 0.035f, 1.4f);
        }

        private static void SummitFlag(Transform b)
        {
            // Bandeira de quem chegou ao topo: mastro nas costas e pano vermelho ondulando.
            S(b, RoundMesh.SoftBox(new Vector3(0.24f, 0.22f, 0.12f), 0.05f), 0, -0.05f, -0.18f, DeepBlue);
            S(b, RoundMesh.Capsule(0.02f, 1f), 0.1f, -0.2f, -0.2f, Metal);
            Ball(b, 0.04f, 0.1f, 0.82f, -0.2f, Yellow);
            var flag = S(b, RoundMesh.Cloth(0.36f, 0.22f), 0.12f, 0.64f, -0.2f, Red);
            Vida.Mark(flag, Vida.Kind.Cloth, 0.05f, 1.3f);
        }

        private static void AviatorGoggles(Transform b)
        {
            // Óculos de aviador: tira de couro em volta da cabeça e duas lentes redondas de aro dourado.
            S(b, RoundMesh.Torus(0.25f, 0.03f, 14, 6), 0, 0.05f, 0, Brown);
            for (var s = -1; s <= 1; s += 2)
            {
                S(b, RoundMesh.Torus(0.08f, 0.024f, 12, 6), s * 0.105f, 0.05f, 0.235f, Yellow, 90f);
                S(b, RoundMesh.Dome(0.07f, 0.035f), s * 0.105f, 0.05f, 0.235f, Turquoise, 90f);
            }
            S(b, RoundMesh.SoftBox(new Vector3(0.06f, 0.03f, 0.03f), 0.012f), 0, 0.05f, 0.25f, Yellow);
        }

        private static void EmberTrail(Transform b)
        {
            // Brasas que sobem piscando atrás dos pés, da maior e mais vermelha à menor e mais amarela.
            var colors = new[] { FireRed, Ember, Orange, Yellow, Ember, Yellow };
            for (var i = 0; i < colors.Length; i++)
            {
                var k = i / (float)colors.Length;
                var side = i % 2 == 0 ? -0.09f : 0.09f;
                var ember = Ball(b, 0.06f - k * 0.03f, side, 0.08f + k * 0.34f, -0.3f - k * 0.6f, colors[i]);
                Vida.Mark(ember, Vida.Kind.SpinBob, 0.04f, 1.6f + i * 0.35f);
            }
        }

        private static void EarMuffs(Transform b)
        {
            // Abafador de orelha fofinho, com uma anteninha de pompom que treme em cima.
            S(b, RoundMesh.Torus(0.27f, 0.022f, 14, 6), 0, 0, 0, DeepBlue, 90f);
            for (var s = -1; s <= 1; s += 2)
            {
                Ball(b, 0.11f, s * 0.27f, 0f, 0f, White);
                S(b, RoundMesh.Dome(0.075f, 0.03f), s * 0.36f, 0f, 0f, Cyan, 0, 0, -s * 90f);
            }
            var stem = S(b, RoundMesh.Capsule(0.012f, 0.2f), 0, 0.27f, 0, Metal);
            Vida.Mark(stem, Vida.Kind.Wobble, 0.03f, 1.5f);
            var pom = Ball(b, 0.06f, 0, 0.51f, 0, Cyan);
            Vida.Mark(pom, Vida.Kind.SpinBob, 0.02f, 2f);
        }

        private static void FrogPack(Transform b)
        {
            // Mochila de sapo que respira: olhos saltados para trás, barriga clara e boca de risco.
            var body = S(b, RoundMesh.SoftBox(new Vector3(0.38f, 0.32f, 0.22f), 0.1f), 0, -0.02f, -0.21f, Frog);
            Vida.Mark(body, Vida.Kind.Breathe, 0.04f, 0.8f);
            for (var s = -1; s <= 1; s += 2)
            {
                Ball(b, 0.07f, s * 0.1f, 0.17f, -0.22f, Frog);
                Ball(b, 0.04f, s * 0.1f, 0.185f, -0.27f, White);
                Ball(b, 0.02f, s * 0.1f, 0.19f, -0.305f, Black);
                S(b, RoundMesh.Capsule(0.035f, 0.16f), s * 0.2f, -0.2f, -0.2f, Leaf, 0, 0, s * 25f);
            }
            S(b, RoundMesh.SoftBox(new Vector3(0.22f, 0.16f, 0.03f), 0.012f), 0, -0.07f, -0.315f, Cream);
            S(b, RoundMesh.SoftBox(new Vector3(0.18f, 0.016f, 0.02f), 0.006f), 0, 0.05f, -0.325f, Black);
        }

        private static void Balloons(Transform b)
        {
            // Três balões presos nas costas, cada um flutuando no seu ritmo.
            var colors = new[] { Red, Yellow, Cyan };
            for (var i = 0; i < 3; i++)
            {
                var x = (i - 1) * 0.17f;
                var top = i == 1 ? 0.9f : 0.76f;
                S(b, RoundMesh.Capsule(0.01f, top - 0.1f), x * 0.35f, 0.08f, -0.17f, White, 0, 0, -(i - 1) * 11f);
                var balloon = S(b, RoundMesh.Capsule(0.12f, 0.29f), x, top - 0.14f, -0.19f, colors[i]);
                Vida.Mark(balloon, Vida.Kind.SpinBob, 0.025f, 0.7f + i * 0.2f);
                S(b, RoundMesh.Dome(0.03f, 0.03f), x, top - 0.17f, -0.19f, colors[i]);
            }
            S(b, RoundMesh.SoftBox(new Vector3(0.12f, 0.08f, 0.06f), 0.02f), 0, 0.06f, -0.15f, Orange);
        }

        // ---- Viagem ao espaço ----
        private static void BubbleHelmet(Transform b)
        {
            // Capacete de aquário: bola de vidro, gola prateada e uma antena com luz verde.
            // Vidro de bolha de sabão, para o rosto continuar aparecendo.
            var glass = Art.Part(PrimitiveType.Sphere, b, new Vector3(0f, 0.03f, 0f), Vector3.one * 0.68f, White);
            var renderer = glass.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = SoapBubble.Material();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            S(b, RoundMesh.Torus(0.23f, 0.05f, 14, 8), 0, -0.22f, 0, Silver);
            S(b, RoundMesh.SoftBox(new Vector3(0.1f, 0.05f, 0.04f), 0.015f), 0, -0.22f, 0.27f, Glow);
            var stem = S(b, RoundMesh.Capsule(0.012f, 0.16f), 0.2f, 0.28f, 0, Silver, 0, 0, -20f);
            Vida.Mark(stem, Vida.Kind.Wobble, 0.02f, 1.6f);
            var light = Ball(b, 0.04f, 0.26f, 0.47f, 0, Glow);
            Vida.Mark(light, Vida.Kind.Breathe, 0.15f, 2f);
        }

        // Estrelinha de torno (dois cones juntos pela base).
        private static Mesh Twinkle(float radius) => RoundMesh.Lathe(new[]
        {
            new Vector2(0f, -radius * 1.4f), new Vector2(radius, 0f), new Vector2(radius, 0f), new Vector2(0f, radius * 1.4f),
        }, 4);

        private static void StarTrail(Transform b)
        {
            // Rastro de estrelinhas que giram e sobem atrás dos pés.
            var colors = new[] { StarGold, Glow, StarGold, Silver, StarGold };
            for (var i = 0; i < colors.Length; i++)
            {
                var k = i / (float)colors.Length;
                var side = i % 2 == 0 ? -0.1f : 0.1f;
                var star = S(b, Twinkle(0.075f - k * 0.035f), side, 0.14f + k * 0.34f, -0.3f - k * 0.6f, colors[i]);
                Vida.Mark(star, Vida.Kind.SpinBob, 0.03f, 1.2f + i * 0.4f);
            }
        }

        private static void MiniUfo(Transform b)
        {
            // Disco voador pequeno pairando em cima da cabeça: prato prateado, cúpula verde e aro de luz.
            var plate = S(b, RoundMesh.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(0.12f, 0f), new Vector2(0.27f, 0.05f), new Vector2(0.27f, 0.05f),
                new Vector2(0.12f, 0.1f), new Vector2(0f, 0.1f),
            }), 0, 0.4f, 0, Silver);
            var dome = S(b, RoundMesh.Dome(0.11f, 0.1f), 0, 0.49f, 0, Alien);
            var ring = S(b, RoundMesh.Torus(0.2f, 0.022f, 14, 6), 0, 0.42f, 0, Lemon);
            var beam = S(b, RoundMesh.Capsule(0.015f, 0.12f), 0, 0.27f, 0, Glow);
            foreach (var part in new[] { plate, dome, ring }) Vida.Mark(part, Vida.Kind.SpinBob, 0.03f, 1.5f);
            Vida.Mark(beam, Vida.Kind.Breathe, 0.25f, 2.5f);
        }

        private static void Lollipop(Transform b)
        {
            // Pirulito gigante nas costas: palito branco, espiral de três aros e um laço de pano.
            S(b, RoundMesh.Capsule(0.02f, 0.5f), 0, -0.08f, -0.17f, White);
            var outer = S(b, RoundMesh.Torus(0.18f, 0.045f, 14, 8), 0, 0.5f, -0.17f, Pink, 90f);
            var middle = S(b, RoundMesh.Torus(0.1f, 0.045f, 12, 8), 0, 0.5f, -0.17f, White, 90f);
            var core = Ball(b, 0.06f, 0, 0.5f, -0.17f, Pink);
            foreach (var part in new[] { outer, middle, core }) Vida.Mark(part, Vida.Kind.Breathe, 0.04f, 1f);
            for (var s = -1; s <= 1; s += 2)
            {
                var bow = S(b, RoundMesh.Cloth(0.13f, 0.09f), 0, 0.24f, -0.19f, Lemon, 0, s > 0 ? 0f : 180f, 0);
                Vida.Mark(bow, Vida.Kind.Cloth, 0.02f, 1.5f);
            }
        }

        private static void JellyShoes(Transform b)
        {
            // Sapatos de gelatina que tremem, com sola amarela e uma cereja em cima de cada um.
            for (var s = -1; s <= 1; s += 2)
            {
                S(b, RoundMesh.SoftBox(new Vector3(0.19f, 0.03f, 0.33f), 0.012f), s * 0.1f, 0.015f, 0.04f, Lemon);
                var jelly = S(b, RoundMesh.SoftBox(new Vector3(0.18f, 0.14f, 0.31f), 0.06f), s * 0.1f, 0.1f, 0.04f, Jelly);
                Vida.Mark(jelly, Vida.Kind.Wobble, 0.015f, 1.4f);
                Ball(b, 0.04f, s * 0.1f, 0.2f, 0.13f, MarsRed);
                S(b, RoundMesh.Capsule(0.01f, 0.06f), s * 0.1f, 0.22f, 0.13f, Leaf, 0, 0, s * 20f);
            }
        }
    }
}
