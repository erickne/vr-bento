using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Lista dos bichos vivos do nível. Vive na raiz do nível, então some junto com ele.</summary>
    public sealed class CreatureIndex : MonoBehaviour
    {
        private readonly List<Creature> _all = new List<Creature>();

        public IReadOnlyList<Creature> All => _all;

        /// <summary>Acha (ou cria) o índice na raiz do nível. Null se a partida ainda não tem nível.</summary>
        public static CreatureIndex For(GameContext game)
        {
            var root = game?.LevelRoot;
            if (root == null) return null;
            var index = root.GetComponent<CreatureIndex>();
            return index != null ? index : root.gameObject.AddComponent<CreatureIndex>();
        }

        public void Add(Creature creature)
        {
            if (!_all.Contains(creature)) _all.Add(creature);
        }

        public void Remove(Creature creature) => _all.Remove(creature);
    }
}
