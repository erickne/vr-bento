using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "roller": tatu que se enrola tremendo (aviso), vira bola e rola atrás da criança, rebatendo nas paredes. Enrolado
    /// nada o pega (a bolha estoura, o pisão só quica); depois desenrola cansado: aí vale pisão ou bolha.
    /// </summary>
    public class Roller : Baddie
    {
        private const float RollM = 12f;          // quanto rola numa vez
        private const float RollSpinDegPerM = 105f;

        private Transform _walk, _ball;
        private Vector3 _last;

        protected override string Type => "roller";
        /// <summary>Distância de uma rolada.</summary>
        protected virtual float RollDistanceM => RollM;
        protected override float DefaultSpeedMps => 1.5f;
        protected override float DefaultSightM => 11f;
        private bool Curled => Moves.Sprint.Clock.Phase == MovePhase.Warn || Moves.Sprint.Clock.Phase == MovePhase.Act;
        protected override bool StompWorks => !Curled;
        protected override bool BubbleWorks => !Curled;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre
        protected override bool HasGuard => true;   // o ímã segura o casco aberto por uns segundos

        protected sealed override void Setup(Params args)
        {
            _walk = Body.Get("Walk");
            _ball = Body.Get("Ball");
            var kit = EnsureKit();
            kit.Sprint ??= new SprintMove(Pace, args.GetFloat("roll", RollDistanceM));
            kit.Ricochet = true;
            _last = transform.position;
        }

        protected sealed override void Think(float dt)
        {
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            var curled = Curled;
            _walk.gameObject.SetActive(!curled);
            _ball.gameObject.SetActive(curled);
            var moved = MoveMath.Planar(transform.position - _last).magnitude;
            _last = transform.position;
            if (curled) _ball.Rotate(RollSpinDegPerM * moved, 0f, 0f, Space.Self);
            if (Moves.Busy) return;
            if (!engaged) GoHome(dt);
            else if (PlayerDistance > 2f) Walk(ToPlayer, Speed, dt);
        }
    }
}
