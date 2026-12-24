using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Nomes dos lugares do boneco onde um item se encaixa.</summary>
    public static class CosmeticSlot
    {
        public const string Head = "head";
        public const string Back = "back";
        public const string Feet = "feet";
        public const string Body = "body";
        public const string Trail = "trail";
        /// <summary>Todos os slots, na ordem das abas.</summary>
        public static readonly string[] All = { Head, Back, Feet, Body, Trail };
    }

    /// <summary>Nomes dos mundos onde os itens ficam escondidos.</summary>
    public static class CosmeticWorld
    {
        public const string Forest = "floresta";
        public const string Cave = "caverna";
        public const string Lake = "lago";
        public const string Mountain = "montanha";
        public const string Desert = "deserto";
        public const string Volcano = "vulcao";
        public const string Ice = "gelo";
        public const string Swamp = "pantano";
        public const string Clouds = "nuvens";
        /// <summary>Todos os mundos da nave do Bipe, na ordem dos contadores.</summary>
        public static readonly string[] All = { Forest, Cave, Lake, Mountain, Desert, Volcano, Ice, Swamp, Clouds };
        // Viagem ao espaço: os três mundos dela têm itens próprios (CosmeticCatalog.ForStory).
        public const string Moon = "lua";
        public const string Mars = "marte";
        public const string Candy = "doces";
        /// <summary>Os mundos da Viagem ao espaço, na ordem dos contadores.</summary>
        public static readonly string[] Space = { Moon, Mars, Candy };
    }

    /// <summary>Um item de personalização: onde encaixa, de que mundo vem e como se desenha.</summary>
    public sealed class Cosmetic
    {
        /// <summary>Identificador único, usado no inventário e nas fases.</summary>
        public readonly string Id;
        /// <summary>Um de <see cref="CosmeticSlot"/>.</summary>
        public readonly string Slot;
        /// <summary>Um de <see cref="CosmeticWorld"/>.</summary>
        public readonly string World;
        /// <summary>Monta as peças como filhas do ponto de encaixe (null para itens só de cor).</summary>
        public readonly Action<Transform> Build;
        /// <summary>Cor do macacão (só no slot body).</summary>
        public readonly Color Main;
        /// <summary>Cor do acabamento (só no slot body).</summary>
        public readonly Color Accent;

        public Cosmetic(string id, string slot, string world, Action<Transform> build, Color main = default, Color accent = default)
        {
            Id = id; Slot = slot; World = world; Build = build; Main = main; Accent = accent;
        }
    }
}
