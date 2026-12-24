using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_eagle": rei águia (montanha, nuvens). Voa alto em volta da criança, onde nada o alcança: a bolha estoura
    /// nas penas. Grita e marca o chão, mergulha e fica de bico preso: é preciso derrubá-lo assim. Fase 2: solta um ovo
    /// antes do mergulho. Fase 3: mira mais rápido e mergulha mais forte.
    /// </summary>
    public sealed class EagleKing : Boss
    {
        public const float FlyHeightM = 6f;
        public const float OrbitM = 5f;
        public const float AimS = 1.2f;
        public const float DiveMps = 12f;
        public const float StuckS = 3f;
        public const float ClimbMps = 3.5f;
        public const float RestS = 2.2f;

        private enum Mode { Circle, Aim, Dive, Stuck, Climb }
        private Mode _mode;
        private float _clock, _angle;
        private Vector3 _spot;
        private GameObject _mark;
        private Transform _wingL, _wingR;

        public bool Stuck => _mode == Mode.Stuck;
        public bool Aiming => _mode == Mode.Aim;
        public override bool Weak => Stuck;

        protected override string Look => "diver";
        protected override Color Tint => new Color(0.6f, 0.42f, 0.22f);
        protected override string Voice => "eagleking";
        protected override float DefaultScale => 2.2f;
        protected override float Width => 1.1f;
        protected override float SightHeight => FlyHeightM + 4f;

        protected override void Configure(MoveKit kit, Params args)
        {
            _wingL = Body.Get("WingL");
            _wingR = Body.Get("WingR");
            kit.ShotRange = 20f;
            transform.position = Home + Vector3.up * FlyHeightM;
            _clock = RestS;
        }

        private float Ground(Vector3 at) => VillainMotion.TryGround(at, at.y, 0.3f, 30f, Player?.Body, out var y) ? y : Home.y;

        protected override void Think(float dt)
        {
            Animate(dt);
            _clock -= dt;
            var flap = _mode == Mode.Dive ? 3f : _mode == Mode.Stuck ? 8f : 35f;
            var a = Mathf.Sin(Time.time * 3f * Mathf.PI * 2f) * flap;
            _wingL.localRotation = Quaternion.Euler(0f, 0f, -a);
            _wingR.localRotation = Quaternion.Euler(0f, 0f, a);
            switch (_mode)
            {
                case Mode.Circle:
                    var engaged = Sees();
                    var c = engaged ? Player.Body.position : Home;
                    _angle += Speed / OrbitM * dt;
                    var goal = c + new Vector3(Mathf.Sin(_angle), 0f, Mathf.Cos(_angle)) * OrbitM;
                    goal.y = Ground(goal) + FlyHeightM;
                    transform.position = Vector3.MoveTowards(transform.position, goal, Speed * 2.2f * dt);
                    Face(new Vector3(Mathf.Cos(_angle), 0f, -Mathf.Sin(_angle)), dt);
                    if (!engaged || _clock > 0f || Fair.PlayerSafe) break;
                    _mode = Mode.Aim; _clock = AimS * Pace.Warn * (Phase >= 3 ? 0.7f : 1f); Alert = true;
                    _spot = Player.Body.position; _spot.y = Ground(_spot);
                    _mark = BaddieLook.BuildTargetMark(Game.LevelRoot, _spot, 2.2f);
                    Game.Audio.Play(Cue.VillainScreech, transform.position);
                    if (Phase >= 2) Moves.Fire(transform.position, _spot + ToPlayer * 2f, "egg", false);
                    break;
                case Mode.Aim:
                    Face(_spot - transform.position, dt, 12f);
                    if (_clock <= 0f) { _mode = Mode.Dive; Alert = false; }
                    break;
                case Mode.Dive:
                    var floor = _spot + Vector3.up * 0.2f;
                    transform.position = Vector3.MoveTowards(transform.position, floor, DiveMps * Pace.Speed * (Phase >= 3 ? 1.25f : 1f) * dt);
                    if (Touching(1.2f)) Catch();
                    if ((transform.position - floor).sqrMagnitude > 0.01f) break;
                    ClearMark();
                    _mode = Mode.Stuck; _clock = StuckS * Pace.Weak;
                    Game.Audio.Play(Cue.VillainLand, transform.position);
                    Game.Audio.Play(Cue.VillainDizzy, transform.position);
                    break;
                case Mode.Stuck:
                    Pose.localRotation = Quaternion.Euler(40f, 0f, Mathf.Sin(Time.time * 10f) * 8f);
                    if (_clock <= 0f) Climb();
                    break;
                case Mode.Climb:
                    var up = transform.position; up.y = Ground(up) + FlyHeightM;
                    transform.position = Vector3.MoveTowards(transform.position, up, ClimbMps * dt);
                    if ((transform.position - up).sqrMagnitude < 0.04f) { _mode = Mode.Circle; _clock = RestS * Pace.Rest; }
                    break;
            }
        }

        private void Climb() { Pose.localRotation = Quaternion.identity; _mode = Mode.Climb; }

        private void ClearMark()
        {
            if (_mark != null) Destroy(_mark);
            _mark = null;
        }

        protected override void Woke() => Climb();
        protected override void Cleanup() => ClearMark();
    }
}
