using System;

namespace Bento.Core
{
    /// <summary>Os três níveis de dificuldade. O padrão (Easy) é o jogo sem perder nada.</summary>
    public enum DifficultyLevel { Easy = 0, Normal = 1, Hard = 2 }

    /// <summary>Números de cada dificuldade e o jeito de guardá-la por perfil (no mesmo save do inventário).</summary>
    public static class Difficulty
    {
        /// <summary>Nome do contador no save onde o nível fica guardado (0, 1 ou 2).</summary>
        public const string SaveKind = "difficulty";
        /// <summary>Corações por fase no Normal.</summary>
        public const int NormalHearts = 5;
        /// <summary>Corações por fase no Difícil.</summary>
        public const int HardHearts = 3;
        /// <summary>Multiplicador da velocidade dos vilões no Difícil (20% mais rápidos).</summary>
        public const float HardVillainSpeed = 1.2f;

        /// <summary>Corações por fase. 0 quer dizer infinitos (não se perde nada).</summary>
        public static int Hearts(DifficultyLevel level) =>
            level == DifficultyLevel.Normal ? NormalHearts : level == DifficultyLevel.Hard ? HardHearts : 0;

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
