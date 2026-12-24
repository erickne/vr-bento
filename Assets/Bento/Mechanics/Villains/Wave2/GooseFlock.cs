using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "geese" (visual "flock"): bando de quatro gansos em V voando na altura da cabeça, indo e voltando numa faixa (lane= metros).
    /// Buzinam e aceleram quando a criança está na frente. Vence: pular por cima ou sair da faixa; cada pisão ou bolha
    /// derruba um ganso do bando.
    /// </summary>
    public sealed class GooseFlock : Flyer
    {
        public const float HeadM = 1.2f;          // altura do bando: dá para pular por cima
        public const float DefaultLaneM = 14f;
        public const float AheadM = 7f;           // criança na frente: buzina e acelera
        public const float RushFactor = 1.8f;
        public const float HonkS = 0.6f;
        public const float CatchM = 1.3f;
        public const int Birds = 4;

        private readonly Transform[] _birds = new Transform[Birds];
        private Vector3 _a, _b;
        private bool _toB = true;
        private float _honk;

        /// <summary>Quantos gansos ainda voam.</summary>
        public int BirdsLeft { get; private set; } = Birds;
        public bool Rushing { get; private set; }

        protected override string Type => "flock";
        protected override string Voice => "geese";
        protected override float DefaultScale => 1.3f;
        protected override float DefaultSpeedMps => 3.2f;
        protected override float FlyHeightM => HeadM;
        protected override float Width => 1.6f;

        protected override void Begin(Params args)
        {
            for (var i = 0; i < Birds; i++) _birds[i] = Body.Get("Bird" + i);
            var lane = Mathf.Max(3f, args.GetFloat("lane", DefaultLaneM));
            _a = Home;
            _b = Home + transform.forward * lane;
        }

        protected override void Think(float dt)
        {
            var goal = _toB ? _b : _a;
            var dir = MoveMath.Planar(goal - transform.position);
            if (dir.magnitude < 0.4f) { _toB = !_toB; Rushing = false; return; }
            var ahead = Vector3.Dot(MoveMath.Planar(Player.Body.position - transform.position), dir.normalized);
            var near = ahead > 0f && ahead < AheadM && PlayerDistance < AheadM && !Fair.InSafeZone(Player.Body.position);
            if (near && !Rushing) { Rushing = true; _honk = HonkS; Game.Audio.Play(Cue.VillainHonk, transform.position); }
            if (_honk > 0f) { _honk -= dt; Alert = true; } else Alert = false;
            var speed = Speed * (Rushing && _honk <= 0f ? RushFactor : 1f);
            FlyTo(Above(transform.position + dir.normalized * speed * dt, HeadM), speed, dt);
            Face(dir, dt, 6f);
            Flap(Rushing ? 5f : 3f, 35f);
            for (var i = 0; i < Birds; i++)
                if (_birds[i] != null) _birds[i].localPosition = new Vector3(_birds[i].localPosition.x, Mathf.Sin(Time.time * 3f + i) * 0.08f, _birds[i].localPosition.z);
            if (Touching(CatchM)) Catch();
        }

        // Cada golpe derruba um ganso; o bando fica do tamanho da vida que sobra.
        protected override void Hurt()
        {
            var show = Mathf.Clamp(Mathf.CeilToInt(Birds * (float)HitsLeft / HitsMax), 1, Birds);
            for (var i = 0; i < Birds; i++) if (_birds[i] != null) _birds[i].gameObject.SetActive(i < show);
            BirdsLeft = show;
            Rushing = false;
        }
    }
}
