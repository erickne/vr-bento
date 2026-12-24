using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os temas que vêm com o jogo, como dados. Os valores são os mesmos que antes ficavam espalhados em
    /// switch por nome (LevelTheme, ScenerySet, Art.Ground, Border, Ambient, Ambience, Music, LevelBuilder).
    /// "playground" é o tema de quem não diz tema nenhum (e de nome desconhecido).
    /// </summary>
    public static class BuiltinThemes
    {
        /// <summary>O tema usado quando o nome não existe.</summary>
        public const string Fallback = "playground";

        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        /// <summary>Todos os temas do jogo, numa ordem fixa (os biomas do cartão 44 na ordem do mapa).</summary>
        public static ThemeDef[] All() => new[]
        {
            Forest(), Cave(), Night(), Lake(), Mountain(), Dusk(),
            Desert(), Volcano(), Ice(), Swamp(), CloudIslands(), Playground(),
        };

        private static ThemeDef Forest() => new ThemeDef
        {
            Id = "forest",
            // Cartão 69: lateral de terra (o barranco parece chão), mata de muitas árvores e tons, paredão de pedra com musgo.
            Look = LevelTheme.WithHour(new LevelTheme { Top = C(0.38f, 0.66f, 0.28f), Side = C(0.46f, 0.36f, 0.24f), Water = C(0.30f, 0.60f, 0.70f), Sky = C(0.62f, 0.82f, 0.78f), Fog = C(0.62f, 0.82f, 0.78f) }, SkyHour.Day),
            Scenery = new ScenerySet
            {
                Trees = new[] { "tree_detailed", "tree_oak", "tree_fat", "tree_pineRoundA", "tree_tall", "tree_plateau", "tree_thin", "tree_oak_dark", "tree_detailed_dark", "tree_pineDefaultA", "tree_default", "tree_small" },
                Rocks = new[] { "rock_smallA", "rock_smallC", "stump_old", "stump_round", "rock_smallFlatA" },
                Small = new[] { "mushroom_red", "mushroom_tanGroup", "flower_redA", "flower_yellowB", "flower_purpleB", "grass_leafs", "plant_bush", "plant_bushSmall" },
                // Os modelos vêm verde-água; puxados para verdes diferentes (e um outono de vez em quando).
                TreeTints = new[] { new Color(0.32f, 0.62f, 0.20f, 0.45f), new Color(0.50f, 0.72f, 0.18f, 0.45f), new Color(0.14f, 0.42f, 0.18f, 0.45f), new Color(0.26f, 0.56f, 0.24f, 0.35f), new Color(0.88f, 0.58f, 0.18f, 0.45f), new Color(0.40f, 0.66f, 0.26f, 0.50f) },
                UnderTint = new Color(0.36f, 0.50f, 0.22f, 0.35f),
                Under = new[] { "plant_bushLargeTriangle", "plant_bushTriangle", "grass_leafsLarge", "plant_flatTall", "rock_tallG", "stump_oldTall", "log_stack", "tree_pineGroundA", "plant_bushSmall" },
                UnderFill = 0.75f, UnderSize = 1.8f,
                WallRock = C(0.56f, 0.52f, 0.44f),
                TreeSize = 3.8f, TreesPer100Cells = 12, RocksPer100Cells = 4, SmallPer100Cells = 14
            },
            Ground = new GroundStyle { Patches = 1f, Detail = 0.5f, Dark = new Color(0.72f, 0.84f, 0.62f), Light = new Color(1.16f, 1.10f, 0.78f) },
            Border = ForestBorder(),
            // folhas caindo devagar e pólen boiando
            Particles = new[] { "leaves", "pollen", "birds", "cloudshadows" },
            Ambience = "forest",
            Music = new[] { "forest" },
        };

        private static BorderStyle ForestBorder() => new BorderStyle { Low = C(0.36f, 0.64f, 0.32f), High = C(0.62f, 0.60f, 0.56f) };
        private static BorderStyle SnowBorder() => new BorderStyle { Low = C(0.48f, 0.55f, 0.66f), High = C(0.66f, 0.71f, 0.80f), Cap = C(0.96f, 0.98f, 1f), CapFrom = 0.55f };

        private static ThemeDef Cave() => new ThemeDef
        {
            Id = "cave",
            // Cartão 69: pedra cinza-castanha no lugar do roxo, que parecia nuvem.
            Look = LevelTheme.WithHour(new LevelTheme { Top = C(0.50f, 0.46f, 0.50f), Side = C(0.40f, 0.35f, 0.36f), Water = C(0.20f, 0.35f, 0.70f), Sky = C(0.08f, 0.07f, 0.16f), Fog = C(0.08f, 0.07f, 0.16f), FogStart = 26f, FogEnd = 80f, Dark = 0.45f }, SkyHour.Underground),
            Scenery = new ScenerySet
            {
                Rocks = new[] { "rock_largeA", "rock_largeC", "rock_tallA", "rocks", "stone_tallB", "rock_tallJ" },
                Small = new[] { "mushroom_redGroup", "mushroom_tanTall", "mushroom_red", "mushroom_tan" },
                RockTint = new Color(0.46f, 0.42f, 0.44f, 0.55f),
                UnderTint = new Color(0.46f, 0.42f, 0.44f, 0.55f),
                Under = new[] { "rock_tallG", "rock_tallH", "stone_tallC", "mushroom_tanGroup", "rock_smallFlatB" },
                UnderFill = 0.6f, UnderSize = 2.2f,
                WallRock = C(0.50f, 0.46f, 0.46f),
                RocksPer100Cells = 8, SmallPer100Cells = 14, Clouds = false
            },
            Ground = new GroundStyle { Detail = 0.45f, Hue = 0f, Soft = 1.5f },
            Border = new BorderStyle { Low = C(0.34f, 0.30f, 0.34f), High = C(0.22f, 0.20f, 0.26f), RockFrom = 0.3f, Extra = 22f, FadeToFog = true },
            // poeira brilhante subindo
            Particles = new[] { "motes", "cave-fireflies" },
            Ambience = "cave",
            Music = new[] { "cave" },
            // verde-escuro de gruta no lugar do azul do tema
            Water = LevelBuilder.CaveWater,
        };

        private static ThemeDef Night() => new ThemeDef
        {
            Id = "night",
            Look = LevelTheme.WithHour(new LevelTheme { Top = C(0.30f, 0.58f, 0.30f), Side = C(0.24f, 0.44f, 0.30f), Water = C(0.16f, 0.30f, 0.55f), Sky = C(0.05f, 0.07f, 0.18f), Fog = C(0.05f, 0.07f, 0.18f), FogStart = 18f, FogEnd = 60f, Dark = 0.85f }, SkyHour.Night),
            // Cartão 69: mata escura e variada, mato baixo e paredão de pedra (era o cenário do parquinho).
            Scenery = new ScenerySet
            {
                Trees = new[] { "tree_oak", "tree_default", "tree_simple", "tree_fat", "tree_detailed_dark", "tree_oak_dark", "tree_tall_dark", "tree_plateau_dark", "tree_pineRoundE" },
                Rocks = new[] { "rock_smallA", "rock_smallB" },
                Small = new[] { "flower_purpleA", "flower_redA", "flower_yellowA", "grass_large" },
                TreeTints = new[] { new Color(0.20f, 0.46f, 0.26f, 0.40f), new Color(0.12f, 0.34f, 0.22f, 0.45f), new Color(0.30f, 0.52f, 0.30f, 0.35f) },
                Under = new[] { "plant_bushLargeTriangle", "grass_leafsLarge", "plant_flatTall", "stump_roundDetailed", "mushroom_tanGroup" },
                UnderFill = 0.7f, UnderSize = 1.8f, UnderTint = new Color(0.22f, 0.42f, 0.26f, 0.40f),
                WallRock = C(0.40f, 0.42f, 0.46f),
            },
            Ground = new GroundStyle { Patches = 0.6f },
            Border = new BorderStyle { Low = C(0.13f, 0.27f, 0.17f), High = C(0.24f, 0.25f, 0.30f) },
            // vaga-lumes
            Particles = new[] { "fireflies" },
            Ambience = "night",
            Music = new[] { "night" },
        };

        private static ThemeDef Lake() => new ThemeDef
        {
            Id = "lake",
            Look = LevelTheme.WithHour(new LevelTheme { Top = C(0.85f, 0.80f, 0.55f), Side = C(0.60f, 0.50f, 0.35f), Water = C(0.25f, 0.60f, 0.90f), Sky = C(0.65f, 0.85f, 0.95f), Fog = C(0.65f, 0.85f, 0.95f) }, SkyHour.Morning),
            Scenery = new ScenerySet
            {
                Rocks = new[] { "rock_smallA", "rock_smallB", "rocksSmall" },
                Small = new[] { "plant_bushLarge", "plant_bushDetailed", "grass_large", "flower_yellowA" },
                RocksPer100Cells = 6, SmallPer100Cells = 14
            },
            Ground = new GroundStyle { Detail = 0.35f, Hue = 0f, Soft = 1.5f },
            Border = new BorderStyle { Low = C(0.86f, 0.76f, 0.52f), High = C(0.58f, 0.52f, 0.46f), RockFrom = -0.1f },
            // brilhos que piscam rente à água
            Particles = new[] { "glints", "ripples", "birds", "cloudshadows" },
            Ambience = "lake",
            Music = new[] { "lake" },
        };

        private static ThemeDef Mountain() => new ThemeDef
        {
            Id = "mountain",
            // Cartão 69: lateral de rocha, pinheiros de vários tamanhos, paredão de pedra cinza.
            Look = LevelTheme.WithHour(new LevelTheme { Top = C(0.95f, 0.97f, 1.00f), Side = C(0.52f, 0.54f, 0.60f), Water = C(0.55f, 0.75f, 0.95f), Sky = C(0.72f, 0.84f, 0.98f), Fog = C(0.80f, 0.88f, 0.98f) }, SkyHour.Cold),
            Scenery = new ScenerySet
            {
                Trees = new[] { "tree_pineTallA_detailed", "tree_pineTallB", "tree_pineTallC_detailed", "tree_pineTallD_detailed", "tree_pineDefaultB", "tree_pineRoundC", "tree_cone_dark", "tree_pineSmallA" },
                Rocks = new[] { "rock_largeB", "rock_largeD", "rock_tallB", "rocksTall", "stone_tallA", "rock_tallH" },
                Small = new[] { "rock_smallA", "grass_large", "rock_smallFlatA", "stone_smallA" },
TreeTints = new[] { new Color(0.16f, 0.40f, 0.30f, 0.35f), new Color(0.92f, 0.96f, 1f, 0.30f), new Color(0.10f, 0.30f, 0.26f, 0.40f), new Color(0.30f, 0.48f, 0.30f, 0.35f) },
                // Pedras do kit vêm laranja com topo verde: puxadas para o cinza-azulado de rocha de montanha.
                RockTint = new Color(0.58f, 0.60f, 0.66f, 0.65f), SmallTint = new Color(0.62f, 0.64f, 0.70f, 0.6f),
                UnderTint = new Color(0.60f, 0.62f, 0.68f, 0.6f),
                Under = new[] { "rock_smallFlatB", "rock_tallI", "stone_smallB", "tree_pineSmallC", "plant_bushSmall", "stone_largeA" },
                UnderFill = 0.7f, UnderSize = 1.8f,
                WallRock = C(0.60f, 0.62f, 0.68f),
                TreeSize = 4f, TreesPer100Cells = 8, RocksPer100Cells = 8, SmallPer100Cells = 6
            },
            Ground = new GroundStyle { Detail = 0.32f, Hue = 0f, Soft = 2f, Snow = 1f, Patches = 0.7f, Dark = new Color(0.80f, 0.84f, 0.92f), Light = new Color(1.04f, 1.04f, 1.02f) },
            Border = SnowBorder(),
            Particles = new[] { "snow", "birds", "cloudshadows" },
            Ambience = "mountain",
            Music = new[] { "mountain" },
        };

        // Entardecer: só céu e paredão próprios; o resto é o do parquinho, como sempre foi.
        private static ThemeDef Dusk() => new ThemeDef
        {
            Id = "dusk",
            Look = LevelTheme.WithHour(new LevelTheme { Top = C(0.50f, 0.66f, 0.34f), Side = C(0.52f, 0.38f, 0.30f), Water = C(0.40f, 0.45f, 0.75f), Sky = C(0.96f, 0.66f, 0.52f), Fog = C(0.96f, 0.66f, 0.52f), FogStart = 34f, FogEnd = 100f }, SkyHour.Dusk),
            Scenery = PlaygroundScenery(),
            Ground = new GroundStyle { Patches = 0.4f },
            Border = ForestBorder(),
            Ambience = "forest",
        };

        // Deserto: areia laranja-clara, meio-dia quente, céu quase sem nuvens e horizonte de poeira.
        private static ThemeDef Desert()
        {
            var t = LevelTheme.WithHour(new LevelTheme { Top = C(0.96f, 0.76f, 0.50f), Side = C(0.86f, 0.56f, 0.34f), Water = C(0.18f, 0.70f, 0.72f), Sky = C(0.99f, 0.88f, 0.68f), Fog = C(0.99f, 0.88f, 0.68f), FogStart = 45f, FogEnd = 120f }, SkyHour.Day);
            t.Zenith = C(0.26f, 0.56f, 0.94f);
            t.SunColor = C(1.00f, 0.96f, 0.74f);
            t.LightTint = C(1.08f, 1.00f, 0.88f);
            t.Clouds = 0.06f;
            t.WaterGlint = 0.55f;
            return new ThemeDef
            {
                Id = "desert",
                Look = t,
                Scenery = new ScenerySet
                {
                    Trees = new[] { "cactus_tall", "cactus_tall", "tree_palm" },
                    Rocks = new[] { "rock_tallA", "rock_largeE", "@bones", "cactus_short" },
                    Small = new[] { "@drybush", "@drybush", "rocksSmall" },
                    RockTint = new Color(0.92f, 0.56f, 0.32f, 0.7f), SmallTint = new Color(0.90f, 0.62f, 0.38f, 0.6f),
                    TreeSize = 3.2f, RockSize = 1.6f, SmallSize = 0.7f, TreesPer100Cells = 10, RocksPer100Cells = 5, SmallPer100Cells = 9
                },
                // areia lisa com dunas em manchas largas, mais escuras e mais claras
                Ground = new GroundStyle { Detail = 0.28f, Hue = 0f, Soft = 2.5f, Patches = 1f, Dark = new Color(0.84f, 0.74f, 0.66f), Light = new Color(1.10f, 1.05f, 0.92f) },
                Border = new BorderStyle { Low = C(0.86f, 0.52f, 0.26f), High = C(0.78f, 0.42f, 0.22f), Band = C(0.93f, 0.66f, 0.38f), Mesa = true },
                // areia soprada de lado, rente ao chão
                Particles = new[] { "sand", "dust-motes", "birds" },
                Ambience = "desert",
                Music = new[] { "desert" },
                OwnsWater = true,
            };
        }

        // Vulcão: rocha escura, lava que brilha, entardecer vermelho com fumaça.
        private static ThemeDef Volcano()
        {
            var t = LevelTheme.WithHour(new LevelTheme { Top = C(0.36f, 0.32f, 0.33f), Side = C(0.25f, 0.21f, 0.22f), Water = C(1.00f, 0.46f, 0.10f), Sky = C(0.70f, 0.34f, 0.26f), Fog = C(0.70f, 0.34f, 0.26f), FogStart = 28f, FogEnd = 95f }, SkyHour.Dusk);
            t.Zenith = C(0.24f, 0.10f, 0.14f);
            t.SunColor = C(1.00f, 0.52f, 0.26f);
            t.LightTint = C(1.16f, 0.90f, 0.80f);
            t.Clouds = 0.60f;
            t.CloudColor = C(0.42f, 0.34f, 0.34f);
            t.CloudShade = C(0.22f, 0.16f, 0.17f);
            t.WaterGlow = 1f;
            t.WaterFoam = C(1.00f, 0.86f, 0.30f);
            t.WaterWaves = 0.35f;
            t.WaterGlint = 0f;
            return new ThemeDef
            {
                Id = "volcano",
                Look = t,
                Scenery = new ScenerySet
                {
                    Trees = new[] { "@burnt", "@burnt", "rock_tallE" },
                    Rocks = new[] { "rock_largeA", "rock_largeC", "rock_tallB", "@crystal_hot" },
                    Small = new[] { "@crystal_hot", "rocksSmall", "rock_smallB" },
                    TreeTint = new Color(0.12f, 0.10f, 0.10f, 0.85f), RockTint = new Color(0.10f, 0.09f, 0.10f, 0.8f), SmallTint = new Color(0.14f, 0.11f, 0.11f, 0.8f),
                    TreeSize = 3.4f, RockSize = 1.5f, SmallSize = 0.8f, TreesPer100Cells = 8, RocksPer100Cells = 6, SmallPer100Cells = 8,
                    CloudTint = new Color(0.40f, 0.36f, 0.36f)
                },
                // rocha áspera com veios quentes
                Ground = new GroundStyle { Detail = 0.55f, Hue = 0f, Soft = 1f, Patches = 0.6f, Veins = 1f, Dark = new Color(0.78f, 0.74f, 0.76f), Light = new Color(1.10f, 1.00f, 0.98f) },
                Border = new BorderStyle { Low = C(0.16f, 0.13f, 0.13f), High = C(0.24f, 0.21f, 0.21f), Vein = C(1f, 0.48f, 0.10f), VeinChance = 0.1f },
                // fagulhas subindo, que piscam, e cinza caindo
                Particles = new[] { "sparks", "ash" },
                Ambience = "volcano",
                Music = new[] { "volcano" },
                OwnsWater = true,
            };
        }

        // Geleira: gelo azul-claro liso, céu frio e limpo.
        private static ThemeDef Ice()
        {
            var t = LevelTheme.WithHour(new LevelTheme { Top = C(0.70f, 0.88f, 1.00f), Side = C(0.40f, 0.64f, 0.90f), Water = C(0.14f, 0.46f, 0.80f), Sky = C(0.86f, 0.95f, 1.00f), Fog = C(0.86f, 0.95f, 1.00f), FogStart = 45f, FogEnd = 120f }, SkyHour.Cold);
            t.Zenith = C(0.16f, 0.40f, 0.90f);
            t.Clouds = 0.05f;
            t.LightTint = C(0.94f, 0.99f, 1.08f);
            t.WaterGlint = 0.7f;
            return new ThemeDef
            {
                Id = "ice",
                Look = t,
                Scenery = new ScenerySet
                {
                    Trees = new[] { "@snowpine", "@snowpine", "@igloo" },
                    Rocks = new[] { "@iceblock", "@iceblock", "rock_tallC", "@igloo" },
                    Small = new[] { "@crystal_ice", "@crystal_ice", "rock_smallA" },
                    RockTint = new Color(0.78f, 0.92f, 1.00f, 0.75f), SmallTint = new Color(0.80f, 0.92f, 1.00f, 0.7f),
                    TreeSize = 3.6f, RockSize = 1.5f, SmallSize = 0.7f, TreesPer100Cells = 9, RocksPer100Cells = 6, SmallPer100Cells = 8
                },
                // quase sem textura, brilhante; manchas azuis bem leves
                Ground = new GroundStyle { Detail = 0.16f, Hue = 0f, Soft = 3f, Snow = 0.4f, Gloss = 1f, Patches = 0.7f, Dark = new Color(0.86f, 0.94f, 1.04f), Light = new Color(1.06f, 1.04f, 1.00f) },
                Border = SnowBorder(),
                // flocos finos caindo de lado e brilhos de gelo que piscam
                Particles = new[] { "flakes", "glitter", "birds" },
                Ambience = "ice",
                Music = new[] { "ice" },
                OwnsWater = true,
            };
        }

        // Pântano: lama verde-escura, água verde opaca, névoa baixa e perto, céu nublado esverdeado.
        private static ThemeDef Swamp()
        {
            var t = LevelTheme.WithHour(new LevelTheme { Top = C(0.34f, 0.44f, 0.24f), Side = C(0.34f, 0.28f, 0.18f), Water = C(0.24f, 0.48f, 0.38f), Sky = C(0.58f, 0.66f, 0.50f), Fog = C(0.58f, 0.66f, 0.50f), FogStart = 12f, FogEnd = 48f }, SkyHour.Morning);
            t.Zenith = C(0.38f, 0.48f, 0.40f);
            t.SunColor = C(0.92f, 0.96f, 0.80f);
            t.LightTint = C(0.94f, 1.02f, 0.88f);
            t.Clouds = 0.85f;
            t.CloudColor = C(0.76f, 0.82f, 0.70f);
            t.CloudShade = C(0.52f, 0.58f, 0.48f);
            t.WaterWaves = 0.4f;
            t.WaterGlint = 0.1f;
            t.WaterFoam = C(0.66f, 0.80f, 0.52f);
            return new ThemeDef
            {
                Id = "swamp",
                Look = t,
                Scenery = new ScenerySet
                {
                    Trees = new[] { "@twisted", "@twisted", "@bigshroom" },
                    Rocks = new[] { "@bigshroom", "stump_oldTall", "log_large" },
                    Small = new[] { "@reeds", "@reeds", "mushroom_tanGroup", "mushroom_redGroup" },
                    Under = new[] { "plant_flatTall", "grass_leafsLarge", "stump_roundDetailed", "plant_bushLargeTriangle", "log", "@reeds", "mushroom_tanTall" },
                    UnderFill = 0.8f, UnderSize = 2f, UnderTint = new Color(0.30f, 0.38f, 0.20f, 0.45f),
                    WallRock = C(0.40f, 0.42f, 0.30f),
                    OnWater = new[] { "@lilypad" },
                    RockTint = new Color(0.36f, 0.42f, 0.24f, 0.4f),
                    TreeSize = 4.2f, RockSize = 1.8f, SmallSize = 0.8f, TreesPer100Cells = 11, RocksPer100Cells = 5, SmallPer100Cells = 12, WaterPer100Cells = 20,
                    CloudTint = new Color(0.82f, 0.88f, 0.78f)
                },
                // lama com poças mais escuras e partes secas
                Ground = new GroundStyle { Detail = 0.6f, Hue = 0.35f, Soft = 1f, Patches = 1f, Dark = new Color(0.66f, 0.78f, 0.66f), Light = new Color(1.14f, 1.06f, 0.82f) },
                Border = new BorderStyle { Low = C(0.22f, 0.20f, 0.13f), High = C(0.18f, 0.24f, 0.14f), Trees = true, Trunk = C(0.30f, 0.22f, 0.14f), Leaves = C(0.20f, 0.34f, 0.16f) },
                // vaga-lumes no meio da névoa e bolhas subindo da água
                Particles = new[] { "swamp-fireflies", "bubbles", "rain", "splashes" },
                Ambience = "swamp",
                Music = new[] { "swamp" },
                OwnsWater = true,
            };
        }

        // Ilhas nas nuvens: chão branco e rosado, manhã aberta, sol grande; embaixo é só céu.
        private static ThemeDef CloudIslands()
        {
            var t = LevelTheme.WithHour(new LevelTheme { Top = C(1.00f, 0.86f, 0.92f), Side = C(0.98f, 0.74f, 0.86f), Water = C(0.66f, 0.84f, 1.00f), Sky = C(0.78f, 0.88f, 1.00f), Fog = C(0.84f, 0.92f, 1.00f), FogStart = 50f, FogEnd = 130f }, SkyHour.Morning);
            t.Zenith = C(0.32f, 0.60f, 1.00f);
            t.SunColor = C(1.00f, 0.94f, 0.70f);
            t.SunScale = 2.6f;
            t.Clouds = 0.30f;
            t.CloudColor = C(1.00f, 0.96f, 0.98f);
            t.CloudShade = C(0.96f, 0.82f, 0.90f);
            return new ThemeDef
            {
                Id = "clouds",
                Look = t,
                Scenery = new ScenerySet
                {
                    Trees = new[] { "@balloon", "@balloon", "@balloon" },
                    Rocks = new[] { "@puff", "@puff" },
                    Small = new[] { "@star", "@puff", "flower_purpleA" },
                    TreeSize = 3f, RockSize = 1.6f, SmallSize = 0.7f, TreesPer100Cells = 7, RocksPer100Cells = 5, SmallPer100Cells = 7,
                    CloudTint = new Color(1f, 0.94f, 0.97f), CloudsBelow = true, Rainbow = true
                },
                // fofa e lisa, com manchas rosadas
                Ground = new GroundStyle { Detail = 0.14f, Hue = 0f, Soft = 3f, Snow = 1f, Patches = 0.8f, Dark = new Color(1.02f, 0.84f, 0.93f), Light = new Color(1.04f, 1.04f, 1.06f) },
                Border = new BorderStyle { Low = C(0.80f, 0.86f, 0.96f), High = C(0.98f, 0.98f, 1f), RockFrom = 0.25f, Puffy = true },
                // brilhinhos subindo devagar
                Particles = new[] { "sparkles", "birds" },
                Ambience = "clouds",
                Music = new[] { "clouds" },
                OwnsWater = true,
            };
        }

        private static ScenerySet PlaygroundScenery() => new ScenerySet
        {
            Trees = new[] { "tree_oak", "tree_default", "tree_simple", "tree_fat" },
            Rocks = new[] { "rock_smallA", "rock_smallB" },
            Small = new[] { "flower_purpleA", "flower_redA", "flower_yellowA", "grass_large" }
        };

        // Parquinho: o tema de quem não tem tema. Sem partículas; som e música da floresta.
        private static ThemeDef Playground() => new ThemeDef
        {
            Id = Fallback,
            Look = LevelTheme.WithHour(new LevelTheme { Top = C(0.55f, 0.82f, 0.38f), Side = C(0.55f, 0.38f, 0.24f), Water = C(0.35f, 0.70f, 0.95f), Sky = C(0.60f, 0.82f, 0.98f), Fog = C(0.60f, 0.82f, 0.98f) }, SkyHour.Day),
            Scenery = PlaygroundScenery(),
            Ground = new GroundStyle { Patches = 0.4f },
            Border = new BorderStyle { Low = C(0.50f, 0.50f, 0.52f), High = C(0.64f, 0.64f, 0.66f) },
            Ambience = "forest",
        };
    }
}
