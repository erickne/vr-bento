using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Pedras flutuantes ("floatrocks"): ilhotas de grama no ar formando uma escada ao longo de +z, subindo rise
    /// metros por pedra (nunca mais que 1 m). Cada uma sobe e desce devagar e gira um pouquinho; pedregulhos
    /// pequenos orbitam em volta. Quem está em cima vai junto. Embaixo de cada uma, sombra.
    /// </summary>
    public sealed class FloatRocks : Challenge
    {
        private const float MaxRise = 1f;             // m entre pedras vizinhas
        private const float BobMeters = 0.25f;        // m de sobe-e-desce
        private const float SpinDegrees = 6f;         // graus por segundo

        private static readonly Color[] Tops = { new Color(0.45f, 0.78f, 0.35f), new Color(0.55f, 0.82f, 0.4f), new Color(0.4f, 0.7f, 0.45f) };

        private float _clock;
        private Pad[] _rocks;
        private Transform[] _pebbles;
        private float[] _homeY, _sizes;

        /// <summary>Posição (mundo) da pedra i.</summary>
        public Vector3 RockAt(int i) => _rocks[i].T.position;

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 5), 1, 12);
            var gap = Mathf.Clamp(args.GetFloat("gap", 2.6f), 2f, 3.4f);
            var rise = Mathf.Clamp(args.GetFloat("rise", 0.6f), -MaxRise, MaxRise);
            _clock = args.GetFloat("offset", 0f);
            _rocks = new Pad[n]; _pebbles = new Transform[n]; _homeY = new float[n]; _sizes = new float[n];
            for (var i = 0; i < n; i++)
            {
                _sizes[i] = 1.5f + (i % 3) * 0.25f;
                _homeY[i] = rise * (i + 1);
                var pad = AddPad(transform, new Vector3((i % 2 == 0 ? 0.25f : -0.25f), _homeY[i], (i + 0.5f) * gap), new Vector3(_sizes[i], 0.5f, _sizes[i]), true, "Rock" + i);
                ChallengeArt.FloatingRock(pad.T, _sizes[i] * 0.55f, Tops[i % Tops.Length]);
                Round(pad, _sizes[i] * 0.55f);   // pedra redonda: sem quinas de chão no ar
                // Florzinha e tufo no topo: lê como "ilha", não como pedra solta.
                Art.Part(PrimitiveType.Sphere, pad.T, new Vector3(_sizes[i] * 0.25f, 0.08f, _sizes[i] * 0.2f), new Vector3(0.25f, 0.18f, 0.25f), Color.Lerp(Tops[0], Color.black, 0.2f));
                Art.Part(PrimitiveType.Sphere, pad.T, new Vector3(-_sizes[i] * 0.25f, 0.1f, -_sizes[i] * 0.15f), Vector3.one * 0.14f, new Color(1f, 0.6f, 0.75f));
                var ring = new GameObject("Pebbles").transform;
                ring.SetParent(pad.T, false);
                ring.localPosition = new Vector3(0f, -0.5f, 0f);
                for (var k = 0; k < 3; k++)
                {
                    var a = k * Mathf.PI * 2f / 3f;
                    Art.Part(PrimitiveType.Sphere, ring, new Vector3(Mathf.Sin(a) * _sizes[i] * 0.75f, (k - 1) * 0.15f, Mathf.Cos(a) * _sizes[i] * 0.75f), Vector3.one * (0.18f + k * 0.04f), ChallengeArt.Stone);
                }
                _pebbles[i] = ring;
                Shadow(pad.T, _sizes[i] * 0.4f);
                _rocks[i] = pad;
            }
            Pose();
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            Pose();
        }

        private void Pose()
        {
            for (var i = 0; i < _rocks.Length; i++)
            {
                var t = _rocks[i].T;
                var p = t.localPosition;
                p.y = _homeY[i] + Mathf.Sin(_clock * 0.9f + i * 1.7f) * BobMeters;
                t.localPosition = p;
                t.localRotation = Quaternion.Euler(0f, Mathf.Sin(_clock * 0.3f + i) * SpinDegrees * 3f, 0f);
                _pebbles[i].localRotation = Quaternion.Euler(0f, _clock * 40f * (i % 2 == 0 ? 1f : -1f), 0f);
            }
        }
    }
}
