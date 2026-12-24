using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "spitter": planta-canhão parada que vira a flor para a criança, abre as pétalas piscando (aviso) e cospe lama
    /// em arco; o alvo aparece no chão. Vence: pisar na flor (ela fecha) ou bolha.
    /// </summary>
    public sealed class CannonPlant : Baddie
    {
        private const float TurnLerp = 3f;
        private const float RangeM = 12f;
        private const float OpenScale = 1.35f;     // pétalas abertas no aviso
        private const float ClosedScale = 0.35f;   // pétalas fechadas (vencida)

        private Transform _head;
        private Transform _petals;

        protected override string Type => "cannon";
        protected override float DefaultSightM => RangeM;

        protected override void Setup(Params args)
        {
            _head = Body.Get("Head");
            _petals = Body.Get("Petals");
            var kit = EnsureKit();
            var kind = args.GetString("shoot", "mud");
            kit.Shoot ??= new ShootMove(Pace, kind == "1" ? "mud" : kind, args.GetBool("straight"), args.GetFloat("every", ShootMove.RestS));
            kit.ShotRange = args.GetFloat("range", RangeM);
            kit.Muzzle = () => _head.position + _head.forward * 0.6f;
        }

        protected override void Think(float dt)
        {
            var engaged = Sees() && PlayerDistance <= Moves.ShotRange;
            if (engaged) Face(ToPlayer, dt, TurnLerp);
            Moves.Tick(dt, engaged);
            var aiming = Moves.Shoot.Clock.Phase == MovePhase.Warn;
            var open = aiming ? Mathf.Lerp(1f, OpenScale, Moves.Shoot.Clock.Progress) : 1f;
            _petals.localScale = Vector3.one * open;
            _head.localRotation = Quaternion.Euler(aiming ? -15f * Moves.Shoot.Clock.Progress : 0f, 0f, 0f);
        }

        protected override void Beaten()
        {
            _petals.localScale = Vector3.one * ClosedScale;
            Capture();
        }
    }
}
