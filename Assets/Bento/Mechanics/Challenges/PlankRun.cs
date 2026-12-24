using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponte de tábuas que caem uma a uma ("plankrun"), ao longo de +z. Pisou na primeira, a queda começa pela
    /// primeira e corre para a frente no ritmo pace: cada tábua treme e range 1 s antes. Andando, dá e sobra;
    /// parada, a tábua cai. Depois de todas caírem (e a criança fora), voltam subindo.
    /// </summary>
    public sealed class PlankRun : Challenge
    {
        private const float PlankDepth = 1.2f;        // m de cada tábua
        private const float WarnSeconds = 1f;         // s tremendo antes de cair
        private const float StartDelay = 1.2f;        // s entre pisar na primeira e ela começar a tremer
        private const float FallGravity = 16f;        // m/s² da queda
        private const float ShakeMeters = 0.05f;      // m de tremor
        private const float ReturnSeconds = 3f;       // s depois da última cair até voltarem

        private float _width = 1.8f, _pace = 0.9f;
        private Pad[] _planks;
        private Transform[] _art;
        private float[] _drop, _speed;
        private bool _running;
        private float _clock;

        /// <summary>A queda está correndo?</summary>
        public bool Running => _running;
        /// <summary>Quantas tábuas.</summary>
        public int Count => _planks.Length;
        /// <summary>A tábua i ainda segura?</summary>
        public bool Holds(int i) => _planks[i].Solid;
        /// <summary>A tábua i está tremendo (aviso)?</summary>
        public bool Shaking(int i) => _running && _planks[i].Solid && _clock >= FallAt(i) - WarnSeconds;

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 8), 2, 20);
            _width = Mathf.Clamp(args.GetFloat("w", 1.8f), 1f, 3f);
            _pace = Mathf.Clamp(args.GetFloat("pace", 0.9f), 0.5f, 3f);
            _planks = new Pad[n];
            _art = new Transform[n];
            _drop = new float[n];
            _speed = new float[n];
            for (var i = 0; i < n; i++)
            {
                var pad = AddPad(transform, Home(i), new Vector3(_width, 0.2f, PlankDepth - 0.08f), true, "Plank" + i);
                _art[i] = ChallengeArt.Plank(pad.T, Vector3.zero, new Vector3(_width, 0.18f, PlankDepth - 0.1f), i % 2 == 0 ? ChallengeArt.Wood : ChallengeArt.WoodLight).transform;
                // Pregos nas pontas: deixam claro que cada tábua é uma peça solta.
                for (var s = -1; s <= 1; s += 2)
                    Art.Part(PrimitiveType.Sphere, _art[i], new Vector3(s * _width * 0.4f, 0.01f, 0f), Vector3.one * 0.07f, ChallengeArt.Iron);
                _planks[i] = pad;
            }
            // Vigas dos lados, que ficam: mostram por onde a ponte vai.
            for (var s = -1; s <= 1; s += 2)
                Art.Part(PrimitiveType.Cube, transform, new Vector3(s * (_width * 0.5f + 0.1f), -0.25f, n * PlankDepth * 0.5f),
                    new Vector3(0.14f, 0.14f, n * PlankDepth), ChallengeArt.WoodDark);
        }

        private Vector3 Home(int i) => new Vector3(0f, 0f, (i + 0.5f) * PlankDepth);
        private float FallAt(int i) => StartDelay + WarnSeconds + i * _pace;

        protected override void Tick(float dt)
        {
            if (!_running)
            {
                if (IsOn(_planks[0])) { _running = true; _clock = 0f; Sound(Cue.Creak, transform.position, 0.45f); }
                return;
            }
            var before = _clock;
            _clock += dt;
            var allDown = true;
            for (var i = 0; i < _planks.Length; i++)
            {
                var pad = _planks[i];
                var fall = FallAt(i);
                if (before < fall - WarnSeconds && _clock >= fall - WarnSeconds) Sound(Cue.Creak, pad.T.position, 0.4f);
                if (pad.Solid && _clock >= fall)
                {
                    pad.Solid = false;
                    _speed[i] = 0f; _drop[i] = 0f;
                    Sound(Cue.Crack, pad.T.position, 0.35f);
                }
                if (pad.Solid)
                {
                    allDown = false;
                    var shake = Shaking(i) ? ShakeMeters : 0f;
                    _art[i].localPosition = new Vector3(Mathf.Sin(_clock * 70f + i) * shake, 0f, Mathf.Cos(_clock * 63f + i) * shake);
                }
                else
                {
                    _speed[i] += FallGravity * dt;
                    _drop[i] = Mathf.Min(12f, _drop[i] + _speed[i] * dt);
                    pad.T.localPosition = Home(i) + Vector3.down * _drop[i];
                    pad.T.localRotation = Quaternion.Euler(_drop[i] * 8f, 0f, _drop[i] * (i % 2 == 0 ? 5f : -5f));
                    pad.T.gameObject.SetActive(_drop[i] < 12f);
                }
            }
            if (allDown && _clock >= FallAt(_planks.Length - 1) + ReturnSeconds) Restore();
        }

        private void Restore()
        {
            _running = false;
            for (var i = 0; i < _planks.Length; i++)
            {
                var pad = _planks[i];
                pad.T.gameObject.SetActive(true);
                pad.T.localPosition = Home(i);
                pad.T.localRotation = Quaternion.identity;
                _art[i].localPosition = Vector3.zero;
                pad.Solid = true;
            }
            Burst.Play(transform, transform.TransformPoint(new Vector3(0f, 0.2f, _planks.Length * PlankDepth * 0.5f)), ChallengeArt.WoodLight, 10, 2f, 0.5f, 0.12f, 6f, true);
            Sound(Cue.Chime, transform.position, 0.4f);
        }
    }
}
