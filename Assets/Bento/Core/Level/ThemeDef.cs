using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Um tema de nível como dado: céu e cores, cenário, textura do chão, paredão da borda, partículas, som e músicas.
    /// Os temas do jogo nascem em BuiltinThemes; uma historinha pode trazer outros em themes.json.
    /// </summary>
    public sealed class ThemeDef
    {
        /// <summary>Nome usado no campo "theme" dos níveis (minúsculo).</summary>
        public string Id;
        /// <summary>Cores de chão, parede e água, céu, luz e neblina.</summary>
        public LevelTheme Look = new LevelTheme();
        /// <summary>Árvores, pedras e plantas do enfeite, com pesos e tamanhos.</summary>
        public ScenerySet Scenery = new ScenerySet();
        /// <summary>Como a textura do chão aparece.</summary>
        public GroundStyle Ground = new GroundStyle();
        /// <summary>Visual do paredão em volta da fase.</summary>
        public BorderStyle Border = new BorderStyle();
        /// <summary>Camadas de partículas de ambiente, pelos nomes de Ambient.Layers.</summary>
        public string[] Particles = Array.Empty<string>();
        /// <summary>Som de fundo, um dos nomes de Ambience.Sounds.</summary>
        public string Ambience = "forest";
        /// <summary>Pastas de Resources/Music tocadas em sequência; vazio cai na música da floresta.</summary>
        public string[] Music = Array.Empty<string>();
        /// <summary>Cor da água no material, quando não é a cor de água do Look (caverna: verde de gruta).</summary>
        public Color? Water;
        /// <summary>O material da água segue o jeito deste tema (brilho, ondas, espuma). Falso: água comum.</summary>
        public bool OwnsWater;
    }

    /// <summary>Ajuste da textura do chão de um tema (força, cor, desfoque, manchas, neve, brilho e veios).</summary>
    public sealed class GroundStyle
    {
        /// <summary>Força da textura, de 0 a 1.</summary>
        public float Detail = 0.8f;
        /// <summary>Quanto da cor da textura fica, de 0 a 1.</summary>
        public float Hue = 1f;
        /// <summary>Desfoque da textura (nível de mip).</summary>
        public float Soft;
        public float Patches, Snow, Gloss, Veins;
        /// <summary>Tons das manchas; null fica com o padrão do shader (grama funda e grama seca).</summary>
        public Color? Dark, Light;

        /// <summary>Cópia rasa, para quem quiser mudar sem mexer no tema.</summary>
        public GroundStyle Clone() => (GroundStyle)MemberwiseClone();
    }

    /// <summary>Visual do paredão da borda: cores de baixo e de cima, neve, veios, mesas, nuvens e árvores.</summary>
    public sealed class BorderStyle
    {
        public Color Low, High;
        /// <summary>Neve ou topo: triângulos altos e virados para cima.</summary>
        public Color? Cap;
        /// <summary>Fração da altura onde a neve começa.</summary>
        public float CapFrom = 0.72f;
        /// <summary>Fração da altura onde Low vira High.</summary>
        public float RockFrom = 0.45f;
        /// <summary>Veios (lava).</summary>
        public Color? Vein;
        /// <summary>Fração dos triângulos com veio.</summary>
        public float VeinChance;
        /// <summary>Topos chatos em grupos e faixas de cor.</summary>
        public bool Mesa;
        /// <summary>Segunda cor das faixas da mesa.</summary>
        public Color Band;
        /// <summary>Nuvens: bolas fofas por cima.</summary>
        public bool Puffy;
        /// <summary>Pântano: troncos grossos e copas.</summary>
        public bool Trees;
        public Color Trunk, Leaves;
        /// <summary>Altura a mais, em metros (caverna: até sumir no teto).</summary>
        public float Extra;
        /// <summary>O alto some na cor da neblina.</summary>
        public bool FadeToFog;

        /// <summary>Cópia rasa.</summary>
        public BorderStyle Clone() => (BorderStyle)MemberwiseClone();
    }
}
