using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Cascata de lava ("lavafall") atravessando o caminho (+z) em z=depth/2: cai por on segundos e seca por off
    /// segundos. Um segundo antes de voltar pinga e chia, e a faixa no chão acende. Passar na hora seca é seguro;
    /// passar com ela caindo custa um coração.
    /// </summary>
    public sealed class LavaFall : Challenge
    {
        private const float Height = 5f;              // m da boca da cascata
        private const float Depth = 1.2f;             // m de espessura da cortina
        private const float WarnSeconds = 1.2f;       // s de pingos antes de cair
        private const float FillSeconds = 0.35f;      // s da cortina descendo da boca ao chão

        private float _width = 3f, _on = 3f, _off = 3f, _clock;
        private Transform _curtain;
        private ParticleSystem _drips, _splash;
        private Renderer[] _stripe;
        private bool _wasOn;

        /// <summary>A cascata está caindo (perigo)?</summary>
        public bool Pouring { get; private set; }
        /// <summary>Está pingando (vai cair)?</summary>
        public bool Warning { get; private set; }

        protected override void Build(Params args)
        {
            _width = Mathf.Clamp(args.GetFloat("w", 3f), 1.6f, 6f);
            _on = Mathf.Max(1f, args.GetFloat("on", 3f));
            _off = Mathf.Max(2f, args.GetFloat("off", 3f));
            _clock = args.GetFloat("offset", 0f);
            var mid = new Vector3(0f, 0f, Depth * 0.5f);
            // Boca de pedra lá em cima, apoiada em duas colunas dos lados.
            Art.Part(PrimitiveType.Cube, transform, mid + Vector3.up * (Height + 0.4f), new Vector3(_width + 1.6f, 0.8f, Depth + 1f), ChallengeArt.LavaCrust);
            for (var s = -1; s <= 1; s += 2)
                Art.Part(PrimitiveType.Cube, transform, mid + new Vector3(s * (_width * 0.5f + 0.5f), Height * 0.5f, 0f), new Vector3(0.8f, Height, Depth + 0.6f), ChallengeArt.StoneDark);
            BiomeArt.Glowing(Art.Part(PrimitiveType.Cube, transform, mid + Vector3.up * Height, new Vector3(_width, 0.1f, Depth * 0.8f), ChallengeArt.LavaBright));
            _curtain = new GameObject("Curtain").transform;
            _curtain.SetParent(transform, false);
            _curtain.localPosition = mid + Vector3.up * Height;
            for (var k = 0; k < 3; k++) // três camadas com tons diferentes dão volume à cortina
            {
                var c = k == 1 ? ChallengeArt.LavaBright : ChallengeArt.LavaDeep;
                var sheet = Art.Part(PrimitiveType.Cube, _curtain, new Vector3((k - 1) * _width * 0.05f, -0.5f, (k - 1) * Depth * 0.25f), new Vector3(_width * (1f - k * 0.05f), 1f, Depth * 0.35f), c);
                BiomeArt.Glowing(sheet);
                BiomeArt.NoShadow(sheet);
            }
            _drips = BiomeArt.Particles(transform, mid + Vector3.up * (Height - 0.1f), ChallengeArt.Ember, 0.12f, 0.6f, 0f, new Vector3(0.1f, -6f, 0.1f), _width * 0.4f, 8f, 30);
            _splash = BiomeArt.Particles(transform, mid + Vector3.up * 0.05f, ChallengeArt.Ember, 0.14f, 0.5f, 0f, new Vector3(1.5f, 2.5f, 1.5f), _width * 0.4f, 6f, 40);
            var stripe = Art.Part(PrimitiveType.Cube, transform, mid + Vector3.up * 0.01f, new Vector3(_width, 0.02f, Depth), ChallengeArt.LavaCrust);
            BiomeArt.NoShadow(stripe);
            _stripe = new[] { stripe.GetComponent<Renderer>() };
            Pose(0f);
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            var t = Mathf.Repeat(_clock, _on + _off);
            Pouring = t < _on;
            Warning = !Pouring && t >= _on + _off - WarnSeconds;
            var fill = Pouring ? Mathf.Clamp01(t / FillSeconds) : Mathf.Clamp01(1f - (t - _on) / FillSeconds);
            Pose(fill);
            BiomeArt.Rate(_drips, Warning ? 25f : 0f);
            BiomeArt.Rate(_splash, Pouring ? 30f : 0f);
            if (Pouring && !_wasOn) Sound(Cue.Splash, transform.position, 0.5f);
            if (Warning && Mathf.Repeat(t, 0.4f) < dt) Sound(Cue.Sizzle, transform.position + Vector3.up * 2f, 0.35f);
            _wasOn = Pouring;
            var color = Pouring ? ChallengeArt.LavaBright : Warning && ChallengeArt.Blink((t - _on - _off + WarnSeconds) / WarnSeconds) ? ChallengeArt.Warn : ChallengeArt.LavaCrust;
            ChallengeArt.Tint(_stripe, color);
            if (Player == null) return;
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (local.z < -0.5f) SafePoint(Player.Body.position);
            if (Pouring && fill > 0.6f && FeetInside(transform, new Vector3(0f, 1f, Depth * 0.5f), new Vector3(_width, 2.5f, Depth))) Hurt(ChallengeArt.LavaBright);
        }

        private void Pose(float fill)
        {
            _curtain.gameObject.SetActive(fill > 0.01f);
            _curtain.localScale = new Vector3(1f, Mathf.Max(0.01f, fill * Height), 1f);
        }
    }
}
