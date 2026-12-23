using System.Collections.Generic;

namespace Bento.Core
{
    /// <summary>Guarda os perfis na memória; serve para testes.</summary>
    public sealed class MemorySaveStore : ISaveStore
    {
        private readonly Dictionary<int, string> _slots = new Dictionary<int, string>();

        public SaveData Load(int slot) => _slots.TryGetValue(slot, out var json) ? SaveData.FromJson(json) : null;
        public void Save(int slot, SaveData data) => _slots[slot] = data.ToJson();
        public void Delete(int slot) => _slots.Remove(slot);
        public bool Exists(int slot) => _slots.ContainsKey(slot);
    }
}
