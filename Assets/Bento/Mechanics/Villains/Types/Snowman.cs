using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "snowman": boneco de neve que desliza devagar e joga bolas de neve em arco (ergue o braço antes; alvo no chão).
    /// A neve não tira coração: deixa a criança lenta um instante. Encostar só empurra. Vence: pisão ou bolha.
    /// </summary>
    public sealed class Snowman : Baddie
    {
        private const float KeepAwayM = 4f;       // não chega mais perto que isto
        private const float PushMps = 5f;         // encostou: empurra
        private const float RegrowS = 0.8f;
        private const float RangeM = 12f;

        private Transform _arm, _held;
        private float _regrow;

        protected override string Type => "snowman";
        protected override BaddieSize Size => BaddieSize.Big;
        protected override float DefaultSpeedMps => 1f;
        protected override float DefaultSightM => RangeM;

        protected override void Setup(Params args)
        {
            _arm = Body.Get("Arm");
            _held = Body.Get("Held");
            var kit = EnsureKit();
            kit.Shoot ??= new ShootMove(Pace, "snow", false, args.GetFloat("every", 3f));
            kit.ShotRange = RangeM;
            kit.Muzzle = () => _held.position;
            kit.Fired = () => { _regrow = RegrowS; _held.gameObject.SetActive(false); };
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            if (engaged) Face(ToPlayer, dt, 4f);
            Moves.Tick(dt, engaged);
            _regrow -= dt;
            if (_regrow <= 0f && !_held.gameObject.activeSelf) _held.gameObject.SetActive(true);
            var aim = Moves.Shoot.Clock.Phase == MovePhase.Warn ? Moves.Shoot.Clock.Progress : 0f;
            _arm.localRotation = Quaternion.Euler(0f, 0f, 70f * aim);
            if (Touching()) Player.Launch(ToPlayer * PushMps + Vector3.up * 2f);
            if (Moves.Busy) return;
            if (!engaged) GoHome(dt);
            else if (PlayerDistance > KeepAwayM) Walk(ToPlayer, Speed, dt);
        }
    }
}
