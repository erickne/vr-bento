using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Fumaça de chaminé: bolinhas cinzas que sobem, crescem e voltam ao começo.</summary>
    public sealed class CastleSmoke : MonoBehaviour
    {
        private const int Puffs = 4;
        private const float RiseM = 3f;            // altura que cada bolinha sobe
        private const float CycleSeconds = 3.2f;   // tempo de uma bolinha subir
        private readonly Transform[] _puffs = new Transform[Puffs];

        /// <summary>Monta as bolinhas na cor dada.</summary>
        public void Build(Color color)
        {
            for (var i = 0; i < Puffs; i++)
                _puffs[i] = Art.Part(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * 0.4f, Color.Lerp(color, Color.white, i * 0.12f)).transform;
        }

        private void Update()
        {
            for (var i = 0; i < Puffs; i++)
            {
                if (_puffs[i] == null) continue;
                var k = Mathf.Repeat(Time.time / CycleSeconds + i / (float)Puffs, 1f);
                _puffs[i].localPosition = new Vector3(Mathf.Sin(k * 5f + i) * 0.3f, k * RiseM, k * 0.6f);
                _puffs[i].localScale = Vector3.one * Mathf.Lerp(0.35f, 1.1f, k) * (k > 0.85f ? (1f - k) / 0.15f : 1f);
            }
        }
    }
}
