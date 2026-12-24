using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "cloudwhale": baleia das nuvens, enorme, flutuando devagar. Enche o peito (aviso, ela incha) e sopra um vento
    /// forte pelo esguicho na direção da criança, empurrando-a para longe (cuidado com a beira). Cansada, desce
    /// baixinho de boca aberta. Vence: se esconder atrás de algo ou ficar longe; bolha ou pisão quando ela desce.
    /// </summary>
    public sealed class Cloudwhale : Flyer
    {
        public const float FloatM = 3.2f;
        public const float TiredM = 1f;
        public const float InhaleS = 1.3f;
        public const float BlowS = 2.5f;
        public const float TiredS = 3f;
        public const float RestS = 3f;
        public const float WindM = 12f;
        public const float PushMps = 4f;
        public const float PushEveryS = 0.3f;

        private enum Mode { Float, Inhale, Blow, Tired }
        private Mode _mode;
        private float _clock, _push, _angle;
        private Transform _spout;

        public bool Blowing => _mode == Mode.Blow;
        public bool Tired => _mode == Mode.Tired;

        protected override string Type => "cloudwhale";
        protected override BaddieSize Size => BaddieSize.Big;
        protected override float DefaultScale => 1.8f;
        protected override float Width => 1.6f;
        protected override float DefaultSpeedMps => 1.2f;
        protected override float DefaultSightM => 15f;
        protected override float FlyHeightM => FloatM;
        protected override bool BubbleWorks => Tired;
        protected override bool StompWorks => Tired;
        protected override bool TiredLook => Tired;   // cansado: corpo caído, ofegando
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre

        protected override void Begin(Params args) { _spout = Body.Get("Spout"); _clock = RestS; }

        protected override void Think(float dt)
        {
            _clock -= dt;
            Flap(0.6f, 20f);
            var engaged = Sees();
            switch (_mode)
            {
                case Mode.Float:
                    Pose.localScale = Vector3.one;
                    _angle += Speed / 5f * dt;
                    var center = engaged ? Player.Body.position : Home;
                    FlyTo(Above(center + new Vector3(Mathf.Sin(_angle), 0f, Mathf.Cos(_angle)) * 6f, FloatM + Mathf.Sin(Time.time) * 0.2f), Speed, dt);
                    Face(engaged ? ToPlayer : new Vector3(Mathf.Cos(_angle), 0f, -Mathf.Sin(_angle)), dt, 1.5f);
                    if (!engaged || _clock > 0f || Fair.PlayerSafe) break;
                    _mode = Mode.Inhale; _clock = InhaleS * Pace.Warn; Alert = true;
                    Game.Audio.Play(Cue.Hiss, transform.position);
                    break;
                case Mode.Inhale:
                    Face(ToPlayer, dt, 4f);
                    Pose.localScale = Vector3.one * (1f + 0.2f * (1f - Mathf.Clamp01(_clock / (InhaleS * Pace.Warn))));
                    if (_clock > 0f) break;
                    _mode = Mode.Blow; _clock = BlowS; Alert = false;
                    _spout.gameObject.SetActive(true);
                    Game.Audio.Play(Cue.VillainBlow, transform.position);
                    break;
                case Mode.Blow:
                    Pose.localScale = Vector3.one;
                    _spout.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(Time.time * 20f));
                    if ((_push -= dt) <= 0f) { _push = PushEveryS; Gust(); }
                    if (_clock > 0f) break;
                    _spout.gameObject.SetActive(false);
                    _mode = Mode.Tired; _clock = TiredS * Pace.Weak;
                    Game.Audio.Play(Cue.VillainDizzy, transform.position);
                    break;
                case Mode.Tired:
                    FlyTo(Above(transform.position, TiredM), 2f, dt);
                    Pose.localRotation = Quaternion.Euler(10f, 0f, Mathf.Sin(Time.time * 2f) * 5f);
                    if (_clock > 0f) break;
                    Pose.localRotation = Quaternion.identity;
                    _mode = Mode.Float; _clock = RestS * Pace.Rest;
                    break;
            }
        }

        private void Gust()
        {
            var to = MoveMath.Planar(Player.Body.position - transform.position);
            if (to.magnitude > WindM || Fair.PlayerSafe || Player.Frozen) return;
            var v = Player.Velocity;
            Player.Launch(new Vector3(to.normalized.x * PushMps, Mathf.Max(v.y, 1f), to.normalized.z * PushMps));
        }

        protected override void Hurt() { _spout.gameObject.SetActive(false); Alert = false; }
        protected override void Woke() { _mode = Mode.Float; _clock = RestS; Pose.localRotation = Quaternion.identity; Pose.localScale = Vector3.one; }
    }
}
