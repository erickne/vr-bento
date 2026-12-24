using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "golem": golem de pedra grande. Anda devagar, arranca uma pedra do chão (ela aparece na mão: aviso, alvo no chão)
    /// e joga. Depois de três pedras senta cansado, com a rachadura piscando. Vence: desviar dos alvos; pisão ou bolha
    /// enquanto está sentado.
    /// </summary>
    public sealed class Golem : Baddie
    {
        public const int RocksBeforeRest = 3;
        public const float SitS = 3f;
        public const float KeepM = 5f;

        private Transform _held, _arm;
        private int _rocks;
        private float _sit;

        public bool Sitting => _sit > 0f;
        public int Rocks => _rocks;

        protected override string Type => "golem";
        protected override BaddieSize Size => BaddieSize.Big;
        protected override float DefaultScale => 1.5f;
        protected override float Width => 1.4f;
        protected override float DefaultSpeedMps => 1.1f;
        protected override float DefaultSightM => 14f;
        protected override bool StompWorks => Sitting;
        protected override bool TiredLook => Sitting;   // cansado: corpo caído, ofegando
        protected override bool BubbleWorks => Sitting;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre
        protected override float StompTopM => Sitting ? HeightM * 0.6f : HeightM;

        protected override void Setup(Params args)
        {
            _held = Body.Get("Held");
            _arm = Body.Get("Arm");
            var kit = EnsureKit();
            kit.Shoot ??= new ShootMove(Pace, "rock", false, 1.3f);
            kit.ShotRange = 14f;
            kit.Muzzle = () => _held != null ? _held.position : transform.position + Vector3.up * HeightM;
            kit.Fired = () =>
            {
                if (++_rocks < RocksBeforeRest) return;
                _rocks = 0;
                _sit = SitS * Pace.Weak;
                Moves.Cancel();
                Game.Audio.Play(Cue.VillainLand, transform.position);
            };
        }

        protected override void Think(float dt)
        {
            if (Sitting)
            {
                _sit -= dt;
                Pose.localScale = new Vector3(1.05f, 0.7f, 1.05f);
                _held.gameObject.SetActive(false);
                return;
            }
            Pose.localScale = Vector3.one;
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            var aiming = Moves.Shoot.Clock.Phase == MovePhase.Warn;
            _held.gameObject.SetActive(aiming);
            if (_arm != null) _arm.localRotation = Quaternion.Euler(aiming ? -150f * Moves.Shoot.Clock.Progress : 0f, 0f, 0f);
            if (!engaged) { GoHome(dt); return; }
            Face(ToPlayer, dt);
            if (Touching()) { Catch(); return; }
            if (!aiming && PlayerDistance > KeepM) Walk(ToPlayer, Speed, dt);
        }

        protected override void Woke() { _sit = 0f; _rocks = 0; }
    }
}
