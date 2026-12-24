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
        private const float SwirlTurnsPerSecond = 0.08f; // voltas por segundo do redemoinho
        private const int SwirlArms = 3;             // braços do redemoinho
        private const int GrainsPerArm = 7;          // grãos em cada braço

        private static readonly Color Sand = new Color(0.86f, 0.62f, 0.3f);
        private static readonly Color SandDeep = new Color(0.66f, 0.43f, 0.18f);
        private static readonly Color SandEdge = new Color(0.94f, 0.8f, 0.52f);

        private Transform _swirl;
        private Transform[] _grains;

        protected override float SpeedFactor => SpeedPercent;
        protected override float JumpFactor => JumpPercent;
        protected override float MaxSink => SinkMeters;
        protected override Color ChurnColor => SandEdge;
        protected override Color SlabColor => new Color(0.78f, 0.52f, 0.2f);
        protected override Material LiquidMaterial => BiomeArt.Liquid("quicksand", Sand, SandDeep, SandEdge, 0f, 0.25f, 0f, 0.02f);

        protected override void Decorate(Params args)
        {
            AddBubbles(Mathf.Max(3, Mathf.RoundToInt(Extent.x * Extent.y / 4f)), 0.35f, SandEdge, 2.4f);
            // Funil: discos cada vez mais escuros para o meio (lê como buraco que puxa) e grãos claros
            // escorregando em espiral para dentro.
            _swirl = new GameObject("Swirl").transform;
            _swirl.SetParent(transform, false);
            _swirl.localPosition = new Vector3(0f, SlabTop + 0.012f, 0f);
            var radius = Mathf.Min(Extent.x, Extent.y) * 0.45f;
            _swirl.localScale = new Vector3(radius, 1f, radius);
            for (var i = 0; i < 4; i++)
            {
                var r = 2f * (1f - i * 0.22f);
                Art.Part(PrimitiveType.Cylinder, _swirl, new Vector3(0f, i * 0.004f, 0f), new Vector3(r, 0.004f, r),
                    Color.Lerp(new Color(0.8f, 0.56f, 0.26f), new Color(0.52f, 0.33f, 0.14f), i / 3f));
            }
            _grains = new Transform[SwirlArms * GrainsPerArm];
            for (var i = 0; i < _grains.Length; i++)
                _grains[i] = Art.Part(PrimitiveType.Sphere, _swirl, Vector3.zero, Vector3.one * 0.05f, i % 3 == 0 ? SandEdge : new Color(0.92f, 0.72f, 0.42f)).transform;
            BiomeArt.NoShadow(_swirl.gameObject);
        }

        protected override void Tick(bool on)
        {
            base.Tick(on);
            if (_swirl == null) return;
            _swirl.localRotation = Quaternion.Euler(0f, -Time.time * SwirlTurnsPerSecond * 360f, 0f);
            for (var arm = 0; arm < SwirlArms; arm++)
                for (var k = 0; k < GrainsPerArm; k++)
                {
                    // Cada grão anda pelo braço em espiral, de fora para dentro, e recomeça na borda.
                    var f = Mathf.Repeat(k / (float)GrainsPerArm + Time.time * 0.12f, 1f);
                    var r = 1f - f * 0.85f;
                    var a = arm * Mathf.PI * 2f / SwirlArms + f * 2.6f;
                    var g = _grains[arm * GrainsPerArm + k];
                    g.localPosition = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    var s = (0.07f * Mathf.Sin(f * Mathf.PI) + 0.02f) * (1f - f * 0.5f);
                    g.localScale = new Vector3(s * 2.2f, 0.03f, s);
                    g.localPosition += Vector3.up * (0.02f - f * 0.015f);
                    g.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                }
        }
    }
}
