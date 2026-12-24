using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Plataformas que somem em ritmo ("blinkpads") ao longo de +z: as pares e as ímpares se revezam. Cada grupo fica
    /// metade do ciclo mais overlap segundos, então sempre há um instante com as duas: dá para pular sem pressa.
    /// Antes de sumir, a plataforma pisca e faz tique-taque.
    /// </summary>
    public sealed class BlinkPads : Challenge
    {
        private const float PadSize = 1.7f;           // m de lado
        private const float WarnSeconds = 1.2f;       // s piscando antes de sumir
        private const float TickSeconds = 0.3f;       // s entre tiques

        private static readonly Color A = new Color(0.98f, 0.55f, 0.75f);
        private static readonly Color B = new Color(0.5f, 0.8f, 0.98f);

        private float _cycle = 6f, _overlap = 1.2f, _clock, _tick;
        private Pad[] _pads;
        private Renderer[][] _looks;

        /// <summary>A plataforma i está lá?</summary>
        public bool Solid(int i) => _pads[i].Solid;
        /// <summary>A plataforma i está piscando?</summary>
        public bool Warning(int i) => _pads[i].Solid && Left(i) < WarnSeconds;
        /// <summary>Quantas plataformas.</summary>
        public int Count => _pads.Length;

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 6), 2, 16);
            var gap = Mathf.Clamp(args.GetFloat("gap", 2.4f), 1.8f, 3.4f);
            _cycle = Mathf.Max(3f, args.GetFloat("beat", 6f));
            _overlap = Mathf.Clamp(args.GetFloat("overlap", 1.2f), 0.5f, _cycle * 0.3f);
            _clock = args.GetFloat("offset", 0f);
            _pads = new Pad[n];
            _looks = new Renderer[n][];
            for (var i = 0; i < n; i++)
            {
                var pad = AddPad(transform, new Vector3(0f, 0f, (i + 0.5f) * gap), new Vector3(PadSize, 0.3f, PadSize), false, "Blink" + i);
                var color = i % 2 == 0 ? A : B;
                Art.Part(PrimitiveType.Cylinder, pad.T, new Vector3(0f, -0.15f, 0f), new Vector3(PadSize * 1.1f, 0.15f, PadSize * 1.1f), color);
                Art.Part(PrimitiveType.Cylinder, pad.T, new Vector3(0f, 0.005f, 0f), new Vector3(PadSize * 0.6f, 0.01f, PadSize * 0.6f), Color.Lerp(color, Color.white, 0.55f));
                BiomeArt.Glowing(pad.T.gameObject);
                _looks[i] = pad.T.GetComponentsInChildren<Renderer>();
                _pads[i] = pad;
                // Anel no chão: mostra onde a plataforma vai voltar.
                ChallengeArt.Disc(transform, new Vector3(0f, -2.5f, (i + 0.5f) * gap), PadSize * 0.4f, Color.Lerp(color, Color.black, 0.4f));
            }
        }

        // Segundos até a plataforma i sumir (negativo = apagada).
        private float Left(int i)
        {
            var on = _cycle * 0.5f + _overlap;
            var t = Mathf.Repeat(_clock + (i % 2 == 0 ? 0f : _cycle * 0.5f), _cycle);
            return on - t;
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            var warnNear = false;
            for (var i = 0; i < _pads.Length; i++)
            {
                var left = Left(i);
                var on = left > 0f;
                var pad = _pads[i];
                if (on != pad.Solid)
                {
                    pad.Solid = on;
                    pad.T.gameObject.SetActive(on);
                    if (on) Burst.Play(transform, pad.T.position, Color.white, 6, 1.5f, 0.35f, 0.1f, 0f);
                }
                if (!on) continue;
                var appear = Mathf.Clamp01((_cycle * 0.5f + _overlap - left) / 0.25f);
                pad.T.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, BiomeArt.Overshoot(appear));
                if (left < WarnSeconds)
                {
                    if (ChallengeArt.Blink(1f - left / WarnSeconds)) ChallengeArt.Tint(_looks[i], Color.white); else ChallengeArt.Untint(_looks[i]);
                    warnNear |= PlayerWithin(pad.T.position, 6f);
                }
                else ChallengeArt.Untint(_looks[i]);
            }
            _tick -= dt;
            if (warnNear && _tick <= 0f) { _tick = TickSeconds; Game.Audio.Play(Cue.Tick, transform.position, 0.35f); }
        }
    }
}
