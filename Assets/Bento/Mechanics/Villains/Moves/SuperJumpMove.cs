using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Onde o super salto pegou: longe (nada), no tranco (empurra) ou bem embaixo (pega).</summary>
    public enum Landing { Miss, Push, Squash }

    /// <summary>
    /// Super salto: agacha tremendo e brilhando (aviso longo), sobe alto e cai no alvo marcado no chão,
    /// dá um tranco que empurra e fica tonto (janela para pisar ou prender). O alvo é escolhido no começo
    /// do aviso, então a criança vê o círculo e tem tempo de sair.
    /// </summary>
    public sealed class SuperJumpMove
    {
        public const float CrouchS = 1.4f;        // aviso: agachado, tremendo
        public const float AirS = 1.1f;           // no ar
        public const float DizzyS = 2.2f;         // tonto depois de cair
        public const float RestS = 6f;            // entre um super salto e outro
        public const float FirstS = 2.5f;         // espera antes do primeiro
        public const float PeakM = 5f;            // altura acima da reta
        public const float ReachM = 9f;           // alcance máximo do salto
        public const float MinRangeM = 2.5f;      // perto demais não vale saltar
        public const float MaxRangeM = 12f;       // longe demais não vale saltar
        public const float ShockRadiusM = 2.6f;   // tranco ao cair
        public const float SquashRadiusM = 0.8f;  // caiu em cima da criança
        public const float PushMps = 6f;          // empurrão para fora
        public const float PushUpMps = 4f;        // e para cima

        /// <summary>O relógio do salto, já no ritmo da dificuldade.</summary>
        public MoveClock Clock { get; }
        public Vector3 From { get; private set; }
        public Vector3 Target { get; private set; }

        public SuperJumpMove(Pace pace)
        {
            Clock = new MoveClock(CrouchS * pace.Warn, AirS, DizzyS * pace.Weak, RestS * pace.Rest, FirstS * pace.Rest);
        }

        /// <summary>Distância boa para saltar?</summary>
        public static bool InRange(float distance) => distance >= MinRangeM && distance <= MaxRangeM;

        /// <summary>Começa o aviso mirando onde a criança está agora (preso ao alcance).</summary>
        public bool Begin(Vector3 self, Vector3 playerFeet)
        {
            if (!Clock.Start()) return false;
            From = self;
            Target = MoveMath.ClampReach(self, playerFeet, ReachM);
            return true;
        }

        /// <summary>Muda o ponto de pouso (o chão de verdade no alvo).</summary>
        public void SetTarget(Vector3 target) => Target = target;

        /// <summary>Posição durante o voo.</summary>
        public Vector3 Position => MoveMath.Arc(From, Target, PeakM, Clock.Progress);

        /// <summary>O que o pouso faz à criança com os pés em feet.</summary>
        public Landing Hit(Vector3 feet)
        {
            var d = MoveMath.Planar(feet - Target).magnitude;
            if (Mathf.Abs(feet.y - Target.y) > 2f) return Landing.Miss;
            return d <= SquashRadiusM ? Landing.Squash : d <= ShockRadiusM ? Landing.Push : Landing.Miss;
        }

        /// <summary>Empurrão do tranco: para longe do alvo e para cima.</summary>
        public Vector3 Push(Vector3 feet)
        {
            var away = MoveMath.Planar(feet - Target);
            if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;
            return away.normalized * PushMps + Vector3.up * PushUpMps;
        }
    }
}
