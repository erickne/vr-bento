using System;

namespace Bento.Core
{
    /// <summary>A vista escolhida pelo perfil (terceira ou primeira pessoa na tela), guardada como a dificuldade.</summary>
    public static class ViewChoice
    {
        /// <summary>Nome do contador no save onde a vista fica guardada (0 = terceira pessoa, 2 = primeira pessoa).</summary>
        public const string SaveKind = "view";

        /// <summary>Só as vistas de tela entram na escolha; o óculos é um botão à parte.</summary>
        public static ViewMode Clean(ViewMode mode) => mode == ViewMode.FirstPerson ? ViewMode.FirstPerson : ViewMode.Screen;

        /// <summary>A outra vista de tela. O óculos conta como primeira pessoa: a outra dele é a terceira.</summary>
        public static ViewMode Other(ViewMode mode) => mode == ViewMode.Screen ? ViewMode.FirstPerson : ViewMode.Screen;

        /// <summary>Lê a vista do perfil. Perfil sem save, ou valor estranho, vale terceira pessoa.</summary>
        public static ViewMode Load(ISaveStore store, int slot)
        {
            var data = store?.Load(slot);
            if (data?.inventory == null) return ViewMode.Screen;
            foreach (var counter in data.inventory)
                if (counter.kind == SaveKind) return counter.total == (int)ViewMode.FirstPerson ? ViewMode.FirstPerson : ViewMode.Screen;
            return ViewMode.Screen;
        }

        /// <summary>Guarda a vista no perfil sem mexer no resto do save.</summary>
        public static void Save(ISaveStore store, int slot, ViewMode mode)
        {
            if (store == null) return;
            var data = store.Load(slot) ?? new SaveData();
            var counters = new System.Collections.Generic.List<SaveData.Counter>(data.inventory ?? Array.Empty<SaveData.Counter>());
            counters.RemoveAll(c => c.kind == SaveKind);
            counters.Add(new SaveData.Counter { kind = SaveKind, total = (int)Clean(mode) });
            data.inventory = counters.ToArray();
            store.Save(slot, data);
        }
    }
}
