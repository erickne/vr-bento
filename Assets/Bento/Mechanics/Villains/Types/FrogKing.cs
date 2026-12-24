using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_frog": rei sapo-robô de coroa. Fase 1: pulinhos e super salto com alvo no chão. Fase 2: também cospe gosma.
    /// Fase 3: também corre. Janela: tonto depois do super salto, cansado depois do tiro.
    /// </summary>
    public sealed class FrogKing : Boss
    {
        protected override string Look => "hopper";
        protected override Color Tint => new Color(0.3f, 0.75f, 0.2f);
        protected override string Voice => "frogking";
        protected override float DefaultScale => 2.3f;
        protected override float Width => 1f;

        protected override void Configure(MoveKit kit, Params args)
        {
            kit.Hop ??= new HopMove(Pace);
            kit.SuperJump ??= new SuperJumpMove(Pace);
        }

        protected override void OnPhase(int phase)
        {
            if (phase >= 2) Moves.Shoot ??= new ShootMove(Pace, "goo", false, 2.6f, ShotWeakS);
            if (phase >= 3) Moves.Sprint ??= new SprintMove(Pace);
        }
    }
}
