using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_bull": rei javali de lata. Fase 1: corridas em linha reta (bate na parede e fica tonto). Fase 2: também
    /// super salto. Fase 3: também joga lama. Pilares na arena são ótimos para ele bater.
    /// </summary>
    public sealed class BullKing : Boss
    {
        protected override string Look => "charger";
        protected override Color Tint => new Color(0.85f, 0.3f, 0.25f);
        protected override string Voice => "bullking";
        protected override float DefaultScale => 2.1f;
        protected override float Width => 1.1f;

        protected override void Configure(MoveKit kit, Params args) => kit.Sprint ??= new SprintMove(Pace, 10f);

        protected override void OnPhase(int phase)
        {
            if (phase >= 2) Moves.SuperJump ??= new SuperJumpMove(Pace);
            if (phase >= 3) Moves.Shoot ??= new ShootMove(Pace, "mud", false, 2.4f, ShotWeakS);
        }
    }
}
