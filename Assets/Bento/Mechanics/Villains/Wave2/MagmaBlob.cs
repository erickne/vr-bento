using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "magma": bolha de lava que mora dentro da lava. Sobe borbulhando (aviso), cospe duas bolas de fogo com alvo no
    /// chão e esfria: fica com casca cinza por um tempo. Quente, a bolha e o pisão não pegam (bate e volta).
    /// Vence: desviar dos alvos e, com a casca cinza, pisão ou bolha.
    /// </summary>
    public sealed class MagmaBlob : Baddie
    {
        public const float SunkM = 1.2f;
        public const float RiseS = 0.9f;
        public const float ShootS = 2.2f;
        public const float CoolS = 3f;
        public const float SinkS = 0.6f;
        public const float RestS = 2f;
        public const float TriggerM = 9f;

        private enum Mode { Sunk, Rise, Shoot, Cool, Sink }
        private Mode _mode;
        private float _clock;
        private int _shots;
        private Transform _crust;

        public bool Cooled => _mode == Mode.Cool;
        public bool Sunk => _mode == Mode.Sunk;

        protected override string Type => "magma";
        protected override float DefaultScale => 1.2f;
        protected override bool StompWorks => Cooled;
        protected override bool BubbleWorks => Cooled;
        protected override bool BubbleReach => !Sunk;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre

        protected override void Setup(Params args)
        {
            _crust = Body.Get("Crust");
            var kit = EnsureKit();
            kit.ShotRange = 12f;
            _clock = RestS;
            Place(SunkM);
        }

        private void Place(float down) => transform.position = Home + Vector3.down * down;

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Sunk:
                    Place(SunkM);
                    if (_clock > 0f || PlayerDistance > TriggerM || Fair.InSafeZone(Player.Body.position)) break;
                    _mode = Mode.Rise; _clock = RiseS * Pace.Warn; Alert = true;
                    Game.Audio.Play(Cue.Bloop, Home);
                    break;
                case Mode.Rise:
                    Place(SunkM * Mathf.Clamp01(_clock / (RiseS * Pace.Warn)));
                    if (_clock > 0f) break;
                    _mode = Mode.Shoot; _clock = ShootS; _shots = 0; Alert = false;
                    break;
                case Mode.Shoot:
                    Place(0f);
                    Face(ToPlayer, dt);
                    var due = _clock < ShootS * (1f - 0.45f * (_shots + 1));
                    if (due && _shots < 2)
                    {
                        _shots++;
                        Moves.Fire(transform.position + Vector3.up * HeightM, Player.Body.position, "fire", false);
                        Game.Audio.Play(Cue.Crackle, transform.position);
                    }
                    if (_clock > 0f) break;
                    _mode = Mode.Cool; _clock = CoolS * Pace.Weak; Crust(true);
                    Game.Audio.Play(Cue.Hiss, transform.position);
                    break;
                case Mode.Cool:
                    if (Touching()) Catch();
                    if (_clock > 0f) break;
                    _mode = Mode.Sink; _clock = SinkS; Crust(false);
                    break;
                case Mode.Sink:
                    Place(SunkM * (1f - Mathf.Clamp01(_clock / SinkS)));
                    if (_clock <= 0f) { _mode = Mode.Sunk; _clock = RestS * Pace.Rest; }
                    break;
            }
        }

        private void Crust(bool on) { if (_crust != null) _crust.gameObject.SetActive(on); }

        protected override void Woke() { _mode = Mode.Sink; _clock = SinkS; Crust(false); }
    }
}
