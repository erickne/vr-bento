using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_armadillo": rei tatu. Fase 1: enrola e rola rebatendo nas paredes (enrolado nada o pega). Fase 2: também
    /// atira nozes. Fase 3: também super salto. Janela: desenrolado e cansado depois de rolar.
    /// </summary>
    public sealed class ArmadilloKing : Boss
    {
        private Transform _walk, _ball;
        private Vector3 _last;

        protected override string Look => "roller";
        protected override Color Tint => new Color(0.75f, 0.5f, 0.3f);
        protected override string Voice => "armadilloking";
        protected override float DefaultScale => 2.2f;
        protected override float Width => 1f;

        protected override void Configure(MoveKit kit, Params args)
        {
            _walk = Body.Get("Walk");
            _ball = Body.Get("Ball");
            kit.Sprint ??= new SprintMove(Pace, 14f);
            kit.Ricochet = true;
            _last = transform.position;
        }

        protected override void OnPhase(int phase)
        {
            if (phase >= 2) Moves.Shoot ??= new ShootMove(Pace, "nut", false, 2.4f, ShotWeakS);
            if (phase >= 3) Moves.SuperJump ??= new SuperJumpMove(Pace);
        }

        protected override void Think(float dt)
        {
            base.Think(dt);
            var p = Moves.Sprint.Clock.Phase;
            var curled = p == MovePhase.Warn || p == MovePhase.Act;
            _walk.gameObject.SetActive(!curled);
            _ball.gameObject.SetActive(curled);
            var moved = MoveMath.Planar(transform.position - _last).magnitude;
            _last = transform.position;
            if (curled) _ball.Rotate(105f * moved / Scale, 0f, 0f, Space.Self);
        }
    }
}
