using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "puffer": baiacu. Nada devagar perto de casa; com a criança perto, enche as bochechas (aviso) e incha cheio de
    /// espinhos: quem encosta é empurrado para longe (sem perder coração — cuidado com a beira). Murcha cansado.
    /// Inchado, a bolha estoura nos espinhos e o pisão quica. Vence: esperar murchar; bolha ou pisão.
    /// </summary>
    public sealed class Puffer : Baddie
    {
        public const float TriggerM = 3.2f;
        public const float WarnS = 0.7f;
        public const float PuffS = 2.2f;
        public const float PuffScale = 1.9f;
        public const float PushMps = 7f;
        public const float PushReachM = 2.4f;   // alcance dos espinhos com ele inchado
        public const float TiredS = 2.6f;
        public const float RestS = 1.5f;

        private enum Mode { Swim, Warn, Puff, Tired }
        private Mode _mode;
        private float _clock;
        private Transform _spikes;
        private bool _pushed;
        private float _swimT;   // relógio do nado, do próprio baiacu: o rumo não depende da hora em que nasceu

        public bool Puffed => _mode == Mode.Puff;
        public bool Tired => _mode == Mode.Tired;

        protected override string Type => "puffer";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultScale => 1.2f;
        protected override float DefaultSpeedMps => 1.2f;
        protected override bool StompWorks => !Puffed;
        protected override bool TiredLook => Tired;   // cansado: corpo caído, ofegando
        protected override bool BubbleWorks => !Puffed;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre

        protected override void Setup(Params args) { _spikes = Body.Get("Spikes"); _clock = RestS; }

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Swim:
                    Pose.localScale = Vector3.one;
                    _swimT += dt;
                    var wander = Home + new Vector3(Mathf.Sin(_swimT * 0.5f), 0f, Mathf.Cos(_swimT * 0.4f)) * 1.5f;
                    Walk(wander - transform.position, Speed, dt);
                    if (_clock > 0f || PlayerDistance > TriggerM || Fair.PlayerSafe) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    break;
                case Mode.Warn:
                    Face(ToPlayer, dt);
                    Pose.localScale = Vector3.one * (1f + 0.15f * Mathf.Abs(Mathf.Sin(Time.time * 18f)));
                    if (_clock > 0f) break;
                    _mode = Mode.Puff; _clock = PuffS; Alert = false; _pushed = false;
                    _spikes.gameObject.SetActive(true);
                    Game.Audio.Play(Cue.Bloop, transform.position);
                    break;
                case Mode.Puff:
                    Pose.localScale = Vector3.one * Mathf.MoveTowards(Pose.localScale.x, PuffScale, dt * 6f);
                    if (!_pushed && PlayerDistance < PushReachM) _pushed = Shove(Player.Body.position - transform.position, PushMps, 3f);
                    if (_clock > 0f) break;
                    _spikes.gameObject.SetActive(false);
                    _mode = Mode.Tired; _clock = TiredS * Pace.Weak;
                    Game.Audio.Play(Cue.Hiss, transform.position);
                    break;
                case Mode.Tired:
                    Pose.localScale = new Vector3(1.1f, 0.75f, 1.1f);
                    if (_clock <= 0f) { _mode = Mode.Swim; _clock = RestS * Pace.Rest; }
                    break;
            }
        }

        protected override void Woke() { _mode = Mode.Swim; _clock = RestS; _spikes.gameObject.SetActive(false); Pose.localScale = Vector3.one; }
    }
}
