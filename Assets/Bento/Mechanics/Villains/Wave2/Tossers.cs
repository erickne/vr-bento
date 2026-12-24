using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "tossers": dupla do arremesso. O grandão ergue o pequeno balançando (aviso, alvo no chão onde a criança está) e
    /// joga o amigo em arco; o pequeno cai no alvo e volta correndo. Sozinho, o grandão fica com medo (tremendo):
    /// só então a bolha e o pisão contam. Vence: sair do alvo e pegar o grandão enquanto o amigo está longe.
    /// </summary>
    public sealed class Tossers : Baddie
    {
        public const float RangeM = 9f;
        public const float MinM = 2.5f;
        public const float WarnS = 1.1f;
        public const float FlyS = 1.1f;
        public const float PeakM = 3f;
        public const float BackMps = 3f;
        public const float RestS = 1.5f;
        public const float LandCatchM = 1.3f;

        private enum Mode { Hold, Warn, Fly, Back }
        private Mode _mode;
        private float _clock, _t;
        private Transform _buddy;
        private Vector3 _hand, _from, _to;
        private GameObject _mark;

        /// <summary>O pequeno está longe: o grandão está sozinho (a janela).</summary>
        public bool BuddyAway => _mode == Mode.Fly || _mode == Mode.Back;
        public Vector3 BuddyPosition => _buddy.position;

        protected override string Type => "tossers";
        protected override float DefaultSpeedMps => 1.2f;
        protected override bool StompWorks => BuddyAway;
        protected override bool BubbleWorks => BuddyAway;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre

        protected override void Setup(Params args)
        {
            _buddy = Body.Get("Buddy");
            _hand = _buddy.localPosition;
            _clock = RestS;
        }

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Hold:
                    _buddy.localPosition = _hand;
                    if (!Sees()) { GoHome(dt); break; }
                    Face(ToPlayer, dt);
                    if (Touching()) Catch();
                    var d = PlayerDistance;
                    if (d > RangeM) { Walk(ToPlayer, Speed, dt); break; }
                    if (_clock > 0f || d < MinM || Fair.PlayerSafe) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    _to = Player.Body.position;
                    if (VillainMotion.TryGround(_to, _to.y, 1f, 3f, Player.Body, out var y)) _to.y = y;
                    _mark = BaddieLook.BuildTargetMark(Game.LevelRoot, _to, LandCatchM * 2f);
                    break;
                case Mode.Warn:
                    _buddy.localPosition = _hand + new Vector3(Mathf.Sin(Time.time * 14f) * 0.2f, 0.4f, -0.2f);
                    if (_clock > 0f) break;
                    _mode = Mode.Fly; _t = 0f; Alert = false;
                    _from = _buddy.position;
                    Game.Audio.Play(Cue.Whoosh, transform.position);
                    break;
                case Mode.Fly:
                    _t += dt / (FlyS / Pace.Speed);
                    _buddy.position = MoveMath.Arc(_from, _to, PeakM, Mathf.Clamp01(_t));
                    _buddy.Rotate(720f * dt, 0f, 0f, Space.Self);
                    Shiver();
                    if (_t < 1f) break;
                    ClearMark();
                    _buddy.localRotation = Quaternion.identity;
                    Game.Audio.Play(Cue.VillainLand, _to);
                    if (MoveMath.Planar(Player.Body.position - _to).magnitude < LandCatchM && Mathf.Abs(Player.Body.position.y - _to.y) < 1.5f) Catch();
                    _mode = Mode.Back;
                    break;
                case Mode.Back:
                    Shiver();
                    var home = Model.TransformPoint(_hand);
                    _buddy.position = Vector3.MoveTowards(_buddy.position, home, BackMps * Pace.Speed * dt);
                    if ((_buddy.position - home).sqrMagnitude < 0.01f) { _mode = Mode.Hold; _clock = RestS * Pace.Rest; Pose.localRotation = Quaternion.identity; }
                    break;
            }
        }

        // Sozinho, o grandão treme de medo: a criança vê que é a hora.
        private void Shiver() => Pose.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 35f) * 4f);

        private void ClearMark()
        {
            if (_mark != null) Destroy(_mark);
            _mark = null;
        }

        protected override void Cleanup() => ClearMark();
    }
}
