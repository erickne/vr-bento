using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Enfeites grandes (marcos de paisagem: ruína, estátua, tronco caído, placa de figuras, torre) e os enfeites dos
    /// temas do espaço (doces, Marte, Lua). Só desenho, sem colisor; altura perto de 1, escalados por quem chama.
    /// </summary>
    public static class DecorLandmarks
    {
        /// <summary>Nomes dos enfeites daqui (todos com "@").</summary>
        public static readonly string[] Names =
        {
            "@bigruin", "@bigstatue", "@giantlog", "@signpic", "@tower", "@arch", "@totem", "@bigshell",
            "@lollipop", "@candycane", "@gumdrops", "@cupcake", "@donut",
            "@marsrocks", "@antenna", "@dome", "@rover",
            "@moonrocks", "@moonflag", "@lander", "@dish",
        };

        /// <summary>Verdadeiro se o nome é daqui.</summary>
        public static bool Has(string name) => System.Array.IndexOf(Names, name) >= 0;

        private static float R(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);
        private static Color C(float r, float g, float b) => new Color(r, g, b);
        private static readonly Color Stone = C(0.66f, 0.63f, 0.6f), StoneDark = C(0.5f, 0.48f, 0.46f), Moss = C(0.4f, 0.55f, 0.3f);
        private static readonly Color Wood = C(0.55f, 0.4f, 0.27f), WoodDark = C(0.4f, 0.29f, 0.2f);
        private static readonly Color Metal = C(0.72f, 0.74f, 0.78f), MetalDark = C(0.45f, 0.47f, 0.52f);

        private static GameObject Box(Transform t, Vector3 at, Vector3 size, Color c, float yaw = 0f, float roll = 0f)
        {
            var go = Art.Part(PrimitiveType.Cube, t, at, size, c);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, roll);
            return go;
        }

        /// <summary>Monta o enfeite em t. Falso se o nome não é daqui.</summary>
        public static bool Build(string name, Transform t, System.Random rng)
        {
            switch (name)
            {
                case "@bigruin":
                    // Arco quebrado: duas colunas, viga torta e blocos caídos com musgo.
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(-0.35f, 0.42f, 0f), new Vector3(0.18f, 0.42f, 0.18f), Stone);
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0.35f, 0.3f, 0f), new Vector3(0.18f, 0.3f, 0.18f), Stone);
                    Box(t, new Vector3(-0.1f, 0.88f, 0f), new Vector3(0.75f, 0.12f, 0.22f), StoneDark, 0f, -8f);
                    Box(t, new Vector3(0.45f, 0.06f, 0.3f), new Vector3(0.3f, 0.12f, 0.2f), StoneDark, 30f);
                    Box(t, new Vector3(0.2f, 0.05f, -0.35f), new Vector3(0.22f, 0.1f, 0.22f), Stone, 12f);
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(-0.35f, 0.84f, 0f), new Vector3(0.24f, 0.08f, 0.24f), Moss);
                    return true;
                case "@arch":
                    for (var i = 0; i < 7; i++)
                    {
                        var a = Mathf.PI * i / 6f;
                        Box(t, new Vector3(Mathf.Cos(a) * 0.42f, 0.05f + Mathf.Sin(a) * 0.85f, 0f), new Vector3(0.2f, 0.22f, 0.22f), i % 2 == 0 ? Stone : StoneDark, 0f, a * Mathf.Rad2Deg);
                    }
                    return true;
                case "@bigstatue":
                    // Estátua grande de bichinho redondo num pedestal (pedra, não é inimigo).
                    Box(t, new Vector3(0f, 0.12f, 0f), new Vector3(0.5f, 0.24f, 0.5f), StoneDark);
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.48f, 0f), new Vector3(0.42f, 0.46f, 0.38f), Stone);
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.82f, 0f), Vector3.one * 0.3f, Stone);
                    foreach (var x in new[] { -0.1f, 0.1f }) Art.Part(PrimitiveType.Capsule, t, new Vector3(x, 1.0f, 0f), new Vector3(0.07f, 0.1f, 0.06f), Stone);
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0.22f, 0.5f, -0.1f), new Vector3(0.12f, 0.2f, 0.12f), StoneDark);
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.3f, 0.2f), new Vector3(0.2f, 0.05f, 0.2f), Moss);
                    return true;
                case "@giantlog":
                {
                    // Tronco gigante caído, com galho, raízes e musgo por cima.
                    var log = Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.18f, 0f), new Vector3(0.36f, 0.6f, 0.36f), C(0.48f, 0.34f, 0.22f));
                    log.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0.61f, 0.18f, 0f), new Vector3(0.3f, 0.01f, 0.3f), C(0.78f, 0.62f, 0.42f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Box(t, new Vector3(-0.1f, 0.42f, 0.05f), new Vector3(0.08f, 0.35f, 0.08f), WoodDark, 0f, 25f);
                    for (var i = 0; i < 4; i++) Box(t, new Vector3(-0.62f, 0.12f + i * 0.05f, (i - 1.5f) * 0.12f), new Vector3(0.25f, 0.05f, 0.05f), WoodDark, i * 25f, -20f);
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0.15f, 0.36f, 0f), new Vector3(0.5f, 0.08f, 0.3f), Moss);
                    return true;
                }
                case "@signpic":
                {
                    // Placa sem letras: três tábuas com figuras (seta, estrela, casinha).
                    Box(t, new Vector3(0f, 0.5f, 0f), new Vector3(0.07f, 1f, 0.07f), WoodDark);
                    var colors = new[] { C(0.85f, 0.45f, 0.35f), C(0.95f, 0.8f, 0.35f), C(0.45f, 0.65f, 0.85f) };
                    for (var i = 0; i < 3; i++)
                    {
                        var side = i % 2 == 0 ? 1f : -1f;
                        var board = new GameObject("Board").transform;
                        board.SetParent(t, false);
                        board.localPosition = new Vector3(side * 0.2f, 0.85f - i * 0.22f, 0f);
                        board.localRotation = Quaternion.Euler(0f, i * 25f, 0f);
                        Box(board, Vector3.zero, new Vector3(0.42f, 0.17f, 0.04f), Wood);
                        if (i == 0) { Box(board, new Vector3(-0.04f, 0f, -0.03f), new Vector3(0.2f, 0.04f, 0.01f), colors[0]); Box(board, new Vector3(0.08f, 0f, -0.03f), new Vector3(0.08f, 0.08f, 0.01f), colors[0], 0f, 45f); }
                        if (i == 1) for (var k = 0; k < 5; k++) Box(board, new Vector3(0f, 0f, -0.03f), new Vector3(0.03f, 0.13f, 0.01f), colors[1], 0f, k * 36f);
                        if (i == 2) { Box(board, new Vector3(0f, -0.02f, -0.03f), new Vector3(0.1f, 0.07f, 0.01f), colors[2]); Box(board, new Vector3(0f, 0.04f, -0.03f), new Vector3(0.08f, 0.08f, 0.01f), colors[2], 0f, 45f); }
                    }
                    return true;
                }
                case "@tower":
                {
                    // Torre de vigia de pedra com bandeira que tremula.
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.38f, 0f), new Vector3(0.32f, 0.38f, 0.32f), Stone);
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.8f, 0f), new Vector3(0.4f, 0.05f, 0.4f), StoneDark);
                    for (var i = 0; i < 6; i++)
                    {
                        var a = i * Mathf.PI / 3f;
                        Box(t, new Vector3(Mathf.Cos(a) * 0.17f, 0.88f, Mathf.Sin(a) * 0.17f), new Vector3(0.08f, 0.1f, 0.08f), Stone);
                    }
                    Box(t, new Vector3(0f, 0.35f, -0.16f), new Vector3(0.1f, 0.16f, 0.02f), WoodDark);
                    Box(t, new Vector3(0f, 1.02f, 0f), new Vector3(0.02f, 0.3f, 0.02f), WoodDark);
                    var flag = DecorProps.Pivot(t, new Vector3(0f, 1.14f, 0f));
                    Box(flag, new Vector3(0f, -0.03f, 0.08f), new Vector3(0.01f, 0.07f, 0.16f), C(0.85f, 0.4f, 0.35f));
                    DecorProps.Move(flag, SceneryMotion.Kind.Sway, 20f, 0.8f, Vector3.up);
                    return true;
                }
                case "@totem":
                    for (var i = 0; i < 4; i++)
                    {
                        Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.12f + i * 0.24f, 0f), new Vector3(0.24f, 0.12f, 0.24f), i % 2 == 0 ? Wood : C(0.7f, 0.45f, 0.3f));
                        foreach (var x in new[] { -0.05f, 0.05f }) Art.Part(PrimitiveType.Sphere, t, new Vector3(x, 0.15f + i * 0.24f, -0.11f), Vector3.one * 0.05f, C(0.95f, 0.9f, 0.8f));
                    }
                    Box(t, new Vector3(0f, 0.85f, 0f), new Vector3(0.55f, 0.06f, 0.1f), C(0.8f, 0.5f, 0.3f));
                    return true;
                case "@bigshell":
                    for (var i = 0; i < 7; i++)
                    {
                        var rib = Art.Part(PrimitiveType.Sphere, t, new Vector3((i - 3) * 0.08f, 0.2f, 0f), new Vector3(0.1f, 0.4f, 0.5f), i % 2 == 0 ? C(0.98f, 0.85f, 0.8f) : C(0.95f, 0.75f, 0.7f));
                        rib.transform.localRotation = Quaternion.Euler(0f, 0f, (i - 3) * 14f);
                    }
                    return true;

                // ---- Doces ----
                case "@lollipop":
                {
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.38f, 0f), new Vector3(0.04f, 0.38f, 0.04f), C(0.97f, 0.95f, 0.92f));
                    var candy = DecorProps.Pivot(t, new Vector3(0f, 0.82f, 0f));
                    var swirl = new[] { C(0.95f, 0.45f, 0.6f), C(0.98f, 0.9f, 0.95f) };
                    for (var i = 0; i < 4; i++) Art.Part(PrimitiveType.Cylinder, candy, new Vector3(0f, 0f, -0.01f * i), new Vector3(0.44f - i * 0.1f, 0.02f, 0.44f - i * 0.1f), swirl[i % 2]).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    DecorProps.Move(candy, SceneryMotion.Kind.Spin, 25f, 1f, Vector3.forward);
                    return true;
                }
                case "@candycane":
                    for (var i = 0; i < 8; i++) Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.05f + i * 0.1f, 0f), new Vector3(0.09f, 0.05f, 0.09f), i % 2 == 0 ? C(0.92f, 0.35f, 0.4f) : C(0.98f, 0.96f, 0.94f));
                    for (var i = 0; i < 4; i++)
                    {
                        var a = Mathf.PI * i / 4f;
                        Art.Part(PrimitiveType.Sphere, t, new Vector3(0.12f - Mathf.Cos(a) * 0.12f, 0.82f + Mathf.Sin(a) * 0.12f, 0f), Vector3.one * 0.1f, i % 2 == 0 ? C(0.98f, 0.96f, 0.94f) : C(0.92f, 0.35f, 0.4f));
                    }
                    return true;
                case "@gumdrops":
                    for (var i = 0; i < 5; i++)
                    {
                        var at = new Vector3(R(rng, -0.35f, 0.35f), 0f, R(rng, -0.35f, 0.35f));
                        var s = R(rng, 0.18f, 0.32f);
                        var c = new[] { C(0.6f, 0.85f, 0.5f), C(0.95f, 0.6f, 0.7f), C(0.65f, 0.7f, 0.95f), C(1f, 0.85f, 0.45f) }[rng.Next(4)];
                        Art.Cone(t, at, new Vector3(s, s * 1.1f, s), c);
                    }
                    return true;
                case "@cupcake":
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.2f, 0f), new Vector3(0.7f, 0.2f, 0.7f), C(0.85f, 0.65f, 0.45f));
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.48f, 0f), new Vector3(0.8f, 0.4f, 0.8f), C(0.98f, 0.8f, 0.88f));
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.7f, 0f), new Vector3(0.45f, 0.3f, 0.45f), C(0.99f, 0.88f, 0.92f));
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.9f, 0f), Vector3.one * 0.16f, C(0.9f, 0.25f, 0.3f));
                    return true;
                case "@donut":
                {
                    var ring = DecorProps.Pivot(t, new Vector3(0f, 0.45f, 0f));
                    for (var i = 0; i < 12; i++)
                    {
                        var a = i * Mathf.PI / 6f;
                        Art.Part(PrimitiveType.Sphere, ring, new Vector3(Mathf.Cos(a) * 0.32f, Mathf.Sin(a) * 0.32f, 0f), Vector3.one * 0.24f, i % 3 == 0 ? C(0.95f, 0.6f, 0.75f) : C(0.85f, 0.6f, 0.4f));
                    }
                    Box(t, new Vector3(0f, 0.05f, 0f), new Vector3(0.3f, 0.1f, 0.2f), C(0.85f, 0.6f, 0.4f));
                    return true;
                }

                // ---- Marte ----
                case "@marsrocks":
                    for (var i = 0; i < 4; i++)
                        Art.Part(PrimitiveType.Sphere, t, new Vector3(R(rng, -0.35f, 0.35f), 0.1f, R(rng, -0.35f, 0.35f)), new Vector3(R(rng, 0.25f, 0.5f), R(rng, 0.2f, 0.35f), R(rng, 0.25f, 0.45f)), new[] { C(0.7f, 0.38f, 0.26f), C(0.6f, 0.3f, 0.22f) }[i % 2]);
                    return true;
                case "@antenna":
                {
                    Box(t, new Vector3(0f, 0.45f, 0f), new Vector3(0.05f, 0.9f, 0.05f), MetalDark);
                    foreach (var y in new[] { 0.5f, 0.7f }) Box(t, new Vector3(0f, y, 0f), new Vector3(0.3f, 0.03f, 0.03f), Metal);
                    var top = DecorProps.Pivot(t, new Vector3(0f, 0.95f, 0f));
                    Art.Part(PrimitiveType.Sphere, top, Vector3.zero, Vector3.one * 0.1f, C(1f, 0.4f, 0.3f));
                    DecorProps.Move(top, SceneryMotion.Kind.Spin, 60f, 1f, Vector3.up);
                    return true;
                }
                case "@dome":
                    Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.1f, 0f), new Vector3(1f, 0.9f, 1f), C(0.88f, 0.9f, 0.94f));
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.04f, 0f), new Vector3(1.04f, 0.05f, 1.04f), MetalDark);
                    Box(t, new Vector3(0f, 0.15f, -0.47f), new Vector3(0.22f, 0.3f, 0.1f), C(0.4f, 0.6f, 0.8f));
                    for (var i = 0; i < 3; i++) Art.Part(PrimitiveType.Sphere, t, new Vector3((i - 1) * 0.25f, 0.42f, -0.36f), Vector3.one * 0.08f, C(0.55f, 0.8f, 0.95f));
                    return true;
                case "@rover":
                {
                    Box(t, new Vector3(0f, 0.32f, 0f), new Vector3(0.8f, 0.2f, 0.5f), C(0.92f, 0.9f, 0.85f));
                    for (var i = 0; i < 6; i++)
                        Art.Part(PrimitiveType.Cylinder, t, new Vector3((i % 3 - 1) * 0.32f, 0.13f, i < 3 ? -0.3f : 0.3f), new Vector3(0.22f, 0.05f, 0.22f), MetalDark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Box(t, new Vector3(0.2f, 0.62f, 0f), new Vector3(0.05f, 0.4f, 0.05f), MetalDark);
                    var head = DecorProps.Pivot(t, new Vector3(0.2f, 0.85f, 0f));
                    Box(head, Vector3.zero, new Vector3(0.2f, 0.12f, 0.12f), Metal);
                    foreach (var z in new[] { -0.035f, 0.035f }) Art.Part(PrimitiveType.Sphere, head, new Vector3(-0.1f, 0f, z), Vector3.one * 0.06f, C(0.3f, 0.5f, 0.8f));
                    DecorProps.Move(head, SceneryMotion.Kind.Sway, 35f, 0.15f, Vector3.up);
                    Box(t, new Vector3(-0.15f, 0.45f, 0f), new Vector3(0.4f, 0.02f, 0.45f), C(0.25f, 0.35f, 0.6f));
                    return true;
                }

                // ---- Lua ----
                case "@moonrocks":
                    for (var i = 0; i < 4; i++)
                        Art.Part(PrimitiveType.Sphere, t, new Vector3(R(rng, -0.35f, 0.35f), 0.08f, R(rng, -0.35f, 0.35f)), new Vector3(R(rng, 0.25f, 0.5f), R(rng, 0.18f, 0.3f), R(rng, 0.25f, 0.45f)), new[] { C(0.75f, 0.75f, 0.78f), C(0.6f, 0.6f, 0.65f) }[i % 2]);
                    return true;
                case "@moonflag":
                    Box(t, new Vector3(0f, 0.5f, 0f), new Vector3(0.03f, 1f, 0.03f), Metal);
                    Box(t, new Vector3(0f, 0.86f, 0.18f), new Vector3(0.01f, 0.22f, 0.34f), C(0.35f, 0.55f, 0.9f));
                    for (var i = 0; i < 3; i++) Box(t, new Vector3(-0.01f, 0.86f, 0.1f + i * 0.08f), new Vector3(0.01f, 0.06f, 0.06f), C(0.98f, 0.95f, 0.7f), 0f, 45f);
                    return true;
                case "@lander":
                    Box(t, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.35f, 0.6f), C(0.85f, 0.72f, 0.35f));
                    Art.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.78f, 0f), new Vector3(0.45f, 0.12f, 0.45f), Metal);
                    for (var i = 0; i < 4; i++)
                    {
                        var a = (i + 0.5f) * Mathf.PI / 2f;
                        var leg = Box(t, new Vector3(Mathf.Cos(a) * 0.42f, 0.22f, Mathf.Sin(a) * 0.42f), new Vector3(0.04f, 0.5f, 0.04f), MetalDark);
                        leg.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * -25f, 0f, Mathf.Cos(a) * 25f);
                        Art.Part(PrimitiveType.Cylinder, t, new Vector3(Mathf.Cos(a) * 0.52f, 0.02f, Mathf.Sin(a) * 0.52f), new Vector3(0.14f, 0.02f, 0.14f), MetalDark);
                    }
                    Box(t, new Vector3(0f, 0.55f, -0.31f), new Vector3(0.2f, 0.16f, 0.02f), C(0.3f, 0.45f, 0.7f));
                    return true;
                case "@dish":
                {
                    Box(t, new Vector3(0f, 0.3f, 0f), new Vector3(0.06f, 0.6f, 0.06f), MetalDark);
                    var dish = DecorProps.Pivot(t, new Vector3(0f, 0.65f, 0f));
                    var bowl = Art.Part(PrimitiveType.Sphere, dish, Vector3.zero, new Vector3(0.7f, 0.15f, 0.7f), Metal);
                    bowl.transform.localRotation = Quaternion.Euler(-50f, 0f, 0f);
                    Box(dish, new Vector3(0f, 0.12f, -0.12f), new Vector3(0.03f, 0.25f, 0.03f), MetalDark, 0f, 0f).transform.localRotation = Quaternion.Euler(-50f, 0f, 0f);
                    DecorProps.Move(dish, SceneryMotion.Kind.Spin, 12f, 1f, Vector3.up);
                    return true;
                }
            }
            return false;
        }
    }
}
