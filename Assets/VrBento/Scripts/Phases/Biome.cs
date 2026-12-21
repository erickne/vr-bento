using System;
using UnityEngine;

namespace VrBento
{
    /// <summary>Bicho escondido: cor e chamado. O formato do corpo é o mesmo em todos os mundos.</summary>
    public readonly struct Creature
    {
        public readonly Color Color;
        public readonly Func<AudioClip> Call;
        public Creature(Color color, Func<AudioClip> call) { Color = color; Call = call; }
    }

    /// <summary>
    /// Um mundo da história: cores, cenário, sons e a peça que se ganha. A mecânica é a mesma em
    /// todos (achar os bichos pelo som e pegar a peça); mundo novo é só uma entrada em <see cref="Biomes"/>.
    /// </summary>
    public sealed class Biome
    {
        public string Id;
        public Color Sky, Ground, PieceColor;
        public float FogNear = 8f, FogFar = 32f, Radius = 18f;
        public Func<AudioClip> Ambience;
        public float AmbienceVolume = 0.5f;
        /// <summary>Monta o cenário (parent, aleatório, raio da fase).</summary>
        public Action<Transform, System.Random, float> Scenery;
        public Creature[] Creatures;
        /// <summary>Modelo 3D dos bichos deste mundo (null = o corpo simples de bolinhas).</summary>
        public string CreatureModel;
        /// <summary>Desenha a peça que o bicho entrega.</summary>
        public Action<Transform> Piece;
        /// <summary>Peças da nave já montadas ao terminar este mundo (a nave é montada nos quatro primeiros).</summary>
        public int ShipParts;
        /// <summary>Se a nave decola para o espaço antes deste mundo.</summary>
        public bool LaunchBefore;

        // Desafios do mundo. Cada um se vence com uma ferramenta nas mãos (ver <see cref="Tools"/>).
        /// <summary>Escuro: só se enxerga bem de perto, a não ser com a lanterna.</summary>
        public bool Dark;
        /// <summary>Bichos mudos: só respondem quando se toca o sininho.</summary>
        public bool Silent;
        /// <summary>Nevasca ou tempestade: o radar some e a névoa fecha; a bússola aponta o caminho.</summary>
        public bool Blizzard;

        /// <summary>Missão do mundo: de coletar a repetir melodias, ou frio/calor com abrigos.</summary>
        public Mechanic Mechanic;
        public int MechanicCount;
        /// <summary>Borboletas fujonas a pegar com a rede, depois da missão (0 = sem rede neste mundo).</summary>
        public int Catch;

        public Tool[] Tools
        {
            get
            {
                var tools = new System.Collections.Generic.List<Tool>();
                if (Dark) tools.Add(Tool.Lanterna);
                if (Silent) tools.Add(Tool.Sino);
                if (Blizzard) tools.Add(Tool.Bussola);
                if (Catch > 0) tools.Add(Tool.Rede);
                return tools.ToArray();
            }
        }
    }

    /// <summary>Sorteio de lugares no mapa (mesma semente = mesmo mundo).</summary>
    public static class Placement
    {
        public const float Clearing = 3f;

        public static float Range(System.Random random, float min, float max) =>
            min + (float)random.NextDouble() * (max - min);

        public static Vector3 Spot(System.Random random, float minRadius, float maxRadius)
        {
            var angle = Range(random, 0f, Mathf.PI * 2f);
            // Raiz quadrada distribui por área, sem concentrar no centro.
            var distance = Mathf.Sqrt(Range(random, minRadius * minRadius, maxRadius * maxRadius));
            return new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
        }

        public static void Scatter(Transform parent, System.Random random, int count, float min, float max,
            Action<Transform, Vector3, System.Random> make)
        {
            for (var i = 0; i < count; i++) make(parent, Spot(random, min, max), random);
        }
    }
}
