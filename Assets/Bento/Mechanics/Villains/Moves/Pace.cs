using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// O ritmo dos vilões novos em cada dificuldade: no fácil andam mais devagar, avisam por mais tempo,
    /// descansam mais entre ataques e ficam tontos por mais tempo (mais chance de pisar).
    /// </summary>
    public readonly struct Pace
    {
        /// <summary>Multiplicador das velocidades.</summary>
        public readonly float Speed;
        /// <summary>Multiplicador do tempo de aviso antes de cada ataque.</summary>
        public readonly float Warn;
        /// <summary>Multiplicador da pausa entre ataques (tiros, saltos, corridas).</summary>
        public readonly float Rest;
        /// <summary>Multiplicador das janelas de fraqueza (tonto, cansado).</summary>
        public readonly float Weak;

        public Pace(float speed, float warn, float rest, float weak) { Speed = speed; Warn = warn; Rest = rest; Weak = weak; }

        /// <summary>Normal: tudo como escrito no topo das classes.</summary>
        public static readonly Pace Normal = new Pace(1f, 1f, 1f, 1f);

        /// <summary>Ritmo de cada nível de dificuldade.</summary>
        public static Pace For(DifficultyLevel level)
        {
            switch (level)
            {
                case DifficultyLevel.Hard: return new Pace(Difficulty.HardVillainSpeed, 0.85f, 0.8f, 0.85f);
                case DifficultyLevel.Normal: return Normal;
                default: return new Pace(0.85f, 1.4f, 1.5f, 1.3f);
            }
        }

        /// <summary>Lê a dificuldade como o jogo já lê (contador no inventário).</summary>
        public static Pace From(GameContext game) =>
            For((DifficultyLevel)Mathf.Clamp(game?.Inventory.Get(Difficulty.SaveKind) ?? 0, 0, 2));
    }
}
