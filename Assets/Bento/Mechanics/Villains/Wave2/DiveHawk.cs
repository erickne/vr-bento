using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "diver": falcão que circula alto. Vendo a criança, para no ar, grita e marca o chão; mergulha em linha reta no
    /// alvo e fica com o bico preso no chão, balançando. Vence: sair do alvo e, enquanto está preso, pisão ou bolha.
    /// </summary>
    public sealed class DiveHawk : Flyer
    {
        public const float CircleM = 4f;
        public const float AimS = 1.1f;          // parado no ar com o alvo no chão
        public const float DiveMps = 11f;
        public const float StuckS = 2.6f;        // bico preso: a janela
        public const float ClimbMps = 3f;
        public const float RestS = 2.5f;
        private const float MarkM = 1.6f;

        private enum Mode { Circle, Aim, Dive, Stuck, Climb }
        private Mode _mode;
        private float _clock, _angle;
        private Vector3 _spot;
        private GameObject _mark;

        public bool Aiming => _mode == Mode.Aim;
        public bool Diving => _mode == Mode.Dive;
        public bool Stuck => _mode == Mode.Stuck;

        protected override string Type => "diver";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultScale => 1.4f;
        protected override float DefaultSpeedMps => 3f;
        protected override float DefaultSightM => 12f;
        protected override float FlyHeightM => 5f;

        protected override void Begin(Params args) => _clock = RestS;

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Circle:
                    Flap(3f, 30f);
                    var center = Sees() ? Player.Body.position : Home;
                    _angle += Speed / CircleM * dt;
                    FlyTo(Above(center + new Vector3(Mathf.Sin(_angle), 0f, Mathf.Cos(_angle)) * CircleM, FlyHeightM), Speed * 1.5f, dt);
                    Face(new Vector3(Mathf.Cos(_angle), 0f, -Mathf.Sin(_angle)), dt);
                    if (_clock > 0f || !Sees() || Fair.PlayerSafe) break;
                    _mode = Mode.Aim;
                    _clock = AimS * Pace.Warn;
                    _spot = Above(Player.Body.position, 0f);
                    _mark = BaddieLook.BuildTargetMark(Game.LevelRoot, _spot, MarkM);
                    Alert = true;
                    Game.Audio.Play(Cue.VillainScreech, transform.position);
                    break;
                case Mode.Aim:
                    Flap(6f, 40f);
                    Face(_spot - transform.position, dt, 12f);
                    if (_clock <= 0f) { _mode = Mode.Dive; Alert = false; }
                    break;
                case Mode.Dive:
                    Flap(0.5f, 4f);   // asas fechadas: um dardo
                    var floor = _spot + Vector3.up * 0.2f;
                    FlyTo(floor, DiveMps * Pace.Speed, dt);
                    if (Touching(1.1f)) Catch();
                    if ((transform.position - floor).sqrMagnitude > 0.01f) break;
                    _mode = Mode.Stuck;
                    _clock = StuckS * Pace.Weak;
                    ClearMark();
                    Game.Audio.Play(Cue.VillainLand, transform.position);
                    Game.Audio.Play(Cue.VillainDizzy, transform.position, 0.6f);
                    break;
                case Mode.Stuck:
                    Pose.localRotation = Quaternion.Euler(45f, 0f, Mathf.Sin(Time.time * 12f) * 10f);
                    if (_clock <= 0f) Release();
                    break;
                case Mode.Climb:
                    Flap(4f, 35f);
                    FlyTo(Above(transform.position, FlyHeightM), ClimbMps, dt);
                    if (Altitude >= FlyHeightM - 0.2f) { _mode = Mode.Circle; _clock = RestS * Pace.Rest; }
                    break;
            }
        }

        private void Release()
        {
            Pose.localRotation = Quaternion.identity;
            _mode = Mode.Climb;
        }

        private void ClearMark()
        {
            if (_mark != null) Destroy(_mark);
            _mark = null;
        }

        protected override void Hurt() { ClearMark(); Alert = false; Release(); }
        protected override void Cleanup() => ClearMark();
    }
}
