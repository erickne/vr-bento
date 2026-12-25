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
        public override PatchLook Look => PatchLook.For("sticky", new PatchLook.Spec
        {
            Core = new Color(0.9f, 0.54f, 0.3f), Deep = new Color(0.66f, 0.33f, 0.16f), Lip = new Color(0.98f, 0.72f, 0.46f),
            Band = new Color(0.62f, 0.3f, 0.14f, 0.35f), Swirl = 0.45f, Gloss = 0.85f, Speed = 0.5f,
            LipWidth = 0.35f, LipHeight = 0.05f, BandWidth = 0.4f,
        });
        protected override Color SlabColor => new Color(0.86f, 0.5f, 0.32f);

        protected override void Decorate(Params args)
        {
            // Bolhas grandes e lentas de caramelo: poucas, para o chão ficar calmo.
            AddBubbles(Mathf.Max(2, Mathf.RoundToInt(Extent.x * Extent.y / 6f)), 0.5f, new Color(0.95f, 0.68f, 0.42f), 2.6f);
        }
    }
}
