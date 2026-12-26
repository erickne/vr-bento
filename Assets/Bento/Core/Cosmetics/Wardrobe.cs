using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Guarda o que a criança achou e o que está vestindo, tudo no inventário (que já entra no save).</summary>
    public sealed class Wardrobe : IDisposable
    {
        private readonly GameContext _game;
        private readonly IDisposable _subscription;

        public Wardrobe(GameContext game) : this(game, StoryCatalog.Default) { }

        /// <summary>Guarda-roupa de uma historinha: mostra e veste só os itens dela.</summary>
        public Wardrobe(GameContext game, string story)
        {
            _game = game;
            Story = story;
            _subscription = game.Events.Subscribe<SecretFound>(e => Unlock(e.Id));
        }

        /// <summary>
        /// A historinha da partida: escolhe quais itens aparecem e vestem (CosmeticCatalog.ForStory).
        /// As chaves do inventário são as mesmas de sempre, então nenhum save muda de forma.
        /// </summary>
        public string Story { get; set; }

        /// <summary>Os itens da historinha, em ordem fixa, e depois os de fase escondida que a criança já achou.</summary>
        public System.Collections.Generic.IReadOnlyList<Cosmetic> Items
        {
            get
            {
                var story = CosmeticCatalog.ForStory(Story);
                System.Collections.Generic.List<Cosmetic> all = null;
                foreach (var c in CosmeticCatalog.Secret)
                {
                    if (!Owns(c.Id)) continue;
                    if (all == null) all = new System.Collections.Generic.List<Cosmetic>(story);
                    all.Add(c);
                }
                // O que a criança comprou na lojinha (cartão 116) também aparece aqui.
                foreach (var c in CosmeticCatalog.ShopItems)
                {
                    if (!Owns(c.Id)) continue;
                    if (all == null) all = new System.Collections.Generic.List<Cosmetic>(story);
                    all.Add(c);
                }
                return all ?? story;
            }
        }

        private System.Collections.Generic.Dictionary<string, int> _hidden;
        private string _hiddenStory;

        /// <summary>O número (o do mapa) da fase da historinha que esconde o item; 0 se nenhuma esconde.</summary>
        public int LevelNumber(string id)
        {
            if (_hidden == null || _hiddenStory != Story)
            {
                // Lê as fases uma vez por historinha: o próprio nível diz o que esconde, sem tabela à parte.
                _hidden = new System.Collections.Generic.Dictionary<string, int>();
                _hiddenStory = Story;
                var levels = LevelLoader.Levels(Story);
                for (var i = 0; i < levels.Length; i++)
                {
                    var def = LevelLoader.Load(Story, levels[i]);
                    if (def == null) continue;
                    foreach (var l in def.legend) Note(l.type, l.args, i + 1);
                    foreach (var e in def.entities) Note(e.type, e.args, i + 1);
                }
            }
            return id != null && _hidden.TryGetValue(id, out var n) ? n : 0;
        }

        private void Note(string type, string args, int number)
        {
            if (type != "secret") return;
            var id = new Params(args).GetString("id", "");
            if (id != "") _hidden[id] = number;
        }

        /// <summary>Os mundos da historinha, na ordem dos contadores.</summary>
        public string[] Worlds => CosmeticCatalog.Worlds(Story);

        /// <summary>Os itens da historinha num slot.</summary>
        public System.Collections.Generic.List<Cosmetic> ForSlot(string slot)
        {
            var list = CosmeticCatalog.ForSlot(Story, slot);
            foreach (var c in CosmeticCatalog.Secret)
                if (c.Slot == slot && Owns(c.Id)) list.Add(c);
            foreach (var c in CosmeticCatalog.ShopItems)
                if (c.Slot == slot && Owns(c.Id)) list.Add(c);
            return list;
        }

        private bool InStory(Cosmetic item)
        {
            foreach (var c in Items) if (c == item) return true;
            return false;
        }

        /// <summary>Chave do inventário que marca o item como achado.</summary>
        public static string SkinKey(string id) => "skin:" + id;
        private static string WearKey(string slot, string id) => "wear:" + slot + ":" + id;

        /// <summary>A criança já achou o item? Vale para item de qualquer historinha (o save não perde nada).</summary>
        public bool Owns(string id) => CosmeticCatalog.Find(id) != null && _game.Inventory.Get(SkinKey(id)) > 0;

        /// <summary>Marca o item como achado. Id desconhecido não faz nada.</summary>
        public void Unlock(string id)
        {
            if (CosmeticCatalog.Find(id) == null || Owns(id)) return;
            _game.Inventory.Set(SkinKey(id), 1);
        }

        /// <summary>O id vestido no slot, ou null.</summary>
        public string Worn(string slot)
        {
            foreach (var c in ForSlot(slot))
                if (_game.Inventory.Get(WearKey(slot, c.Id)) > 0) return c.Id;
            return null;
        }

        /// <summary>Veste o item (e tira o que estava no mesmo slot). Só vale para item achado e desta historinha.</summary>
        public void Wear(string id)
        {
            var item = CosmeticCatalog.Find(id);
            if (item == null || !Owns(id) || !InStory(item)) return;
            Clear(item.Slot);
            _game.Inventory.Set(WearKey(item.Slot, id), 1);
        }

        /// <summary>Tira o que está no slot.</summary>
        public void Clear(string slot)
        {
            foreach (var c in ForSlot(slot))
                if (_game.Inventory.Get(WearKey(slot, c.Id)) > 0) _game.Inventory.Set(WearKey(slot, c.Id), 0);
        }

        /// <summary>Quantos itens do mundo já foram achados.</summary>
        public int OwnedCount(string world)
        {
            var n = 0;
            foreach (var c in CosmeticCatalog.ForWorld(world)) if (Owns(c.Id)) n++;
            return n;
        }

        /// <summary>Quantos itens o mundo esconde.</summary>
        public int TotalCount(string world) => CosmeticCatalog.ForWorld(world).Count;

        /// <summary>Veste o boneco com o que está em uso e tira o resto. tryOn (a lojinha) prova um item no lugar do que está no mesmo slot.</summary>
        public void Apply(PlayerAvatar avatar, Cosmetic tryOn = null)
        {
            if (avatar == null) return;
            avatar.ResetBodyColors();
            Empty(avatar.HeadAnchor);
            Empty(avatar.BackAnchor);
            Empty(avatar.FeetAnchor);
            foreach (var slot in CosmeticSlot.All)
            {
                var item = tryOn != null && tryOn.Slot == slot ? tryOn : CosmeticCatalog.Find(Worn(slot));
                if (item == null) continue;
                switch (slot)
                {
                    case CosmeticSlot.Head: item.Build?.Invoke(avatar.HeadAnchor); break;
                    case CosmeticSlot.Back: item.Build?.Invoke(avatar.BackAnchor); break;
                    case CosmeticSlot.Body: avatar.SetBodyColors(item.Main, item.Accent); break;
                    default: item.Build?.Invoke(avatar.FeetAnchor); break; // feet e trail
                }
            }
        }

        private static void Empty(Transform anchor)
        {
            if (anchor == null) return;
            for (var i = anchor.childCount - 1; i >= 0; i--)
            {
                var child = anchor.GetChild(i);
                child.SetParent(null, false);       // some da contagem na hora; o Destroy vale no fim do quadro
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }

        public void Dispose() => _subscription.Dispose();
    }
}
