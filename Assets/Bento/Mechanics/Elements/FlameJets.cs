using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Fileira de bicos de fogo (+z local) que sobem e descem no ritmo. Antes de acender o bico brilha e solta
    /// faísca; encostar na chama acesa manda ao ponto seguro. wave atrasa cada bico (onda que corre).
    /// </summary>
    public sealed class FlameJets : MechanicBehaviour
    {
        private const float WarningSeconds = 0.9f;   // s de aviso antes de acender
        private const float FlameHeight = 1.9f;      // m da chama acesa
        private const float HitRadius = 0.55f;       // m, no plano, em que a chama pega
        private const float RiseSeconds = 0.18f;     // s para a chama subir

        private static readonly Color Metal = new Color(0.32f, 0.3f, 0.3f);
        private static readonly Color Hot = new Color(1f, 0.5f, 0.15f);
        private static readonly Color Spark = new Color(1f, 0.75f, 0.3f);

        private sealed class Jet
        {
            public Vector3 At;
            public FlameDance Flame;
            public GameObject Glow;
            public ParticleSystem Sparks;
            public bool WasOn, WasWarn;
        }

        private Jet[] _jets;
        private float _on = 1.5f, _off = 2f, _wave, _clock;
        private float _cooldown;

        /// <summary>O bico i está aceso agora?</summary>
        public bool Burning(int i) => Phase(i) < _on;
        /// <summary>O bico i está avisando (vai acender)?</summary>
        public bool Warning(int i) { var p = Phase(i); return p >= _on + _off - WarningSeconds; }

        protected override void OnInit(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 5), 1, 16);
            var spacing = Mathf.Max(0.6f, args.GetFloat("spacing", 1.2f));
            _on = Mathf.Max(0.3f, args.GetFloat("on", 1.5f));
            _off = Mathf.Max(WarningSeconds + 0.2f, args.GetFloat("off", 2f));
            _wave = args.GetFloat("wave", 0f);
            _clock = args.GetFloat("offset", 0f) + _on; // começa apagado
            _jets = new Jet[n];
            for (var i = 0; i < n; i++)
            {
                var at = new Vector3(0f, 0f, i * spacing);
                Art.Part(PrimitiveType.Cylinder, transform, at + new Vector3(0f, 0.08f, 0f), new Vector3(0.7f, 0.08f, 0.7f), Metal);
                Art.Part(PrimitiveType.Cylinder, transform, at + new Vector3(0f, 0.17f, 0f), new Vector3(0.4f, 0.02f, 0.4f), new Color(0.12f, 0.1f, 0.1f));
                var glow = BiomeArt.Glowing(Art.Part(PrimitiveType.Cylinder, transform, at + new Vector3(0f, 0.19f, 0f), new Vector3(0.34f, 0.01f, 0.34f), Hot));
                glow.SetActive(false);
                var flame = FlameDance.Create(transform, at + new Vector3(0f, 0.16f, 0f), FlameHeight, 3);
                flame.Target = 0f;
                var sparks = BiomeArt.Particles(transform, at + new Vector3(0f, 0.2f, 0f), Spark, 0.07f, 0.5f, 0f, new Vector3(0.6f, 2.2f, 0.6f), 0.15f, 6f, 16);
                _jets[i] = new Jet { At = at, Flame = flame, Glow = glow, Sparks = sparks };
            }
        }

        private float Phase(int i) => Mathf.Repeat(_clock - i * _wave, _on + _off);

        private void Update()
        {
            _clock += Time.deltaTime;
            _cooldown -= Time.deltaTime;
            for (var i = 0; i < _jets.Length; i++)
            {
                var jet = _jets[i];
                var p = Phase(i);
                var on = p < _on;
                var warn = !on && p >= _on + _off - WarningSeconds;
                var world = transform.TransformPoint(jet.At);
                if (on && !jet.WasOn && PlayerWithin(world, 12f)) Game.Audio.Play(Cue.Whoosh, world, 0.5f);
                if (warn && !jet.WasWarn && PlayerWithin(world, 10f)) Game.Audio.Play(Cue.Crackle, world, 0.4f);
                jet.WasOn = on; jet.WasWarn = warn;
                // Aviso: chaminha baixa e faísca; aceso: chama inteira (sobe rápido e cai no fim).
                var warnT = warn ? (p - (_on + _off - WarningSeconds)) / WarningSeconds : 0f;
                jet.Flame.Target = on ? (p > _on - 0.2f ? 0.5f : 1f) : warn ? 0.12f + 0.1f * warnT : 0f;
                jet.Glow.SetActive(on || (warn && Mathf.Repeat(p * 8f, 1f) < 0.65f));
                BiomeArt.Rate(jet.Sparks, warn ? 18f : on ? 6f : 0f);
                if (!on || _cooldown > 0f || Player == null) continue;
                var rel = transform.InverseTransformPoint(Player.Body.position) - jet.At;
                if (new Vector2(rel.x, rel.z).magnitude <= HitRadius && rel.y < FlameHeight && rel.y > -0.5f && p > RiseSeconds * 0.5f)
                {
                    _cooldown = 1f;
                    Burst.Play(transform, Player.Center, Spark, 12, 3f, 0.5f, 0.12f, -2f);
                    Damage.Hit(Game, "flame", transform.position);
                }
            }
        }
    }
}
