using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "monkey": macaco que fica no alto de uma plataforma jogando cocos em arco (levanta o braço antes; o alvo aparece
    /// no chão). Quando a criança chega perto, foge aos pulos. Vence: pisão ou bolha.
    /// </summary>
    public sealed class Monkey : Baddie
    {
        private const float FleeRadiusM = 3.5f;   // perto assim, ele foge
        private const float FleeStepM = 2.4f;
        private const float FleeRestS = 1.2f;
        private const float RangeM = 14f;
        private const float RegrowS = 0.8f;       // o coco novo aparece na mão

        private Transform _arm;
        private Transform _held;
        private float _flee;
        private float _regrow;

        protected override string Type => "monkey";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultSightM => RangeM;
        protected override float SightHeight => 7f;   // vê lá de cima

        protected override void Setup(Params args)
        {
            _arm = Body.Get("Arm");
            _held = Body.Get("Held");
            var kit = EnsureKit();
            kit.Shoot ??= new ShootMove(Pace, args.GetString("shoot", "coconut"), false, args.GetFloat("every", 3.2f));
            kit.Hop ??= new HopMove(Pace);
            kit.ShotRange = RangeM;
            kit.Muzzle = () => _held.position;
            kit.Fired = () => { _regrow = RegrowS; _held.gameObject.SetActive(false); };
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            _flee -= dt;
            if (!Moves.Busy && _flee <= 0f && PlayerDistance < FleeRadiusM && Mathf.Abs(Player.Body.position.y - transform.position.y) < 2f)
            {
                _flee = FleeRestS;
                var away = -ToPlayer;
                var side = Vector3.Cross(Vector3.up, away);
                foreach (var d in new[] { away, (away + side).normalized, (away - side).normalized, side, -side })
                    if (Moves.HopTo(transform.position + d * FleeStepM)) break;
            }
            if (engaged && !Moves.Busy) Face(ToPlayer, dt, 4f);
            Moves.Tick(dt, engaged && PlayerDistance >= FleeRadiusM);
            _regrow -= dt;
            if (_regrow <= 0f && !_held.gameObject.activeSelf) _held.gameObject.SetActive(true);
            var aim = Moves.Shoot.Clock.Phase == MovePhase.Warn ? Moves.Shoot.Clock.Progress : 0f;
            _arm.localRotation = Quaternion.Euler(-40f * aim, 0f, -20f + 10f * aim);
        }
    }
}
