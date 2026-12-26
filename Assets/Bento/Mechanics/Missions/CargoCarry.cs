using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Transporte ("carry"): ovos grandes esperam em lugares espalhados. A criança pega um (encostando), leva nas costas
    /// até o ninho e volta para o próximo, antes de a barra do tempo acabar. Cair ou acabar o tempo devolve os ovos aos
    /// lugares (nenhum coração a mais). Argumentos: id; pick "x,z|..." (onde cada ovo fica, metros desta peça);
    /// nest "x,z" (o ninho); time (s no Normal).
    /// </summary>
    public sealed class CargoCarry : MissionChallenge
    {
        private const float DefaultTimeS = 50f;
        private const float StartM = 5f;
        private const float PickM = 1.6f;
        private const float NestM = 2.1f;
        private const float CarryAboveM = 1.5f;         // o ovo vai acima da cabeça
        private const float LowFraction = 0.25f;
        private static readonly Color[] EggColors = { new Color(1f, 0.95f, 0.8f), new Color(0.8f, 0.95f, 1f), new Color(1f, 0.85f, 0.9f), new Color(0.85f, 1f, 0.85f) };
        private static readonly Color NestColor = new Color(0.65f, 0.45f, 0.25f);

        private sealed class Egg
        {
            public Transform T;
            public Vector3 Home;
            public bool Delivered;
        }

        private readonly List<Egg> _eggs = new List<Egg>();
        private Vector3 _nest;
        private Transform _nestMark;
        private Egg _carried;
        private float _baseTime, _timeLeft, _timeTotal;
        private int _delivered, _lastTick;

        /// <summary>Quantos ovos.</summary>
        public int Count => _eggs.Count;
        /// <summary>Quantos já estão no ninho.</summary>
        public int Delivered => _delivered;
        /// <summary>A criança está carregando um ovo.</summary>
        public bool Carrying => _carried != null;
        /// <summary>Onde está o ovo i, no mundo.</summary>
        public Vector3 EggAt(int i) => _eggs[i].T.position;
        /// <summary>Onde o ovo i espera (lugar de origem).</summary>
        public Vector3 HomeAt(int i) => _eggs[i].Home;
        /// <summary>O ninho.</summary>
        public Vector3 NestAt => _nest;
        /// <summary>Segundos que faltam (só correndo).</summary>
        public float TimeLeft => _timeLeft;

        protected override string Kind => ChallengeKinds.Carry;
        protected override string Icon => "backpack";
        protected override string[] HintIcons => new[] { "backpack", "home", "clock" };
        protected override Vector3 GuidePoint
        {
            get
            {
                if (_carried != null) return _nest;
                var best = _nest;
                var bestM = float.MaxValue;
                var from = Player != null ? Player.Center : transform.position;
                foreach (var e in _eggs)
                {
                    if (e.Delivered) continue;
                    var m = Vector3.Distance(from, e.Home);
                    if (m < bestM) { bestM = m; best = e.Home; }
                }
                return best;
            }
        }
        protected override IReadOnlyList<Vector3> TrailPoints => _eggs.Count > 0 ? new[] { _eggs[0].Home, _nest } : null;

        protected override void Build(Params args)
        {
            _baseTime = Mathf.Max(10f, args.GetFloat("time", DefaultTimeS));
            var picks = ParsePath(args.GetString("pick"));
            if (picks.Count == 0) picks.Add(Ground(transform.position));
            var nests = ParsePath(args.GetString("nest"));
            _nest = nests.Count > 0 ? nests[0] : Ground(transform.position + new Vector3(10f, 0f, 0f));
            for (var i = 0; i < picks.Count; i++)
            {
                var t = new GameObject("Egg" + i).transform;
                t.SetParent(transform, false);
                Art.Part(PrimitiveType.Sphere, t, Vector3.up * 0.55f, new Vector3(0.75f, 1.0f, 0.75f), EggColors[i % EggColors.Length]);
                Art.Part(PrimitiveType.Cylinder, t, Vector3.up * 0.55f, new Vector3(0.78f, 0.06f, 0.78f), new Color(1f, 0.45f, 0.4f));
                _eggs.Add(new Egg { T = t, Home = picks[i] });
            }
            _nestMark = new GameObject("Nest").transform;
            _nestMark.SetParent(transform, false);
            _nestMark.position = _nest;
            Art.Part(PrimitiveType.Cylinder, _nestMark, Vector3.up * 0.06f, new Vector3(NestM * 1.6f, 0.06f, NestM * 1.6f), NestColor);
            Art.Part(PrimitiveType.Cylinder, _nestMark, Vector3.up * 0.04f, new Vector3(NestM * 2f, 0.04f, NestM * 2f), new Color(0.45f, 1f, 0.55f));
            Art.Part(PrimitiveType.Cylinder, _nestMark, Vector3.up * 1.6f, new Vector3(0.1f, 1.6f, 0.1f), Color.white);
            Art.Part(PrimitiveType.Sphere, _nestMark, Vector3.up * 3.3f, Vector3.one * 0.7f, new Color(0.45f, 1f, 0.55f));
        }

        protected override void ResetChallenge()
        {
            _carried = null;
            _delivered = 0;
            _timeLeft = 0f;
            _timeTotal = 0f;
            _lastTick = -1;
            foreach (var e in _eggs) { e.Delivered = false; e.T.position = e.Home; }
            var show = Phase != ChallengePhase.Off && Phase != ChallengePhase.Won;
            foreach (var e in _eggs) e.T.gameObject.SetActive(show);
            _nestMark.gameObject.SetActive(show);
        }

        protected override bool ReadyToStart() => Near(_eggs[0].Home, StartM, 4f) || Near(_nest, StartM, 4f);

        protected override void OnBegin()
        {
            _timeTotal = _baseTime * Tuning.TimeFactor;
            _timeLeft = _timeTotal;
            Game.Audio.Play(Cue.Whistle, _nest);
        }

        protected override void TickRunning(float dt)
        {
            _timeLeft -= dt;
            if (_carried == null)
            {
                foreach (var e in _eggs)
                {
                    if (e.Delivered || !Near(e.T.position, PickM * Tuning.ReachFactor)) continue;
                    _carried = e;
                    Game.Audio.Play(Cue.Collect, e.T.position);
                    break;
                }
            }
            else if (Near(_nest, NestM * Tuning.ReachFactor))
            {
                var e = _carried;
                _carried = null;
                e.Delivered = true;
                e.T.position = _nest + Slot(_delivered);
                _delivered++;
                Game.Audio.Play(Cue.Deliver, _nest);
                if (_delivered >= _eggs.Count) { Win(); return; }
            }
            var whole = Mathf.CeilToInt(_timeLeft);
            if (_timeLeft < _timeTotal * LowFraction && whole != _lastTick)
            {
                _lastTick = whole;
                Game.Audio.Play(Cue.Tick, Player.Center, 0.6f);
            }
            if (_timeLeft <= 0f) Fail(false);
        }

        protected override void TickAlways(float dt)
        {
            if (_carried != null && Player != null)
                _carried.T.position = Player.Body.position + Vector3.up * (CarryAboveM + 0.9f) + Vector3.up * (Mathf.Sin(Time.time * 6f) * 0.06f);
        }

        // Os ovos já entregues ficam amontoados no ninho.
        private static Vector3 Slot(int i)
        {
            var a = i * 2.1f;
            return new Vector3(Mathf.Sin(a), 0.1f + (i / 3) * 0.7f, Mathf.Cos(a)) * (i % 3 == 0 ? 0f : 0.55f);
        }

        // Cena de apresentação: o robozinho pega um ovo, o leva (o ovo vai em cima dele) e o deixa no ninho.
        protected override MechanicIntroSpec IntroSpec()
        {
            if (_eggs.Count == 0) return null;
            return new MechanicIntroSpec
            {
                Danger = _eggs[0].Home, Goal = _nest, ActionIcon = "backpack", GoalIcon = "home", Ghost = new[] { _eggs[0].Home, _nest },
                Pose = (t, intro) =>
                {
                    var g = intro.GhostPosition;
                    if (g == null) return;
                    var arrived = Vector3.Distance(g.Value, _nest) < NestM * 0.8f;
                    _eggs[0].T.position = arrived ? _nest + Slot(0) : g.Value + Vector3.up * 3.2f;
                }
            };
        }

        protected override void Measure(out float fill, out int pips, out int pipsDone, out bool low)
        {
            fill = _timeTotal > 0f ? _timeLeft / _timeTotal : 1f;
            pips = _eggs.Count;
            pipsDone = _delivered;
            low = fill < LowFraction;
        }
    }
}
