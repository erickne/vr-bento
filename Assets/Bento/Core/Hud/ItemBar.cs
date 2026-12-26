using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Fileira de ícones do cinto de itens, no alto no meio, logo abaixo da missão: o item na mão fica grande e aceso.
    /// Só aparece com mais de um item. Tocar num ícone troca; no joystick o botão de cima passa para o próximo.
    /// </summary>
    public sealed class ItemBar : MonoBehaviour
    {
        private const float IconPx = 84f;            // ícone na mão
        private const float SmallIconPx = 64f;       // os outros
        private const float GapPx = 14f;
        private const float BelowTopPx = 108f;       // abaixo do cartão da missão (92 px) com um vão; embaixo ficam os botões do polegar
        private const float PadPx = 14f;
        private const float MaxRowPx = 780f;         // fileira mais larga que isto encolhe os ícones (cinto cheio, cartão 105)
        private const float TapSlackPx = 12f;        // folga do toque em volta de cada ícone (pixels de referência)

        private GameContext _game;
        private RectTransform _row;
        private Image _back;
        private readonly List<(string Item, RectTransform Chip)> _chips = new List<(string, RectTransform)>();
        private string _key;
        private float _lowered;
        private System.IDisposable _sub;

        /// <summary>Verdadeiro enquanto a fileira aparece (mais de um item na fase).</summary>
        public bool Shown => _row != null && _row.gameObject.activeSelf;
        /// <summary>Quantos ícones a fileira mostra.</summary>
        public int Count => _chips.Count;
        /// <summary>O item destacado.</summary>
        public string Highlighted { get; private set; } = ItemBelt.Bubbler;

        /// <summary>Cria a fileira dentro do HUD de tela (parent é a raiz do canvas) e liga ao cinto da partida.</summary>
        public static ItemBar Create(GameContext game, Transform parent)
        {
            var top = new Vector2(0.5f, 1f);
            var row = UiKit.Anchored("ItemBar", parent, top, top, new Vector2(0f, -BelowTopPx), new Vector2(600f, IconPx + PadPx * 2f));
            var bar = row.gameObject.AddComponent<ItemBar>();
            bar._game = game;
            bar._row = row;
            bar._back = Estilo.Pill(row, "Back", Estilo.Surface, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, row.sizeDelta, 0.94f);
            bar._sub = game.Events.Subscribe<BeltChanged>(_ => bar.Redraw());
            game.Items.ScreenTap = bar.Tap;
            bar.Redraw();
            return bar;
        }

        /// <summary>Desce a fileira por px (a barra do chefão ocupa o lugar de baixo do cartão da missão).</summary>
        public void Lower(float px)
        {
            _lowered = px;
            if (_row != null) _row.anchoredPosition = new Vector2(0f, -(BelowTopPx + px));
        }

        private void OnDestroy()
        {
            _sub?.Dispose();
            if (_game != null && _game.Items.ScreenTap == (System.Func<Vector2, bool>)Tap) _game.Items.ScreenTap = null;
        }

        private void Update()
        {
            if (_game?.Input == null || _game.Player == null || _game.Player.Frozen) return;
            if (_game.Items.Mode == BarMode.Free && _game.Input.Frame.SwitchToolPressed) _game.Items.Next();
        }

        /// <summary>Centro do ícone do item em pixels de tela (para testes de toque). Zero se não está na fileira.</summary>
        public Vector2 ScreenCenterOf(string item)
        {
            foreach (var chip in _chips)
                if (chip.Item == item) return RectTransformUtility.WorldToScreenPoint(null, chip.Chip.position);
            return Vector2.zero;
        }

        // O toque caiu num ícone? Troca o item (só com a fileira à mostra e o HUD de tela ligado).
        private bool Tap(Vector2 screen)
        {
            if (!Shown || !isActiveAndEnabled) return false;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null || !canvas.enabled) return false;
            var scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            foreach (var chip in _chips)
            {
                var center = RectTransformUtility.WorldToScreenPoint(null, chip.Chip.position);
                var half = (chip.Chip.sizeDelta * 0.5f + Vector2.one * TapSlackPx) * scale;
                if (Mathf.Abs(screen.x - center.x) <= half.x && Mathf.Abs(screen.y - center.y) <= half.y)
                {
                    _game.Items.Select(chip.Item);
                    return true;
                }
            }
            // Toque no vidro em volta também não vira tiro.
            return RectTransformUtility.RectangleContainsScreenPoint(_back.rectTransform, screen, null);
        }

        private void Redraw()
        {
            var belt = _game.Items;
            var items = belt.Available;
            // Trocou o item da mão: um "clique" curto confirma sem precisar olhar.
            if (_key != null && Highlighted != belt.Active) _game.Audio.Play(Cue.ItemSwitch);
            Highlighted = belt.Active;
            var key = string.Join(",", items) + "|" + belt.Active + "|" + belt.Mode;
            if (key == _key) return;
            _key = key;
            foreach (var chip in _chips) UiKit.Kill(chip.Chip.gameObject);
            _chips.Clear();
            var show = items.Count > 1 && belt.Mode == BarMode.Free;
            _row.gameObject.SetActive(show);
            if (!show) return;

            var width = PadPx * 2f;
            foreach (var item in items) width += (belt.IsActive(item) ? IconPx : SmallIconPx) + GapPx;
            width -= GapPx;
            // Cinto cheio: todos os ícones encolhem juntos para a fileira não passar por baixo dos cantos do HUD.
            var fit = Mathf.Min(1f, MaxRowPx / width);
            width *= fit;
            _back.rectTransform.sizeDelta = new Vector2(width, IconPx + PadPx * 2f);
            var left = new Vector2(0f, 0.5f);
            var middle = new Vector2(0.5f, 0.5f);
            var x = -width * 0.5f + PadPx * fit;
            foreach (var item in items)
            {
                var active = belt.IsActive(item);
                var size = (active ? IconPx : SmallIconPx) * fit;
                // O item na mão é um disco amarelo grande; os outros, discos creme menores e mais fracos.
                var chip = UiKit.Picture("Item_" + item, _row, Estilo.SpriteDisc(active ? Estilo.Accent : Estilo.Cream), middle, left, new Vector2(x, 2f), Vector2.one * size);
                chip.color = active ? Color.white : new Color(1f, 1f, 1f, 0.8f);
                var icon = UiKit.Picture("Icon", chip.transform, Icons.Get(belt.IconOf(item)), middle, middle, new Vector2(0f, size * 0.03f), Vector2.one * size * 0.72f);
                if (!active) icon.color = new Color(1f, 1f, 1f, 0.85f);
                _chips.Add((item, chip.rectTransform));
                x += size + GapPx * fit;
            }
        }
    }
}
