using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "crab": caranguejo com um casco grosso na frente. A bolha estoura no casco: só pega por trás (as costas são claras)
    /// ou pisando. Vira devagar, então quem dá a volta chega nas costas. Encostar nas garras: volta ao ponto seguro.
    /// </summary>
    public sealed class Crab : Baddie
    {
        private const float TurnDegPerS = 55f;    // vira devagar: dá para dar a volta
        private const float ClawHz = 4f;
        private const float BlockFlashS = 0.3f;

        private Transform _shell, _clawL, _clawR;
        private float _flash;

        protected override string Type => "crab";
        protected override BaddieSize Size => BaddieSize.Big;
        protected override float DefaultSpeedMps => 2f;
        protected override float DefaultSightM => 9f;
        protected override bool BubbleWorks => MoveMath.Behind(transform.position, transform.forward, Player.Body.position);
        protected override bool HasGuard => true;   // o ímã arranca o casco por uns segundos

        protected override void Setup(Params args)
        {
            _shell = Body.Get("Shell");
            _clawL = Body.Get("ClawL");
            _clawR = Body.Get("ClawR");
            EnsureKit();
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            _flash -= dt;
            _shell.localScale = Vector3.one * (_flash > 0f ? 1.15f : 1f);
            if (Moves.Busy) return;
            if (!engaged) { GoHome(dt); return; }
            if (Touching()) { Catch(); return; }
            // Vira devagar para a criança e anda para ela.
            var want = Quaternion.LookRotation(ToPlayer, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, TurnDegPerS * Pace.Speed * dt);
            var near = PlayerDistance < 3f;
            var snap = near ? Mathf.Sin(Time.time * ClawHz * Mathf.PI * 2f) * 20f : 0f;
            _clawL.localRotation = Quaternion.Euler(snap, 0f, 0f);
            _clawR.localRotation = Quaternion.Euler(-snap, 0f, 0f);
            if (Vector3.Angle(transform.forward, ToPlayer) < 60f)
            {
                var here = transform.rotation;
                Walk(ToPlayer, Speed, dt);
                transform.rotation = here;   // anda sem virar mais rápido que o casco
            }
        }

        protected override void Blocked() => _flash = BlockFlashS;
    }
}
