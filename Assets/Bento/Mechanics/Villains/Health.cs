using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Tamanho do vilão para a vida padrão.</summary>
    public enum BaddieSize { Small, Normal, Big, Boss }

    /// <summary>
    /// Vida de um vilão: cada pisão, barrigada ou bolha tira um ponto; só o último manda para a mochila.
    /// A vida padrão depende do tamanho e da dificuldade; "hp=" na fase manda mais.
    /// </summary>
    public sealed class Health
    {
        public const int SmallHp = 2;
        public const int NormalHp = 3;
        public const int BigHp = 4;
        public const int BossHp = 6;
        public const int EasyDelta = -1;     // fácil: um ponto a menos...
        public const int MinEasyHp = 2;      // ...mas nunca de um golpe só
        public const int HardDelta = 1;      // difícil: um ponto a mais
        public const float AngerPerHit = 0.12f;   // fica 12% mais rápido a cada ponto perdido

        /// <summary>Vida cheia.</summary>
        public int Max { get; }
        /// <summary>Pontos que ainda faltam.</summary>
        public int Left { get; private set; }
        /// <summary>Pontos já tirados.</summary>
        public int Lost => Max - Left;
        /// <summary>Multiplicador de velocidade: fica mais bravo a cada ponto perdido.</summary>
        public float Anger => 1f + AngerPerHit * Lost;

        public Health(int max)
        {
            Max = Mathf.Max(1, max);
            Left = Max;
        }

        /// <summary>Vida padrão para o tamanho e a dificuldade.</summary>
        public static int Default(BaddieSize size, DifficultyLevel level)
        {
            var hp = size switch
            {
                BaddieSize.Small => SmallHp,
                BaddieSize.Big => BigHp,
                BaddieSize.Boss => BossHp,
                _ => NormalHp
            };
            if (level == DifficultyLevel.Easy) return Mathf.Max(Mathf.Min(hp, MinEasyHp), hp + EasyDelta);
            if (level == DifficultyLevel.Hard) return hp + HardDelta;
            return hp;
        }

        /// <summary>Lê "hp=" da fase, ou usa a vida padrão do tamanho na dificuldade do perfil.</summary>
        public static Health From(Params args, BaddieSize size, GameContext game) =>
            new Health(args.Has("hp") ? args.GetInt("hp", 1) : Default(size, Level(game)));

        /// <summary>Dificuldade do perfil, como o jogo guarda no inventário.</summary>
        public static DifficultyLevel Level(GameContext game) =>
            (DifficultyLevel)Mathf.Clamp(game.Inventory.Get(Difficulty.SaveKind), 0, 2);

        /// <summary>Devolve até amount pontos (o vilão médico), sem passar da vida cheia. Verdadeiro se curou algum.</summary>
        public bool Heal(int amount = 1)
        {
            if (Left <= 0 || Left >= Max || amount <= 0) return false;
            Left = Mathf.Min(Max, Left + amount);
            return true;
        }

        /// <summary>Tira um ponto. Verdadeiro se era o último.</summary>
        public bool Take()
        {
            if (Left <= 0) return true;
            Left--;
            return Left == 0;
        }
    }
}
