using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_yeti": iéti do gelo (arena com floor=ice: chão que escorrega). Joga bolas de neve (deixam lento) e dá
    /// corridas de barriga que terminam num tombo escorregando: caído, pisão e bolha contam. Fase 2: ganha o super salto
    /// que treme o gelo. Fase 3: bolas de neve mais seguidas e corrida mais longa.
    /// </summary>
    public sealed class YetiKing : Boss
    {
        protected override string Look => "yeti";
        protected override Color Tint => new Color(0.92f, 0.95f, 1f);
        protected override string Voice => "yetiking";
        protected override float DefaultScale => 2.1f;

        protected override void Configure(MoveKit kit, Params args)
        {
            kit.Sprint ??= new SprintMove(Pace);
            kit.Shoot ??= new ShootMove(Pace, "snow", false, 2.6f, ShotWeakS);
        }

        protected override void OnPhase(int phase)
        {
            if (phase == 2) Moves.SuperJump ??= new SuperJumpMove(Pace);
            if (phase == 3)
            {
                Moves.Shoot = new ShootMove(Pace, "snow", false, 1.6f, ShotWeakS);
                Moves.Sprint = new SprintMove(Pace, SprintMove.DashM * 1.4f);
            }
        }

        protected override void Think(float dt)
        {
            base.Think(dt);
            // Caído de barriga escorregando depois da corrida.
            if (Moves.Sprint.Clock.Phase == MovePhase.Weak) Pose.localRotation = Quaternion.Euler(70f, 0f, Mathf.Sin(Time.time * 6f) * 10f);
            else if (!Moves.Busy) Pose.localRotation = Quaternion.identity;
        }
    }
}
