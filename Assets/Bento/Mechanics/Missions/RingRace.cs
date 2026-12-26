using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Corrida de argolas ("race"): uma fila de argolas brilhantes; passar pela primeira liga a barra do tempo, e é preciso
    /// passar por todas, na ordem, antes de ela acabar. Se o tempo acaba, as argolas apagam e a criança volta à primeira
    /// quando quiser (sem perder coração). Argumentos: id, rings "x,z|x,z|..." (metros desta peça), time (s no Normal), r (m).
    /// </summary>
    public sealed class RingRace : MissionChallenge
    {
        private const float DefaultTimeS = 20f;
        private const float DefaultRadiusM = 1.6f;      // raio da argola (e de quanto perto conta como passar)
        private const float RingHeightM = 1.3f;         // centro da argola acima do chão
        private const int RingBeads = 14;               // bolinhas que formam a argola
        private const float BeadM = 0.34f;
        private const float SpinDegPerS = 40f;
        private const float GlowHz = 2.5f;
        private const float PassedShrink = 0.35f;       // argola passada encolhe para isto
        private const float LowFraction = 0.25f;        // barra vermelha abaixo disto
        private static readonly Color Next = new Color(1f, 0.85f, 0.15f);
        private static readonly Color Later = new Color(0.55f, 0.75f, 1f);
        private static readonly Color Passed = new Color(0.3f, 0.85f, 0.4f);

        private readonly List<Vector3> _rings = new List<Vector3>();
        private readonly List<Transform> _ringViews = new List<Transform>();
        private float _baseTime;
        private float _baseRadius;
        private float _timeLeft;
        private float _timeTotal;
        private int _passed;
        private int _lastTick;

        /// <summary>Quantas argolas a corrida tem.</summary>
        public int Rings => _rings.Count;
        /// <summary>Quantas já foram passadas nesta tentativa.</summary>
        public int Passes => _passed;
        /// <summary>Segundos que faltam (só correndo).</summary>
        public float TimeLeft => _timeLeft;
        /// <summary>Centro da argola i, no mundo.</summary>
        public Vector3 RingAt(int i) => _rings[i];
        /// <summary>Raio de agora (com a dificuldade).</summary>
        public float Radius => _baseRadius * Tuning.ReachFactor;

        protected override string Kind => ChallengeKinds.Race;
        protected override string Icon => "race";
        protected override string[] HintIcons => new[] { "race", "clock", "flag" };
        protected override Vector3 GuidePoint => _rings.Count == 0 ? transform.position : _rings[Mathf.Min(_passed, _rings.Count - 1)];
        protected override IReadOnlyList<Vector3> TrailPoints => _rings;

        protected override void Build(Params args)
        {
            _baseTime = Mathf.Max(3f, args.GetFloat("time", DefaultTimeS));
            _baseRadius = Mathf.Max(0.5f, args.GetFloat("r", DefaultRadiusM));
            foreach (var p in ParsePath(args.GetString("rings"))) _rings.Add(p + Vector3.up * RingHeightM);
            if (_rings.Count == 0) _rings.Add(transform.position + Vector3.up * RingHeightM);
            for (var i = 0; i < _rings.Count; i++) _ringViews.Add(BuildRing(i));
        }

        // Argola de bolinhas em pé, virada para a próxima.
        private Transform BuildRing(int i)
        {
            var root = new GameObject("Ring" + i).transform;
            root.SetParent(transform, false);
            root.position = _rings[i];
            var to = i + 1 < _rings.Count ? _rings[i + 1] - _rings[i] : _rings[i] - _rings[Mathf.Max(0, i - 1)];
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) root.rotation = Quaternion.LookRotation(to, Vector3.up);
            var spin = new GameObject("Spin").transform;
            spin.SetParent(root, false);
            for (var k = 0; k < RingBeads; k++)
            {
                var a = k * Mathf.PI * 2f / RingBeads;
                var bead = Art.Part(PrimitiveType.Sphere, spin, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * _baseRadius, Vector3.one * BeadM, Later);
                bead.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }

        protected override void ResetChallenge()
        {
            _passed = 0;
            _timeLeft = 0f;
            _timeTotal = 0f;
            _lastTick = -1;
            Paint();
        }

        protected override bool ReadyToStart() => _rings.Count > 0 && Near(_rings[0] - Vector3.up * RingHeightM, Radius, RingHeightM * 2f);

        protected override void OnBegin()
        {
            _timeTotal = _baseTime * Tuning.TimeFactor;
            _timeLeft = _timeTotal;
            Pass();
        }

        protected override void TickRunning(float dt)
        {
            _timeLeft -= dt;
            if (_passed < _rings.Count && Near(_rings[_passed] - Vector3.up * RingHeightM, Radius, RingHeightM * 2f)) Pass();
            if (Phase != ChallengePhase.Running) return;
            var whole = Mathf.CeilToInt(_timeLeft);
            if (_timeLeft < _timeTotal * LowFraction && whole != _lastTick)
            {
                _lastTick = whole;
                Game.Audio.Play(Cue.Tick, Player.Center, 0.6f);
            }
            if (_timeLeft <= 0f) Fail(false);
        }

        private void Pass()
        {
            _passed++;
            Game.Audio.Play(Cue.Chime, _rings[_passed - 1]);
            Paint();
            if (_passed >= _rings.Count) Win();
        }

        protected override void TickAlways(float dt)
        {
            for (var i = 0; i < _ringViews.Count; i++)
            {
                var spin = _ringViews[i].GetChild(0);
                spin.Rotate(0f, 0f, SpinDegPerS * dt, Space.Self);
                var glow = i == _passed && Phase != ChallengePhase.Won && Phase != ChallengePhase.Off
                    ? 1f + 0.12f * Mathf.Sin(Time.time * Mathf.PI * 2f * GlowHz) : 1f;
                var size = i < _passed ? PassedShrink : Radius / _baseRadius * glow;
                _ringViews[i].localScale = Vector3.one * size;
            }
        }

        private void Paint()
        {
            for (var i = 0; i < _ringViews.Count; i++)
            {
                var color = i < _passed ? Passed : i == _passed ? Next : Later;
                var material = Art.Paint(color);
                foreach (var r in _ringViews[i].GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = material;
            }
        }

        // Cena de apresentação: o robozinho-fantasma corre pelas argolas e cada uma acende (verde) quando ele passa.
        protected override MechanicIntroSpec IntroSpec()
        {
            if (_rings.Count == 0) return null;
            var ground = new List<Vector3>();
            foreach (var r in _rings) ground.Add(r - Vector3.up * RingHeightM);
            return new MechanicIntroSpec
            {
                Danger = ground[0], Goal = ground[ground.Count - 1], ActionIcon = "race", GoalIcon = "flag", Ghost = ground,
                Pose = (t, intro) =>
                {
                    var g = intro.GhostPosition;
                    if (g == null || _passed >= _rings.Count) return;
                    var d = g.Value - (_rings[_passed] - Vector3.up * RingHeightM);
                    d.y = 0f;
                    if (d.magnitude > _baseRadius) return;
                    _passed++;
                    Game.Audio.Play(Cue.Chime, _rings[_passed - 1], 0.6f);
                    Paint();
                }
            };
        }

        protected override void Measure(out float fill, out int pips, out int pipsDone, out bool low)
        {
            fill = _timeTotal > 0f ? _timeLeft / _timeTotal : 1f;
            pips = _rings.Count;
            pipsDone = _passed;
            low = fill < LowFraction;
        }
    }
}
