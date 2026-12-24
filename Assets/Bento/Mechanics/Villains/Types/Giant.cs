using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "giant": gigante de pedra (umas 3 vezes o robô) que anda devagar fazendo o chão tremer. De tempos em tempos
    /// ergue o pé (aviso) e pisa: sai um anel de poeira pelo chão; quem pula por cima escapa, quem está no chão é
    /// empurrado. Depois do pisão senta cansado: aí a cabeça fica baixa para o pisão. A bolha pega sempre.
    /// </summary>
    public sealed class Giant : Baddie
    {
        public const float StompEveryS = 4.5f;    // pausa entre pisões
        public const float LiftS = 1.1f;          // pé no alto (aviso)
        public const float RingMps = 7f;          // velocidade do anel
        public const float RingMaxM = 7f;
        public const float RingBandM = 0.7f;      // largura do anel que empurra
        public const float RingJumpM = 0.35f;     // pés acima do chão disto: pulou por cima
        public const float PushMps = 6f;
        public const float SitS = 2.4f;           // sentado cansado
        public const float SitTop = 0.55f;        // cabeça desce a isto da altura
        public const float StartRangeM = 9f;

        private MoveClock _clock;
        private Transform _footL, _footR;
        private Transform _ring;
        private float _ringR = -1f;
        private bool _ringHit;

        /// <summary>Raio atual do anel de poeira (negativo: sem anel).</summary>
        public float RingRadius => _ringR;
        /// <summary>Fase do pisão.</summary>
        public MovePhase StompPhase => _clock.Phase;

        protected override string Type => "giant";
        protected override float DefaultScale => 2.6f;
        protected override float DefaultSpeedMps => 1.6f;
        protected override float DefaultSightM => 14f;
        protected override BaddieSize Size => BaddieSize.Big;
        protected override float StompTopM => _clock != null && _clock.Phase == MovePhase.Weak ? HeightM * SitTop : HeightM;

        protected override void Setup(Params args)
        {
            _footL = Body.Get("FootL");
            _footR = Body.Get("FootR");
            _clock = new MoveClock(LiftS * Pace.Warn, 0.15f, SitS * Pace.Weak, StompEveryS * Pace.Rest, 2f * Pace.Rest);
            EnsureKit();
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            var before = _clock.Phase;
            _clock.Tick(dt);
            if (before == MovePhase.Act && _clock.Phase != MovePhase.Act) Slam();
            Alert = _clock.Phase == MovePhase.Warn;
            UpdateRing(dt);
            var lift = _clock.Phase == MovePhase.Warn ? Mathf.Sin(_clock.Progress * Mathf.PI * 0.5f) * 0.5f : 0f;
            _footR.localPosition = new Vector3(_footR.localPosition.x, lift, 0f);
            Model.localScale = new Vector3(Scale, Scale * (_clock.Phase == MovePhase.Weak ? SitTop + 0.15f : 1f), Scale);
            if (_clock.Busy || Moves.Busy) return;
            if (!engaged) { GoHome(dt); return; }
            if (Touching()) { Catch(); return; }
            if (PlayerDistance < StartRangeM && !Fair.PlayerSafe && _clock.Start()) { Alert = true; return; }
            Walk(ToPlayer, Speed, dt);
            var swing = Mathf.Sin(Time.time * 3f) * 0.12f;
            _footL.localPosition = new Vector3(_footL.localPosition.x, Mathf.Max(0f, swing), 0f);
        }

        private void Slam()
        {
            Game.Audio.Play(Cue.VillainLand, transform.position, 1f);
            Game.Audio.Play(Cue.VillainDizzy, transform.position, 0.6f);
            _ringR = 0.5f;
            _ringHit = false;
            if (_ring == null)
            {
                _ring = new GameObject("DustRing").transform;
                _ring.SetParent(transform.parent, false);
                for (var i = 0; i < 16; i++)
                {
                    var a = i * Mathf.PI * 2f / 16f;
                    Art.Part(PrimitiveType.Sphere, _ring, new Vector3(Mathf.Sin(a), 0.15f, Mathf.Cos(a)), new Vector3(0.35f, 0.25f, 0.35f), new Color(0.85f, 0.75f, 0.55f));
                }
            }
            _ring.gameObject.SetActive(true);
        }

        private void UpdateRing(float dt)
        {
            if (_ringR < 0f) return;
            _ringR += RingMps * dt;
            _ring.position = new Vector3(transform.position.x, transform.position.y, transform.position.z);
            foreach (Transform dot in _ring)
            {
                var d = dot.localPosition; d.y = 0f;
                dot.localPosition = d.normalized * _ringR + Vector3.up * 0.15f;
            }
            if (!_ringHit && !Fair.PlayerSafe && !Player.Frozen)
            {
                var feet = Player.Body.position;
                var d = MoveMath.Planar(feet - transform.position).magnitude;
                var onGround = feet.y - transform.position.y < RingJumpM;
                if (Mathf.Abs(d - _ringR) < RingBandM && onGround)
                {
                    _ringHit = true;
                    Player.Launch(ToPlayer * PushMps + Vector3.up * 4f);
                }
            }
            if (_ringR <= RingMaxM * Mathf.Max(1f, Scale / 2.6f)) return;
            _ringR = -1f;
            _ring.gameObject.SetActive(false);
        }

        protected override void Hurt() => _clock.Cancel();

        protected override void Cleanup()
        {
            if (_ring != null) Destroy(_ring.gameObject);
        }
    }
}
