using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "bomber": pássaro-drone que voa em círculo no alto. Vendo a criança, rodeia por cima dela, pisca e solta bolas de
    /// gosma que marcam no chão onde vão cair. Pisão não alcança: só a bolha o pega.
    /// </summary>
    public sealed class Bomber : Baddie
    {
        private const float FlyHeightM = 5f;      // acima do chão de casa
        private const float CircleRadiusM = 4f;
        private const float OrbitRadiusM = 3.5f;  // em volta da criança quando a vê
        private const float CircleSpeedMps = 2.2f;
        private const float LeashM = 14f;
        private const float FlapHz = 5f;
        private const float PropDegPerS = 900f;
        private const float RangeM = 12f;

        private Transform _wingL, _wingR, _prop;
        private float _angle;

        protected override string Type => "bomber";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultSpeedMps => CircleSpeedMps;
        protected override float DefaultSightM => 12f;
        protected override float SightHeight => FlyHeightM + 3f;
        protected override bool StompWorks => false;

        protected override void Setup(Params args)
        {
            _wingL = Body.Get("WingL");
            _wingR = Body.Get("WingR");
            _prop = Body.Get("Prop");
            var kit = EnsureKit();
            kit.Shoot ??= new ShootMove(Pace, args.GetString("shoot", "goo"), false, args.GetFloat("every", 3.2f));
            kit.ShotRange = RangeM;
            kit.Muzzle = () => transform.position + Vector3.down * 0.1f;
            transform.position = Home + Vector3.up * FlyHeightM;
        }

        protected override void Think(float dt)
        {
            var feet = Player.Body.position;
            var engaged = Sees() && MoveMath.Planar(feet - Home).magnitude < LeashM;
            var center = engaged ? feet : Home;
            var radius = engaged ? OrbitRadiusM : CircleRadiusM;
            _angle += Speed / radius * dt;
            var goal = new Vector3(center.x + Mathf.Sin(_angle) * radius, Home.y + FlyHeightM, center.z + Mathf.Cos(_angle) * radius);
            var to = goal - transform.position;
            var step = Speed * 1.6f * dt;
            transform.position += to.magnitude > step ? to.normalized * step : to;
            Face(engaged && Moves.Shoot.Clock.Phase == MovePhase.Warn ? ToPlayer : new Vector3(Mathf.Cos(_angle), 0f, -Mathf.Sin(_angle)), dt);
            Moves.Tick(dt, engaged);
            var flap = Mathf.Sin(Time.time * FlapHz * Mathf.PI * 2f) * 35f;
            _wingL.localRotation = Quaternion.Euler(0f, 0f, -flap);
            _wingR.localRotation = Quaternion.Euler(0f, 0f, flap);
            _prop.Rotate(0f, PropDegPerS * dt, 0f, Space.Self);
        }
    }
}
