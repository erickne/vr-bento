using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Gelo: a criança escorrega, acelerando e freando devagar (aderência baixa no motor).</summary>
    public sealed class Ice : SurfacePatch
    {
        private const float GripFactor = 0.1f;       // fração da aceleração normal no chão

        public override PatchLook Look => PatchLook.For("ice", new PatchLook.Spec
        {
            Core = new Color(0.7f, 0.9f, 0.99f), Deep = new Color(0.46f, 0.72f, 0.92f), Lip = new Color(0.9f, 0.97f, 1f),
            Band = new Color(0.94f, 0.98f, 1f, 0.62f), Cracks = 1f, Gloss = 1f, Frost = 1f, Speed = 1f,
            LipWidth = 0.3f, LipHeight = 0f, BandWidth = 0.6f,
        });
        protected override Color SlabColor => new Color(0.65f, 0.88f, 0.98f);

        protected override void Decorate(Params args)
        {
            // Riscos brancos de brilho, sempre nos mesmos lugares.
            var white = new Color(0.96f, 1f, 1f);
            for (var i = 0; i < 4; i++)
            {
                var flat = Inset(new Vector2((Mathf.Repeat(0.2f + i * 0.41f, 1f) - 0.5f) * Extent.x * 0.8f,
                    (Mathf.Repeat(0.6f + i * 0.29f, 1f) - 0.5f) * Extent.y * 0.8f), 0.6f);
                var at = new Vector3(flat.x, SurfaceY, flat.y);
                var streak = Art.Part(PrimitiveType.Cube, transform, at, new Vector3(0.9f, 0.02f, 0.1f), white);
                streak.transform.localRotation = Quaternion.Euler(0f, 30f + i * 40f, 0f);
            }
        }

        protected override void Tick(bool on)
        {
            if (on) Player.RequestTerrain(1f, 1f, GripFactor);
        }
    }
}
