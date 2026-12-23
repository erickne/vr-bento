using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Mancha que deixa a criança lenta e com pulo baixo (areia movediça, lama). Sai-se andando.</summary>
    public abstract class SlowPatch : SurfacePatch
    {
        /// <summary>Fração da velocidade normal em cima da mancha.</summary>
        protected abstract float SpeedFactor { get; }
        /// <summary>Fração da altura normal do pulo em cima da mancha.</summary>
        protected abstract float JumpFactor { get; }

        protected override void Tick(bool on)
        {
            if (on) Player.RequestTerrain(SpeedFactor, JumpFactor, 1f);
        }
    }
}
