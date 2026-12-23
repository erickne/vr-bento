using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Lama do pântano: a criança anda a 55% da velocidade. Borbulha.</summary>
    public sealed class Mud : SlowPatch
    {
        private const float SpeedPercent = 0.55f;    // fração da velocidade
        private const float JumpPercent = 0.8f;      // fração da altura do pulo

        protected override float SpeedFactor => SpeedPercent;
        protected override float JumpFactor => JumpPercent;
        protected override Color SlabColor => new Color(0.36f, 0.27f, 0.14f);

        protected override void Decorate(Params args)
        {
            AddBubbles(Mathf.Max(4, Mathf.RoundToInt(Extent.x * Extent.y / 2f)), 0.38f, new Color(0.55f, 0.5f, 0.2f), 1.6f);
        }
    }
}
