using System;
using UnityEngine;
using static VrBento.Placement;

namespace VrBento
{
    /// <summary>Os mundos da história, na ordem. Mundo novo = uma entrada aqui.</summary>
    public static class Biomes
    {
        private static Color C(float r, float g, float b) => new Color(r, g, b);

        private static readonly Color Trunk = C(0.40f, 0.26f, 0.15f);
        private static readonly Color Pine = C(0.12f, 0.40f, 0.22f);
        private static readonly Color PineLight = C(0.20f, 0.52f, 0.26f);

        public static readonly Biome[] All =
        {
            new Biome
            {
                Id = "floresta", Mechanic = Mechanic.Fruits, MechanicCount = 3, Sky = C(0.66f, 0.82f, 0.92f), Ground = C(0.30f, 0.55f, 0.24f),
                Ambience = () => SoundSynth.Wind(), ShipParts = 1,
                PieceColor = C(1f, 0.82f, 0.15f), Piece = GearPiece,
                Scenery = (p, r, radius) =>
                {
                    Models.Props(p, r, 70, Clearing, radius + 6f, new[] { "tree_default", "tree_oak", "tree_pineTallA", "tree_pineTallB", "tree_pineRoundA", "tree_fat" }, 3f, 5.5f, null, true);
                    Models.Props(p, r, 40, Clearing, radius, new[] { "plant_bush", "plant_bushLarge", "plant_bushDetailed" }, 0.7f, 1.3f);
                    Models.Props(p, r, 50, Clearing, radius, new[] { "flower_redA", "flower_yellowA", "flower_purpleA", "grass_large", "mushroom_red", "mushroom_tan" }, 0.3f, 0.7f);
                    Models.Props(p, r, 14, Clearing, radius, new[] { "rock_smallA", "rock_smallB", "log", "stump_old" }, 0.5f, 1.1f);
                },
                Creatures = new[]
                {
                    new Creature(C(0.95f, 0.75f, 0.10f), SoundSynth.Bird), new Creature(C(0.45f, 0.85f, 0.20f), SoundSynth.Frog),
                    new Creature(C(0.55f, 0.40f, 0.30f), SoundSynth.Owl), new Creature(C(0.10f, 0.60f, 0.55f), SoundSynth.Cricket),
                    new Creature(C(0.95f, 0.50f, 0.15f), SoundSynth.Cat),
                },
            },
            new Biome
            {
                Id = "caverna", Mechanic = Mechanic.Crystals, MechanicCount = 3, Dark = true, Sky = C(0.07f, 0.06f, 0.12f), Ground = C(0.28f, 0.24f, 0.30f), FogNear = 4f, FogFar = 20f,
                Ambience = () => SoundSynth.Ambience("cave", 0.012f, 70f, true), AmbienceVolume = 0.6f, ShipParts = 2,
                PieceColor = C(0.3f, 1f, 0.45f), Piece = BatteryPiece,
                Scenery = (p, r, radius) =>
                {
                    var dark = new Color(0.35f, 0.32f, 0.45f, 0.55f);
                    Models.Props(p, r, 60, Clearing, radius + 6f, new[] { "rock_tallA", "rock_tallB", "rock_tallC", "rock_tallD", "rock_tallE", "rock_tallF" }, 2f, 4.5f, dark, true);
                    Models.Props(p, r, 30, Clearing, radius, new[] { "rock_largeA", "rock_largeB", "rock_largeC" }, 1f, 2f, dark);
                    Models.Props(p, r, 30, Clearing, radius, new[] { "mushroom_redTall", "mushroom_tanTall", "mushroom_redGroup" }, 0.5f, 1.2f);
                    Scatter(p, r, 40, Clearing, radius, (t, at, rnd) =>
                        LowPoly.Cone(t, at, new Vector3(0.25f, Range(rnd, 0.5f, 1.2f), 0.25f), rnd.Next(2) == 0 ? C(0.3f, 0.9f, 1f) : C(1f, 0.4f, 0.8f)));
                },
                Creatures = new[]
                {
                    new Creature(C(0.35f, 0.2f, 0.5f), () => SoundSynth.Call("bat", 4500f, -2500f, 0.5f, 0.15f, 2.5f)),
                    new Creature(C(1f, 0.95f, 0.3f), () => SoundSynth.Call("firefly", 1800f, 300f, 0.4f, 0.2f, 2.4f)),
                    new Creature(C(0.2f, 0.8f, 0.9f), () => SoundSynth.Call("beetle", 300f, 100f, 0.3f, 0.12f, 2f, true)),
                    new Creature(C(0.6f, 0.6f, 0.65f), () => SoundSynth.Call("mouse", 2800f, 600f, 0.25f, 0.08f, 2f)),
                    new Creature(C(0.9f, 0.2f, 0.25f), () => SoundSynth.Call("shroom", 200f, 300f, 0.8f, 0.5f, 3f)),
                },
            },
            new Biome
            {
                Id = "lago", Catch = 4, Mechanic = Mechanic.Sequence, MechanicCount = 3, Silent = true, Sky = C(0.72f, 0.88f, 0.95f), Ground = C(0.35f, 0.60f, 0.30f),
                Ambience = () => SoundSynth.Ambience("lake", 0.05f), ShipParts = 3,
                PieceColor = C(0.35f, 0.7f, 1f), Piece = AntennaPiece,
                Scenery = (p, r, radius) =>
                {
                    Scatter(p, r, 4, 6f, radius - 3f, (t, at, rnd) =>
                    {
                        var size = Range(rnd, 3f, 5f);
                        LowPoly.Part(PrimitiveType.Cylinder, t, at + Vector3.up * 0.03f, new Vector3(size, 0.02f, size), C(0.2f, 0.5f, 0.85f));
                        for (var i = 0; i < 5; i++)
                            LowPoly.Part(PrimitiveType.Cylinder, t, at + new Vector3(Range(rnd, -1.5f, 1.5f), 0.06f, Range(rnd, -1.5f, 1.5f)),
                                new Vector3(0.5f, 0.01f, 0.5f), C(0.2f, 0.65f, 0.3f));
                    });
                    Models.Props(p, r, 30, Clearing, radius + 4f, new[] { "tree_oak", "tree_default", "tree_fat" }, 3f, 5f, null, true);
                    Models.Props(p, r, 40, Clearing, radius, new[] { "plant_bush", "plant_bushLarge", "grass_large" }, 0.6f, 1.2f);
                    Models.Props(p, r, 30, Clearing, radius, new[] { "flower_redA", "flower_yellowA", "flower_purpleA", "rock_smallA", "log" }, 0.3f, 0.8f);
                },
                Creatures = new[]
                {
                    new Creature(C(1f, 0.9f, 0.3f), () => SoundSynth.Call("duck", 350f, -150f, 0.5f, 0.2f, 2.5f, true)),
                    new Creature(C(0.45f, 0.85f, 0.20f), SoundSynth.Frog),
                    new Creature(C(1f, 0.55f, 0.2f), () => SoundSynth.Call("fish", 600f, 900f, 0.35f, 0.1f, 2f)),
                    new Creature(C(0.25f, 0.6f, 0.35f), () => SoundSynth.Call("turtle", 130f, 40f, 1f, 0.6f, 3f)),
                    new Creature(C(0.3f, 0.5f, 1f), () => SoundSynth.Call("dragonfly", 3200f, 400f, 0.2f, 0.1f, 2f)),
                },
            },
            new Biome
            {
                Id = "montanha", Catch = 3, Mechanic = Mechanic.Cold, Blizzard = true, Sky = C(0.82f, 0.9f, 1f), Ground = C(0.93f, 0.95f, 1f), FogNear = 6f, FogFar = 26f,
                Ambience = () => SoundSynth.Ambience("snow", 0.07f), AmbienceVolume = 0.6f, ShipParts = 4,
                PieceColor = C(1f, 0.35f, 0.3f), Piece = WingPiece,
                Scenery = (p, r, radius) =>
                {
                    var snow = new Color(0.95f, 0.97f, 1f, 0.7f);
                    Models.Props(p, r, 60, Clearing, radius + 6f, new[] { "tree_pineTallA", "tree_pineTallB", "tree_pineRoundA" }, 3f, 5.5f, snow, true);
                    Models.Props(p, r, 25, Clearing, radius + 4f, new[] { "rock_tallA", "rock_tallB", "rock_largeA", "rock_largeB" }, 1.5f, 3.5f, new Color(0.55f, 0.6f, 0.7f, 0.5f), true);
                    Scatter(p, r, 4, 5f, radius - 2f, (t, at, rnd) => Snowman(t, at));
                },
                Creatures = new[]
                {
                    new Creature(C(0.1f, 0.1f, 0.15f), () => SoundSynth.Call("penguin", 500f, 200f, 0.45f, 0.2f, 2.5f, true)),
                    new Creature(C(1f, 1f, 1f), () => SoundSynth.Call("bear", 110f, -40f, 1.2f, 0.8f, 3.5f, true)),
                    new Creature(C(0.95f, 0.5f, 0.2f), () => SoundSynth.Call("fox", 900f, 500f, 0.6f, 0.25f, 2.6f)),
                    new Creature(C(0.8f, 0.78f, 0.75f), () => SoundSynth.Call("rabbit", 1500f, -600f, 0.3f, 0.1f, 2f)),
                    new Creature(C(0.3f, 0.5f, 0.95f), SoundSynth.Bird),
                },
            },
            new Biome
            {
                Id = "lua", Mechanic = Mechanic.Crystals, MechanicCount = 5, Dark = true, Silent = true, Sky = C(0.02f, 0.02f, 0.07f), Ground = C(0.62f, 0.62f, 0.66f), FogNear = 30f, FogFar = 90f,
                Ambience = () => SoundSynth.Ambience("space", 0.004f, 55f), AmbienceVolume = 0.5f, ShipParts = 4,
                LaunchBefore = true, CreatureModel = "alien", PieceColor = C(0.4f, 0.9f, 1f), Piece = CrystalPiece,
                Scenery = (p, r, radius) =>
                {
                    Models.Props(p, r, 25, 4f, radius + 8f, new[] { "crater", "craterLarge" }, 3f, 6f);
                    Models.Props(p, r, 30, Clearing, radius + 4f, new[] { "rocks", "rocksTall", "rocksSmall", "meteorFull", "meteorHalf" }, 0.8f, 2.2f, null, true);
                    Models.Props(p, r, 3, 6f, radius, new[] { "satelliteDish" }, 2f, 2.5f);
                    Models.Props(p, r, 4, 5f, radius, new[] { "barrel" }, 0.8f, 0.9f);
                    Scatter(p, r, 120, 50f, 56f, (t, at, rnd) =>
                        LowPoly.Part(PrimitiveType.Sphere, t, at + Vector3.up * Range(rnd, 3f, 45f), Vector3.one * Range(rnd, 0.15f, 0.4f), Color.white));
                    LowPoly.Part(PrimitiveType.Sphere, p, new Vector3(-30f, 25f, -38f), Vector3.one * 12f, C(0.2f, 0.5f, 0.95f));
                },
                Creatures = new[]
                {
                    new Creature(C(0.4f, 0.9f, 0.4f), () => SoundSynth.Call("alien1", 900f, 600f, 0.4f, 0.15f, 2.4f)),
                    new Creature(C(0.7f, 0.4f, 0.9f), () => SoundSynth.Call("alien2", 500f, -300f, 0.35f, 0.12f, 2.2f, true)),
                    new Creature(C(1f, 0.5f, 0.75f), () => SoundSynth.Call("alien3", 1500f, 900f, 0.5f, 0.2f, 2.6f)),
                    new Creature(C(0.35f, 0.65f, 1f), () => SoundSynth.Call("alien4", 250f, 200f, 0.6f, 0.3f, 3f, true)),
                    new Creature(C(1f, 0.9f, 0.3f), () => SoundSynth.Call("alien5", 2000f, -1200f, 0.3f, 0.1f, 2f)),
                },
            },
            new Biome
            {
                Id = "deserto", Catch = 4, Mechanic = Mechanic.Heat, Silent = true, Blizzard = true, Sky = C(0.96f, 0.62f, 0.45f), Ground = C(0.78f, 0.40f, 0.25f), FogNear = 10f, FogFar = 40f,
                Ambience = () => SoundSynth.Ambience("desert", 0.06f), AmbienceVolume = 0.6f, ShipParts = 4,
                PieceColor = C(1f, 0.45f, 0.1f), Piece = FireStonePiece,
                Scenery = (p, r, radius) =>
                {
                    Scatter(p, r, 14, 5f, radius + 8f, (t, at, rnd) =>
                        LowPoly.Part(PrimitiveType.Sphere, t, at, new Vector3(Range(rnd, 6f, 12f), Range(rnd, 0.8f, 1.8f), Range(rnd, 6f, 12f)), C(0.84f, 0.46f, 0.3f)));
                    var red = new Color(0.75f, 0.35f, 0.22f, 0.6f);
                    Models.Props(p, r, 45, Clearing, radius + 2f, new[] { "cactus_short", "cactus_tall" }, 1.4f, 3f, null, true);
                    Models.Props(p, r, 30, Clearing, radius + 2f, new[] { "rock_largeA", "rock_largeB", "rock_largeC", "rock_largeD", "rock_largeE", "rock_largeF" }, 1.2f, 2.8f, red, true);
                    Models.Props(p, r, 20, Clearing, radius, new[] { "rock_smallA", "rock_smallB", "rock_tallA", "rock_tallB" }, 0.6f, 1.6f, red);
                    Models.Props(p, r, 8, 8f, radius, new[] { "tree_palm" }, 4f, 5.5f, null, true);
                },
                Creatures = new[]
                {
                    new Creature(C(0.8f, 0.65f, 0.4f), () => SoundSynth.Call("camel", 180f, 60f, 1f, 0.5f, 3f, true)),
                    new Creature(C(0.5f, 0.1f, 0.15f), () => SoundSynth.Call("scorpion", 3500f, 500f, 0.15f, 0.05f, 2f)),
                    new Creature(C(0.4f, 0.8f, 0.3f), () => SoundSynth.Call("lizard", 800f, -200f, 0.5f, 0.1f, 2.5f)),
                    new Creature(C(0.95f, 0.85f, 0.3f), () => SoundSynth.Call("snake", 5000f, 0f, 0.7f, 0.5f, 2.8f, true)),
                    new Creature(C(0.6f, 0.55f, 0.5f), () => SoundSynth.Call("coyote", 600f, 500f, 1.2f, 0.9f, 3.5f)),
                },
            },
            new Biome
            {
                Id = "doces", Catch = 5, Mechanic = Mechanic.Sequence, MechanicCount = 4, Dark = true, Silent = true, Blizzard = true, Sky = C(1f, 0.80f, 0.90f), Ground = C(0.75f, 0.95f, 0.85f), FogNear = 10f, FogFar = 40f,
                Ambience = () => SoundSynth.Ambience("candy", 0.02f, 330f), AmbienceVolume = 0.3f, ShipParts = 4,
                PieceColor = C(1f, 0.3f, 0.6f), Piece = CandyPiece,
                Scenery = (p, r, radius) =>
                {
                    Scatter(p, r, 50, Clearing, radius + 4f, (t, at, rnd) => Lollipop(t, at, rnd));
                    Scatter(p, r, 25, Clearing, radius + 2f, (t, at, rnd) => Cupcake(t, at, rnd));
                    Scatter(p, r, 60, Clearing, radius, (t, at, rnd) =>
                        LowPoly.Part(PrimitiveType.Sphere, t, at + Vector3.up * 0.15f, new Vector3(0.4f, 0.3f, 0.4f), Candy(rnd)));
                    Models.Props(p, r, 30, Clearing, radius + 4f, new[] { "tree_simple", "tree_blocks", "tree_plateau", "tree_cone" }, 3f, 5f, new Color(1f, 0.55f, 0.75f, 0.85f), true);
                    Models.Props(p, r, 20, Clearing, radius, new[] { "tree_simple", "tree_cone" }, 2f, 3.5f, new Color(0.55f, 0.9f, 0.75f, 0.85f), true);
                    Models.Props(p, r, 15, Clearing, radius, new[] { "mushroom_redTall", "mushroom_tanTall", "mushroom_redGroup" }, 1f, 2f, new Color(1f, 0.8f, 0.9f, 0.5f));
                },
                Creatures = new[]
                {
                    new Creature(C(1f, 0.5f, 0.7f), () => SoundSynth.Call("jelly1", 700f, 700f, 0.3f, 0.15f, 2f)),
                    new Creature(C(0.4f, 0.7f, 1f), () => SoundSynth.Call("jelly2", 1100f, -500f, 0.4f, 0.2f, 2.4f)),
                    new Creature(C(0.85f, 0.65f, 0.4f), () => SoundSynth.Call("biscuit", 400f, 100f, 0.5f, 0.1f, 2.2f, true)),
                    new Creature(C(1f, 0.85f, 0.95f), () => SoundSynth.Call("unicorn", 1800f, 800f, 0.6f, 0.3f, 3f)),
                    new Creature(C(0.9f, 0.2f, 0.2f), () => SoundSynth.Call("bean", 250f, 500f, 0.35f, 0.15f, 2.4f, true)),
                },
            },
        };

