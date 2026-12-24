using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "vulture": urubu que circula bem alto em cima da criança. Se ela fica parada, aparece um alvo debaixo dos pés dela,
    /// e logo cai um ovo ali. Depois de dois ovos pousa cansado no chão. Vence: não ficar parado; pisão ou bolha quando pousa.
    /// </summary>
    public sealed class Vulture : Flyer
    {
        public const float CircleM = 3.5f;
        public const float StillS = 1.6f;          // parada por isto: marca
        public const float StillM = 0.6f;          // andou menos que isto: "parada"
        public const float MarkS = 1.2f;           // alvo no chão antes do ovo
        public const int DropsBeforeRest = 2;
        public const float RestS = 3f;
        public const float LandMps = 4f;

        private float _angle, _still, _markClock, _rest;
        private Vector3 _lastFeet, _spot;
        private GameObject _mark;
        private int _drops;

        public bool Marking => _mark != null;
        public bool Resting => _rest > 0f;
        public float StillFor => _still;

        protected override string Type => "vulture";
        protected override float DefaultScale => 1.5f;
        protected override float DefaultSpeedMps => 2.4f;
        protected override float DefaultSightM => 14f;
        protected override float FlyHeightM => 6f;

        protected override void Begin(Params args)
        {
            var kit = EnsureKit();
            kit.ShotRange = 20f;
            _lastFeet = Player != null ? Player.Body.position : Home;
        }

        protected override void Think(float dt)
        {
            if (Resting)
            {
                _rest -= dt;
                Flap(0.5f, 8f);
                FlyTo(Above(transform.position, 0f), LandMps, dt);
                if (_rest <= 0f) _drops = 0;
                return;
            }
            Flap(1.2f, 12f);   // plana
            var engaged = Sees();
            var center = engaged ? Player.Body.position : Home;
            _angle += Speed / CircleM * dt;
            FlyTo(Above(center + new Vector3(Mathf.Sin(_angle), 0f, Mathf.Cos(_angle)) * CircleM, FlyHeightM), Speed * 1.5f, dt);
            Face(new Vector3(Mathf.Cos(_angle), 0f, -Mathf.Sin(_angle)), dt);

            var feet = Player.Body.position;
            if (MoveMath.Planar(feet - _lastFeet).magnitude > StillM) { _still = 0f; _lastFeet = feet; }
            else _still += dt;
            if (_mark == null)
            {
                if (!engaged || _still < StillS || Fair.PlayerSafe) return;
                _spot = Above(feet, 0f);
                _mark = BaddieLook.BuildTargetMark(Game.LevelRoot, _spot, 1.5f);
                _markClock = MarkS * Pace.Warn;
                Alert = true;
                Game.Audio.Play(Cue.VillainScreech, transform.position, 0.6f);
                return;
            }
            _markClock -= dt;
            if (_markClock > 0f) return;
            Alert = false;
            ClearMark();
            Moves.Fire(transform.position + Vector3.down * 0.3f, _spot, "egg", false);
            _still = 0f;
            if (++_drops >= DropsBeforeRest) { _rest = RestS * Pace.Weak; Game.Audio.Play(Cue.VillainDizzy, transform.position, 0.5f); }
        }

        private void ClearMark()
        {
            if (_mark != null) Destroy(_mark);
            _mark = null;
        }

        protected override void Hurt() { ClearMark(); Alert = false; }
        protected override void Woke() { _rest = 0f; _drops = 0; }
        protected override void Cleanup() => ClearMark();
    }
}
