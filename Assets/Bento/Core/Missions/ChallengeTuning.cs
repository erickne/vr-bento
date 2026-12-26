using System;

namespace Bento.Core
{
    /// <summary>Os tipos de desafio de missão (cartão 123): o objetivo do passo é "tipo:id", como "race:trilha".</summary>
    public static class ChallengeKinds
    {
        /// <summary>Corrida de argolas contra a barra do tempo.</summary>
        public const string Race = "race";
        /// <summary>Fuga: algo grande rola atrás da criança até a saída.</summary>
        public const string Escape = "escape";
        /// <summary>Perseguição: pegar o ladrão que foge num caminho em volta.</summary>
        public const string Chase = "chase";
        /// <summary>Defesa: proteger a fogueira de ondas de bichinhos.</summary>
        public const string Defend = "defend";
        /// <summary>Alvos: estourar os balões-alvo (bolha ou encostando) antes de a barra do tempo acabar.</summary>
        public const string Targets = "targets";
        /// <summary>Resgate: abrir as gaiolas dos bichinhos antes de a barra do tempo acabar.</summary>
        public const string Rescue = "rescue";

        /// <summary>Escolta: levar um bichinho pelo caminho até o cercadinho, esperando por ele.</summary>
        public const string Escort = "escort";
        /// <summary>Enigma: repetir a sequência de lajes que acendem.</summary>
        public const string Puzzle = "puzzle";
        /// <summary>Furtividade: atravessar sem entrar na luz dos holofotes que giram.</summary>
        public const string Sneak = "sneak";
        /// <summary>Transporte: levar as cargas, uma de cada vez, até o ninho antes de o tempo acabar.</summary>
        public const string Carry = "carry";

        /// <summary>Todos os tipos, na ordem em que aparecem nas fases.</summary>
        public static readonly string[] All = { Race, Chase, Escape, Defend, Targets, Rescue, Escort, Puzzle, Sneak, Carry };

        /// <summary>O objetivo (ou a chave "tipo:id") é de um desafio?</summary>
        public static bool Is(string goal)
        {
            if (string.IsNullOrEmpty(goal)) return false;
            var colon = goal.IndexOf(':');
            if (colon <= 0) return false;
            var kind = goal.Substring(0, colon);
            return Array.IndexOf(All, kind.ToLowerInvariant()) >= 0;
        }
    }

    /// <summary>
    /// Quanto um desafio aperta, pela dificuldade e pelas falhas seguidas. Lógica pura: cada peça multiplica os números
    /// dela por estes fatores. Fácil é mais leve; depois de 2 falhas vem a dica forte; depois de 4 no Fácil, a versão mais fácil.
    /// </summary>
    public readonly struct ChallengeTuning
    {
        /// <summary>Falhas a partir das quais a dica fica forte (trilha no chão e o Bipe mostra de novo).</summary>
        public const int StrongHintAfterFails = 2;
        /// <summary>Falhas no Fácil a partir das quais o desafio fica mais fácil sozinho.</summary>
        public const int EasierAfterFails = 4;

        // Fatores por dificuldade (Normal = 1).
        private const float EasyTime = 1.5f, HardTime = 0.85f, EasierTime = 2f;       // tempo da corrida e da perseguição
        private const float EasySpeed = 0.75f, HardSpeed = 1.15f, EasierSpeed = 0.55f; // quem foge ou persegue
        private const float EasyReach = 1.3f, EasierReach = 1.5f;                      // raio das argolas e do toque
        private const float EasyLead = 1f, EasierLead = 2f;                            // s a mais de vantagem na fuga

        /// <summary>Multiplica o tempo dado.</summary>
        public float TimeFactor { get; }
        /// <summary>Multiplica a velocidade da pedra, do ladrão e dos bichinhos.</summary>
        public float SpeedFactor { get; }
        /// <summary>Multiplica raios de alcance (argola, toque).</summary>
        public float ReachFactor { get; }
        /// <summary>Soma ao número de ondas e argolas (negativo = menos).</summary>
        public int CountDelta { get; }
        /// <summary>Segundos a mais de vantagem antes de a pedra rolar.</summary>
        public float ExtraLeadS { get; }
        /// <summary>Mostrar a trilha de bolinhas no chão (dica forte).</summary>
        public bool Trail { get; }
        /// <summary>Já está na versão mais fácil (Fácil depois de 4 falhas).</summary>
        public bool Easier { get; }

        private ChallengeTuning(float time, float speed, float reach, int count, float lead, bool trail, bool easier)
        {
            TimeFactor = time;
            SpeedFactor = speed;
            ReachFactor = reach;
            CountDelta = count;
            ExtraLeadS = lead;
            Trail = trail;
            Easier = easier;
        }

        /// <summary>Os fatores para esta dificuldade com tantas falhas seguidas no mesmo desafio.</summary>
        public static ChallengeTuning For(DifficultyLevel level, int fails)
        {
            var trail = fails >= StrongHintAfterFails;
            switch (level)
            {
                case DifficultyLevel.Hard: return new ChallengeTuning(HardTime, HardSpeed, 1f, 1, 0f, trail, false);
                case DifficultyLevel.Normal: return new ChallengeTuning(1f, 1f, 1f, 0, 0f, trail, false);
                default:
                    if (fails >= EasierAfterFails)
                        return new ChallengeTuning(EasierTime, EasierSpeed, EasierReach, -9, EasierLead, true, true);
                    return new ChallengeTuning(EasyTime, EasySpeed, EasyReach, -1, EasyLead, trail, false);
            }
        }

        /// <summary>Quantidade ajustada (ondas, por exemplo), nunca menos que min.</summary>
        public int Count(int normal, int min = 1) => Math.Max(min, normal + CountDelta);
    }
}
