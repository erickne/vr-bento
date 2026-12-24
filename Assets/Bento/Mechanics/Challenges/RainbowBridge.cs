using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponte de arco-íris ("rainbow") ao longo de +z, com uma corcova suave (degraus baixinhos) e nuvens nas pontas.
    /// Fica on segundos, pisca 1,5 s com tique-taque, some por off segundos e volta com um brilho.
    /// </summary>
    public sealed class RainbowBridge : Challenge
    {
        private const float SegmentMeters = 0.9f;     // m de cada pedaço
        private const float BlinkSeconds = 1.5f;      // s piscando antes de sumir
        private const float TickSeconds = 0.35f;      // s entre dois tiques

        private static readonly Color[] Bands =
        {
            new Color(0.95f, 0.3f, 0.3f), new Color(1f, 0.6f, 0.2f), new Color(1f, 0.9f, 0.25f),
            new Color(0.4f, 0.85f, 0.4f), new Color(0.35f, 0.6f, 1f), new Color(0.65f, 0.45f, 0.95f),
        };
        private static readonly Color Cloud = new Color(0.97f, 0.97f, 1f);

        private float _on = 5f, _off = 2.5f, _clock, _tick;
        private Pad[] _parts;
        private Renderer[] _all;
        private bool _visible = true;

        /// <summary>A ponte está lá (dá para pisar)?</summary>
        public bool Visible => _visible;
        /// <summary>Está piscando (vai sumir)?</summary>
        public bool Blinking { get; private set; }

        protected override void Build(Params args)
        {
            var length = Mathf.Clamp(args.GetFloat("length", 8f), 3f, 20f);
            var width = Mathf.Clamp(args.GetFloat("w", 1.8f), 1.2f, 3f);
            var arc = Mathf.Clamp(args.GetFloat("arc", 0.8f), 0f, 2f);
            _on = Mathf.Max(2f, args.GetFloat("on", 5f));
            _off = Mathf.Max(1f, args.GetFloat("off", 2.5f));
            _clock = args.GetFloat("offset", 0f);
            var n = Mathf.Max(3, Mathf.RoundToInt(length / SegmentMeters));
            var seg = length / n;
            _parts = new Pad[n];
            for (var i = 0; i < n; i++)
            {
                var f = (i + 0.5f) / n;
                var pad = AddPad(transform, new Vector3(0f, arc * Mathf.Sin(f * Mathf.PI), f * length), new Vector3(width, 0.2f, seg + 0.02f), false, "Band" + i);
                var stripe = width / Bands.Length;
                for (var b = 0; b < Bands.Length; b++)
                    Art.Part(PrimitiveType.Cube, pad.T, new Vector3((b + 0.5f) * stripe - width * 0.5f, -0.1f, 0f), new Vector3(stripe, 0.2f, seg + 0.02f), Bands[b]);
                BiomeArt.Glowing(pad.T.gameObject);
                _parts[i] = pad;
            }
            for (var e = 0; e < 2; e++)
            for (var k = 0; k < 4; k++)
                Art.Part(PrimitiveType.Sphere, transform, new Vector3((k - 1.5f) * width * 0.4f, 0.1f + (k % 2) * 0.2f, e * length + (e == 0 ? -0.3f : 0.3f)),
                    new Vector3(1.1f, 0.7f, 1f) * (0.8f + 0.2f * (k % 3)), Cloud);
            var list = new System.Collections.Generic.List<Renderer>();
            foreach (var p in _parts) list.AddRange(p.T.GetComponentsInChildren<Renderer>());
            _all = list.ToArray();
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            var t = Mathf.Repeat(_clock, _on + _off);
            var show = t < _on;
            Blinking = show && t >= _on - BlinkSeconds;
            if (show != _visible)
            {
                _visible = show;
                foreach (var p in _parts) p.T.gameObject.SetActive(show);
                var mid = _parts[_parts.Length / 2].T.position;
                Burst.Play(transform, mid, Color.white, 14, 2.5f, 0.6f, 0.14f, 0f);
                Sound(show ? Cue.Chime : Cue.BubblePop, mid, 0.45f);
            }
            if (Blinking)
            {
                if (ChallengeArt.Blink((t - _on + BlinkSeconds) / BlinkSeconds)) ChallengeArt.Tint(_all, Color.white); else ChallengeArt.Untint(_all);
                _tick -= dt;
                if (_tick <= 0f) { _tick = TickSeconds; Sound(Cue.Tick, _parts[_parts.Length / 2].T.position, 0.4f); }
            }
            else if (show) ChallengeArt.Untint(_all);
        }
    }
}
