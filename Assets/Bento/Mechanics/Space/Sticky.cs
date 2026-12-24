using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Chão de caramelo que gruda: a criança anda devagar e o pulo sai baixo. Sai-se andando.</summary>
    public sealed class Sticky : SlowPatch
    {
        private const float SpeedPercent = 0.4f;     // fração da velocidade
        private const float JumpPercent = 0.45f;     // fração da altura do pulo

        protected override float SpeedFactor => SpeedPercent;
        protected override float JumpFactor => JumpPercent;
        protected override Color SlabColor => new Color(0.86f, 0.5f, 0.32f);

        protected override void Decorate(Params args)
        {
            // Bolhas grandes e lentas de caramelo: poucas, para o chão ficar calmo.
            AddBubbles(Mathf.Max(2, Mathf.RoundToInt(Extent.x * Extent.y / 6f)), 0.5f, new Color(0.95f, 0.68f, 0.42f), 2.6f);
        }
    }
}
