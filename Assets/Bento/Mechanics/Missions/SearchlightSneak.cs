using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Furtividade ("sneak"): holofotes de brinquedo giram devagar no caminho, cada um com um feixe de luz no chão. Chegar
    /// até o ponto verde sem pisar no feixe. Se a luz pega, a criança volta ao começo, como cair num buraco (um coração).
    /// Argumentos: id; lamps "x,z|..." (metros desta peça); goal "x,z" (o ponto verde); len (m do feixe); width (m);
    /// speed (graus por segundo no Normal).
    /// </summary>
    public sealed class SearchlightSneak : MissionChallenge
    {
        private const float DefaultLenM = 6.5f;
        private const float DefaultWidthM = 1.8f;
        private const float DefaultDegPerS = 22f;           // devagar: a criança de 6 anos vê a luz chegar e espera
        private const float StartM = 3.5f;
        private const float PadM = 1.6f;                // raio do esconderijo (a luz não pega aqui)
        private const float PadEveryM = 7f;             // um esconderijo a cada tanto de caminho
        private const float CaughtPauseS = 2.5f;        // a luz para um instante depois de pegar
        private static readonly Color PadColor = new Color(0.4f, 0.85f, 1f);
        private const float GoalM = 1.8f;
        private const float HeadM = 0.9f;               // perto do poste o feixe não pega (o poste é a base dele)
        private const float JumpClearM = 1.7f;          // com os pés tão alto, o pulo passa por cima da luz
        private static readonly Color BeamColor = new Color(1f, 0.92f, 0.3f);
        private static readonly Color PoleColor = new Color(0.4f, 0.4f, 0.5f);

        private sealed class Lamp
        {
            public Vector3 At;
            public Transform Beam;
            public float Angle, Dir, Start;
        }

        private readonly List<Lamp> _lamps = new List<Lamp>();
        private Vector3 _start, _goal;
        private Transform _goalMark;
        private float _len, _width, _degPerS, _startDist, _pause;
        private readonly List<Vector3> _pads = new List<Vector3>();
        private Vector3 _safe;

        /// <summary>Ponto de onde a criança sai (no mundo).</summary>
        public Vector3 StartPoint => _start;
        /// <summary>O ponto verde.</summary>
        public Vector3 GoalPoint => _goal;
        /// <summary>Quantos holofotes.</summary>
        public int LampCount => _lamps.Count;
        /// <summary>Onde está o holofote i.</summary>
        public Vector3 LampAt(int i) => _lamps[i].At;
        /// <summary>O ângulo atual do feixe i, graus.</summary>
        public float BeamAngle(int i) => _lamps[i].Angle;
        /// <summary>A luz do holofote i cobre este ponto (no plano)?</summary>
        public bool Lit(int i, Vector3 p) => InBeam(_lamps[i], p, 0f);

        protected override string Kind => ChallengeKinds.Sneak;
        protected override string Icon => "eye";
        protected override string[] HintIcons => new[] { "eye", "flag", "jump" };
        protected override Vector3 GuidePoint => _goal;
        protected override IReadOnlyList<Vector3> TrailPoints => new[] { _start, _goal };

        protected override void Build(Params args)
        {
            _len = Mathf.Max(3f, args.GetFloat("len", DefaultLenM));
            _width = Mathf.Max(1f, args.GetFloat("width", DefaultWidthM));
            _degPerS = Mathf.Max(5f, args.GetFloat("speed", DefaultDegPerS));
            _start = Ground(transform.position);
            var goals = ParsePath(args.GetString("goal"));
            _goal = goals.Count > 0 ? goals[0] : Ground(transform.position + new Vector3(12f, 0f, 0f));
            _startDist = Mathf.Max(1f, Vector3.Distance(_start, _goal));
            var lamps = ParsePath(args.GetString("lamps"));
            if (lamps.Count == 0) lamps.Add(Ground((_start + _goal) * 0.5f + new Vector3(0f, 0f, 3f)));
            for (var i = 0; i < lamps.Count; i++) _lamps.Add(BuildLamp(i, lamps[i]));
            // Esconderidos azuis ao longo do caminho: a criança descansa neles e, se for pega, volta ao último.
            var pads = Mathf.Clamp(Mathf.FloorToInt(_startDist / PadEveryM), 1, 4);
            for (var i = 1; i <= pads; i++)
            {
                var at = Ground(Vector3.Lerp(_start, _goal, i / (pads + 1f)));
                _pads.Add(at);
                var pad = new GameObject("SneakPad" + i).transform;
                pad.SetParent(transform, false);
                pad.position = at;
                Art.Part(PrimitiveType.Cylinder, pad, Vector3.up * 0.04f, new Vector3(PadM * 2f, 0.04f, PadM * 2f), PadColor);
                Art.Part(PrimitiveType.Cylinder, pad, Vector3.up * 0.7f, new Vector3(0.1f, 0.7f, 0.1f), Color.white);
                Art.Part(PrimitiveType.Sphere, pad, Vector3.up * 1.5f, Vector3.one * 0.45f, PadColor);
            }
            _safe = _start;
            _goalMark = new GameObject("SneakGoal").transform;
            _goalMark.SetParent(transform, false);
            _goalMark.position = _goal;
            Art.Part(PrimitiveType.Cylinder, _goalMark, Vector3.up * 0.04f, new Vector3(GoalM * 2f, 0.04f, GoalM * 2f), new Color(0.45f, 1f, 0.55f));
            Art.Part(PrimitiveType.Cylinder, _goalMark, Vector3.up * 1.2f, new Vector3(0.08f, 1.2f, 0.08f), Color.white);
            Art.Part(PrimitiveType.Cube, _goalMark, new Vector3(0.4f, 2.1f, 0f), new Vector3(0.8f, 0.5f, 0.05f), new Color(0.35f, 0.9f, 0.45f));
        }

        // Poste com a cabeça de luz no alto e o feixe achatado no chão, girando em torno do poste.
        private Lamp BuildLamp(int i, Vector3 at)
        {
            var root = new GameObject("Lamp" + i).transform;
            root.SetParent(transform, false);
            root.position = at;
            Art.Part(PrimitiveType.Cylinder, root, Vector3.up * 1f, new Vector3(0.3f, 1f, 0.3f), PoleColor);
            Art.Part(PrimitiveType.Sphere, root, Vector3.up * 2.2f, Vector3.one * 0.7f, BeamColor);
            var pivot = new GameObject("Beam").transform;
            pivot.SetParent(root, false);
            var strip = Art.Part(PrimitiveType.Cube, pivot, new Vector3(0f, 0.07f, _len * 0.5f), new Vector3(_width, 0.04f, _len), BeamColor);
            strip.name = "Strip";
            return new Lamp { At = at, Beam = pivot, Angle = i * 140f, Dir = i % 2 == 0 ? 1f : -1f, Start = i * 140f };
        }

        protected override void ResetChallenge()
        {
            foreach (var l in _lamps) l.Angle = l.Start;
            _pause = 0f;
            _safe = _start;
            Spin(0f);
            var show = Phase != ChallengePhase.Off && Phase != ChallengePhase.Won;
            foreach (var l in _lamps) l.Beam.parent.gameObject.SetActive(show);
            _goalMark.gameObject.SetActive(show);
        }

        protected override bool ReadyToStart() => Near(_start, StartM, 4f);

        protected override void OnBegin() => Game.Audio.Play(Cue.Whistle, _start);

        // Os feixes giram sempre que a fase está viva (a criança vê o padrão antes de ir).
        protected override void TickAlways(float dt)
        {
            if (Phase == ChallengePhase.Off || !ClockRuns) return;
            if (_pause > 0f) { _pause -= dt; return; }
            Spin(dt);
        }

        private void Spin(float dt)
        {
            foreach (var l in _lamps)
            {
                l.Angle += l.Dir * _degPerS * Tuning.SpeedFactor * dt;
                l.Beam.localRotation = Quaternion.Euler(0f, l.Angle, 0f);
            }
        }

        // O ponto está no feixe: entre o poste e a ponta, de lado menos que a meia largura (mais margem).
        private bool InBeam(Lamp l, Vector3 p, float margin)
        {
            var d = p - l.At;
            d.y = 0f;
            var dir = Quaternion.Euler(0f, l.Angle, 0f) * Vector3.forward;
            var along = Vector3.Dot(d, dir);
            if (along < HeadM || along > _len + margin) return false;
            var side = Mathf.Abs(Vector3.Dot(d, Vector3.Cross(Vector3.up, dir)));
            return side <= _width * 0.5f / Mathf.Max(1f, Tuning.ReachFactor * 0.9f) + margin;
        }

        protected override void TickRunning(float dt)
        {
            if (Player == null) return;
            var feet = Player.Body.position;
            if (Near(_goal, GoalM)) { Win(); return; }
            foreach (var p in _pads)
                if (Near(p, PadM)) _safe = p;
            if (_pause > 0f || Near(_safe, PadM)) return;
            foreach (var l in _lamps)
            {
                if (feet.y - l.At.y > JumpClearM || !InBeam(l, feet, 0f)) continue;
                // A luz pegou: apito, a luz para um instante e a criança volta ao último esconderijo (um coração, como num buraco).
                Game.Audio.Play(Cue.Whistle, Player.Center, 0.8f);
                Player.RespawnPoint = _safe;
                _pause = CaughtPauseS;
                Setback();
                return;
            }
        }

        // Cena de apresentação: os feixes giram e o robozinho passa entre eles até o ponto verde.
        protected override MechanicIntroSpec IntroSpec()
        {
            var last = 0f;
            return new MechanicIntroSpec
            {
                Danger = _lamps[0].At, Goal = _goal, ActionIcon = "eye", GoalIcon = "flag", Ghost = new[] { _start, _goal },
                Pose = (t, intro) =>
                {
                    var dt = Mathf.Max(0f, t - last);
                    last = t;
                    Spin(dt);
                }
            };
        }

        protected override void Measure(out float fill, out int pips, out int pipsDone, out bool low)
        {
            fill = 1f - Mathf.Clamp01(Vector3.Distance(Player != null ? Player.Body.position : _start, _goal) / _startDist);
            pips = 0;
            pipsDone = 0;
            low = false;
        }
    }
}
