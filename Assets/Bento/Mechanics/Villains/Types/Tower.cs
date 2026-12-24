using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "tower": pernas-de-pau bem alto (quase 4 m) que fica longe e joga cocos longe, em arco alto (ergue o braço
    /// antes, alvo no chão). Se a criança chega, dá passos largos para trás. Vence: bolha, ou pisão de um lugar alto.
    /// </summary>
    public sealed class Tower : Baddie
    {
        public const float KeepAwayM = 7f;
        public const float RangeM = 20f;
        public const float RegrowS = 0.8f;

        private Transform _arm, _held, _legL, _legR;
        private float _regrow;

        protected override string Type => "tower";
        protected override float DefaultScale => 1.6f;
        protected override float DefaultSpeedMps => 1.8f;
        protected override float DefaultSightM => RangeM;
        protected override float SightHeight => 6f;
        protected override BaddieSize Size => BaddieSize.Big;

        protected override void Setup(Params args)
        {
            _arm = Body.Get("Arm");
            _held = Body.Get("Held");
            _legL = Body.Get("LegL");
            _legR = Body.Get("LegR");
            var kit = EnsureKit();
            kit.Shoot ??= new ShootMove(Pace, args.GetString("shoot", "coconut"), false, args.GetFloat("every", 3.4f));
            kit.ShotRange = args.GetFloat("range", RangeM);
            kit.Muzzle = () => _held.position;
            kit.Fired = () => { _regrow = RegrowS; _held.gameObject.SetActive(false); };
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            if (engaged) Face(ToPlayer, dt, 3f);
            Moves.Tick(dt, engaged);
            _regrow -= dt;
            if (_regrow <= 0f && !_held.gameObject.activeSelf) _held.gameObject.SetActive(true);
            var aim = Moves.Shoot.Clock.Phase == MovePhase.Warn ? Moves.Shoot.Clock.Progress : 0f;
            _arm.localRotation = Quaternion.Euler(-60f * aim, 0f, -15f);
            var walking = false;
            if (!Moves.Busy && engaged && PlayerDistance < KeepAwayM)
            {
                var here = transform.rotation;
                walking = Walk(-ToPlayer, Speed, dt);
                transform.rotation = here;   // recua olhando para a criança
            }
            else if (!Moves.Busy && !engaged) walking = !GoHome(dt);
            var swing = walking ? Mathf.Sin(Time.time * 4f) * 20f : 0f;
            _legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        }
    }
}
