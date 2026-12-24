using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_flower": rainha planta-canhão, parada no meio. Fase 1: lama em arco, cansa depois de cada tiro.
    /// Fase 2: tiros retos e mais rápidos (esconda atrás dos pilares). Fase 3: também pula de lugar com super salto.
    /// </summary>
    public sealed class FlowerQueen : Boss
    {
        private Transform _petals, _head;

        protected override string Look => "cannon";
        protected override Color Tint => new Color(0.7f, 0.25f, 0.85f);
        protected override string Voice => "flowerqueen";
        protected override float DefaultScale => 2f;
        protected override float Width => 1.1f;

        protected override void Configure(MoveKit kit, Params args)
        {
            _petals = Body.Get("Petals");
            _head = Body.Get("Head");
            kit.Shoot ??= new ShootMove(Pace, "mud", false, 2.6f, 2.4f);
            kit.ShotRange = 16f;
            kit.Muzzle = () => _head.position + _head.forward * 0.6f * Scale;
        }

        protected override void OnPhase(int phase)
        {
            if (phase == 2) Moves.Shoot = new ShootMove(Pace, "goo", true, 1.8f, 2f);
            if (phase >= 3) Moves.SuperJump ??= new SuperJumpMove(Pace);
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            if (engaged) Face(ToPlayer, dt, 3f);
            Moves.Tick(dt, engaged);
            Animate(dt);
            var aiming = Moves.Shoot.Clock.Phase == MovePhase.Warn;
            _petals.localScale = Vector3.one * (aiming ? Mathf.Lerp(1f, 1.4f, Moves.Shoot.Clock.Progress) : Weak ? 0.6f : 1f);
        }
    }
}
