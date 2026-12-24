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

        /// <summary>Conjunto do tema (vem do ThemeRegistry); nome desconhecido vira "playground". Cada chamada é uma cópia.</summary>
        public static ScenerySet For(string theme) => ThemeRegistry.Get(theme).Scenery.Clone();

        /// <summary>Cópia com listas próprias, para quem quiser mudar sem estragar o tema registrado.</summary>
        public ScenerySet Clone()
        {
            var copy = (ScenerySet)MemberwiseClone();
            copy.Trees = (string[])Trees.Clone();
            copy.Rocks = (string[])Rocks.Clone();
            copy.Small = (string[])Small.Clone();
            copy.OnWater = (string[])OnWater.Clone();
            return copy;
        }
    }
}
