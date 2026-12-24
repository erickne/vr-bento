using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "dragonfly": libélula que paira a uns passos da criança, treme brilhando (aviso) e dá um bote reto e rápido.
    /// Depois do bote fica cansada, descendo e pairando baixinho. Vence: pular de lado no aviso; pisão ou bolha quando cansada.
    /// </summary>
    public sealed class Dragonfly : Flyer
    {
        public const float HoverM = 1.8f;
        public const float KeepM = 5f;
        public const float AimS = 0.8f;
        public const float LungeM = 6.5f;
        public const float LungeMps = 12f;
        public const float TiredS = 2.5f;
        public const float TiredM = 0.8f;
        public const float RestS = 1.8f;

        private enum Mode { Hover, Aim, Lunge, Tired }
        private Mode _mode;
        private float _clock;
        private Vector3 _from, _dir;

        public bool Lunging => _mode == Mode.Lunge;
        public bool Tired => _mode == Mode.Tired;

        protected override string Type => "dragonfly";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultScale => 1.4f;
        protected override float DefaultSpeedMps => 3f;
        protected override float FlyHeightM => HoverM;

        protected override void Begin(Params args) => _clock = RestS;

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Hover:
                    Flap(16f, 25f);
                    var engaged = Sees();
                    var keep = engaged ? Player.Body.position - ToPlayer * KeepM : Home;
                    FlyTo(Above(keep, HoverM + Mathf.Sin(Time.time * 3f) * 0.1f), Speed, dt);
                    if (engaged) Face(ToPlayer, dt);
                    if (!engaged || _clock > 0f || Fair.PlayerSafe) break;
                    _mode = Mode.Aim; _clock = AimS * Pace.Warn; Alert = true;
                    Game.Audio.Play(Cue.VillainBuzz, transform.position);
                    break;
                case Mode.Aim:
                    Flap(25f, 30f);
                    Face(ToPlayer, dt, 14f);
                    Pose.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(Time.time * 20f)) * 0.08f);
                    if (_clock > 0f) break;
                    Pose.localScale = Vector3.one;
                    _from = transform.position;
                    _dir = MoveMath.Planar(Player.Body.position - transform.position).normalized;
                    _mode = Mode.Lunge; Alert = false;
                    Game.Audio.Play(Cue.VillainDash, transform.position);
                    break;
                case Mode.Lunge:
                    Flap(4f, 10f);
                    FlyTo(Above(transform.position + _dir * LungeMps * Pace.Speed * dt, 1f), LungeMps * Pace.Speed, dt);
                    if (Touching()) Catch();
                    if (MoveMath.Planar(transform.position - _from).magnitude >= LungeM) { _mode = Mode.Tired; _clock = TiredS * Pace.Weak; Game.Audio.Play(Cue.VillainDizzy, transform.position, 0.5f); }
                    break;
                case Mode.Tired:
                    Flap(5f, 15f);
                    FlyTo(Above(transform.position, TiredM), 2f, dt);
                    if (_clock <= 0f) { _mode = Mode.Hover; _clock = RestS * Pace.Rest; }
                    break;
            }
        }

        protected override void Hurt() { _mode = Mode.Hover; _clock = RestS; Alert = false; Pose.localScale = Vector3.one; }
    }
}
