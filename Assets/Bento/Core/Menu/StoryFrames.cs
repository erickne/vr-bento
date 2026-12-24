using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os quadros que o StoryCard sabe desenhar, pelo nome. Uma historinha monta a abertura e o final dela
    /// escolhendo uma lista deles no story.json ("intro" e "ending"); sem lista vale a da nave do Bipe.
    /// </summary>
    public static class StoryFrames
    {
        /// <summary>A nave do Bipe cai e as quatro engrenagens voam para os mundos (abertura de sempre).</summary>
        public const string Crash = "crash";
        /// <summary>As engrenagens voltam, a nave consertada decola e chove confete (final de sempre).</summary>
        public const string Repair = "repair";
        /// <summary>A nave em pé no chão liga o motor e decola, com fumaça embaixo.</summary>
        public const string Liftoff = "liftoff";
        /// <summary>A nave voa deitada pelo céu estrelado, passando entre planetas.</summary>
        public const string Cruise = "cruise";
        /// <summary>O Bipe acena grande no chão enquanto chove confete.</summary>
        public const string Party = "party";

        /// <summary>Todos os nomes que existem.</summary>
        public static readonly string[] All = { Crash, Repair, Liftoff, Cruise, Party };

        /// <summary>Abertura de quem não diz nada: a da nave do Bipe.</summary>
        public static readonly string[] DefaultIntro = { Crash };
        /// <summary>Final de quem não diz nada: o da nave do Bipe.</summary>
        public static readonly string[] DefaultEnding = { Repair };

        /// <summary>Verdadeiro se o StoryCard sabe desenhar o quadro.</summary>
        public static bool Exists(string name) => Array.IndexOf(All, name) >= 0;

        /// <summary>Duração do quadro, em segundos.</summary>
        public static float Seconds(string name)
        {
            switch (name)
            {
                case Crash: return 9f;
                case Repair: return 8f;
                case Liftoff: return 4.6f;
                case Cruise: return 5f;
                case Party: return 3.5f;
                default: return 0f;
            }
        }

        /// <summary>
        /// Só os nomes conhecidos, na ordem dada (aviso no log para os outros). Lista vazia ou só de nomes
        /// desconhecidos devolve fallback.
        /// </summary>
        public static string[] Clean(string[] names, string[] fallback, string where = null)
        {
            if (names == null || names.Length == 0) return fallback;
            var kept = new List<string>();
            foreach (var n in names)
                if (Exists(n)) kept.Add(n);
                else Debug.LogWarning($"Bento: {where ?? "a historinha"} pede o quadro '{n}', que o StoryCard não sabe desenhar.");
            return kept.Count > 0 ? kept.ToArray() : fallback;
        }
    }
}
