using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Qual mini game fecha qual fase (historinha nave-do-bipe): só no Fácil, nunca na primeira fase, cada um no máximo
    /// três vezes e nunca em fases seguidas. Os ids de fase só existem nesta historinha.
    /// </summary>
    public static class MiniGameBook
    {
        /// <summary>Fases que terminam com o Laço de Bolhas.</summary>
        public static readonly string[] Bubbles = { "pantano-2", "floresta-5", "lago-7" };
        /// <summary>Fases que terminam com os Pares da Nave.</summary>
        public static readonly string[] Pairs = { "pantano-1", "gelo-3", "floresta-6" };

        /// <summary>Abre o mini game desta fase, ou devolve null se ela não tem (ou o perfil não está no Fácil).</summary>
        public static MiniGame Open(string level, DifficultyLevel difficulty, GameContext game, Transform parent, float volume, Action done)
        {
            if (difficulty != DifficultyLevel.Easy) return null;
            if (Array.IndexOf(Bubbles, level) >= 0) return MiniGame.Open<BubbleMiniGame>(game, parent, volume, done);
            if (Array.IndexOf(Pairs, level) >= 0) return MiniGame.Open<PairsMiniGame>(game, parent, volume, done);
            return null;
        }
    }
}
