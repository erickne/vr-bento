using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Areia movediça: a criança anda a 40% da velocidade e não pula alto. Sai andando.</summary>
    public sealed class Quicksand : SlowPatch
    {
        private const float SpeedPercent = 0.4f;     // fração da velocidade
        private const float JumpPercent = 0.55f;     // fração da altura do pulo

        protected override float SpeedFactor => SpeedPercent;
        protected override float JumpFactor => JumpPercent;
        protected override Color SlabColor => new Color(0.78f, 0.52f, 0.2f);

        protected override void Decorate(Params args)
        {
            // Redemoinho: grãos claros que sobem e somem devagar.
            AddBubbles(Mathf.Max(3, Mathf.RoundToInt(Extent.x * Extent.y / 3f)), 0.45f, new Color(0.95f, 0.8f, 0.45f), 2.4f);
        }
    }
}
