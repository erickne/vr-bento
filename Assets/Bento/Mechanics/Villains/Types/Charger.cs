using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "charger": javali de lata. Anda devagar, raspa o pé soltando fumaça e dispara em linha reta (a faixa no chão
    /// mostra por onde). Quem desvia para o lado escapa; batendo na parede ele fica tonto mais tempo. Vence: pisão ou bolha.
    /// </summary>
    public sealed class Charger : Baddie
    {
        protected override string Type => "charger";
        protected override float DefaultSpeedMps => 1.6f;
        protected override float DefaultSightM => 11f;

        protected override void Setup(Params args)
        {
            var kit = EnsureKit();
            kit.Sprint ??= new SprintMove(Pace, args.GetFloat("dash", SprintMove.DashM));
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            if (Moves.Busy) return;
            if (!engaged) { GoHome(dt); return; }
            if (Touching()) { Catch(); return; }
            Walk(ToPlayer, Speed, dt);
        }
    }
}
