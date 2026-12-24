using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Enfeites novos (cartão 60): só desenho, sem colisor, cores calmas, alguns com movimento (balança, gira, voa,
    /// solta fumaça). Cada tema ganha uma lista própria em Decor; o tamanho é a maior dimensão, em metros.
    /// </summary>
    public static class DecorProps
    {
        private const int SmokeMax = 10;             // partículas de fumaça por chaminé (iPad)
        private const float SmokeRate = 3f;          // por segundo

        /// <summary>Nomes dos enfeites daqui (todos com "@").</summary>
        public static readonly string[] Names =
        {
            "@flowers", "@fence", "@signpost", "@butterfly", "@pinwheel", "@pennant", "@hut", "@mushring",
            "@dunegrass", "@pot", "@mesa", "@smoker", "@obsidian", "@charstump", "@snowman", "@icespike",
            "@sled", "@snowdrift", "@cattail", "@mossstump", "@lilyflower", "@kite", "@cloudtuft", "@moonstone",
            "@glowshroom", "@stalagmite", "@ruin", "@statue", "@dinobones", "@stall", "@lamp",
        };

        /// <summary>Enfeites de um tema em três grupos: pequenos (em moitas), médios e marcos grandes da paisagem.</summary>
        public sealed class Set
        {
            /// <summary>Pequenos, já em grupinho (flores, cogumelos, pedrinhas).</summary>
            public string[] Small = System.Array.Empty<string>();
            /// <summary>Médios (cerca, barraca, casinha, placa).</summary>
            public string[] Mid = System.Array.Empty<string>();
            /// <summary>Marcos grandes: poucos por fase, vistos de longe.</summary>
            public string[] Landmarks = System.Array.Empty<string>();
        }

        private static Set S(string[] small, string[] mid, string[] landmarks) => new Set { Small = small, Mid = mid, Landmarks = landmarks };

        /// <summary>Conjunto de enfeites do tema (vazio para tema desconhecido).</summary>
        public static Set For(string theme)
        {
            switch (theme)
            {
                case "forest": return S(new[] { "@flowers", "@mushring", "@butterfly", "@flowers" }, new[] { "@fence", "@signpost", "tent_detailedOpen", "@pennant", "log_stack", "campfire_stones", "fence_planks", "@hut", "Town/cart", "crop_pumpkin" }, new[] { "@giantlog", "@bigruin", "@signpic", "@tower", "@totem" });
                case "lake": return S(new[] { "@flowers", "@butterfly", "@cattail" }, new[] { "@pinwheel", "@fence", "@stall", "@hut" }, new[] { "@giantlog", "@signpic", "@bigshell", "@tower" });
                case "mountain": return S(new[] { "@snowdrift", "@flowers" }, new[] { "@pennant", "fence_simple", "@signpost", "tent_smallClosed", "@ruin", "log_stackLarge", "Town/banner-red", "campfire_logs" }, new[] { "@tower", "@bigruin", "@bigstatue", "@arch" });
                case "dusk": return S(new[] { "@flowers", "@butterfly" }, new[] { "@lamp", "@pennant", "@fence", "@statue" }, new[] { "@bigstatue", "@arch", "@tower", "@signpic" });
                case "night": return S(new[] { "@mushring", "@glowshroom" }, new[] { "@lamp", "@fence", "@hut" }, new[] { "@bigruin", "@tower", "@totem" });
                case "cave": return S(new[] { "@glowshroom", "@glowshroom" }, new[] { "@stalagmite", "@lamp", "@ruin", "Pirate/chest", "Pirate/crate", "statue_columnDamaged" }, new[] { "@dinobones", "@bigruin", "@arch", "@bigstatue" });
                case "desert": return S(new[] { "@dunegrass", "@pot" }, new[] { "@pennant", "@stall", "@dinobones", "@pot" }, new[] { "@mesa", "@arch", "@bigstatue", "@totem", "@signpic" });
                case "volcano": return S(new[] { "@obsidian", "@charstump" }, new[] { "@smoker", "@ruin", "@dinobones" }, new[] { "@bigruin", "@arch", "@bigstatue" });
                case "ice": return S(new[] { "@icespike", "@snowdrift" }, new[] { "@snowman", "@sled", "@pennant" }, new[] { "@tower", "@arch", "@bigstatue", "@signpic" });
                case "swamp": return S(new[] { "@cattail", "@lilyflower", "@mushring" }, new[] { "@mossstump", "@lamp", "canoe", "Pirate/barrel", "log_stack", "Pirate/boat-row-small", "@hut" }, new[] { "@giantlog", "@bigruin", "@totem" });
                case "clouds": return S(new[] { "@cloudtuft", "@moonstone" }, new[] { "@kite", "@pinwheel", "@pennant" }, new[] { "@arch", "@bigstatue", "@tower" });
                case "playground": return S(new[] { "@flowers", "@butterfly" }, new[] { "@pinwheel", "@kite", "@fence", "@statue" }, new[] { "@signpic", "@arch" });
                case "candy": return S(new[] { "@gumdrops", "@gumdrops" }, new[] { "@lollipop", "@candycane", "@donut" }, new[] { "@cupcake", "@donut", "@lollipop" });
                case "mars": return S(new[] { "@marsrocks", "@marsrocks" }, new[] { "@antenna", "@rover", "@dish" }, new[] { "@dome", "@arch", "@lander" });
                case "moon": return S(new[] { "@moonrocks", "@moonrocks" }, new[] { "@moonflag", "@dish", "@antenna" }, new[] { "@lander", "@dome", "@rover" });
                default: return new Set();
            }
        }

        /// <summary>Verdadeiro se o nome é daqui.</summary>
        public static bool Has(string name) => System.Array.IndexOf(Names, name) >= 0 || DecorLandmarks.Has(name);

        private static float R(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);
        private static Color Pick(System.Random rng, params Color[] colors) => colors[rng.Next(colors.Length)];
        private static Color C(float r, float g, float b) => new Color(r, g, b);

        private static readonly Color Wood = C(0.55f, 0.4f, 0.27f), WoodDark = C(0.4f, 0.29f, 0.2f);
        private static readonly Color Stone = C(0.62f, 0.6f, 0.57f), StoneDark = C(0.47f, 0.45f, 0.44f);
        private static readonly Color Leaf = C(0.4f, 0.6f, 0.3f), LeafDark = C(0.3f, 0.47f, 0.26f);
        private static readonly Color Cloth = C(0.85f, 0.45f, 0.35f), Cloth2 = C(0.4f, 0.6f, 0.8f), Cloth3 = C(0.9f, 0.78f, 0.4f);

        internal static SceneryMotion Move(Transform t, SceneryMotion.Kind kind, float amount, float speed, Vector3 axis)
        {
            var m = t.gameObject.AddComponent<SceneryMotion>();
            m.Mode = kind; m.Amount = amount; m.Speed = speed; m.Axis = axis;
            return m;
        }

        internal static Transform Pivot(Transform parent, Vector3 at)
        {
            var p = new GameObject("Pivot").transform;
            p.SetParent(parent, false);
            p.localPosition = at;
            return p;
        }

        /// <summary>Monta o enfeite em t (escala já aplicada). Falso se o nome não é daqui.</summary>
        public static bool Build(string name, Transform t, System.Random rng)
        {
            if (DecorLandmarks.Build(name, t, rng)) return true;
            switch (name)
            {
                case "@flowers":
                    for (var i = 0; i < 4; i++)
                    {
                        var p = Pivot(t, new Vector3(R(rng, -0.4f, 0.4f), 0f, R(rng, -0.4f, 0.4f)));
                        var h = R(rng, 0.45f, 0.8f);
                        Art.Part(PrimitiveType.Cylinder, p, new Vector3(0f, h * 0.5f, 0f), new Vector3(0.05f, h * 0.5f, 0.05f), Leaf);
                        Art.Part(PrimitiveType.Sphere, p, new Vector3(0f, h, 0f), new Vector3(0.22f, 0.12f, 0.22f), Pick(rng, C(0.9f, 0.6f, 0.65f), C(0.95f, 0.85f, 0.5f), C(0.7f, 0.65f, 0.9f)));
                        Move(p, SceneryMotion.Kind.Sway, 7f, 0.4f, Vector3.forward);
                    }
                    return true;
                case "@fence":
                    for (var i = 0; i < 3; i++) Art.Part(PrimitiveType.Cube, t, new Vector3(-0.45f + i * 0.45f, 0.3f, 0f), new Vector3(0.08f, 0.6f, 0.08f), Wood);
                    foreach (var y in new[] { 0.22f, 0.45f }) Art.Part(PrimitiveType.Cube, t, new Vector3(0f, y, 0f), new Vector3(1f, 0.07f, 0.04f), WoodDark);
                    return true;
                case "@signpost":
                    // Placa sem letras: só uma seta de madeira e uma flor pintada.
                    Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.4f, 0f), new Vector3(0.08f, 0.8f, 0.08f), WoodDark);
                    Art.Part(PrimitiveType.Cube, t, new Vector3(0.12f, 0.7f, 0f), new Vector3(0.5f, 0.22f, 0.05f), Wood);
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0.12f, 0.7f, -0.03f), new Vector3(0.1f, 0.1f, 0.03f), C(0.85f, 0.55f, 0.5f));
                    return true;
                case "@butterfly":
                    {
                        var fly = Pivot(t, new Vector3(0f, R(rng, 0.8f, 1.3f), 0f));
                        var color = Pick(rng, C(0.95f, 0.75f, 0.35f), C(0.6f, 0.7f, 0.95f), C(0.95f, 0.6f, 0.7f));
                        foreach (var side in new[] { -1f, 1f })
                        {
                            var wing = Pivot(fly, Vector3.zero);
                            Art.Part(PrimitiveType.Sphere, wing, new Vector3(side * 0.09f, 0f, 0f), new Vector3(0.16f, 0.02f, 0.13f), color);
                            Move(wing, SceneryMotion.Kind.Sway, 35f, 3f, Vector3.forward * side);
                        }
                        Art.Part(PrimitiveType.Capsule, fly, Vector3.zero, new Vector3(0.03f, 0.06f, 0.03f), WoodDark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        Move(fly, SceneryMotion.Kind.Hover, 0.6f, 0.5f, Vector3.up);
                    }
                    return true;
                case "@pinwheel":
                    {
                        Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.45f, 0f), new Vector3(0.04f, 0.45f, 0.04f), Wood);
                        var wheel = Pivot(t, new Vector3(0f, 0.9f, 0.04f));
                        for (var i = 0; i < 4; i++)
                        {
                            var blade = Art.Part(PrimitiveType.Cube, wheel, Quaternion.Euler(0f, 0f, i * 90f) * new Vector3(0.12f, 0.05f, 0f), new Vector3(0.24f, 0.1f, 0.02f), new[] { Cloth, Cloth2, Cloth3, C(0.6f, 0.8f, 0.5f) }[i]);
                            blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                        }
                        Move(wheel, SceneryMotion.Kind.Spin, 160f, 1f, Vector3.forward);
                    }
                    return true;
                case "@pennant":
                    {
                        Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.5f, 0f), new Vector3(0.04f, 0.5f, 0.04f), WoodDark);
                        var cloth = Pivot(t, new Vector3(0f, 0.92f, 0f));
                        var color = Pick(rng, Cloth, Cloth2, Cloth3);
                        Art.Part(PrimitiveType.Cube, cloth, new Vector3(0f, -0.08f, 0.18f), new Vector3(0.015f, 0.16f, 0.36f), color);
                        Art.Part(PrimitiveType.Cube, cloth, new Vector3(0f, -0.08f, 0.4f), new Vector3(0.015f, 0.1f, 0.1f), color);
                        Move(cloth, SceneryMotion.Kind.Sway, 18f, 0.9f, Vector3.up);
                    }
                    return true;
                case "@hut":
                    {
                        // Casinha baixa de enfeite com chaminé que solta fumaça.
                        Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.25f, 0f), new Vector3(0.8f, 0.5f, 0.6f), C(0.8f, 0.72f, 0.6f));
                        var roof = Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.6f, 0f), new Vector3(0.62f, 0.62f, 0.7f), C(0.6f, 0.35f, 0.3f));
                        roof.transform.localRotation = Quaternion.Euler(0f, 90f, 45f);
                        roof.transform.localScale = new Vector3(0.45f, 0.45f, 0.86f);
                        Art.Part(PrimitiveType.Cube, t, new Vector3(0.22f, 0.85f, 0.1f), new Vector3(0.1f, 0.3f, 0.1f), StoneDark);
                        Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.15f, -0.31f), new Vector3(0.16f, 0.3f, 0.02f), WoodDark);
                        Smoke(t, new Vector3(0.22f, 1.02f, 0.1f), C(0.85f, 0.85f, 0.88f));
                    }
                    return true;
                case "@mushring":
                    for (var i = 0; i < 6; i++)
                    {
                        var a = i * Mathf.PI / 3f;
                        var h = R(rng, 0.15f, 0.3f);
                        var at = new Vector3(Mathf.Cos(a) * 0.4f, 0f, Mathf.Sin(a) * 0.4f);
                        Art.Part(PrimitiveType.Cylinder, t, at + Vector3.up * h * 0.5f, new Vector3(0.05f, h * 0.5f, 0.05f), C(0.9f, 0.88f, 0.8f));
                        Art.Part(PrimitiveType.Sphere, t, at + Vector3.up * h, new Vector3(0.16f, 0.08f, 0.16f), Pick(rng, C(0.8f, 0.45f, 0.4f), C(0.82f, 0.7f, 0.5f)));
                    }
                    return true;
                case "@dunegrass":
                    for (var i = 0; i < 5; i++)
                    {
                        var p = Pivot(t, new Vector3(R(rng, -0.3f, 0.3f), 0f, R(rng, -0.3f, 0.3f)));
                        Art.Cone(p, Vector3.zero, new Vector3(0.08f, R(rng, 0.5f, 0.9f), 0.08f), C(0.72f, 0.68f, 0.42f));
                        Move(p, SceneryMotion.Kind.Sway, 9f, 0.5f, Vector3.forward);
                    }
                    return true;
                case "@pot":
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.3f, 0f), new Vector3(0.6f, 0.6f, 0.6f), C(0.75f, 0.48f, 0.32f));
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.62f, 0f), new Vector3(0.3f, 0.06f, 0.3f), C(0.68f, 0.42f, 0.28f));
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.3f, 0f), new Vector3(0.62f, 0.04f, 0.62f), C(0.85f, 0.7f, 0.5f));
                    return true;
                case "@mesa":
                    for (var i = 0; i < 3; i++)
                        Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.15f + i * 0.28f, 0f), new Vector3(1f - i * 0.22f, 0.3f, 0.7f - i * 0.15f), new[] { C(0.78f, 0.5f, 0.35f), C(0.85f, 0.62f, 0.42f), C(0.74f, 0.46f, 0.33f) }[i]);
                    return true;
                case "@smoker":
                    Art.Cone(t, Vector3.zero, new Vector3(0.8f, 0.5f, 0.8f), C(0.32f, 0.28f, 0.28f));
                    Smoke(t, new Vector3(0f, 0.48f, 0f), C(0.6f, 0.56f, 0.56f));
                    return true;
                case "@obsidian":
                    for (var i = 0; i < 3; i++)
                    {
                        var shard = Art.Cone(t, new Vector3((i - 1) * 0.2f, 0f, R(rng, -0.1f, 0.1f)), new Vector3(0.25f, R(rng, 0.5f, 0.9f), 0.25f), C(0.2f, 0.18f, 0.24f));
                        shard.transform.localRotation = Quaternion.Euler(R(rng, -15f, 15f), 0f, (i - 1) * 14f);
                    }
                    return true;
                case "@charstump":
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.2f, 0f), new Vector3(0.45f, 0.2f, 0.45f), C(0.22f, 0.18f, 0.17f));
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.41f, 0f), new Vector3(0.38f, 0.01f, 0.38f), C(0.7f, 0.32f, 0.15f));
                    return true;
                case "@snowman":
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.22f, 0f), Vector3.one * 0.45f, C(0.95f, 0.97f, 1f));
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.55f, 0f), Vector3.one * 0.32f, C(0.95f, 0.97f, 1f));
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.8f, 0f), Vector3.one * 0.22f, C(0.95f, 0.97f, 1f));
                    Art.Cone(t, new Vector3(0f, 0.8f, -0.1f), new Vector3(0.05f, 0.14f, 0.05f), C(0.9f, 0.55f, 0.3f)).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.93f, 0f), new Vector3(0.18f, 0.06f, 0.18f), C(0.4f, 0.35f, 0.45f));
                    var scarf = Pivot(t, new Vector3(0.1f, 0.66f, -0.05f));
                    Art.Part(PrimitiveType.Cube, scarf, new Vector3(0.06f, -0.08f, 0f), new Vector3(0.06f, 0.16f, 0.03f), Cloth);
                    Move(scarf, SceneryMotion.Kind.Sway, 12f, 0.7f, Vector3.right);
                    return true;
                case "@icespike":
                    for (var i = 0; i < 3; i++)
                        Art.Cone(t, new Vector3((i - 1) * 0.22f, 0f, R(rng, -0.12f, 0.12f)), new Vector3(0.2f, R(rng, 0.4f, 0.9f), 0.2f), C(0.75f, 0.88f, 0.96f));
                    return true;
                case "@sled":
                    Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.12f, 0f), new Vector3(0.4f, 0.05f, 0.9f), C(0.7f, 0.4f, 0.3f));
                    foreach (var x in new[] { -0.18f, 0.18f }) Art.Part(PrimitiveType.Cube, t, new Vector3(x, 0.04f, 0f), new Vector3(0.04f, 0.04f, 1f), StoneDark);
                    return true;
                case "@snowdrift":
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.05f, 0f), new Vector3(1f, 0.3f, 0.6f), C(0.93f, 0.96f, 1f));
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0.25f, 0.08f, 0.1f), new Vector3(0.5f, 0.3f, 0.4f), C(0.97f, 0.98f, 1f));
                    return true;
                case "@cattail":
                    for (var i = 0; i < 4; i++)
                    {
                        var p = Pivot(t, new Vector3(R(rng, -0.25f, 0.25f), 0f, R(rng, -0.25f, 0.25f)));
                        var h = R(rng, 0.6f, 1f);
                        Art.Part(PrimitiveType.Cylinder, p, new Vector3(0f, h * 0.5f, 0f), new Vector3(0.03f, h * 0.5f, 0.03f), LeafDark);
                        Art.Part(PrimitiveType.Capsule, p, new Vector3(0f, h, 0f), new Vector3(0.07f, 0.1f, 0.07f), C(0.5f, 0.35f, 0.22f));
                        Move(p, SceneryMotion.Kind.Sway, 6f, 0.35f, Vector3.right);
                    }
                    return true;
                case "@mossstump":
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.2f, 0.5f), WoodDark);
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.4f, 0f), new Vector3(0.52f, 0.12f, 0.52f), C(0.38f, 0.52f, 0.28f));
                    return true;
                case "@lilyflower":
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.02f, 0f), new Vector3(0.8f, 0.02f, 0.8f), C(0.35f, 0.55f, 0.3f));
                    for (var i = 0; i < 5; i++)
                        Art.Part(PrimitiveType.Sphere, t, Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.08f, 0.1f), new Vector3(0.12f, 0.08f, 0.2f), C(0.95f, 0.8f, 0.85f)).transform.localRotation = Quaternion.Euler(0f, i * 72f, 0f);
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.1f, 0f), Vector3.one * 0.1f, C(0.95f, 0.88f, 0.5f));
                    return true;
                case "@kite":
                    {
                        var kite = Pivot(t, new Vector3(0f, 1.6f, 0f));
                        var diamond = Art.Part(PrimitiveType.Cube, kite, Vector3.zero, new Vector3(0.3f, 0.3f, 0.02f), Pick(rng, Cloth, Cloth2, Cloth3));
                        diamond.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                        Art.Part(PrimitiveType.Cube, kite, new Vector3(0f, -0.35f, 0f), new Vector3(0.015f, 0.4f, 0.015f), C(0.95f, 0.95f, 0.95f));
                        Move(kite, SceneryMotion.Kind.Hover, 0.35f, 0.4f, Vector3.up);
                    }
                    return true;
                case "@cloudtuft":
                    for (var i = 0; i < 3; i++)
                        Art.Part(PrimitiveType.Sphere, t, new Vector3((i - 1) * 0.3f, 0.15f + (i == 1 ? 0.1f : 0f), 0f), Vector3.one * (i == 1 ? 0.5f : 0.36f), C(0.97f, 0.97f, 1f));
                    return true;
                case "@moonstone":
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.5f, 0.45f), C(0.82f, 0.82f, 0.92f));
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0.1f, 0.35f, -0.18f), Vector3.one * 0.12f, C(0.68f, 0.68f, 0.8f));
                    return true;
                case "@glowshroom":
                    for (var i = 0; i < 3; i++)
                    {
                        var h = R(rng, 0.2f, 0.45f);
                        var at = new Vector3((i - 1) * 0.25f, 0f, R(rng, -0.15f, 0.15f));
                        Art.Part(PrimitiveType.Cylinder, t, at + Vector3.up * h * 0.5f, new Vector3(0.05f, h * 0.5f, 0.05f), C(0.75f, 0.8f, 0.85f));
                        Art.Part(PrimitiveType.Sphere, t, at + Vector3.up * h, new Vector3(0.2f, 0.1f, 0.2f), C(0.45f, 0.75f, 0.85f));
                    }
                    return true;
                case "@stalagmite":
                    Art.Cone(t, Vector3.zero, new Vector3(0.5f, 1f, 0.5f), StoneDark);
                    Art.Cone(t, new Vector3(0.22f, 0f, 0.1f), new Vector3(0.3f, 0.55f, 0.3f), Stone);
                    return true;
                case "@ruin":
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(-0.25f, 0.45f, 0f), new Vector3(0.22f, 0.45f, 0.22f), Stone);
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0.25f, 0.2f, 0f), new Vector3(0.22f, 0.2f, 0.22f), Stone);
                    Art.Part(PrimitiveType.Cube, t, new Vector3(0.15f, 0.05f, 0.25f), new Vector3(0.5f, 0.1f, 0.22f), StoneDark).transform.localRotation = Quaternion.Euler(0f, 30f, 0f);
                    return true;
                case "@statue":
                    // Bichinho de pedra redondo (não é inimigo: é estátua de jardim).
                    Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.12f, 0f), new Vector3(0.5f, 0.24f, 0.5f), StoneDark);
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.45f, 0.4f), Stone);
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.78f, 0f), Vector3.one * 0.3f, Stone);
                    foreach (var x in new[] { -0.1f, 0.1f }) Art.Part(PrimitiveType.Sphere, t, new Vector3(x, 0.94f, 0f), new Vector3(0.1f, 0.12f, 0.08f), Stone);
                    return true;
                case "@dinobones":
                    // Ossos de dinossauro de brinquedo: espinha curva e três costelas.
                    for (var i = 0; i < 5; i++)
                        Art.Part(PrimitiveType.Sphere, t, new Vector3(-0.4f + i * 0.2f, 0.08f + Mathf.Sin(i * 0.7f) * 0.06f, 0f), new Vector3(0.14f, 0.1f, 0.1f), C(0.9f, 0.86f, 0.76f));
                    for (var i = 0; i < 3; i++)
                    {
                        var rib = Art.Part(PrimitiveType.Capsule, t, new Vector3(-0.15f + i * 0.2f, 0.2f, 0f), new Vector3(0.05f, 0.18f, 0.05f), C(0.9f, 0.86f, 0.76f));
                        rib.transform.localRotation = Quaternion.Euler(0f, 0f, 15f - i * 10f);
                    }
                    return true;
                case "@stall":
                    // Barraquinha de feira: balcão, dois paus e toldo listrado.
                    Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 0.4f), Wood);
                    foreach (var x in new[] { -0.42f, 0.42f }) Art.Part(PrimitiveType.Cube, t, new Vector3(x, 0.55f, 0.15f), new Vector3(0.05f, 1.1f, 0.05f), WoodDark);
                    for (var i = 0; i < 4; i++)
                        Art.Part(PrimitiveType.Cube, t, new Vector3(-0.34f + i * 0.23f, 1.1f, 0f), new Vector3(0.23f, 0.04f, 0.6f), i % 2 == 0 ? Cloth : C(0.95f, 0.93f, 0.88f));
                    for (var i = 0; i < 3; i++) Art.Part(PrimitiveType.Sphere, t, new Vector3(-0.25f + i * 0.25f, 0.56f, 0f), Vector3.one * 0.14f, Pick(rng, C(0.9f, 0.5f, 0.4f), C(0.95f, 0.8f, 0.4f), C(0.55f, 0.75f, 0.4f)));
                    return true;
                case "@lamp":
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.5f, 0f), new Vector3(0.05f, 0.5f, 0.05f), C(0.3f, 0.3f, 0.32f));
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 1.02f, 0f), Vector3.one * 0.18f, C(1f, 0.88f, 0.55f));
                    var glow = new GameObject("Glow").AddComponent<GlowSource>();
                    glow.transform.SetParent(t, false);
                    glow.transform.localPosition = new Vector3(0f, 1f, 0f);
                    glow.Radius = 3f;
                    glow.As(GlowSource.LampTint, 0.4f);
                    return true;
            }
            return false;
        }

        // Fumacinha subindo devagar (chaminé, buraco de vapor). Poucas partículas.
        internal static void Smoke(Transform parent, Vector3 at, Color color)
        {
            var go = new GameObject("Smoke", typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.maxParticles = SmokeMax;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 3f;
            main.startSpeed = 0.4f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startColor = new Color(color.r, color.g, color.b, 0.7f);
            var emission = ps.emission;
            emission.rateOverTime = SmokeRate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.05f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var grow = ps.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2f));
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.2f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Ambient.ParticleMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        /// <summary>Enfeites pequenos (moitas) por 100 células.</summary>
        public const int SmallPer100Cells = 8;
        /// <summary>Enfeites médios por 100 células.</summary>
        public const int MidPer100Cells = 5;
        /// <summary>Marcos grandes por 100 células (pelo menos MinLandmarks, no máximo MaxLandmarks por fase).</summary>
        public const float LandmarksPer100Cells = 1.2f;
        /// <summary>Marcos grandes no mínimo por fase.</summary>
        public const int MinLandmarks = 2;
        /// <summary>Marcos grandes no máximo por fase.</summary>
        public const int MaxLandmarks = 6;
        /// <summary>Maior dimensão de um enfeite pequeno, em metros.</summary>
        public const float SmallSize = 1.3f;
        /// <summary>Maior dimensão de um enfeite médio, em metros.</summary>
        public const float MidSize = 2.1f;
        /// <summary>Maior dimensão de um marco grande, em metros.</summary>
        public const float LandmarkSize = 3.8f;

        /// <summary>Todos os nomes citados pelos temas, para conferir que existem.</summary>
        public static IEnumerable<string> AllCited()
        {
            foreach (var theme in new[] { "forest", "lake", "mountain", "dusk", "night", "cave", "desert", "volcano", "ice", "swamp", "clouds", "playground", "candy", "mars", "moon" })
            {
                var set = For(theme);
                foreach (var n in set.Small) yield return n;
                foreach (var n in set.Mid) yield return n;
                foreach (var n in set.Landmarks) yield return n;
            }
        }
    }
}
