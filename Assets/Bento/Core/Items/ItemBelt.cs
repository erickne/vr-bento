using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// O cinto de itens de uso: quais itens existem (cada mecânica registra o seu, com ícone), quais a criança tem,
    /// quais a fase deixa usar e qual está na mão. O botão de usar vale só para o item ativo.
    /// A bolha está sempre no cinto: save antigo e fase sem o campo "items" ficam como antes.
    /// </summary>
    public sealed class ItemBelt
    {
        /// <summary>A bolha, o item de sempre.</summary>
        public const string Bubbler = "bubbler";

        private readonly EventBus _events;
        private readonly List<string> _registered = new List<string>();
        private readonly Dictionary<string, string> _icons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _owned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _available = new List<string>();
        // O que a criança escolheu por último (fica no save), mesmo se a fase atual não deixa usar.
        private string _preferred = Bubbler;

        public ItemBelt(EventBus events)
        {
            _events = events;
            Register(Bubbler, "bubble");
            Rebuild(false);
        }

        /// <summary>Item na mão agora. Nunca é nulo: sem outro, é a bolha.</summary>
        public string Active { get; private set; } = Bubbler;
        /// <summary>O último item escolhido pela criança (vai para o save).</summary>
        public string Preferred => _preferred;
        /// <summary>Itens que dá para usar nesta fase, na ordem em que foram registrados (a bolha primeiro).</summary>
        public IReadOnlyList<string> Available => _available;
        /// <summary>Todos os itens de uso que existem no jogo, na ordem de registro (a bolha primeiro).</summary>
        public IReadOnlyList<string> Registered => _registered;
        /// <summary>Itens que a criança tem, em qualquer fase (sem a bolha), em ordem de registro e depois de nome.</summary>
        public string[] Owned
        {
            get
            {
                var list = new List<string>();
                foreach (var item in _registered) if (_owned.Contains(item)) list.Add(item);
                var rest = new List<string>();
                foreach (var item in _owned) if (!list.Contains(item)) rest.Add(item);
                rest.Sort(StringComparer.Ordinal);
                list.AddRange(rest);
                return list.ToArray();
            }
        }

        /// <summary>Um item de uso existe no jogo (a mecânica dele chama ao nascer). Registrar de novo só troca o ícone.</summary>
        public void Register(string item, string icon)
        {
            if (string.IsNullOrEmpty(item)) return;
            _icons[item] = string.IsNullOrEmpty(icon) ? "circle" : icon;
            if (_registered.Exists(r => string.Equals(r, item, StringComparison.OrdinalIgnoreCase))) return;
            _registered.Add(item);
            Rebuild(true);
        }

        public bool IsRegistered(string item) => item != null && _icons.ContainsKey(item);

        /// <summary>Nome do ícone do item (desenho de Icons); "circle" se o item não foi registrado.</summary>
        public string IconOf(string item) => item != null && _icons.TryGetValue(item, out var icon) ? icon : "circle";

        public bool Owns(string item) => string.Equals(item, Bubbler, StringComparison.OrdinalIgnoreCase) || (item != null && _owned.Contains(item));

        /// <summary>A fase deixa usar o item (a bolha sempre).</summary>
        public bool Allowed(string item) => string.Equals(item, Bubbler, StringComparison.OrdinalIgnoreCase) || (item != null && _allowed.Contains(item));

        /// <summary>Verdadeiro se o item é o que está na mão.</summary>
        public bool IsActive(string item) => string.Equals(Active, item, StringComparison.OrdinalIgnoreCase);

        /// <summary>A criança achou um item. Se a fase deixa usar, ele já vai para a mão. Publica ItemGranted uma vez.</summary>
        public void Give(string item)
        {
            if (string.IsNullOrEmpty(item) || Owns(item)) return;
            _owned.Add(item);
            _events?.Publish(new ItemGranted { Item = item });
            if (Allowed(item) && IsRegistered(item)) _preferred = item;
            Rebuild(true);
        }

        /// <summary>Os itens que a fase deixa usar (o campo "items" do nível). Nulo ou vazio = só a bolha.</summary>
        public void AllowForLevel(IEnumerable<string> items)
        {
            _allowed.Clear();
            if (items != null)
                foreach (var item in items)
                    if (!string.IsNullOrWhiteSpace(item)) _allowed.Add(item.Trim());
            Rebuild(true);
        }

        /// <summary>Põe o item na mão, se dá para usá-lo nesta fase. Falso (e nada muda) se não dá.</summary>
        public bool Select(string item)
        {
            var found = _available.Find(a => string.Equals(a, item, StringComparison.OrdinalIgnoreCase));
            if (found == null) return false;
            _preferred = found;
            if (Active == found) return true;
            Active = found;
            Publish();
            return true;
        }

        /// <summary>Passa para o próximo item que dá para usar (volta ao primeiro depois do último).</summary>
        public void Next()
        {
            if (_available.Count < 2) return;
            var index = _available.IndexOf(Active);
            Select(_available[(index + 1) % _available.Count]);
        }

        /// <summary>Volta ao cinto de perfil novo (só a bolha) ou ao do save: itens que tem e o último escolhido.</summary>
        public void Load(string[] owned, string active)
        {
            _owned.Clear();
            foreach (var item in owned ?? Array.Empty<string>())
                if (!string.IsNullOrWhiteSpace(item) && !string.Equals(item, Bubbler, StringComparison.OrdinalIgnoreCase)) _owned.Add(item.Trim());
            _preferred = string.IsNullOrEmpty(active) || !Owns(active) ? Bubbler : active;
            Rebuild(true);
        }

        // Refaz a lista do que dá para usar e acerta o item da mão: o preferido, se der; senão a bolha.
        private void Rebuild(bool publish)
        {
            _available.Clear();
            foreach (var item in _registered)
                if (Owns(item) && Allowed(item)) _available.Add(item);
            if (_available.Count == 0) _available.Add(Bubbler);
            var want = _available.Find(a => string.Equals(a, _preferred, StringComparison.OrdinalIgnoreCase)) ?? _available[0];
            Active = want;
            if (publish) Publish();
        }

        private void Publish() => _events?.Publish(new BeltChanged { Active = Active, Available = _available.Count });

        /// <summary>
        /// O HUD registra aqui o teste de toque da fileira de ícones (pixels de tela). O toque chama antes de virar
        /// comando: verdadeiro quer dizer que o dedo caiu num ícone (e o item já foi trocado).
        /// </summary>
        public Func<Vector2, bool> ScreenTap { get; set; }

        /// <summary>O toque caiu na fileira de itens? Se caiu, troca o item e devolve verdadeiro.</summary>
        public bool TryScreenTap(Vector2 screenPosition) => ScreenTap != null && ScreenTap(screenPosition);
    }
}
