using System.Collections.Generic;
using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Base de todas as fases. A fase monta o próprio mundo a partir de uma semente
    /// (mesma semente = mesmo mundo em qualquer aparelho) e expõe o progresso.
    /// Uma fase nova é só uma subclasse registrada em GameBootstrap.
    /// </summary>
    public abstract class Phase : MonoBehaviour
    {
        public PhaseProgress Progress { get; private set; }

        /// <summary>O que ainda falta achar ou pegar; o radar do HUD lê esta lista.</summary>
        public IReadOnlyList<Transform> Targets => _targets;
        private readonly List<Transform> _targets = new List<Transform>();

        public void Track(Transform target) => _targets.Add(target);
        public void Untrack(Transform target) => _targets.Remove(target);

        /// <summary>Raio em metros que o jogador pode percorrer.</summary>
        public abstract float PlayRadius { get; }

        public void Build(int seed, Transform player)
        {
            var random = new System.Random(seed);
            Progress = new PhaseProgress(BuildWorld(random, player));
        }

        /// <returns>Quantidade de alvos a encontrar.</returns>
        protected abstract int BuildWorld(System.Random random, Transform player);
    }
}
