using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Bolhas de lava que pulam em arco ("lavahop"): dois poços dos lados do caminho (+z); de tempos em tempos uma
    /// bolha salta de um poço ao outro passando por cima do caminho. Um anel no chão acende onde ela vai passar 1 s
    /// antes e o poço borbulha. Encostar na bolha custa um coração; esperar o anel apagar é sempre seguro.
    /// </summary>
    public sealed class LavaHop : Challenge
    {
        private const float BlobRadius = 0.45f;       // m
        private const float FlightSeconds = 1.3f;     // s no ar
        private const float WarnSeconds = 1f;         // s de anel aceso antes do pulo
        private const float ArcHeight = 1f;           // m do arco: baixo o bastante para a bolha encostar em quem está no anel
        private const float PoolRadius = 0.9f;        // m

        private float _width = 3f, _every = 3f, _clock;
        private Transform[] _blobs;
        private Renderer[][] _rings;
        private ParticleSystem[] _boil;
        private float[] _offsets, _z;
        private bool[] _flying;
        private int _n;

        /// <summary>A bolha i está no ar?</summary>
        public bool Flying(int i) => _flying[i];
        /// <summary>O anel da bolha i está aceso (vai pular)?</summary>
        public bool Warning(int i) { Phase(i, out var w); return w; }

        protected override void Build(Params args)
        {
            _n = Mathf.Clamp(args.GetInt("n", 2), 1, 6);
            var gap = Mathf.Clamp(args.GetFloat("gap", 2.5f), 1.8f, 5f);
            _width = Mathf.Clamp(args.GetFloat("w", 3f), 2f, 5f);
            _every = Mathf.Max(FlightSeconds + WarnSeconds + 1f, args.GetFloat("every", 3f));
            _clock = args.GetFloat("offset", 0f);
            _blobs = new Transform[_n]; _rings = new Renderer[_n][]; _boil = new ParticleSystem[_n * 2]; _offsets = new float[_n]; _z = new float[_n]; _flying = new bool[_n];
            for (var i = 0; i < _n; i++)
            {
                var z = (i + 0.5f) * gap;
                _offsets[i] = i * _every * 0.5f;
                _z[i] = z;
                for (var s = 0; s < 2; s++)
                {
                    var at = new Vector3((s * 2 - 1) * (_width * 0.5f + PoolRadius), 0f, z);
                    Art.Part(PrimitiveType.Cylinder, transform, at + Vector3.down * 0.05f, new Vector3(PoolRadius * 2.5f, 0.08f, PoolRadius * 2.5f), ChallengeArt.LavaCrust);
                    BiomeArt.Glowing(Art.Part(PrimitiveType.Cylinder, transform, at + Vector3.up * 0.01f, new Vector3(PoolRadius * 2f, 0.03f, PoolRadius * 2f), ChallengeArt.LavaBright));
                    _boil[i * 2 + s] = BiomeArt.Particles(transform, at + Vector3.up * 0.05f, ChallengeArt.Ember, 0.12f, 0.6f, 2f, new Vector3(0.3f, 1.5f, 0.3f), PoolRadius * 0.6f, 2f, 20);
                }
                var ring = new GameObject("Ring" + i).transform;
                ring.SetParent(transform, false);
                ring.localPosition = new Vector3(0f, 0.015f, z);
                for (var k = 0; k < 12; k++)
                {
                    var a = k * Mathf.PI / 6f;
                    var dash = Art.Part(PrimitiveType.Cube, ring, new Vector3(Mathf.Sin(a) * 0.9f, 0f, Mathf.Cos(a) * 0.9f), new Vector3(0.3f, 0.02f, 0.1f), ChallengeArt.LavaCrust);
                    dash.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg + 90f, 0f);
                    BiomeArt.NoShadow(dash);
                }
                _rings[i] = ring.GetComponentsInChildren<Renderer>();
                var blob = Art.Part(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * BlobRadius * 2f, ChallengeArt.LavaBright).transform;
                BiomeArt.Glowing(blob.gameObject);
                Art.Part(PrimitiveType.Sphere, blob, new Vector3(0f, 0.1f, 0f), Vector3.one * 0.7f, new Color(1f, 0.85f, 0.4f));
                blob.gameObject.SetActive(false);
                _blobs[i] = blob;
            }
        }

        // Fração do voo (0..1) ou -1 fora dele; warning = anel aceso.
        private float Phase(int i, out bool warning)
        {
            var t = Mathf.Repeat(_clock + _offsets[i], _every);
            var start = _every - FlightSeconds;
            warning = t >= start - WarnSeconds && t < start + FlightSeconds;
            return t >= start ? (t - start) / FlightSeconds : -1f;
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            for (var i = 0; i < _n; i++)
            {
                var f = Phase(i, out var warning);
                var z = _z[i];
                var cycle = Mathf.FloorToInt((_clock + _offsets[i]) / _every);
                var dir = cycle % 2 == 0 ? 1f : -1f; // vai e volta entre os poços
                var flying = f >= 0f;
                if (flying && !_flying[i]) Sound(Cue.Bloop, transform.TransformPoint(new Vector3(-dir * _width * 0.5f, 0f, z)), 0.5f);
                if (!flying && _flying[i]) Sound(Cue.Splash, transform.TransformPoint(new Vector3(dir * _width * 0.5f, 0f, z)), 0.4f);
                _flying[i] = flying;
                _blobs[i].gameObject.SetActive(flying);
                BiomeArt.Rate(_boil[i * 2 + (dir > 0 ? 0 : 1)], warning && !flying ? 25f : 2f);
                if (warning) ChallengeArt.Tint(_rings[i], ChallengeArt.Blink(Mathf.Repeat(_clock, 1f)) ? ChallengeArt.Warn : ChallengeArt.LavaBright);
                else ChallengeArt.Untint(_rings[i]);
                if (!flying) continue;
                var span = _width + PoolRadius * 2f;
                var x = Mathf.Lerp(-dir * span * 0.5f, dir * span * 0.5f, f);
                var y = 4f * ArcHeight * f * (1f - f);
                _blobs[i].localPosition = new Vector3(x, y + BlobRadius * 0.5f, z);
                _blobs[i].localScale = Vector3.one * BlobRadius * 2f * (1f + 0.15f * Mathf.Sin(f * Mathf.PI * 6f));
                if (Touches(_blobs[i].position, BlobRadius)) Hurt(ChallengeArt.LavaBright);
            }
        }
    }
}
