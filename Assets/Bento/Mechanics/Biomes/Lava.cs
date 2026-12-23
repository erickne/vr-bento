using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Poça ou rio de lava que borbulha: encostar manda a criança de volta ao ponto seguro.</summary>
    public sealed class Lava : SurfacePatch
    {
        private const float RespawnCooldown = 1f;    // s sem repetir o respawn

        private float _cooldown;

        protected override Color SlabColor => new Color(1f, 0.32f, 0.04f);

        protected override void Decorate(Params args)
        {
            AddBubbles(Mathf.Max(4, Mathf.RoundToInt(Extent.x * Extent.y / 1.5f)), 0.6f, new Color(1f, 0.85f, 0.2f), 1.3f);
        }

        protected override void Tick(bool on)
        {
            _cooldown -= Time.deltaTime;
            if (!on || _cooldown > 0f) return;
            _cooldown = RespawnCooldown;
            Player.Respawn();
        }
    }
}
