using System;

namespace Bento.Core
{
    /// <summary>Quais modelos do Kenney cada tema usa para enfeitar o nível, e em que quantidade.</summary>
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
