using UnityEngine;

namespace Bento.Core
{
    /// <summary>Formas de cabeça que o boneco sabe montar.</summary>
    public static class HeadShape
    {
        /// <summary>Bola (o capacete de sempre).</summary>
        public const string Round = "round";
        /// <summary>Caixa.</summary>
        public const string Square = "square";
        /// <summary>Cápsula comprida.</summary>
        public const string Tall = "tall";
        public static readonly string[] All = { Round, Square, Tall };

        /// <summary>Verdadeiro se o nome é uma das formas.</summary>
        public static bool Exists(string name) => System.Array.IndexOf(All, name) >= 0;
    }

    /// <summary>Um personagem jogável: cores do macacão, do detalhe e do visor, forma da cabeça e tamanho.</summary>
    public sealed class CharacterDef
    {
        public string Id;
        /// <summary>Cor do macacão.</summary>
        public Color Main;
        /// <summary>Cor do detalhe (mochila).</summary>
        public Color Accent;
        /// <summary>Cor do visor do capacete.</summary>
        public Color Visor = PlayerAvatar.DefaultVisor;
        /// <summary>Uma das formas de HeadShape.</summary>
        public string Head = HeadShape.Round;
        /// <summary>Tamanho do boneco, em vezes o normal (só o desenho; o corpo que colide não muda).</summary>
        public float Scale = 1f;
        /// <summary>
        /// Veste a criança dentro das fases. Os robôs de sempre só colorem os pedestais da abertura:
        /// nas fases a criança usa o macacão azul clássico, como antes.
        /// </summary>
        public bool InGame = true;
        /// <summary>
        /// Macacão inteiro na cor do corpo (barriga, quadril, mangas e calças grossas). Os personagens de story.json
        /// usam; os robôs de sempre não, para continuarem com a cara de antes.
        /// </summary>
        public bool FullSuit;
    }
}
