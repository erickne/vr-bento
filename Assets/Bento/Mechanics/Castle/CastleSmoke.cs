using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Fumaça de chaminé do castelo e da fábrica: nuvens fofas do kit de efeitos que sobem e vão com o vento.</summary>
    public sealed class CastleSmoke : MonoBehaviour
    {
        private const float Scale = 1.5f;      // chaminé de castelo é mais larga que a da casinha
        private const float Strength = 1f;     // nuvens por segundo, relativo ao padrão do kit

        /// <summary>Liga a fumaça na cor dada.</summary>
        public void Build(Color color) => Fx.Smoke(transform, Vector3.zero, color, Scale, Strength);
    }
}