        // ---- Peças (cada mundo entrega uma) ----

        private static void GearPiece(Transform t)
        {
            var gold = C(1f, 0.82f, 0.15f);
            LowPoly.Part(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.3f, 0.04f, 0.3f), gold).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (var i = 0; i < 4; i++)
                LowPoly.Part(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.09f, 0.42f, 0.07f), gold).transform.localRotation = Quaternion.Euler(0f, 0f, 45f * i);
        }

        private static void BatteryPiece(Transform t)
        {
            LowPoly.Part(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), C(0.3f, 1f, 0.45f));
            LowPoly.Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.27f, 0f), new Vector3(0.1f, 0.05f, 0.1f), Color.white);
        }

        private static void AntennaPiece(Transform t)
        {
            LowPoly.Part(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.05f, 0.3f, 0.05f), C(0.8f, 0.8f, 0.85f));
            LowPoly.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.34f, 0f), Vector3.one * 0.14f, C(0.35f, 0.7f, 1f));
        }

        private static void WingPiece(Transform t)
        {
            LowPoly.Part(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.6f, 0.05f, 0.25f), C(1f, 0.35f, 0.3f)).transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
        }

        private static void CrystalPiece(Transform t)
        {
            LowPoly.Cone(t, new Vector3(0f, -0.2f, 0f), new Vector3(0.28f, 0.5f, 0.28f), C(0.4f, 0.9f, 1f));
            LowPoly.Cone(t, new Vector3(0f, 0.2f, 0f), new Vector3(0.28f, -0.4f, 0.28f), C(0.4f, 0.9f, 1f));
        }

        private static void FireStonePiece(Transform t)
        {
            LowPoly.Part(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.3f, 0.26f, 0.3f), C(1f, 0.45f, 0.1f));
            LowPoly.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.04f, 0f), Vector3.one * 0.16f, C(1f, 0.9f, 0.3f));
        }

        private static void CandyPiece(Transform t)
        {
            LowPoly.Part(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one * 0.22f, C(1f, 0.3f, 0.6f));
            LowPoly.Cone(t, new Vector3(0.17f, 0f, 0f), new Vector3(0.14f, 0.1f, 0.14f), C(1f, 0.85f, 0.2f)).transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            LowPoly.Cone(t, new Vector3(-0.17f, 0f, 0f), new Vector3(0.14f, 0.1f, 0.14f), C(1f, 0.85f, 0.2f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        // ---- Cenário ----

        private static void Pines(Transform parent, Vector3 spot, System.Random random, Color a, Color b, bool trunk)
        {
            var tree = new GameObject("Tree").transform;
            tree.SetParent(parent, false);
            tree.localPosition = spot;
            tree.localScale = Vector3.one * Range(random, 0.8f, 1.5f);
            LowPoly.Part(PrimitiveType.Cylinder, tree, new Vector3(0f, 0.6f, 0f), new Vector3(0.3f, 0.6f, 0.3f), Trunk).AddComponent<CapsuleCollider>();
            var leaves = random.Next(2) == 0 ? a : b;
            LowPoly.Cone(tree, new Vector3(0f, 1.0f, 0f), new Vector3(1.8f, 1.6f, 1.8f), leaves);
            LowPoly.Cone(tree, new Vector3(0f, 1.8f, 0f), new Vector3(1.3f, 1.4f, 1.3f), leaves);
        }

        private static void RoundTree(Transform parent, Vector3 spot, System.Random random)
        {
            var tree = new GameObject("Tree").transform;
            tree.SetParent(parent, false);
            tree.localPosition = spot;
            tree.localScale = Vector3.one * Range(random, 0.9f, 1.4f);
            LowPoly.Part(PrimitiveType.Cylinder, tree, new Vector3(0f, 0.7f, 0f), new Vector3(0.3f, 0.7f, 0.3f), Trunk).AddComponent<CapsuleCollider>();
            LowPoly.Part(PrimitiveType.Sphere, tree, new Vector3(0f, 1.9f, 0f), Vector3.one * 1.8f, random.Next(2) == 0 ? Pine : PineLight);
        }

        private static void Blob(Transform parent, Vector3 spot, System.Random random, Color a, Color b, float min, float max)
        {
            var size = Range(random, min, max);
            LowPoly.Part(PrimitiveType.Sphere, parent, spot + Vector3.up * size * 0.25f, new Vector3(size, size * 0.7f, size), random.Next(2) == 0 ? a : b);
        }

        private static void Snowman(Transform parent, Vector3 spot)
        {
            var white = Color.white;
            LowPoly.Part(PrimitiveType.Sphere, parent, spot + Vector3.up * 0.4f, Vector3.one * 0.8f, white);
            LowPoly.Part(PrimitiveType.Sphere, parent, spot + Vector3.up * 1.0f, Vector3.one * 0.6f, white);
            LowPoly.Part(PrimitiveType.Sphere, parent, spot + Vector3.up * 1.5f, Vector3.one * 0.45f, white);
            LowPoly.Cone(parent, spot + new Vector3(0f, 1.5f, 0.22f), new Vector3(0.08f, 0.25f, 0.08f), C(1f, 0.5f, 0.1f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private static void Cactus(Transform parent, Vector3 spot, System.Random random)
        {
            var green = C(0.25f, 0.5f, 0.25f);
            var height = Range(random, 0.8f, 1.8f);
            LowPoly.Part(PrimitiveType.Cylinder, parent, spot + Vector3.up * height * 0.5f, new Vector3(0.35f, height * 0.5f, 0.35f), green).AddComponent<CapsuleCollider>();
            LowPoly.Part(PrimitiveType.Cylinder, parent, spot + new Vector3(0.3f, height * 0.6f, 0f), new Vector3(0.16f, 0.3f, 0.16f), green);
            LowPoly.Part(PrimitiveType.Cylinder, parent, spot + new Vector3(-0.3f, height * 0.45f, 0f), new Vector3(0.16f, 0.25f, 0.16f), green);
        }

        private static Color Candy(System.Random random)
        {
            Color[] colors = { C(1f, 0.4f, 0.6f), C(1f, 0.85f, 0.2f), C(0.4f, 0.7f, 1f), C(0.6f, 0.9f, 0.4f), C(0.8f, 0.5f, 1f) };
            return colors[random.Next(colors.Length)];
        }

        private static void Lollipop(Transform parent, Vector3 spot, System.Random random)
        {
            var scale = Range(random, 0.8f, 1.5f);
            LowPoly.Part(PrimitiveType.Cylinder, parent, spot + Vector3.up * scale, new Vector3(0.08f, scale, 0.08f), Color.white).AddComponent<CapsuleCollider>();
            LowPoly.Part(PrimitiveType.Cylinder, parent, spot + Vector3.up * scale * 2.1f, new Vector3(0.9f * scale, 0.05f, 0.9f * scale), Candy(random))
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private static void Cupcake(Transform parent, Vector3 spot, System.Random random)
        {
            var scale = Range(random, 0.8f, 1.4f);
            LowPoly.Part(PrimitiveType.Cylinder, parent, spot + Vector3.up * 0.3f * scale, new Vector3(0.8f * scale, 0.3f * scale, 0.8f * scale), C(0.7f, 0.5f, 0.3f)).AddComponent<CapsuleCollider>();
            LowPoly.Part(PrimitiveType.Sphere, parent, spot + Vector3.up * 0.8f * scale, new Vector3(0.9f * scale, 0.6f * scale, 0.9f * scale), Candy(random));
        }
    }
}
