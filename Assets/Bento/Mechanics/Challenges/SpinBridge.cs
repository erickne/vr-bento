using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponte giratória ("spinbridge"): uma viga sobre um pilar no meio do vão (+z). Fica alinhada (dá para passar)
    /// por open segundos, faz tique-taque e gira 90° (fecha a passagem), espera e volta. Quem está em cima gira junto.
    /// </summary>
    public sealed class SpinBridge : Challenge
    {
        private const float TurnSeconds = 2f;         // s girando
        private const float WarnSeconds = 1.2f;       // s de aviso antes de girar
        private const float TickSeconds = 0.3f;       // s entre dois tiques do aviso
        private const float PillarRadius = 0.6f;      // m

        private float _length = 8f, _width = 1.8f, _open = 4f, _closed = 3f, _clock, _tick;
        private Pad _beam;
        private Transform _gear;
        private Renderer[] _lamps;
        private bool _wasTurning;

        /// <summary>Ângulo da viga agora (0 = alinhada).</summary>
        public float Angle { get; private set; }
        /// <summary>A viga está alinhada e parada (dá para atravessar)?</summary>
        public bool Aligned => Mathf.Abs(Angle) < 1f;

        protected override void Build(Params args)
        {
            _length = Mathf.Clamp(args.GetFloat("length", 8f), 4f, 16f);
            _width = Mathf.Clamp(args.GetFloat("w", 1.8f), 1f, 3f);
            _open = Mathf.Max(2f, args.GetFloat("open", 4f));
            _closed = Mathf.Max(1f, args.GetFloat("closed", 3f));
            _clock = args.GetFloat("offset", 0f);
            var mid = new Vector3(0f, 0f, _length * 0.5f);
            Art.Part(PrimitiveType.Cylinder, transform, mid + Vector3.down * 3f, new Vector3(PillarRadius * 2f, 2.9f, PillarRadius * 2f), ChallengeArt.Stone);
            Art.Part(PrimitiveType.Cylinder, transform, mid + Vector3.down * 0.2f, new Vector3(PillarRadius * 2.4f, 0.08f, PillarRadius * 2.4f), ChallengeArt.StoneDark);
            var beamLength = _length - 0.3f;
            _beam = AddPad(transform, mid, new Vector3(_width, 0.25f, beamLength), true, "Beam");
            var planks = Mathf.Max(3, Mathf.RoundToInt(beamLength / 0.9f));
            for (var i = 0; i < planks; i++)
                ChallengeArt.Plank(_beam.T, new Vector3(0f, 0f, (i + 0.5f) * beamLength / planks - beamLength * 0.5f), new Vector3(_width, 0.24f, beamLength / planks - 0.05f),
                    i % 2 == 0 ? ChallengeArt.Wood : ChallengeArt.WoodLight);
            // Engrenagem no meio, que gira junto: mostra que a ponte roda.
            _gear = Art.Part(PrimitiveType.Cylinder, _beam.T, new Vector3(0f, 0.02f, 0f), new Vector3(1f, 0.03f, 1f), ChallengeArt.Warn).transform;
            for (var k = 0; k < 4; k++)
                Art.Part(PrimitiveType.Cube, _beam.T, new Vector3(0f, 0.045f, 0f), new Vector3(0.14f, 0.03f, 1.25f), ChallengeArt.Iron).transform.localRotation = Quaternion.Euler(0f, k * 45f, 0f);
            // Lâmpadas nas pontas: verdes quando dá para passar, piscam amarelo antes de girar.
            _lamps = new Renderer[2];
            for (var e = 0; e < 2; e++)
            {
                var lamp = Art.Part(PrimitiveType.Sphere, _beam.T, new Vector3(_width * 0.5f - 0.1f, 0.25f, (e - 0.5f) * (beamLength - 0.3f)), Vector3.one * 0.3f, Color.white);
                BiomeArt.Glowing(lamp);
                _lamps[e] = lamp.GetComponent<Renderer>();
            }
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            var cycle = 2f * TurnSeconds + _open + _closed;
            var t = Mathf.Repeat(_clock, cycle);
            float target;
            if (t < _open) target = 0f;
            else if (t < _open + TurnSeconds) target = BiomeArt.Smooth((t - _open) / TurnSeconds);
            else if (t < _open + TurnSeconds + _closed) target = 1f;
            else target = 1f - BiomeArt.Smooth((t - _open - TurnSeconds - _closed) / TurnSeconds);
            Angle = target * 90f;
            _beam.T.localRotation = Quaternion.Euler(0f, Angle, 0f);

            var warning = t >= _open - WarnSeconds && t < _open;
            var turning = Angle > 0.5f && Angle < 89.5f;
            _tick -= dt;
            if (warning && _tick <= 0f) { _tick = TickSeconds; Sound(Cue.Tick, _beam.T.position, 0.45f); }
            if (turning && !_wasTurning) Sound(Cue.Clank, _beam.T.position, 0.5f);
            _wasTurning = turning;
            var color = Aligned && !warning ? ChallengeArt.Safe : warning && ChallengeArt.Blink((t - _open + WarnSeconds) / WarnSeconds) ? ChallengeArt.Warn : ChallengeArt.Danger;
            ChallengeArt.Tint(_lamps, color);
        }
    }
}
