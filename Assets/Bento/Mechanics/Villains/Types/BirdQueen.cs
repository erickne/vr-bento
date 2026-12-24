using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_bird": rainha pássaro-drone. Voa em círculo por cima da criança soltando gosma (o alvo aparece no chão).
    /// Depois de dois tiros pousa cansada (janela: pisão ou bolha). Fase 2: atira mais rápido.
    /// Fase 3: solta duas gosmas de cada vez.
    /// </summary>
    public sealed class BirdQueen : Boss
    {
        public const float FlyHeightM = 5.5f;
        public const float OrbitM = 4.5f;
        public const float LandS = 3.5f;          // pousada cansada
        public const float DescendMps = 4f;
        public const int ShotsBeforeLand = 2;

        private Transform _wingL, _wingR, _prop;
        private float _angle;
        private int _shots;
        private float _landed;

        /// <summary>Verdadeiro enquanto está pousada cansada.</summary>
        public bool Landed => _landed > 0f;
        public override bool Weak => Landed;

        protected override string Look => "bomber";
        protected override Color Tint => new Color(0.95f, 0.55f, 0.15f);
        protected override string Voice => "birdqueen";
        protected override float DefaultScale => 2f;
        protected override float Width => 1.1f;
        protected override float SightHeight => FlyHeightM + 4f;

        protected override void Configure(MoveKit kit, Params args)
        {
            _wingL = Body.Get("WingL");
            _wingR = Body.Get("WingR");
            _prop = Body.Get("Prop");
            kit.Shoot ??= new ShootMove(Pace, "goo", false, 2.2f);
            kit.ShotRange = 14f;
            kit.Muzzle = () => transform.position + Vector3.down * 0.2f;
            kit.Fired = OnFired;
            transform.position = Home + Vector3.up * FlyHeightM;
        }

        protected override void OnPhase(int phase)
        {
            if (phase == 2) Moves.Shoot = new ShootMove(Pace, "goo", false, 1.6f);
        }

        private void OnFired()
        {
            _shots++;
            if (Phase >= 3) Moves.Fire(transform.position, Player.Body.position + ToPlayer * 2.5f, "goo", false);
            if (_shots < ShotsBeforeLand) return;
            _shots = 0;
            _landed = LandS * Pace.Weak;
            Moves.Cancel();
            Game.Audio.Play(Cue.VillainDizzy, transform.position, 0.6f);
        }

        protected override void Think(float dt)
        {
            Animate(dt);
            var flap = Mathf.Sin(Time.time * (Landed ? 1.5f : 5f) * Mathf.PI * 2f) * (Landed ? 10f : 35f);
            _wingL.localRotation = Quaternion.Euler(0f, 0f, -flap);
            _wingR.localRotation = Quaternion.Euler(0f, 0f, flap);
            _prop.Rotate(0f, (Landed ? 90f : 900f) * dt, 0f, Space.Self);
            var engaged = Sees();
            if (Landed)
            {
                _landed -= dt;
                var ground = new Vector3(transform.position.x, Home.y, transform.position.z);
                transform.position = Vector3.MoveTowards(transform.position, ground, DescendMps * dt);
                return;
            }
            var center = engaged ? Player.Body.position : Home;
            _angle += Speed / OrbitM * dt;
            var goal = new Vector3(center.x + Mathf.Sin(_angle) * OrbitM, Home.y + FlyHeightM, center.z + Mathf.Cos(_angle) * OrbitM);
            transform.position = Vector3.MoveTowards(transform.position, goal, Speed * 2f * dt);
            Face(engaged ? ToPlayer : new Vector3(Mathf.Cos(_angle), 0f, -Mathf.Sin(_angle)), dt);
            Moves.Tick(dt, engaged);
        }

        // Golpe na janela: levanta voo de novo depois do susto.
        protected override void Woke() => _landed = 0f;
    }
}
