using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "hopper": sapo-robô que só anda aos pulos atrás da criança e, de tempos em tempos, dá o super salto
    /// (agacha tremendo, cai no alvo marcado, empurra e fica tonto). Vence: pisão ou bolha, melhor quando tonto.
    /// </summary>
    public sealed class Hopper : Baddie
    {
        private const float HopEveryS = 0.75f;   // pausa entre pulinhos
        private const float HopStepM = 1.8f;     // quanto avança num pulinho

        private float _hopClock;

        protected override string Type => "hopper";
        protected override float DefaultSightM => 10f;

        protected override void Setup(Params args)
        {
            var kit = EnsureKit();
            kit.Hop ??= new HopMove(Pace);
            if (args.GetBool("superjump", true)) kit.SuperJump ??= new SuperJumpMove(Pace);
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            if (Moves.Busy) return;
            if (Touching()) { Catch(); return; }
            _hopClock -= dt;
            if (_hopClock > 0f) return;
            _hopClock = HopEveryS * Pace.Rest;
            var toHome = MoveMath.Planar(Home - transform.position);
            Vector3 dir;
            float step;
            if (engaged) { dir = ToPlayer; step = Mathf.Min(HopStepM, Mathf.Max(0.6f, PlayerDistance - 0.3f)); }
            else if (toHome.magnitude > 1f) { dir = toHome.normalized; step = Mathf.Min(HopStepM, toHome.magnitude); }
            else return;
            if (!Moves.HopTo(transform.position + dir * step)) Moves.TryHop(dir);
        }
    }
}
