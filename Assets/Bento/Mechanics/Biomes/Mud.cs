using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Lama do pântano: a criança anda a 55% da velocidade e afunda um tiquinho. Borbulha e faz "blup".</summary>
    public sealed class Mud : SlowPatch
    {
        private const float SpeedPercent = 0.55f;    // fração da velocidade
        private const float JumpPercent = 0.8f;      // fração da altura do pulo
        private const float SinkMeters = 0.18f;      // m que o boneco afunda no máximo
        private const float BloopSeconds = 1.8f;     // s entre dois "blup" com a criança perto
        private const float HearMeters = 8f;         // m até onde se ouve

        private static readonly Color MudTop = new Color(0.46f, 0.35f, 0.2f);
        private static readonly Color MudDeep = new Color(0.3f, 0.22f, 0.12f);
        private static readonly Color MudEdge = new Color(0.4f, 0.42f, 0.2f);
        private float _bloop;

        protected override float SpeedFactor => SpeedPercent;
        protected override float JumpFactor => JumpPercent;
        protected override float MaxSink => SinkMeters;
        protected override Color ChurnColor => new Color(0.38f, 0.28f, 0.16f);
        protected override Color SlabColor => new Color(0.36f, 0.27f, 0.14f);
        public override PatchLook Look => PatchLook.For("mud", new PatchLook.Spec
        {
            Core = new Color(0.44f, 0.33f, 0.19f), Deep = new Color(0.25f, 0.18f, 0.09f), Lip = new Color(0.31f, 0.23f, 0.12f),
            Band = new Color(0.2f, 0.16f, 0.07f, 0.5f), Boil = 0.7f, Gloss = 0.7f, Swirl = 0.15f, Speed = 0.7f,
            LipWidth = 0.38f, LipHeight = 0.05f, BandWidth = 0.6f,
        });
        protected override Material LiquidMaterial => BiomeArt.Liquid("mud", MudTop, MudDeep, MudEdge, 0f, 0.3f, 0.08f, 0.025f);

        protected override void Decorate(Params args)
        {
            AddBubbles(Mathf.Max(4, Mathf.RoundToInt(Extent.x * Extent.y / 2f)), 0.38f, new Color(0.58f, 0.5f, 0.3f), 1.6f);
            // Juncos e folhas boiando nas bordas: diz "pântano" mesmo de longe.
            var reed = new Color(0.42f, 0.5f, 0.22f);
            for (var i = 0; i < 4; i++)
            {
                // Na beirada, em quatro rumos tortos (o contorno é redondo: o canto do retângulo fica fora).
                var rim = OnRim(new Vector2(i % 2 == 0 ? -1f : 1f, (i < 2 ? -1f : 1f) * (0.6f + 0.25f * i)), 0.15f);
                var u = rim.x; var v = rim.y;
                for (var k = 0; k < 3; k++)
                {
                    var stem = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(u + k * 0.12f - 0.12f, 0.35f + k * 0.05f, v), new Vector3(0.05f, 0.35f + k * 0.08f, 0.05f), reed);
                    stem.transform.localRotation = Quaternion.Euler((k - 1) * 9f, 0f, (k - 1) * 12f);
                }
                Art.Part(PrimitiveType.Capsule, transform, new Vector3(u, 0.78f, v), new Vector3(0.1f, 0.14f, 0.1f), new Color(0.45f, 0.3f, 0.18f));
            }
        }

        protected override void Tick(bool on)
        {
            base.Tick(on);
            _bloop -= Time.deltaTime;
            if (_bloop > 0f || !PlayerWithin(HearMeters)) return;
            _bloop = BloopSeconds * (0.7f + 0.6f * Mathf.Repeat(Time.time * 0.29f, 1f));
            Game.Audio.Play(Cue.Bloop, transform.position, 0.3f);
        }
    }
}
