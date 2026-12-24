using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "blower": robô ventilador. Parado, sopra um vento forte para a frente que empurra a criança para trás (e leva a
    /// bolha embora); de tempos em tempos o ventilador para, gira ao contrário e puxa. Na troca, fica alguns segundos
    /// parado: a janela. Vence: andar de lado, fora do vento; bolha na troca ou pisão.
    /// </summary>
    public sealed class Blower : Baddie
    {
        public const float WindM = 8f;
        public const float WindHalfDeg = 30f;
        public const float PushMps = 3.2f;
        public const float PushEveryS = 0.3f;
        public const float BlowS = 3f;
        public const float SwapS = 1.6f;          // ventilador parado: a janela

        private enum Mode { Blow, Swap }
        private Mode _mode;
        private float _clock, _push;
        private Transform _fan;

        /// <summary>+1 soprando para longe, -1 puxando, 0 parado na troca.</summary>
        public int Wind { get; private set; } = 1;
        public bool Swapping => _mode == Mode.Swap;

        protected override string Type => "blower";
        protected override float DefaultSpeedMps => 1f;
        protected override bool BubbleWorks => Swapping;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre

        protected override void Setup(Params args) { _fan = Body.Get("Fan"); _clock = BlowS; Wind = 1; }

        protected override void Think(float dt)
        {
            _clock -= dt;
            var engaged = Sees();
            if (engaged) Face(ToPlayer, dt, 1.5f);
            if (_fan != null) _fan.Rotate(0f, 0f, Wind * 900f * dt, Space.Self);
            if (_mode == Mode.Swap)
            {
                Alert = true;
                if (_clock > 0f) return;
                Alert = false;
                _mode = Mode.Blow; _clock = BlowS; Wind = -_lastWind;
                Game.Audio.Play(Cue.VillainBlow, transform.position);
                return;
            }
            if (engaged && (_push -= dt) <= 0f) { _push = PushEveryS; Gust(); }
            if (_clock > 0f) return;
            _lastWind = Wind;
            Wind = 0; _mode = Mode.Swap; _clock = SwapS * Pace.Weak;
            Game.Audio.Play(Cue.Clank, transform.position, 0.6f);
        }

        private int _lastWind = 1;

        private void Gust()
        {
            var to = Player.Body.position - transform.position;
            if (MoveMath.Planar(to).magnitude > WindM || !MoveMath.Looking(transform.position, transform.forward, Player.Body.position, WindHalfDeg)) return;
            if (Fair.PlayerSafe || Player.Frozen) return;
            var dir = MoveMath.Planar(transform.forward).normalized * Wind;
            var v = Player.Velocity;
            Player.Launch(new Vector3(dir.x * PushMps, Mathf.Max(v.y, 0.5f), dir.z * PushMps));
        }

        protected override void Blocked() => Game.Audio.Play(Cue.Whoosh, transform.position, 0.5f);

        // O soprador da criança desfaz o vento dele: o ventilador para e abre a janela da troca.
        protected override void ToyStruck(ToyHit hit)
        {
            if (hit.Tool != BlowerTool.Name || _mode == Mode.Swap) return;
            if (Wind != 0) _lastWind = Wind;
            Wind = 0; _mode = Mode.Swap; _clock = SwapS * Pace.Weak;
            Game.Audio.Play(Cue.Clank, transform.position, 0.6f);
        }
    }
}
