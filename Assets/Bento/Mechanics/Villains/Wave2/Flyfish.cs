using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "flyfish": peixe voador escondido na água (fica onde a fase o põe, na superfície). Com a criança perto, a água
    /// borbulha e um alvo aparece onde ela está; ele salta em arco e cai ali, debatendo-se na margem; depois volta pulando.
    /// Vence: sair do alvo; pisão ou bolha enquanto ele se debate.
    /// </summary>
    public sealed class Flyfish : Flyer
    {
        public const float TriggerM = 7f;
        public const float WarnS = 0.9f;
        public const float JumpS = 1.1f;
        public const float PeakM = 3f;
        public const float FlopS = 2.6f;
        public const float HiddenM = 0.7f;        // abaixo da superfície
        public const float RestS = 2f;

        private enum Mode { Hidden, Warn, Jump, Flop, Return }
        private Mode _mode;
        private float _clock, _t;
        private Vector3 _from, _to;
        private GameObject _mark;

        public bool Hidden => _mode == Mode.Hidden || _mode == Mode.Warn;
        public bool Jumping => _mode == Mode.Jump || _mode == Mode.Return;
        public bool Flopping => _mode == Mode.Flop;

        protected override string Type => "flyfish";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultScale => 1.4f;
        protected override float FlyHeightM => 0f;
        protected override bool StompWorks => Flopping;
        protected override bool BubbleReach => !Hidden;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre

        protected override void Begin(Params args) { transform.position = Home + Vector3.down * HiddenM; _clock = RestS; }

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Hidden:
                    transform.position = Home + Vector3.down * HiddenM;
                    var near = PlayerDistance < TriggerM && Mathf.Abs(Player.Body.position.y - Home.y) < 3f && !Fair.InSafeZone(Player.Body.position);
                    if (_clock > 0f || !near) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    _to = Above(Player.Body.position, 0f);
                    _mark = BaddieLook.BuildTargetMark(Game.LevelRoot, _to, 1.6f);
                    Game.Audio.Play(Cue.Bloop, Home);
                    break;
                case Mode.Warn:
                    transform.position = Home + Vector3.down * HiddenM + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 0.15f);
                    if (_clock > 0f) break;
                    Alert = false; Leap(Home, _to, Mode.Jump);
                    Game.Audio.Play(Cue.Splash, Home);
                    break;
                case Mode.Jump:
                case Mode.Return:
                    _t += dt / (JumpS / Pace.Speed);
                    var at = MoveMath.Arc(_from, _to, PeakM, Mathf.Clamp01(_t));
                    Face(at - transform.position, dt, 20f);
                    transform.position = at;
                    Flap(6f, 35f);
                    if (_mode == Mode.Jump && Touching()) Catch();
                    if (_t < 1f) break;
                    ClearMark();
                    if (_mode == Mode.Jump) { _mode = Mode.Flop; _clock = FlopS * Pace.Weak; Game.Audio.Play(Cue.VillainDizzy, transform.position, 0.5f); }
                    else { _mode = Mode.Hidden; _clock = RestS * Pace.Rest; Game.Audio.Play(Cue.Splash, Home); }
                    break;
                case Mode.Flop:
                    Pose.localRotation = Quaternion.Euler(0f, 0f, 90f + Mathf.Sin(Time.time * 14f) * 20f);
                    Pose.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.25f;
                    if (_clock > 0f) break;
                    Pose.localRotation = Quaternion.identity; Pose.localPosition = Vector3.zero;
                    Leap(transform.position, Home, Mode.Return);
                    break;
            }
        }

        private void Leap(Vector3 from, Vector3 to, Mode mode) { _from = from; _to = to; _t = 0f; _mode = mode; }

        private void ClearMark()
        {
            if (_mark != null) Destroy(_mark);
            _mark = null;
        }

        protected override void Hurt()
        {
            ClearMark();
            Pose.localRotation = Quaternion.identity; Pose.localPosition = Vector3.zero;
            _clock = 0f;
            if (_mode != Mode.Hidden) Leap(transform.position, Home, Mode.Return);
        }

        protected override void Cleanup() => ClearMark();
    }
}
