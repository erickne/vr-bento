using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "sumo": lutador de barrigão. Anda devagar até a criança, bate o pé duas vezes (aviso) e dá uma barrigada: quem
    /// está na frente é empurrado para longe (sem perder coração — perto da beira, cai). Depois senta cansado.
    /// Fora disso a barriga devolve bolha e pisão. Vence: sair da frente no aviso; bolha ou pisão quando sentado.
    /// </summary>
    public sealed class Sumo : Baddie
    {
        public const float ReachM = 2.4f;
        public const float WarnS = 1f;
        public const float SlamS = 0.35f;
        public const float SlamM = 2.2f;
        public const float PushMps = 9f;
        public const float TiredS = 2.6f;
        public const float RestS = 1f;

        private enum Mode { Walk, Warn, Slam, Tired }
        private Mode _mode;
        private float _clock;
        private bool _pushed;
        private Vector3 _dir;

        public bool Tired => _mode == Mode.Tired;
        public bool Slamming => _mode == Mode.Slam;

        protected override string Type => "sumo";
        protected override BaddieSize Size => BaddieSize.Big;
        protected override float DefaultScale => 1.2f;
        protected override float Width => 1.4f;
        protected override float DefaultSpeedMps => 1.3f;
        protected override bool StompWorks => Tired;
        protected override bool TiredLook => Tired;   // cansado: corpo caído, ofegando
        protected override bool BubbleWorks => Tired;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Walk:
                    Model.localScale = Vector3.one * Scale;
                    if (!Sees()) { GoHome(dt); break; }
                    Face(ToPlayer, dt);
                    if (PlayerDistance > ReachM) { Walk(ToPlayer, Speed, dt); break; }
                    if (_clock > 0f || Fair.PlayerSafe) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    break;
                case Mode.Warn:
                    Pose.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 12f) * 10f);
                    if (Mathf.Repeat(_clock, 0.5f) < dt) Game.Audio.Play(Cue.VillainLand, transform.position, 0.7f);
                    if (_clock > 0f) break;
                    Pose.localRotation = Quaternion.identity;
                    _dir = ToPlayer; _pushed = false;
                    _mode = Mode.Slam; _clock = SlamS; Alert = false;
                    Game.Audio.Play(Cue.VillainDash, transform.position);
                    break;
                case Mode.Slam:
                    Walk(_dir, SlamM / SlamS, dt);
                    Model.localScale = new Vector3(Scale * 1.15f, Scale * 0.95f, Scale * 1.15f);
                    if (!_pushed && Touching(1.5f)) _pushed = Shove(_dir, PushMps, 3f);
                    if (_clock > 0f) break;
                    Model.localScale = new Vector3(Scale * 1.1f, Scale * 0.75f, Scale * 1.1f);
                    _mode = Mode.Tired; _clock = TiredS * Pace.Weak;
                    Game.Audio.Play(Cue.VillainDizzy, transform.position, 0.6f);
                    break;
                case Mode.Tired:
                    if (_clock <= 0f) { _mode = Mode.Walk; _clock = RestS * Pace.Rest; }
                    break;
            }
        }

        protected override float StompTopM => Tired ? HeightM * 0.75f : HeightM;
        protected override void Woke() { _mode = Mode.Walk; _clock = RestS; Model.localScale = Vector3.one * Scale; }
    }
}
