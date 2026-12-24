using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Salto curto para seguir a criança: agacha um instante (aviso), pula por cima de um obstáculo baixo
    /// ou de um buraco curto e cai do outro lado.
    /// </summary>
    public sealed class HopMove
    {
        public const float SquatS = 0.3f;         // agachada de aviso
        public const float AirS = 0.55f;
        public const float LandS = 0.15f;         // assenta depois de cair
        public const float RestS = 0.35f;
        public const float PeakM = 1.2f;          // acima do ponto mais alto entre os dois chãos
        public const float LengthM = 2.4f;        // quanto anda num pulo
        public const float MaxRiseM = 1.6f;       // obstáculo mais alto que pula
        public const float MaxDropM = 3f;         // desce no máximo isto num pulo

        /// <summary>O relógio do pulo, já no ritmo da dificuldade.</summary>
        public MoveClock Clock { get; }
        public Vector3 From { get; private set; }
        public Vector3 To { get; private set; }
        private float _peak = PeakM;

        public HopMove(Pace pace)
        {
            Clock = new MoveClock(SquatS * pace.Warn, AirS, LandS, RestS * pace.Rest, 0f);
        }

        /// <summary>O pouso serve? Não sobe nem desce demais.</summary>
        public static bool Fits(Vector3 from, Vector3 to) => to.y - from.y <= MaxRiseM && from.y - to.y <= MaxDropM;

        /// <summary>Começa o pulo de from até to. obstacleTop é a altura do que há no meio (ou from.y).</summary>
        public bool Begin(Vector3 from, Vector3 to, float obstacleTop)
        {
            if (!Fits(from, to) || !Clock.Start()) return false;
            From = from;
            To = to;
            var top = Mathf.Max(obstacleTop, Mathf.Max(from.y, to.y));
            _peak = top - Mathf.Min(from.y, to.y) * 0.5f - Mathf.Max(from.y, to.y) * 0.5f + PeakM;
            return true;
        }

        /// <summary>Posição durante o voo.</summary>
        public Vector3 Position => MoveMath.Arc(From, To, _peak, Clock.Progress);
    }
}
