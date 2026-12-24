using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "knight": cavaleiro de escudo grande. Vira o escudo para a criança o tempo todo: de frente, a bolha bate no escudo
    /// e o pisão quica no capacete. Raspa o pé (aviso) e corre com o escudo; no fim fica cansado e vira as costas,
    /// ofegando. Vence: sair da corrida e, enquanto ele está de costas, bolha ou pisão.
    /// </summary>
    public sealed class Knight : Baddie
    {
        public const float TurnLerp = 9f;

        /// <summary>De costas, cansado: a janela.</summary>
        public bool BackTurned => Moves.Weak;

        protected override string Type => "knight";
        protected override float DefaultScale => 1.1f;
        protected override float DefaultSpeedMps => 1.6f;
        protected override bool StompWorks => BackTurned;
        protected override bool BubbleWorks => BackTurned;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre
        protected override bool HasGuard => true;   // o ímã puxa o escudo: de frente também vale por uns segundos
        protected override int MaxHits => KnightHits; // um golpe por corrida: com 4 no difícil a luta cansava
        public const int KnightHits = 3;

        protected override void Setup(Params args) => EnsureKit().Sprint ??= new SprintMove(Pace);

        protected override void Think(float dt)
        {
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            Visual.localRotation = Quaternion.Slerp(Visual.localRotation, Quaternion.Euler(0f, BackTurned ? 180f : 0f, 0f), 1f - Mathf.Exp(-8f * dt));
            if (Moves.Busy) return;
            if (!engaged) { GoHome(dt); return; }
            Face(ToPlayer, dt, TurnLerp);
            if (Touching()) { Catch(); return; }
            if (PlayerDistance > 2.5f) Walk(ToPlayer, Speed, dt);
        }
    }
}
