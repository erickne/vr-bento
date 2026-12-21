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
