using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Areia movediça: a criança anda a 40% da velocidade, afunda devagar e sai andando ou pulando.</summary>
    public sealed class Quicksand : SlowPatch
    {
        private const float SpeedPercent = 0.4f;     // fração da velocidade
        private const float JumpPercent = 0.55f;     // fração da altura do pulo
        private const float SinkMeters = 0.45f;      // m que o boneco afunda no máximo

        private static readonly Color Sand = new Color(0.86f, 0.62f, 0.3f);
        private static readonly Color SandDeep = new Color(0.66f, 0.43f, 0.18f);
        private static readonly Color SandEdge = new Color(0.94f, 0.8f, 0.52f);


        protected override float SpeedFactor => SpeedPercent;
        protected override float JumpFactor => JumpPercent;
        protected override float MaxSink => SinkMeters;
        protected override Color ChurnColor => SandEdge;
        protected override Color SlabColor => new Color(0.78f, 0.52f, 0.2f);
        public override PatchLook Look => PatchLook.For("quicksand", new PatchLook.Spec
        {
            Core = new Color(0.86f, 0.62f, 0.32f), Deep = new Color(0.5f, 0.32f, 0.14f), Lip = new Color(0.6f, 0.4f, 0.19f),
            Band = new Color(0.46f, 0.3f, 0.14f, 0.42f), Swirl = 1f, Boil = 0.25f, Gloss = 0.12f, Speed = 1f,
            LipWidth = 0.4f, LipHeight = 0.06f, BandWidth = 0.55f,
        });
        protected override Material LiquidMaterial => BiomeArt.Liquid("quicksand", Sand, SandDeep, SandEdge, 0f, 0.25f, 0f, 0.02f);

        protected override void Decorate(Params args)
        {
            AddBubbles(Mathf.Max(3, Mathf.RoundToInt(Extent.x * Extent.y / 4f)), 0.35f, SandEdge, 2.4f);
            // O funil que gira e a beirada molhada vêm do sombreador (PatchLook): nada de disco redondo por cima.
        }

    }
}
