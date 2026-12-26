using System.Collections.Generic;

namespace Bento.Core
{
    /// <summary>Quantos de cada coisa a criança tem. Escuta Collected sozinho.</summary>
    public sealed class Inventory
    {
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
        private readonly EventBus _events;

        public Inventory(EventBus events)
        {
            _events = events;
            events.Subscribe<Collected>(c => Add(c.Kind, c.Amount));
        }

        public IReadOnlyDictionary<string, int> Counts => _counts;

        public int Get(string kind) => _counts.TryGetValue(kind, out var total) ? total : 0;

        public void Add(string kind, int amount)
        {
            if (amount == 0) return;
            Set(kind, Get(kind) + amount);
        }

        /// <summary>Gasta se houver o bastante. Devolve falso sem mexer em nada quando não há.</summary>
        public bool Spend(string kind, int amount)
        {
            if (Get(kind) < amount) return false;
            Set(kind, Get(kind) - amount);
            return true;
        }

        /// <summary>Zera tudo (cada item avisa o HUD). Ao abrir outro perfil: nada de um perfil passa para o outro.</summary>
        public void Clear()
        {
            foreach (var kind in new List<string>(_counts.Keys)) Set(kind, 0);
            _counts.Clear();
        }

        public void Set(string kind, int total)
        {
            _counts[kind] = total;
            _events.Publish(new InventoryChanged { Kind = kind, Total = total });
        }
    }
}
