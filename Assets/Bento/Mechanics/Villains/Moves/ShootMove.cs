using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Tiro: levanta o braço e pisca (aviso), lança um projétil lento e grande, e espera bastante até o próximo.
    /// O alvo é onde a criança está no fim do aviso; o projétil marca o chão onde vai cair.
    /// </summary>
    public sealed class ShootMove
    {
        public const float AimS = 0.9f;           // aviso antes de cada tiro
        public const float RestS = 3.5f;          // cadência baixa
        public const float FirstS = 1.2f;
        public const float MinRangeM = 2f;
        public const float RangeM = 13f;
        public const float SpeedMps = 6f;         // velocidade média no plano
        public const float MinFlightS = 0.9f;
        public const float MaxFlightS = 2.1f;
        public const float StraightMps = 5f;      // tiro reto: devagar

        /// <summary>O relógio do tiro, já no ritmo da dificuldade.</summary>
        public MoveClock Clock { get; }
        /// <summary>Tipo do projétil: mud, nut, goo, coconut, snow.</summary>
        public string Kind { get; }
        /// <summary>Reto em vez de em arco.</summary>
        public bool Straight { get; }

        /// <summary>weakS: janela de cansaço depois do tiro (o chefão ofega); 0 para os outros.</summary>
        public ShootMove(Pace pace, string kind, bool straight = false, float restS = RestS, float weakS = 0f)
        {
            Kind = string.IsNullOrEmpty(kind) ? "mud" : kind.ToLowerInvariant();
            Straight = straight;
            // A ação dura um instante só para separar o disparo do cansaço.
            Clock = new MoveClock(AimS * pace.Warn, weakS > 0f ? 0.05f : 0f, weakS * pace.Weak, restS * pace.Rest, FirstS * pace.Rest);
        }

        /// <summary>Distância boa para atirar?</summary>
        public static bool InRange(float distance, float range = RangeM) => distance >= MinRangeM && distance <= range;
    }
}
