using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Resgate ("rescue"): bichinhos presos em gaiolas (tristes, pulando de leve); encostar na gaiola abre a porta e o
    /// bichinho comemora. Abrir todas antes de a barra do tempo acabar. O tempo liga perto da primeira gaiola; se acaba,
    /// as portas fecham de novo (ninguém se machuca, nenhum coração). Argumentos: id; points "x,z|..." (metros desta
    /// peça); time (s no Normal); species (bicho das gaiolas).
    /// </summary>
    public sealed class CageRescue : MissionChallenge
    {
        private const float DefaultTimeS = 30f;
        private const float StartM = 6f;
        private const float OpenM = 1.4f;               // encostar na gaiola
        private const float CageRadiusM = 0.7f;
        private const float CageHeightM = 1.2f;
        private const int Bars = 8;
        private const float DoorOpenS = 0.4f;
        private const float HopM = 0.12f;
        private const float LowFraction = 0.25f;
        private static readonly Color BarColor = new Color(0.55f, 0.5f, 0.6f);
        private static readonly Color RoofColor = new Color(0.75f, 0.45f, 0.25f);
        private static readonly Color[] Fur = { new Color(0.95f, 0.85f, 0.7f), new Color(0.8f, 0.6f, 0.4f), new Color(0.95f, 0.95f, 0.95f) };

        private sealed class Cage
        {
            public Vector3 At;
            public Transform Door, Animal;
            public CreatureLook Look;
            public bool Open;
            public float DoorT;
        }

        private readonly List<Cage> _cages = new List<Cage>();
        private readonly List<Vector3> _points = new List<Vector3>();
        private float _baseTime, _timeLeft, _timeTotal;
        private int _opened, _lastTick;
        private string _species;

        /// <summary>Quantas gaiolas.</summary>
        public int Count => _cages.Count;
        /// <summary>Abertas nesta tentativa.</summary>
        public int Opened => _opened;
        /// <summary>Segundos que faltam (só correndo).</summary>
        public float TimeLeft => _timeLeft;
        /// <summary>Onde fica a gaiola i, no mundo.</summary>
        public Vector3 CageAt(int i) => _cages[i].At;
        /// <summary>A gaiola i está aberta?</summary>
        public bool IsOpen(int i) => _cages[i].Open;

        protected override string Kind => ChallengeKinds.Rescue;
        protected override string Icon => "rescue";
        protected override string[] HintIcons => new[] { "rescue", "hand", "clock" };
        protected override Vector3 GuidePoint
        {
            get
            {
                var best = transform.position;
                var bestM = float.MaxValue;
                var from = Player != null ? Player.Center : transform.position;
                foreach (var c in _cages)
                {
                    if (c.Open) continue;
                    var m = Vector3.Distance(from, c.At);
                    if (m < bestM) { bestM = m; best = c.At; }
                }
                return best;
            }
        }
        protected override IReadOnlyList<Vector3> TrailPoints => _points;

        protected override void Build(Params args)
        {
            _baseTime = Mathf.Max(5f, args.GetFloat("time", DefaultTimeS));
            _species = args.GetString("species", "bunny");
            _points.AddRange(ParsePath(args.GetString("points")));
            if (_points.Count == 0) _points.Add(transform.position);
            for (var i = 0; i < _points.Count; i++) _cages.Add(BuildCage(i, _points[i]));
        }

        // Gaiola redonda de grades com telhadinho; a porta é uma grade larga na frente que gira para o lado ao abrir.
        private Cage BuildCage(int i, Vector3 at)
        {
            var root = new GameObject("Cage" + i).transform;
            root.SetParent(transform, false);
            root.position = at;
            root.rotation = Quaternion.Euler(0f, i * 47f, 0f);
            for (var k = 1; k < Bars; k++)
            {
                var a = k * Mathf.PI * 2f / Bars;
                Art.Part(PrimitiveType.Cylinder, root, new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * CageRadiusM + Vector3.up * CageHeightM * 0.5f,
                    new Vector3(0.06f, CageHeightM * 0.5f, 0.06f), BarColor);
            }
            Art.Part(PrimitiveType.Cylinder, root, Vector3.up * CageHeightM, new Vector3(CageRadiusM * 2.3f, 0.08f, CageRadiusM * 2.3f), RoofColor);
            Art.Part(PrimitiveType.Cylinder, root, Vector3.up * 0.03f, new Vector3(CageRadiusM * 2.1f, 0.03f, CageRadiusM * 2.1f), RoofColor);
            var hinge = new GameObject("Door").transform;
            hinge.SetParent(root, false);
            hinge.localPosition = new Vector3(-0.35f, 0f, CageRadiusM);
            foreach (var x in new[] { 0.12f, 0.35f, 0.58f })
                Art.Part(PrimitiveType.Cylinder, hinge, new Vector3(x, CageHeightM * 0.5f, 0f), new Vector3(0.07f, CageHeightM * 0.5f, 0.07f), Color.white);
            var animal = new GameObject("Animal").transform;
            animal.SetParent(root, false);
            var look = CreatureLook.Build(animal, _species, Fur[i % Fur.Length]);
            animal.localScale = Vector3.one * 0.8f;
            return new Cage { At = at, Door = hinge, Animal = animal, Look = look };
        }

        protected override void ResetChallenge()
        {
            _opened = 0;
            _timeLeft = 0f;
            _timeTotal = 0f;
            _lastTick = -1;
            foreach (var c in _cages)
            {
                c.Open = false;
                c.DoorT = 0f;
                c.Door.localRotation = Quaternion.identity;
                c.Animal.localPosition = Vector3.zero;
                c.Look?.SetHappy(false);
            }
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
            foreach (var c in _cages)
            {
                if (c.Open || !Near(c.At, OpenM * Tuning.ReachFactor)) continue;
                OpenCage(c);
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

        private void OpenCage(Cage c)
        {
            c.Open = true;
            _opened++;
            c.Look?.SetHappy(true);
            Game.Audio.Play(Cue.Creak, c.At, 0.7f);
            Game.Audio.Play(Cue.Chime, c.At, 0.8f);
            if (Phase == ChallengePhase.Running && _opened >= _cages.Count) Win();
        }

        protected override void TickAlways(float dt) => Animate(dt);

        // Porta girando quando abre; bicho preso dá pulinhos tristes, solto pula mais alto.
        private void Animate(float dt)
        {
            foreach (var c in _cages)
            {
                if (c.Open && c.DoorT < 1f) c.DoorT = Mathf.Min(1f, c.DoorT + dt / DoorOpenS);
                c.Door.localRotation = Quaternion.Euler(0f, -100f * c.DoorT, 0f);
                var hop = Mathf.Abs(Mathf.Sin(Time.time * (c.Open ? 7f : 3f) + c.At.x)) * HopM * (c.Open ? 3f : 1f);
                c.Animal.localPosition = Vector3.up * hop + (c.Open ? Vector3.forward * CageRadiusM * 1.6f * c.DoorT : Vector3.zero);
            }
        }

        // Cena de apresentação: o robozinho-fantasma corre de gaiola em gaiola e cada porta abre quando ele chega.
        protected override MechanicIntroSpec IntroSpec()
        {
            var last = 0f;
            return new MechanicIntroSpec
            {
                Danger = _points[0], Goal = _points[_points.Count - 1], ActionIcon = "rescue", GoalIcon = "heart", Ghost = _points,
                Pose = (t, intro) =>
                {
                    var dt = Mathf.Max(0f, t - last);
                    last = t;
                    var g = intro.GhostPosition;
                    if (g != null)
                        foreach (var c in _cages)
                        {
                            if (c.Open) continue;
                            var d = g.Value - c.At;
                            d.y = 0f;
                            if (d.magnitude < 1f) OpenCage(c);
                        }
                    Animate(dt);   // a pausa do mundo desliga o Update deste desafio durante a cena
                }
            };
        }

        protected override void Measure(out float fill, out int pips, out int pipsDone, out bool low)
        {
            fill = _timeTotal > 0f ? _timeLeft / _timeTotal : 1f;
            pips = _cages.Count;
            pipsDone = _opened;
            low = fill < LowFraction;
        }
    }
}
