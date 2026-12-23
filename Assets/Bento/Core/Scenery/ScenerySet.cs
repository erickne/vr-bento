using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Quais modelos cada tema usa para enfeitar o nível, e em que quantidade. Nome sem "@" é um modelo
    /// do Kenney; nome com "@" é um enfeite montado por código no SceneryBuilder (cacto, osso, iglu...).
    /// </summary>
    public sealed class ScenerySet
    {
        public string[] Trees = Array.Empty<string>();
        public string[] Rocks = Array.Empty<string>();
        /// <summary>Flores, cogumelos, grama e plantas baixas.</summary>
        public string[] Small = Array.Empty<string>();
        /// <summary>Maior dimensão de uma árvore, em metros.</summary>
        public float TreeSize = 3.2f;
        /// <summary>Maior dimensão de uma pedra, em metros.</summary>
        public float RockSize = 1.3f;
        /// <summary>Maior dimensão de uma flor ou cogumelo, em metros.</summary>
        public float SmallSize = 0.6f;
        public int TreesPer100Cells = 8;
        public int RocksPer100Cells = 4;
        public int SmallPer100Cells = 12;
        /// <summary>Se o tema tem céu aberto com nuvens.</summary>
        public bool Clouds = true;
        /// <summary>Mistura de cor dos modelos do Kenney por grupo (rgb = cor, a = quanto); null = cores originais.</summary>
        public Color? TreeTint, RockTint, SmallTint;
        /// <summary>Enfeites que boiam na água (vitória-régia), sem colisor.</summary>
        public string[] OnWater = Array.Empty<string>();
        public int WaterPer100Cells;
        /// <summary>Cor das nuvens do cenário (fumaça no vulcão).</summary>
        public Color CloudTint = Color.white;
        /// <summary>Nuvens também embaixo do chão: nas ilhas do céu o vazio é céu.</summary>
        public bool CloudsBelow;
        /// <summary>Arco-íris grande ao fundo.</summary>
        public bool Rainbow;

        /// <summary>Conjunto do tema; nome desconhecido vira "playground".</summary>
        public static ScenerySet For(string theme)
        {
            switch ((theme ?? "").ToLowerInvariant())
            {
                case "forest":
                    return new ScenerySet
                    {
                        Trees = new[] { "tree_fat", "tree_oak", "tree_pineRoundA", "tree_default" },
                        Rocks = new[] { "rock_smallA", "rock_smallB", "stump_old" },
                        Small = new[] { "mushroom_red", "mushroom_tan", "flower_redA", "grass_large", "plant_bush" },
                        TreeSize = 3.8f, TreesPer100Cells = 12, RocksPer100Cells = 4, SmallPer100Cells = 14
                    };
                case "cave":
                    return new ScenerySet
                    {
                        Rocks = new[] { "rock_largeA", "rock_largeC", "rock_tallA", "rocks" },
                        Small = new[] { "mushroom_redGroup", "mushroom_tanTall", "mushroom_red", "mushroom_tan" },
                        RocksPer100Cells = 8, SmallPer100Cells = 14, Clouds = false
                    };
                case "lake":
                    return new ScenerySet
                    {
                        Rocks = new[] { "rock_smallA", "rock_smallB", "rocksSmall" },
                        Small = new[] { "plant_bushLarge", "plant_bushDetailed", "grass_large", "flower_yellowA" },
                        RocksPer100Cells = 6, SmallPer100Cells = 14
                    };
                case "mountain":
                    return new ScenerySet
                    {
                        Trees = new[] { "tree_pineTallA", "tree_pineTallB", "tree_cone" },
                        Rocks = new[] { "rock_largeB", "rock_largeD", "rock_tallB", "rocksTall" },
                        Small = new[] { "rock_smallA", "grass_large" },
                        TreeSize = 4f, TreesPer100Cells = 8, RocksPer100Cells = 8, SmallPer100Cells = 6
                    };
                case "desert":
                    return new ScenerySet
                    {
                        Trees = new[] { "cactus_tall", "cactus_tall", "tree_palm" },
                        Rocks = new[] { "rock_tallA", "rock_largeE", "@bones", "cactus_short" },
                        Small = new[] { "@drybush", "@drybush", "rocksSmall" },
                        RockTint = new Color(0.92f, 0.56f, 0.32f, 0.7f), SmallTint = new Color(0.90f, 0.62f, 0.38f, 0.6f),
                        TreeSize = 3.2f, RockSize = 1.6f, SmallSize = 0.7f, TreesPer100Cells = 10, RocksPer100Cells = 5, SmallPer100Cells = 9
                    };
                case "volcano":
                    return new ScenerySet
                    {
                        Trees = new[] { "@burnt", "@burnt", "rock_tallE" },
                        Rocks = new[] { "rock_largeA", "rock_largeC", "rock_tallB", "@crystal_hot" },
                        Small = new[] { "@crystal_hot", "rocksSmall", "rock_smallB" },
                        TreeTint = new Color(0.12f, 0.10f, 0.10f, 0.85f), RockTint = new Color(0.10f, 0.09f, 0.10f, 0.8f), SmallTint = new Color(0.14f, 0.11f, 0.11f, 0.8f),
                        TreeSize = 3.4f, RockSize = 1.5f, SmallSize = 0.8f, TreesPer100Cells = 8, RocksPer100Cells = 6, SmallPer100Cells = 8,
                        CloudTint = new Color(0.40f, 0.36f, 0.36f)
                    };
                case "ice":
                    return new ScenerySet
                    {
                        Trees = new[] { "@snowpine", "@snowpine", "@igloo" },
                        Rocks = new[] { "@iceblock", "@iceblock", "rock_tallC", "@igloo" },
                        Small = new[] { "@crystal_ice", "@crystal_ice", "rock_smallA" },
                        RockTint = new Color(0.78f, 0.92f, 1.00f, 0.75f), SmallTint = new Color(0.80f, 0.92f, 1.00f, 0.7f),
                        TreeSize = 3.6f, RockSize = 1.5f, SmallSize = 0.7f, TreesPer100Cells = 9, RocksPer100Cells = 6, SmallPer100Cells = 8
                    };
                case "swamp":
                    return new ScenerySet
                    {
                        Trees = new[] { "@twisted", "@twisted", "@bigshroom" },
                        Rocks = new[] { "@bigshroom", "stump_old", "log" },
                        Small = new[] { "@reeds", "@reeds", "mushroom_tanTall", "mushroom_redGroup" },
                        OnWater = new[] { "@lilypad" },
                        RockTint = new Color(0.36f, 0.42f, 0.24f, 0.4f),
                        TreeSize = 4.2f, RockSize = 1.8f, SmallSize = 0.8f, TreesPer100Cells = 11, RocksPer100Cells = 5, SmallPer100Cells = 12, WaterPer100Cells = 20,
                        CloudTint = new Color(0.82f, 0.88f, 0.78f)
                    };
                case "clouds":
                    return new ScenerySet
                    {
                        Trees = new[] { "@balloon", "@balloon", "@balloon" },
                        Rocks = new[] { "@puff", "@puff" },
                        Small = new[] { "@star", "@puff", "flower_purpleA" },
                        TreeSize = 3f, RockSize = 1.6f, SmallSize = 0.7f, TreesPer100Cells = 7, RocksPer100Cells = 5, SmallPer100Cells = 7,
                        CloudTint = new Color(1f, 0.94f, 0.97f), CloudsBelow = true, Rainbow = true
                    };
                default:
                    return new ScenerySet
                    {
                        Trees = new[] { "tree_oak", "tree_default", "tree_simple", "tree_fat" },
                        Rocks = new[] { "rock_smallA", "rock_smallB" },
                        Small = new[] { "flower_purpleA", "flower_redA", "flower_yellowA", "grass_large" }
                    };
            }
        }
    }
}
