using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Enigma ("puzzle"): lajes coloridas, cada uma com uma forma em cima, formam uma roda. Elas acendem numa ordem e
    /// depois é a vez da criança: pisar nas lajes na mesma ordem. Errou: um tom de "ops" e a ordem passa de novo (sem
    /// perder coração, sem tempo). Argumentos: id; n (lajes, 3 ou 4); len (tamanho da ordem no Normal); r (raio da roda, m);
    /// seq "0,2,1" (a ordem, opcional).
    /// </summary>
    public sealed class SequencePuzzle : MissionChallenge
    {
        private enum Mode { Idle, Show, Wait, Oops }

        private const float DefaultRadiusM = 3.4f;
        private const float PadRadiusM = 0.95f;
        private const float StepM = 1.0f;               // pisar a este tanto do centro da laje conta
        private const float StartExtraM = 3f;           // a criança chega perto da roda e o enigma começa
        private const float LeadS = 1.0f;               // pausa antes de a ordem passar
        private const float LitS = 0.7f;                // cada laje fica acesa isto
        private const float GapS = 0.4f;
        private const float OopsS = 1.2f;
        private const float PressedGlowS = 0.45f;
        private static readonly int[] Pattern = { 0, 2, 1, 3, 0, 2 };
        private static readonly Color[] Colors =
        {
            new Color(1f, 0.35f, 0.3f), new Color(0.3f, 0.55f, 1f), new Color(1f, 0.85f, 0.2f), new Color(0.35f, 0.85f, 0.4f),
        };
        private static readonly PrimitiveType[] Shapes = { PrimitiveType.Sphere, PrimitiveType.Cube, PrimitiveType.Cylinder, PrimitiveType.Capsule };

        private sealed class Pad
        {
            public Vector3 At;
            public GameObject Lit;
            public bool On;           // a criança está em cima agora
            public float Glow;        // s que ainda fica acesa
        }

        private readonly List<Pad> _pads = new List<Pad>();
        private int[] _seq = new int[0];
        private int _len;
        private Mode _mode;
        private float _modeT;
        private int _showIdx, _progress, _mistakes;
        private float _radius;
        private bool _showPhase;     // dentro do passo, true = lajes acesas pela ordem

        /// <summary>Quantas lajes.</summary>
        public int PadCount => _pads.Count;
        /// <summary>Tamanho da ordem agora.</summary>
        public int Length => _len;
        /// <summary>Quantas a criança já acertou nesta rodada.</summary>
        public int Progress => _progress;
        /// <summary>Quantas vezes errou.</summary>
        public int Mistakes => _mistakes;
        /// <summary>É a vez da criança.</summary>
        public bool WaitingForChild => _mode == Mode.Wait;
        /// <summary>A laje i, no mundo.</summary>
        public Vector3 PadAt(int i) => _pads[i].At;
        /// <summary>Qual laje vem na posição k da ordem.</summary>
        public int SeqAt(int k) => _seq[k % _seq.Length];

        protected override string Kind => ChallengeKinds.Puzzle;
        protected override string Icon => "star";
        protected override string[] HintIcons => new[] { "eye", "star", "hand" };
        protected override Vector3 GuidePoint => _mode == Mode.Wait && _progress < _len ? _pads[SeqAt(_progress)].At : transform.position;

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 3), 3, 4);
            _radius = Mathf.Max(2f, args.GetFloat("r", DefaultRadiusM));
            var seq = args.GetString("seq");
            var list = new List<int>();
            if (!string.IsNullOrEmpty(seq))
                foreach (var part in seq.Split(',')) if (int.TryParse(part.Trim(), out var v) && v >= 0 && v < n) list.Add(v);
            if (list.Count < 2) { list.Clear(); foreach (var v in Pattern) list.Add(v % n); }
            _seq = list.ToArray();
            _len = _seq.Length;
            for (var i = 0; i < n; i++)
            {
                var a = i * Mathf.PI * 2f / n;
                var at = Ground(transform.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * _radius);
                var root = new GameObject("Pad" + i).transform;
                root.SetParent(transform, false);
                root.position = at;
                var color = Colors[i];
                var dim = Color.Lerp(color, new Color(0.25f, 0.25f, 0.3f), 0.6f);
                Art.Part(PrimitiveType.Cylinder, root, Vector3.up * 0.05f, new Vector3(PadRadiusM * 2f, 0.05f, PadRadiusM * 2f), dim);
                var shape = Art.Part(Shapes[i], root, Vector3.up * 0.55f, Vector3.one * 0.5f, dim);
                shape.name = "Shape";
                // Acesa: uma laje clara com o brilho em coluna e a forma na cor viva.
                var lit = new GameObject("Lit").transform;
                lit.SetParent(root, false);
                Art.Part(PrimitiveType.Cylinder, lit, Vector3.up * 0.1f, new Vector3(PadRadiusM * 2.05f, 0.06f, PadRadiusM * 2.05f), color);
                Art.Part(PrimitiveType.Cylinder, lit, Vector3.up * 1.4f, new Vector3(0.35f, 1.3f, 0.35f), Color.Lerp(color, Color.white, 0.5f));
                Art.Part(Shapes[i], lit, Vector3.up * 0.9f, Vector3.one * 0.7f, Color.Lerp(color, Color.white, 0.35f));
                lit.gameObject.SetActive(false);
                _pads.Add(new Pad { At = at, Lit = lit.gameObject });
            }
        }

        protected override void ResetChallenge()
        {
            _mode = Mode.Idle;
            _modeT = 0f;
            _progress = 0;
            _showIdx = 0;
            foreach (var p in _pads) { p.Glow = 0f; p.Lit.SetActive(false); }
            var show = Phase != ChallengePhase.Off && Phase != ChallengePhase.Won;
            foreach (Transform t in transform) if (t.name.StartsWith("Pad")) t.gameObject.SetActive(show);
        }

        protected override bool ReadyToStart() => Near(transform.position, _radius + StartExtraM, 3f);

        protected override void OnBegin()
        {
            _len = Mathf.Min(_seq.Length, Tuning.Count(Mathf.Min(_seq.Length, 4), 2));
            StartShow();
        }

        private void StartShow()
        {
            _mode = Mode.Show;
            _modeT = LeadS;
            _showIdx = 0;
            _showPhase = false;
            _progress = 0;
        }

        protected override void TickAlways(float dt)
        {
            foreach (var p in _pads)
            {
                if (p.Glow > 0f) p.Glow -= dt;
                if (p.Lit.activeSelf != (p.Glow > 0f)) p.Lit.SetActive(p.Glow > 0f);
            }
        }

        protected override void TickRunning(float dt)
        {
            for (var i = 0; i < _pads.Count; i++)
            {
                var p = _pads[i];
                var now = Near(p.At, StepM, 2f);
                if (now && !p.On && _mode == Mode.Wait) Press(i);
                p.On = now;
                if (Phase != ChallengePhase.Running) return;
            }
            _modeT -= dt;
            if (_modeT > 0f) return;
            switch (_mode)
            {
                case Mode.Show:
                    // Alterna: acende a laje, espera; apaga, pausa; e assim até o fim da ordem.
                    if (!_showPhase)
                    {
                        if (_showIdx >= _len) { _mode = Mode.Wait; Hand(); return; }
                        Light(SeqAt(_showIdx), LitS);
                        _showPhase = true;
                        _modeT = LitS + GapS;
                    }
                    else { _showPhase = false; _showIdx++; _modeT = 0f; }
                    break;
                case Mode.Oops:
                    StartShow();
                    break;
            }
        }

        private void Hand()
        {
            Game.Events.Publish(new Signal { Name = ChallengeHint.Make(new[] { "hand", "star" }) });
        }

        private void Light(int pad, float seconds)
        {
            _pads[pad].Glow = seconds;
            Game.Audio.Play(Cue.Chime, _pads[pad].At, 0.8f);
        }

        private void Press(int i)
        {
            if (i == SeqAt(_progress))
            {
                Light(i, PressedGlowS);
                _progress++;
                if (_progress >= _len) Win();
                return;
            }
            // Errou: o "ops" e a ordem passa de novo.
            _mistakes++;
            Game.Audio.Play(Cue.Clank, _pads[i].At, 0.6f);
            _mode = Mode.Oops;
            _modeT = OopsS;
            _progress = 0;
        }

        // Cena de apresentação: o robozinho pisa nas lajes na ordem e cada uma acende quando ele passa.
        protected override MechanicIntroSpec IntroSpec()
        {
            var steps = new List<Vector3>();
            for (var k = 0; k < Mathf.Min(_len, 3); k++) steps.Add(_pads[SeqAt(k)].At);
            if (steps.Count < 2) return null;
            var lit = 0;
            return new MechanicIntroSpec
            {
                Danger = transform.position, Goal = steps[steps.Count - 1], ActionIcon = "star", GoalIcon = "star", Ghost = steps,
                Pose = (t, intro) =>
                {
                    var g = intro.GhostPosition;
                    if (g == null || lit >= steps.Count) return;
                    var d = g.Value - steps[lit];
                    d.y = 0f;
                    if (d.magnitude > StepM) return;
                    Light(SeqAt(lit), PressedGlowS * 2f);
                    lit++;
                }
            };
        }

        protected override void Measure(out float fill, out int pips, out int pipsDone, out bool low)
        {
            fill = 1f;
            pips = _len;
            pipsDone = _progress;
            low = false;
        }
    }
}
