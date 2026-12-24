using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "octopus": polvo enorme parado no lugar (na água ou no meio da arena). Ergue um braço de cada vez, marca o chão
    /// perto da criança e bate ali — quatro braços em sequência. Depois do quarto, a cabeça cai cansada no chão.
    /// Vence: sair de cada alvo; pisão ou bolha na cabeça cansada.
    /// </summary>
    public sealed class Octopus : Baddie
    {
        public const int Arms = 4;
        public const float RangeM = 11f;
        public const float WarnS = 0.85f;
        public const float SlamS = 0.25f;
        public const float HitRadiusM = 1.2f;
        public const float TiredS = 3f;
        public const float RestS = 2f;
        private const float ArmLengthM = 1.4f;   // comprimento do braço antes do tamanho

        private enum Mode { Idle, Warn, Slam, Tired }
        private Mode _mode;
        private float _clock;
        private int _arm;
        private Vector3 _spot;
        private GameObject _mark;
        private readonly Transform[] _arms = new Transform[Arms];
        private readonly Quaternion[] _rest = new Quaternion[Arms];

        public bool Tired => _mode == Mode.Tired;
        public int ArmsUsed => _arm;

        protected override string Type => "octopus";
        protected override BaddieSize Size => BaddieSize.Big;
        protected override float DefaultScale => 1.6f;
        protected override float Width => 1.4f;
        protected override float DefaultSightM => 13f;
        protected override bool StompWorks => Tired;
        protected override bool TiredLook => Tired;   // cansado: corpo caído, ofegando
        protected override bool BubbleWorks => Tired;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre
        protected override float StompTopM => Tired ? HeightM * 0.55f : HeightM;

        protected override void Setup(Params args)
        {
            for (var i = 0; i < Arms; i++) { _arms[i] = Body.Get("Arm" + i); _rest[i] = _arms[i].localRotation; }
            _clock = RestS;
        }

        protected override void Think(float dt)
        {
            _clock -= dt;
            var wave = Mathf.Sin(Time.time * 2f);
            switch (_mode)
            {
                case Mode.Idle:
                    for (var i = 0; i < Arms; i++) _arms[i].localRotation = _rest[i] * Quaternion.Euler(wave * 10f, 0f, 0f);
                    Pose.localScale = Vector3.one;
                    if (!Sees()) break;
                    Face(ToPlayer, dt, 2f);
                    if (_clock > 0f || PlayerDistance > RangeM || Fair.PlayerSafe) break;
                    NextArm();
                    break;
                case Mode.Warn:
                    _arms[_arm].localRotation = Quaternion.Slerp(_arms[_arm].localRotation, AimAt(_spot) * Quaternion.Euler(-70f, 0f, 0f), 1f - Mathf.Exp(-10f * dt));
                    if (_clock > 0f) break;
                    _mode = Mode.Slam; _clock = SlamS;
                    break;
                case Mode.Slam:
                    var reach = Mathf.Clamp(MoveMath.Planar(_spot - _arms[_arm].position).magnitude / (ArmLengthM * Scale), 0.6f, 3f);
                    _arms[_arm].localRotation = AimAt(_spot);
                    _arms[_arm].localScale = new Vector3(1f, 1f, reach);
                    if (_clock > 0f) break;
                    Game.Audio.Play(Cue.VillainLand, _spot);
                    if (MoveMath.Planar(Player.Body.position - _spot).magnitude < HitRadiusM && Player.Body.position.y - _spot.y < 1.2f) Catch();
                    ClearMark();
                    _arms[_arm].localScale = Vector3.one;
                    _arms[_arm].localRotation = _rest[_arm];
                    if (++_arm < Arms) NextArm();
                    else { _mode = Mode.Tired; _clock = TiredS * Pace.Weak; Game.Audio.Play(Cue.VillainDizzy, transform.position); }
                    break;
                case Mode.Tired:
                    Pose.localScale = new Vector3(1.1f, 0.6f, 1.1f);
                    if (_clock <= 0f) { _mode = Mode.Idle; _arm = 0; _clock = RestS * Pace.Rest; }
                    break;
            }
        }

        private void NextArm()
        {
            if (_mode == Mode.Idle) _arm = 0;
            _mode = Mode.Warn; _clock = WarnS * Pace.Warn;
            _spot = Player.Body.position;
            if (VillainMotion.TryGround(_spot, _spot.y, 1f, 3f, Player.Body, out var y)) _spot.y = y;
            ClearMark();
            _mark = BaddieLook.BuildTargetMark(Game.LevelRoot, _spot, HitRadiusM * 2f);
            Game.Audio.Play(Cue.Splash, transform.position, 0.6f);
        }

        // Rotação local (no Model) que aponta o braço, deitado, para o ponto no mundo.
        private Quaternion AimAt(Vector3 world)
        {
            var dir = MoveMath.Planar(world - _arms[_arm].position);
            if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;
            return Quaternion.Inverse(Model.rotation) * Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        private void ClearMark()
        {
            if (_mark != null) Destroy(_mark);
            _mark = null;
        }

        protected override void Hurt()
        {
            ClearMark();
            for (var i = 0; i < Arms; i++) { _arms[i].localRotation = _rest[i]; _arms[i].localScale = Vector3.one; }
        }

        protected override void Woke() { _mode = Mode.Idle; _arm = 0; _clock = RestS; Pose.localScale = Vector3.one; }
        protected override void Cleanup() => ClearMark();
    }
}
