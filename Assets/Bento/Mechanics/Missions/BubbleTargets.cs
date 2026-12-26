using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Alvos ("targets"): balões-alvo flutuam no ar; estourar todos (com a bolha, ou pulando e encostando) antes de a
    /// barra do tempo acabar. O tempo liga quando a criança chega perto do primeiro. Se acaba, os alvos voltam (sem
    /// perder coração). Argumentos: id; points "x,z|x,y,z|..." (metros desta peça; o alvo fica high acima do chão);
    /// time (s no Normal); high (m); r (raio do alvo, m).
    /// </summary>
    public sealed class BubbleTargets : MissionChallenge
    {
        private const float DefaultTimeS = 25f;
        private const float DefaultHighM = 1.9f;        // alto o bastante para pedir bolha ou pulo
        private const float DefaultRadiusM = 0.55f;
        private const float StartM = 6f;                // perto assim do primeiro alvo: o tempo liga
        private const float TouchExtraM = 0.45f;        // encostar no alvo (pulando) também estoura
        private const float LowFraction = 0.25f;

        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<TargetBalloon> _targets = new List<TargetBalloon>();
        private float _baseTime, _high, _radius;
        private float _timeLeft, _timeTotal;
        private int _popped;
        private int _lastTick;

        /// <summary>Quantos alvos.</summary>
        public int Count => _targets.Count;
        /// <summary>Estourados nesta tentativa.</summary>
        public int Popped => _popped;
        /// <summary>Segundos que faltam (só correndo).</summary>
        public float TimeLeft => _timeLeft;
        /// <summary>O alvo i (centro, no mundo).</summary>
        public Vector3 TargetAt(int i) => _targets[i].BubbleCenter;
        /// <summary>O alvo i já estourou?</summary>
        public bool IsPopped(int i) => _targets[i].Popped;
        /// <summary>Acerta o alvo i como uma bolha faria (para os testes e a captura).</summary>
        public void HitWithBubble(int i) => ((IBubbleTarget)_targets[i]).OnBubbleHit();

        protected override string Kind => ChallengeKinds.Targets;
        protected override string Icon => "targets";
        protected override string[] HintIcons => new[] { "targets", "bubble", "clock" };
        protected override Vector3 GuidePoint
        {
            get
            {
                var best = transform.position;
                var bestM = float.MaxValue;
                var from = Player != null ? Player.Center : transform.position;
                for (var i = 0; i < _targets.Count; i++)
                {
                    if (_targets[i].Popped) continue;
                    var m = Vector3.Distance(from, _points[i]);
                    if (m < bestM) { bestM = m; best = _points[i]; }
                }
                return best;
            }
        }
        protected override IReadOnlyList<Vector3> TrailPoints => _points;

        protected override void Build(Params args)
        {
            _baseTime = Mathf.Max(5f, args.GetFloat("time", DefaultTimeS));
            _high = Mathf.Clamp(args.GetFloat("high", DefaultHighM), 0.8f, 6f);
            _radius = Mathf.Clamp(args.GetFloat("r", DefaultRadiusM), 0.3f, 1.5f);
            _points.AddRange(ParsePath(args.GetString("points")));
            if (_points.Count == 0) _points.Add(transform.position);
            foreach (var p in _points)
                _targets.Add(TargetBalloon.Create(transform, p + Vector3.up * _high, _radius, () => Phase == ChallengePhase.Running, OnPop));
        }

        protected override void ResetChallenge()
        {
            _popped = 0;
            _timeLeft = 0f;
            _timeTotal = 0f;
            _lastTick = -1;
            foreach (var t in _targets) t.Restore();
            var show = Phase != ChallengePhase.Off && Phase != ChallengePhase.Won;
            foreach (var t in _targets) t.gameObject.SetActive(show);
        }

        protected override bool ReadyToStart() => Near(_points[0], StartM, 4f);

        protected override void OnBegin()
        {
            _timeTotal = _baseTime * Tuning.TimeFactor;
            _timeLeft = _timeTotal;
            Game.Audio.Play(Cue.Whistle, _points[0]);
        }

        protected override void TickRunning(float dt)
        {
            _timeLeft -= dt;
            // Encostar pulando também vale (sem bolha a criança não fica presa).
            for (var i = 0; i < _targets.Count; i++)
            {
                var t = _targets[i];
                if (t.Popped) continue;
                if (Player != null && Vector3.Distance(Player.Center, t.BubbleCenter) <= (_radius + TouchExtraM) * Tuning.ReachFactor + 0.4f) t.Pop();
                if (Phase != ChallengePhase.Running) return;
            }
            var whole = Mathf.CeilToInt(_timeLeft);
            if (_timeLeft < _timeTotal * LowFraction && whole != _lastTick)
            {
                _lastTick = whole;
                Game.Audio.Play(Cue.Tick, Player.Center, 0.6f);
            }
            if (_timeLeft <= 0f) Fail(false);
        }

        private void OnPop(TargetBalloon t)
        {
            _popped++;
            Game.Audio.Play(Cue.BubblePop, t.BubbleCenter);
            if (Phase == ChallengePhase.Running && _popped >= _targets.Count) Win();
        }

        // Cena de apresentação: o robozinho-fantasma passa por baixo de cada alvo e ele estoura.
        protected override MechanicIntroSpec IntroSpec() => new MechanicIntroSpec
        {
            Danger = _points[0], Goal = _points[_points.Count - 1], ActionIcon = "bubble", GoalIcon = "targets", Ghost = _points,
            Pose = (t, intro) =>
            {
                var g = intro.GhostPosition;
                if (g == null) return;
                for (var i = 0; i < _targets.Count; i++)
                {
                    if (_targets[i].Popped) continue;
                    var d = g.Value - _points[i];
                    d.y = 0f;
                    if (d.magnitude < 0.8f) _targets[i].Pop();
                }
            }
        };

        protected override void Measure(out float fill, out int pips, out int pipsDone, out bool low)
        {
            fill = _timeTotal > 0f ? _timeLeft / _timeTotal : 1f;
            pips = _targets.Count;
            pipsDone = _popped;
            low = fill < LowFraction;
        }
    }
}
