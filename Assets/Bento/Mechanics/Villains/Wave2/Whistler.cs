using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "whistler": apitador. Vendo a criança, enche o peito e ergue o apito (aviso); se ninguém o parar, apita e chama
    /// reforço (call=bee, no máximo dois na vida dele, e só se a fase não estiver cheia) e foge. Vence: chegar antes do
    /// apito — bolha ou pisão no aviso cancelam o chamado.
    /// </summary>
    public sealed class Whistler : Baddie
    {
        public const float WarnS = 1.4f;
        public const float FleeM = 6f;
        public const float RestS = 3f;
        public const float CallApartM = 2f;

        private string _call;
        private float _clock;
        private bool _warn;
        private Transform _whistle;

        /// <summary>Quantos reforços já chamou.</summary>
        public int Called { get; private set; }
        public bool Whistling => _warn;

        protected override string Type => "whistler";
        protected override float DefaultSpeedMps => 2.8f;

        protected override void Setup(Params args)
        {
            _call = args.GetString("call", "bee");
            _whistle = Body.Get("Whistle");
            _clock = 0.5f;
        }

        protected override void Think(float dt)
        {
            _clock -= dt;
            var engaged = Sees();
            if (_warn)
            {
                Alert = true;
                Face(ToPlayer, dt);
                Pose.localScale = new Vector3(1f, 1f + 0.1f * Mathf.Abs(Mathf.Sin(Time.time * 10f)), 1f);
                _whistle.localScale = Vector3.one * (1f + 0.3f * Mathf.Abs(Mathf.Sin(Time.time * 10f)));
                if (_clock > 0f) return;
                Blow();
                return;
            }
            if (!engaged) { GoHome(dt); return; }
            if (PlayerDistance < FleeM) Walk(-ToPlayer, Speed, dt);
            else Face(ToPlayer, dt);
            if (_clock > 0f || Called >= VillainCaps.MaxCallsPerWhistler || Fair.PlayerSafe) return;
            _warn = true;
            _clock = WarnS * Pace.Warn;
        }

        private void Blow()
        {
            Calm();
            Game.Audio.Play(Cue.Whistle, transform.position);
            var side = transform.right;
            foreach (var s in new[] { -1f, 1f })
            {
                if (Called >= VillainCaps.MaxCallsPerWhistler) break;
                var helper = VillainCaps.Spawn(Game, transform.parent, _call, transform.position + side * (s * CallApartM), transform.eulerAngles.y, "");
                if (helper != null) Called++;
            }
            _clock = RestS * Pace.Rest;
        }

        private void Calm()
        {
            _warn = false;
            Alert = false;
            Pose.localScale = Vector3.one;
            if (_whistle != null) _whistle.localScale = Vector3.one;
        }

        // Pego no aviso: o apito sai sem som e o chamado não acontece.
        protected override void Hurt() { Calm(); _clock = RestS; }
    }
}
