using System;

namespace Bento.Core
{
    /// <summary>Os três níveis de dificuldade. O padrão (Easy) tem mais corações e nenhuma barra de ferramentas.</summary>
    public enum DifficultyLevel { Easy = 0, Normal = 1, Hard = 2 }

    /// <summary>Números de cada dificuldade e o jeito de guardá-la por perfil (no mesmo save do inventário).</summary>
    public static class Difficulty
    {
        /// <summary>Nome do contador no save onde o nível fica guardado (0, 1 ou 2).</summary>
        public const string SaveKind = "difficulty";
        /// <summary>Corações por fase no Fácil (pedido do pai: em toda dificuldade um golpe tira um coração; só a quantidade muda).</summary>
        public const int EasyHearts = 5;
        /// <summary>Corações por fase no Normal.</summary>
        public const int NormalHearts = 4;
        /// <summary>Corações por fase no Difícil.</summary>
        public const int HardHearts = 3;
        /// <summary>Multiplicador da velocidade dos vilões no Difícil (20% mais rápidos).</summary>
        public const float HardVillainSpeed = 1.2f;

        /// <summary>Corações por fase: 5, 4 e 3. Nunca 0: não existe mais "coração infinito".</summary>
        public static int Hearts(DifficultyLevel level) =>
            level == DifficultyLevel.Normal ? NormalHearts : level == DifficultyLevel.Hard ? HardHearts : EasyHearts;

        /// <summary>Multiplicador da velocidade dos vilões; quem aplica é o app.</summary>
        public static float VillainSpeed(DifficultyLevel level) =>
            level == DifficultyLevel.Hard ? HardVillainSpeed : 1f;

        /// <summary>Lê o nível do perfil. Perfil sem save, ou valor estranho, vale Easy.</summary>
        public static DifficultyLevel Load(ISaveStore store, int slot)
        {
            var data = store?.Load(slot);
            if (data?.inventory == null) return DifficultyLevel.Easy;
            foreach (var counter in data.inventory)
                if (counter.kind == SaveKind && Enum.IsDefined(typeof(DifficultyLevel), counter.total))
                    return (DifficultyLevel)counter.total;
            return DifficultyLevel.Easy;
        }

        /// <summary>Verdadeiro se o perfil já escolheu a dificuldade alguma vez (tem o contador no save). Cartão 127: só quem nunca escolheu é perguntado.</summary>
        public static bool Chosen(ISaveStore store, int slot)
        {
            var data = store?.Load(slot);
            if (data?.inventory == null) return false;
            foreach (var counter in data.inventory) if (counter.kind == SaveKind) return true;
            return false;
        }

        /// <summary>Nome do contador "a explicação da dificuldade já foi mostrada" (como as dicas tip:).</summary>
        public const string GuideKind = "tip:difficulty";

        /// <summary>Lê um contador qualquer do perfil (0 se não há save ou contador).</summary>
        public static int LoadCounter(ISaveStore store, int slot, string kind)
        {
            var data = store?.Load(slot);
            if (data?.inventory == null) return 0;
            foreach (var counter in data.inventory) if (counter.kind == kind) return counter.total;
            return 0;
        }

        /// <summary>Guarda um contador no perfil sem mexer no resto do save.</summary>
        public static void SaveCounter(ISaveStore store, int slot, string kind, int total)
        {
            if (store == null) return;
            var data = store.Load(slot) ?? new SaveData();
            var counters = new System.Collections.Generic.List<SaveData.Counter>(data.inventory ?? Array.Empty<SaveData.Counter>());
            counters.RemoveAll(c => c.kind == kind);
            counters.Add(new SaveData.Counter { kind = kind, total = total });
            data.inventory = counters.ToArray();
            store.Save(slot, data);
        }

        /// <summary>Guarda o nível no perfil sem mexer no resto do save.</summary>
        public static void Save(ISaveStore store, int slot, DifficultyLevel level)
        {
            if (store == null) return;
            var data = store.Load(slot) ?? new SaveData();
            var counters = new System.Collections.Generic.List<SaveData.Counter>(data.inventory ?? Array.Empty<SaveData.Counter>());
            counters.RemoveAll(c => c.kind == SaveKind);
            counters.Add(new SaveData.Counter { kind = SaveKind, total = (int)level });
            data.inventory = counters.ToArray();
            store.Save(slot, data);
        }
    }
}
