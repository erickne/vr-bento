using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Corrida: raspa o pé soltando fumaça (aviso), dispara em linha reta mais rápido que a criança por um trecho
    /// curto e depois cansa (para e ofega). A direção trava no começo do aviso: quem desvia para o lado escapa.
    /// Bater na parede deixa tonto por mais tempo.
    /// </summary>
    public sealed class SprintMove
    {
        public const float WindupS = 1.0f;        // aviso: raspa o pé
        public const float DashM = 7f;            // comprimento da corrida
        public const float DashMps = 7.5f;        // mais que a corrida da criança (5,5)
        public const float TiredS = 1.8f;         // cansado depois
        public const float WallDizzyScale = 1.7f; // bateu na parede: tonto por mais tempo
        public const float RestS = 4.5f;
        public const float FirstS = 1.5f;
        public const float MinRangeM = 2.5f;
        public const float MaxRangeM = 11f;

        /// <summary>O relógio da corrida, já no ritmo da dificuldade.</summary>
        public MoveClock Clock { get; }
        /// <summary>Direção travada da corrida.</summary>
        public Vector3 Dir { get; private set; } = Vector3.forward;
        /// <summary>Velocidade da corrida, em m/s.</summary>
        public float Speed { get; }

        public SprintMove(Pace pace, float lengthM = DashM)
        {
            Speed = DashMps * pace.Speed;
            Clock = new MoveClock(WindupS * pace.Warn, Mathf.Max(1f, lengthM) / Speed, TiredS * pace.Weak, RestS * pace.Rest, FirstS * pace.Rest);
        }

        /// <summary>Distância boa para correr?</summary>
        public static bool InRange(float distance) => distance >= MinRangeM && distance <= MaxRangeM;

        /// <summary>Começa o aviso e trava a direção para onde a criança está agora.</summary>
        public bool Begin(Vector3 self, Vector3 playerFeet)
        {
            var d = MoveMath.Planar(playerFeet - self);
            if (d.sqrMagnitude < 0.0001f || !Clock.Start()) return false;
            Dir = d.normalized;
            return true;
        }

        /// <summary>Bateu: termina a corrida; na parede fica tonto por mais tempo.</summary>
        public void Bump(bool wall) => Clock.EndAct(wall ? WallDizzyScale : 1f);

        /// <summary>Troca a direção (o tatu que rebate na parede).</summary>
        public void Turn(Vector3 dir) { if (dir.sqrMagnitude > 0.0001f) Dir = MoveMath.Planar(dir).normalized; }
    }
}
