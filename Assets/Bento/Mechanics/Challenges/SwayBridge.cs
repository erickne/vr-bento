using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponte pênsil ("swaybridge") ao longo de +z: tábuas presas em cordas entre dois postes. Sozinha mal se mexe;
    /// com a criança em cima afunda onde ela pisa e balança de lado, rangendo. Não derruba: só pede passo firme.
    /// </summary>
    public sealed class SwayBridge : Challenge
    {
        private const float SegmentMeters = 1.1f;     // m de ponte por piso
        private const float RestSag = 0.12f;          // m que a ponte vazia afunda no meio
        private const float WeightSag = 0.32f;        // m a mais que afunda embaixo da criança
        private const float IdleSway = 0.03f;         // m de balanço com a ponte vazia
        private const float LoadedSway = 0.2f;        // m de balanço de lado com a criança
        private const float SwayHz = 0.55f;           // balanços por segundo
        private const float RailHeight = 0.95f;       // m do corrimão de corda
        private const float PostHeight = 1.5f;        // m dos postes
        private const float CreakSeconds = 1.6f;      // s entre dois rangidos com a criança em cima
        private const float Settle = 2.5f;            // por segundo: quão rápido a ponte acompanha o peso

        private float _length = 10f, _width = 1.6f, _sway = LoadedSway;
        private Pad[] _segments;
        private Transform[] _railL, _railR, _hangL, _hangR;
        private float _load, _where, _creak, _time;

        /// <summary>Quanto a ponte está balançando agora, em metros de lado no meio.</summary>
        public float SwayNow { get; private set; }

        protected override void Build(Params args)
        {
            _length = Mathf.Clamp(args.GetFloat("length", 10f), 3f, 24f);
            _width = Mathf.Clamp(args.GetFloat("w", 1.6f), 1f, 3f);
            _sway = Mathf.Clamp(args.GetFloat("sway", LoadedSway), 0f, 0.5f);
            var n = Mathf.Max(2, Mathf.RoundToInt(_length / SegmentMeters));
            var seg = _length / n;
            _segments = new Pad[n];
            _railL = new Transform[n]; _railR = new Transform[n]; _hangL = new Transform[n]; _hangR = new Transform[n];
            for (var i = 0; i < n; i++)
            {
                var pad = AddPad(transform, new Vector3(0f, 0f, (i + 0.5f) * seg), new Vector3(_width, 0.12f, seg + 0.04f), true, "Segment" + i);
                for (var k = 0; k < 2; k++)
                {
                    var plank = ChallengeArt.Plank(pad.T, new Vector3(0f, 0f, (k - 0.5f) * seg * 0.5f), new Vector3(_width, 0.1f, seg * 0.42f),
                        (i + k) % 3 == 0 ? ChallengeArt.WoodLight : ChallengeArt.Wood);
                    plank.transform.localRotation = Quaternion.Euler(0f, (i * 7 + k * 5) % 7 - 3f, 0f);
                }
                _segments[i] = pad;
                _hangL[i] = ChallengeArt.Line(transform, Vector3.zero, Vector3.up, 0.04f, ChallengeArt.Rope).transform;
                _hangR[i] = ChallengeArt.Line(transform, Vector3.zero, Vector3.up, 0.04f, ChallengeArt.Rope).transform;
                _railL[i] = ChallengeArt.Line(transform, Vector3.zero, Vector3.up, 0.06f, ChallengeArt.Rope).transform;
                _railR[i] = ChallengeArt.Line(transform, Vector3.zero, Vector3.up, 0.06f, ChallengeArt.Rope).transform;
            }
            for (var e = 0; e < 2; e++)
            for (var s = -1; s <= 1; s += 2)
                ChallengeArt.Post(transform, new Vector3(s * (_width * 0.5f + 0.15f), 0f, e * _length), PostHeight, ChallengeArt.WoodDark);
            Pose();
        }

        protected override void Tick(float dt)
        {
            _time += dt;
            var target = PlayerOn ? 1f : 0f;
            _load = Mathf.MoveTowards(_load, target, dt * Settle);
            if (PlayerOn) _where = Mathf.Clamp01(transform.InverseTransformPoint(Player.Body.position).z / _length);
            _creak -= dt;
            if (PlayerOn && _creak <= 0f)
            {
                _creak = CreakSeconds;
                Sound(Cue.Creak, Player.Body.position, 0.35f);
            }
            Pose();
        }

        // Cada piso vai para a curva da ponte: barriga no meio, mais funda perto da criança, e um vaivém de lado.
        private void Pose()
        {
            var n = _segments.Length;
            var swing = Mathf.Sin(_time * SwayHz * Mathf.PI * 2f);
            SwayNow = Mathf.Lerp(IdleSway, _sway, _load) * swing;
            var prevL = new Vector3(-_width * 0.5f - 0.15f, PostHeight - 0.2f, 0f);
            var prevR = new Vector3(_width * 0.5f + 0.15f, PostHeight - 0.2f, 0f);
            for (var i = 0; i < n; i++)
            {
                var f = (i + 0.5f) / n;
                var arch = Mathf.Sin(f * Mathf.PI);
                var dip = Mathf.Exp(-Mathf.Pow((f - _where) * 4f, 2f));
                var y = -RestSag * arch - WeightSag * _load * arch * dip;
                var x = SwayNow * arch;
                var t = _segments[i].T;
                t.localPosition = new Vector3(x, y, f * _length);
                t.localRotation = Quaternion.Euler(0f, 0f, -SwayNow * arch * 25f);
                var railL = new Vector3(x - _width * 0.5f, y + RailHeight, f * _length);
                var railR = new Vector3(x + _width * 0.5f, y + RailHeight, f * _length);
                ChallengeArt.Stretch(_hangL[i], new Vector3(x - _width * 0.5f, y, f * _length), railL, 0.04f);
                ChallengeArt.Stretch(_hangR[i], new Vector3(x + _width * 0.5f, y, f * _length), railR, 0.04f);
                ChallengeArt.Stretch(_railL[i], prevL, railL, 0.06f);
                ChallengeArt.Stretch(_railR[i], prevR, railR, 0.06f);
                prevL = railL; prevR = railR;
            }
        }
    }
}
