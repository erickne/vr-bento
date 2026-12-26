using System;
using System.Collections.Generic;

namespace Bento.Core
{
    /// <summary>Resultado de um pedido de compra.</summary>
    public enum BuyResult { Bought, NotEnough, AlreadyOwned, Unknown }

    /// <summary>
    /// A conta da lojinha de um perfil e de uma historinha: lê porcas, engrenagens e roupas do save, compra sem nunca ficar
    /// negativo, nem cobrar duas vezes, e grava de volta só as chaves que mudaram (mesmo formato de save de sempre).
    /// </summary>
    public sealed class ShopLedger : IDisposable
    {
        private readonly ISaveStore _store;
        private readonly int _slot;
        private readonly string _story;
        private readonly HashSet<string> _dirty = new HashSet<string>();
        private readonly IDisposable _watch;

        /// <summary>live é o contexto da partida em andamento (aberta pelo mapa); sem ele a conta é lida do save.</summary>
        public ShopLedger(ISaveStore store, int slot, string story, GameContext live = null)
        {
            _store = store; _slot = slot; _story = story;
            Game = live ?? new GameContext();
            Wardrobe = new Wardrobe(Game, string.IsNullOrEmpty(story) ? StoryCatalog.Default : story);
            // Na partida o inventário dela já é a verdade: nada é relido, e o que mudar aqui vai também para o save.
            var saved = live == null ? Load(store, slot, story) : null;
            if (saved != null)
                foreach (var c in saved.inventory ?? Array.Empty<SaveData.Counter>()) Game.Inventory.Set(c.kind, c.total);
            _watch = Game.Events.Subscribe<InventoryChanged>(e => _dirty.Add(e.Kind));
        }

        // O save da historinha do perfil (o do topo se for a dela, senão o guardado); null se o perfil não existe.
        private static SaveData Load(ISaveStore store, int slot, string story)
        {
            if (store == null || !store.Exists(slot)) return null;
            var top = store.Load(slot);
            return string.IsNullOrEmpty(story) || string.IsNullOrEmpty(top?.story) ? top : StoryProgress.ForStory(top, story);
        }

        /// <summary>Porcas e engrenagens do perfil nessa historinha, sem montar a lojinha (para o botão do título).</summary>
        public static void Peek(ISaveStore store, int slot, string story, out int nuts, out int gears)
        {
            nuts = 0; gears = 0;
            var saved = Load(store, slot, story);
            if (saved?.inventory == null) return;
            foreach (var c in saved.inventory)
            {
                if (c.kind == CosmeticCatalog.NutKind) nuts = c.total;
                else if (c.kind == CosmeticCatalog.GearKind) gears = c.total;
            }
        }

        /// <summary>O contexto próprio da lojinha (o inventário lido do save).</summary>
        public GameContext Game { get; }
        /// <summary>O guarda-roupa sobre esse inventário (veste e tira sem tocar na partida).</summary>
        public Wardrobe Wardrobe { get; }

        /// <summary>Quantas porcas.</summary>
        public int Nuts => Game.Inventory.Get(CosmeticCatalog.NutKind);
        /// <summary>Quantas engrenagens.</summary>
        public int Gears => Game.Inventory.Get(CosmeticCatalog.GearKind);

        /// <summary>A criança já tem o item.</summary>
        public bool Owns(string id) => Wardrobe.Owns(id);
        /// <summary>O item está vestido.</summary>
        public bool IsWorn(string id)
        {
            var item = CosmeticCatalog.Find(id);
            return item != null && Wardrobe.Worn(item.Slot) == id;
        }

        /// <summary>Quanto falta de cada moeda para comprar (0 e 0 se dá).</summary>
        public void Missing(ShopGood good, out int nuts, out int gears)
        {
            nuts = Math.Max(0, good.Nuts - Nuts);
            gears = Math.Max(0, good.Gears - Gears);
        }

        /// <summary>Dá para pagar agora.</summary>
        public bool CanAfford(ShopGood good) => good != null && Nuts >= good.Nuts && Gears >= good.Gears;

        /// <summary>
        /// Compra: confere tudo antes de mexer em qualquer coisa; item já comprado não cobra de novo;
        /// pagou, o item entra no guarda-roupa, é vestido na hora e o save é gravado.
        /// </summary>
        public BuyResult Buy(string id)
        {
            var good = CosmeticCatalog.FindGood(id);
            if (good == null) return BuyResult.Unknown;
            if (Owns(id)) return BuyResult.AlreadyOwned;
            if (!CanAfford(good)) return BuyResult.NotEnough;
            if (good.Nuts > 0) Game.Inventory.Spend(CosmeticCatalog.NutKind, good.Nuts);
            if (good.Gears > 0) Game.Inventory.Spend(CosmeticCatalog.GearKind, good.Gears);
            Wardrobe.Unlock(id);
            Wardrobe.Wear(id);
            Persist();
            return BuyResult.Bought;
        }

        /// <summary>Veste o item que já é dele, ou tira se já estava vestido.</summary>
        public void ToggleWear(string id)
        {
            var item = CosmeticCatalog.Find(id);
            if (item == null || !Owns(id)) return;
            if (IsWorn(id)) Wardrobe.Clear(item.Slot); else Wardrobe.Wear(id);
            Persist();
        }

        /// <summary>Marca uma dica (contador tip:...) e grava.</summary>
        public void MarkTip(string kind)
        {
            Game.Inventory.Set(kind, 1);
            Persist();
        }

        /// <summary>A dica já foi mostrada neste perfil.</summary>
        public bool TipSeen(string kind) => Game.Inventory.Get(kind) > 0;

        // Relê o perfil do disco e troca só os contadores que mudaram: o resto do save nunca é tocado.
        private void Persist()
        {
            if (_store == null || !_store.Exists(_slot) || _dirty.Count == 0) return;
            var profile = _store.Load(_slot);
            if (profile == null) return;
            var target = profile;
            var at = -1;
            if (!string.IsNullOrEmpty(_story) && !string.IsNullOrEmpty(profile.story) && profile.story != _story)
            {
                for (var i = 0; i < (profile.stories?.Length ?? 0); i++) if (profile.stories[i].story == _story) { at = i; break; }
                if (at < 0) return;
                target = SaveData.FromJson(profile.stories[at].data);
                if (target == null) return;
            }
            var list = new List<SaveData.Counter>(target.inventory ?? Array.Empty<SaveData.Counter>());
            foreach (var kind in _dirty)
            {
                var total = Game.Inventory.Get(kind);
                var i = list.FindIndex(c => c.kind == kind);
                var counter = new SaveData.Counter { kind = kind, total = total };
                if (i >= 0) list[i] = counter; else list.Add(counter);
            }
            target.inventory = list.ToArray();
            if (at >= 0) profile.stories[at].data = target.ToJson();
            _store.Save(_slot, profile);
            _dirty.Clear();
        }

        /// <summary>Solta o guarda-roupa.</summary>
        public void Dispose()
        {
            _watch.Dispose();
            Wardrobe.Dispose();
        }
    }
}
