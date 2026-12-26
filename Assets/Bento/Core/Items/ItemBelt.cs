using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Como a dificuldade trata o cinto: solto como sempre (fácil), barra com N lugares (normal) ou barra que também liga e desliga (difícil).</summary>
    public enum BarMode { Free, Bar, BarToggle }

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
        // Barra de ferramentas (cartão 112): só no normal e no difícil. Tudo guardado em contadores do inventário,
        // "bar:item" (1 na barra, 2 guardada, 3 guardada pelo jogo por falta de lugar no difícil) e "off:item" (1 desligada), então o save não muda de formato.
        private Inventory _inventory;
        private BarMode _mode = BarMode.Free;
        private readonly HashSet<string> _useful = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Prefixo do contador "na barra (1), guardada (2) ou sem lugar no difícil (3, volta no normal)".</summary>
        public const string BarKey = "bar:";
        /// <summary>Prefixo do contador "desligada" (só no difícil).</summary>
        public const string OffKey = "off:";
        private const int AutoStoredHard = 3;
        /// <summary>Lugares da barra no normal.</summary>
        public const int MediumSlots = 5;
        /// <summary>Lugares da barra no difícil.</summary>
        public const int HardSlots = 3;

        /// <summary>O jeito do cinto nesta partida (vem da dificuldade).</summary>
        public BarMode Mode => _mode;
        /// <summary>Lugares da barra (0 quando o cinto é solto). A bolha ocupa um.</summary>
        public int Slots => _mode == BarMode.Bar ? MediumSlots : _mode == BarMode.BarToggle ? HardSlots : 0;

        /// <summary>O jeito do cinto para uma dificuldade.</summary>
        public static BarMode ModeOf(DifficultyLevel level) =>
            level == DifficultyLevel.Normal ? BarMode.Bar : level == DifficultyLevel.Hard ? BarMode.BarToggle : BarMode.Free;

        /// <summary>Liga o cinto à dificuldade e ao inventário onde a barra guarda suas escolhas. Refaz a lista.</summary>
        public void Configure(BarMode mode, Inventory inventory)
        {
            _mode = mode;
            _inventory = inventory;
            Rebuild(true);
        }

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
            if (_mode == BarMode.Free || _inventory == null)
            {
                foreach (var item in _registered)
                    if (Owns(item) && Allowed(item)) _available.Add(item);
            }
            else
            {
                AssignBarDefaults();
                foreach (var item in _registered)
                    if (Owns(item) && Allowed(item) && OnBar(item)) _available.Add(item);
            }
            if (_available.Count == 0) _available.Add(Bubbler);
            var want = _available.Find(a => string.Equals(a, _preferred, StringComparison.OrdinalIgnoreCase)) ?? _available[0];
            Active = want;
            if (publish) Publish();
        }

        // Quem ainda não tem escolha guardada entra na barra se há lugar, senão fica guardado. Save antigo (sem "bar:") cai aqui:
        // todos os itens achados entram na ordem do cinto até encher; o item da mão continua o mesmo se couber.
        private void AssignBarDefaults()
        {
            var pinned = 0;
            foreach (var item in _registered)
                if (item != Bubbler && Owns(item) && _inventory.Get(BarKey + item) == 1) pinned++;
            foreach (var item in _registered)
            {
                if (item == Bubbler || !Owns(item)) continue;
                var mark = _inventory.Get(BarKey + item);
                // A marca do difícil (3) volta à barra no normal; o que a criança guardou (2) fica guardado.
                if (mark != 0 && !(mark == AutoStoredHard && _mode == BarMode.Bar)) continue;
                var room = pinned < Slots - 1;
                _inventory.Set(BarKey + item, room ? 1 : _mode == BarMode.BarToggle ? AutoStoredHard : 2);
                if (room) pinned++;
            }
        }

        /// <summary>O item está na barra? A bolha sempre; os outros, na ordem do cinto, até caber nos lugares.</summary>
        public bool OnBar(string item)
        {
            if (_mode == BarMode.Free || string.Equals(item, Bubbler, StringComparison.OrdinalIgnoreCase)) return Owns(item);
            if (_inventory == null || !Owns(item) || _inventory.Get(BarKey + item) != 1) return false;
            var rank = 0;
            foreach (var other in _registered)
            {
                if (other == Bubbler || !Owns(other) || _inventory.Get(BarKey + other) != 1) continue;
                if (string.Equals(other, item, StringComparison.OrdinalIgnoreCase)) return rank < Slots - 1;
                rank++;
            }
            return false;
        }

        /// <summary>Itens na barra (a bolha primeiro), mesmo os que esta fase não deixa usar: quem desenha a barra mostra todos.</summary>
        public List<string> BarItems()
        {
            var list = new List<string>();
            foreach (var item in _registered)
                if (Owns(item) && OnBar(item)) list.Add(item);
            return list;
        }

        /// <summary>Esquece o que a barra guardou (perfil novo ou trocado): o save, se houver, devolve as escolhas dele.</summary>
        public void ClearBarChoices()
        {
            if (_inventory == null) return;
            foreach (var item in _registered)
            {
                if (_inventory.Get(BarKey + item) != 0) _inventory.Set(BarKey + item, 0);
                if (_inventory.Get(OffKey + item) != 0) _inventory.Set(OffKey + item, 0);
            }
        }

        /// <summary>Quantos itens estão na barra agora (a bolha conta).</summary>
        public int BarCount
        {
            get
            {
                var n = 1;
                foreach (var item in _registered) if (item != Bubbler && OnBar(item)) n++;
                return n;
            }
        }

        /// <summary>Tem lugar livre na barra?</summary>
        public bool BarHasRoom => _mode != BarMode.Free && BarCount < Slots;

        /// <summary>Guarda o item longe da barra (a bolha não sai). Falso se não mudou nada.</summary>
        public bool StoreAway(string item)
        {
            if (_mode == BarMode.Free || _inventory == null || !Owns(item) || string.Equals(item, Bubbler, StringComparison.OrdinalIgnoreCase)) return false;
            if (_inventory.Get(BarKey + item) == 2) return false;
            _inventory.Set(BarKey + item, 2);
            Rebuild(true);
            return true;
        }

        /// <summary>Devolve o item à barra se há lugar. Falso (e nada muda) com a barra cheia.</summary>
        public bool ReturnToBar(string item)
        {
            if (_mode == BarMode.Free || _inventory == null || !Owns(item) || string.Equals(item, Bubbler, StringComparison.OrdinalIgnoreCase)) return false;
            if (OnBar(item)) return false;
            // Itens que sobraram da barra maior (normal virou difícil) ficam marcados na barra mas sem lugar: guarda um para dar espaço só se pedido.
            if (BarCount >= Slots) return false;
            _inventory.Set(BarKey + item, 1);
            Rebuild(true);
            return true;
        }

        /// <summary>O item está desligado (só no difícil)? Desligado fica na barra, cinza, e não age.</summary>
        public bool IsOff(string item) =>
            _mode == BarMode.BarToggle && _inventory != null && item != null
            && !string.Equals(item, Bubbler, StringComparison.OrdinalIgnoreCase) && _inventory.Get(OffKey + item) != 0;

        /// <summary>O item está na mão e ligado: é este que age.</summary>
        public bool InHand(string item) => IsActive(item) && !IsOff(item);

        /// <summary>Liga ou desliga o item. Falso fora do difícil, para a bolha ou para item que a criança não tem.</summary>
        public bool SetOff(string item, bool off)
        {
            if (_mode != BarMode.BarToggle || _inventory == null || !Owns(item) || string.Equals(item, Bubbler, StringComparison.OrdinalIgnoreCase)) return false;
            if (IsOff(item) == off) return true;
            _inventory.Set(OffKey + item, off ? 1 : 0);
            Publish();
            return true;
        }

        /// <summary>A fase deixa usar e ele está na barra (dá para pôr na mão).</summary>
        public bool CanUse(string item) => _available.Exists(a => string.Equals(a, item, StringComparison.OrdinalIgnoreCase));

        /// <summary>Liga ou desliga o item da mão.</summary>
        public bool ToggleActive() => SetOff(Active, !IsOff(Active));

        /// <summary>A situação do item vale agora (a barra faz ele brilhar). Quem sabe é a mecânica da lição.</summary>
        public void SetUseful(string item, bool useful)
        {
            if (item == null) return;
            if (useful) _useful.Add(item); else _useful.Remove(item);
        }

        /// <summary>O item serve aqui e agora (a mecânica das lições avisa).</summary>
        public bool IsUseful(string item) => item != null && _useful.Contains(item);

        /// <summary>Passa para o item anterior da barra (volta ao último antes do primeiro).</summary>
        public void Previous()
        {
            if (_available.Count < 2) return;
            var index = _available.IndexOf(Active);
            Select(_available[(index - 1 + _available.Count) % _available.Count]);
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
