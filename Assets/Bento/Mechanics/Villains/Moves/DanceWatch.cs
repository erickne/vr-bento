using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Vilão comum olhando a dancinha da criança: perto dela, para e olha enquanto ela dança. Tem teto de tempo
    /// (dançar não vira invencibilidade) e o teto só se recupera devagar depois que a dança para.
    /// </summary>
    public sealed class DanceWatch
    {
        public const float RadiusM = 4f;           // só quem está perto se distrai
        public const float HeightM = 2f;           // diferença de altura máxima
        public const float MaxS = 6f;              // teto: depois disso volta ao normal mesmo com a dança
        public const float RecoverPerS = 0.5f;     // sem dança, o teto volta a meio segundo por segundo

        private float _watched;

        /// <summary>Verdadeiro enquanto está parado olhando a dança.</summary>
        public bool Watching { get; private set; }
        /// <summary>Segundos de dança já assistidos (até MaxS).</summary>
        public float Watched => _watched;

        /// <summary>Um passo: dancing (a criança dança), distância no plano, diferença de altura e se este vilão liga para dança.</summary>
        public bool Tick(bool dancing, float distanceM, float heightM, float dt, bool cares = true)
        {
            if (!dancing) _watched = Mathf.Max(0f, _watched - RecoverPerS * dt);
            var near = dancing && cares && distanceM <= RadiusM && Mathf.Abs(heightM) <= HeightM;
            Watching = near && _watched < MaxS;
            if (Watching) _watched = Mathf.Min(MaxS, _watched + dt);
            return Watching;
        }

        /// <summary>A criança desta partida está dançando agora (só o corpo de verdade dança)?</summary>
        public static bool Dancing(IPlayer player) => player is PlayerMotor motor && motor.Dancing;
    }
}
