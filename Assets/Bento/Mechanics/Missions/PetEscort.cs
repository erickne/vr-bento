using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Escolta ("escort"): um bichinho assustado anda pelo caminho até o cercadinho, mas só enquanto a criança está por
    /// perto; se ela corre na frente, ele espera. Levar o bichinho até o fim antes de a barra do tempo acabar. Se acaba,
    /// ele volta ao começo (ninguém se machuca, nenhum coração). Argumentos: id; path "x,z|..." (metros desta peça; o
    /// último ponto é o cercadinho); time (s no Normal); speed (m/s do bichinho); species.
    /// </summary>
    public sealed class PetEscort : MissionChallenge
    {
        private const float DefaultTimeS = 60f;
        private const float DefaultSpeedMps = 2.6f;
        private const float FollowM = 7f;               // longe disto da criança, o bichinho espera
        private const float StartM = 5f;
        private const float ArriveM = 0.3f;
        private const float HopM = 0.12f;
        private const float LowFraction = 0.25f;
        private static readonly Color PenColor = new Color(0.55f, 1f, 0.6f);

        private readonly List<Vector3> _path = new List<Vector3>();
        private Transform _pet, _view, _pen;
        private CreatureLook _look;
        private string _species;
        private float _baseTime, _baseSpeed, _timeLeft, _timeTotal;
        private int _next, _lastTick;
        private bool _waiting;

        /// <summary>Onde o bichinho está.</summary>
        public Vector3 PetPosition => _pet.position;
        /// <summary>O cercadinho (último ponto do caminho).</summary>
        public Vector3 PenAt => _path[_path.Count - 1];
        /// <summary>Segundos que faltam (só correndo).</summary>
        public float TimeLeft => _timeLeft;
        /// <summary>O bichinho parou esperando a criança.</summary>
        public bool Waiting => _waiting;
        /// <summary>O caminho, no mundo.</summary>
        public IReadOnlyList<Vector3> Path => _path;

        protected override string Kind => ChallengeKinds.Escort;
        protected override string Icon => "friends";
        protected override string[] HintIcons => new[] { "friends", "flag", "clock" };
        // A seta aponta o bichinho quando a criança está longe dele; perto, o próximo ponto do caminho.
        protected override Vector3 GuidePoint
        {
            get
            {
                if (_pet == null) return transform.position;
                if (Player == null || Flat(Player.Center, _pet.position) > FollowM * 0.7f) return _pet.position;
                return _path[Mathf.Clamp(_next, 0, _path.Count - 1)];
            }
        }
        protected override IReadOnlyList<Vector3> TrailPoints => _path;

        protected override void Build(Params args)
        {
            _baseTime = Mathf.Max(10f, args.GetFloat("time", DefaultTimeS));
            _baseSpeed = Mathf.Max(0.8f, args.GetFloat("speed", DefaultSpeedMps));
            _species = args.GetString("species", "bunny");
            _path.AddRange(ParsePath(args.GetString("path")));
            if (_path.Count < 2)
            {
                _path.Clear();
                _path.Add(Ground(transform.position));
                _path.Add(Ground(transform.position + new Vector3(10f, 0f, 0f)));
            }
            _pet = new GameObject("Pet").transform;
            _pet.SetParent(transform, false);
            _view = new GameObject("PetView").transform;
            _view.SetParent(_pet, false);
            _look = CreatureLook.Build(_view, _species, new Color(0.95f, 0.85f, 0.7f));
            _view.localScale = Vector3.one * 0.9f;
            // O cercadinho: um anel verde no chão, quatro estacas e uma bandeira, de longe se vê onde acaba.
            _pen = new GameObject("PetPen").transform;
            _pen.SetParent(transform, false);
            _pen.position = PenAt;
            Art.Part(PrimitiveType.Cylinder, _pen, Vector3.up * 0.04f, new Vector3(3.4f, 0.04f, 3.4f), PenColor);
            for (var k = 0; k < 4; k++)
            {
                var a = k * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Art.Part(PrimitiveType.Cylinder, _pen, new Vector3(Mathf.Sin(a), 0.5f, Mathf.Cos(a)) * 1.6f, new Vector3(0.14f, 0.5f, 0.14f), new Color(0.75f, 0.5f, 0.3f));
            }
            Art.Part(PrimitiveType.Cylinder, _pen, Vector3.up * 1.4f, new Vector3(0.06f, 1.4f, 0.06f), Color.white);
            Art.Part(PrimitiveType.Cube, _pen, new Vector3(0.4f, 2.5f, 0f), new Vector3(0.8f, 0.5f, 0.05f), new Color(1f, 0.4f, 0.35f));
        }

        protected override void ResetChallenge()
        {
            _next = 1;
            _timeLeft = 0f;
            _timeTotal = 0f;
            _lastTick = -1;
            _waiting = false;
            _pet.position = _path[0];
            _pet.rotation = Quaternion.LookRotation(Flat(_path[1] - _path[0]), Vector3.up);
            _view.localPosition = Vector3.zero;
            _look?.SetHappy(false);
            var show = Phase != ChallengePhase.Off && Phase != ChallengePhase.Won;
            _pet.gameObject.SetActive(show);
            _pen.gameObject.SetActive(show);
        }

        protected override bool ReadyToStart() => Near(_path[0], StartM, 4f);

        protected override void OnBegin()
        {
            _timeTotal = _baseTime * Tuning.TimeFactor;
            _timeLeft = _timeTotal;
            Game.Audio.Play(Cue.Whistle, _path[0]);
        }

        protected override void TickRunning(float dt)
        {
            _timeLeft -= dt;
            var near = Player != null && Flat(Player.Center, _pet.position) <= FollowM * Tuning.ReachFactor;
            _waiting = !near;
            if (near) Step(_baseSpeed * Tuning.SpeedFactor, dt);
            else Hop(0f);
            if (Phase != ChallengePhase.Running) return;
            var whole = Mathf.CeilToInt(_timeLeft);
            if (_timeLeft < _timeTotal * LowFraction && whole != _lastTick)
            {
                _lastTick = whole;
                Game.Audio.Play(Cue.Tick, Player.Center, 0.6f);
            }
            if (_timeLeft <= 0f) Fail(false);
        }

        // Anda um pedaço do caminho; chegando no fim, a escolta está feita.
        private void Step(float speed, float dt)
        {
            var meters = speed * dt;
            while (meters > 0f && _next < _path.Count)
            {
                var to = _path[_next] - _pet.position;
                to.y = 0f;
                var d = to.magnitude;
                if (d <= meters + ArriveM * 0.1f) { _pet.position = Ground(new Vector3(_path[_next].x, _pet.position.y, _path[_next].z)); meters -= d; _next++; continue; }
                _pet.position = Ground(_pet.position + to / d * meters + Vector3.up * 0.5f);
                _pet.rotation = Quaternion.LookRotation(to, Vector3.up);
                meters = 0f;
            }
            Hop(speed);
            if (_next >= _path.Count && Phase == ChallengePhase.Running) Win();
        }

        private void Hop(float speed) => _view.localPosition = Vector3.up * (speed > 0f ? Mathf.Abs(Mathf.Sin(Time.time * 9f)) * HopM : 0f);

        protected override void OnWon() => _look?.SetHappy(true);

        protected override void TickAlways(float dt)
        {
            if (Phase == ChallengePhase.Won && _view != null) _view.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 7f)) * HopM * 3f);
        }

        // Cena de apresentação: o bichinho anda sozinho pelo caminho (a ação), com o cercadinho brilhando no fim.
        protected override MechanicIntroSpec IntroSpec()
        {
            var last = 0f;
            return new MechanicIntroSpec
            {
                Danger = _path[0], DangerActor = _pet, Goal = PenAt, ActionIcon = "friends", GoalIcon = "home",
                Pose = (t, intro) =>
                {
                    var dt = Mathf.Max(0f, t - last);
                    last = t;
                    if (t < intro.ActionAtS) { Hop(0f); return; }
                    Step(_baseSpeed * 1.6f, dt);
                }
            };
        }

        protected override void Measure(out float fill, out int pips, out int pipsDone, out bool low)
        {
            fill = _timeTotal > 0f ? _timeLeft / _timeTotal : 1f;
            pips = _path.Count - 1;
            pipsDone = Mathf.Max(0, _next - 1);
            low = fill < LowFraction;
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, 0f, a.z - b.z).magnitude;
        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 0.0001f ? Vector3.forward : v; }
    }
}
