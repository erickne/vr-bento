using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Barra de ferramentas do normal e do difícil (cartão 112), embaixo no meio: um buraco por lugar (5 ou 3), cada um com
    /// o ícone da ferramenta que a criança achou e guardou na barra. A da mão fica amarela e maior; a que serve aqui e agora
    /// ganha um halo verde que respira (o jogo nunca troca sozinho). No difícil cada lugar tem um interruptor embaixo:
    /// desligada, a ferramenta fica cinza, não age e não é usada. Ombros do joystick trocam, toque no ícone escolhe.
    /// </summary>
    public sealed class ToolBar : MonoBehaviour
    {
        private const float SlotPx = 88f;            // ícone na barra
        private const float SelectedScale = 1.14f;   // o da mão cresce
        private const float GapPx = 12f;
        private const float PadPx = 14f;
        private const float SwitchW = 60f, SwitchH = 36f;   // interruptor do difícil
        private const float HintPx = 64f;            // desenho do controle ao lado (joystick)
        private const float TapSlackPx = 8f;
        private const float EdgeGapPx = 20f;         // vão entre a barra e os botões de toque
        private const float HaloHz = 1.6f;
        private const float WobbleS = 0.35f;
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        private sealed class Slot
        {
            public string Item;
            public RectTransform Chip, Switch;
            public Image Halo, Icon, Disc;
            public Vector2 Center, SwitchCenter;
            public float Size;
        }

        private GameContext _game;
        private RectTransform _safe, _row;
        private Image _back;
        private readonly List<Slot> _slots = new List<Slot>();
        private readonly List<GameObject> _decor = new List<GameObject>();
        private string _key;
        private string _lastActive;
        private float _fit = 1f, _wobbleLeft, _lift;
        private string _wobbleItem;
        private System.IDisposable _sub, _invSub;
        private Vector2 _layoutAt;
        private float _layoutEdge;
        private System.Func<Vector2, bool> _previousTap;
        private bool _gamepad;

        /// <summary>Verdadeiro enquanto a barra aparece (normal e difícil).</summary>
        public bool Shown => _row != null && _row.gameObject.activeSelf;
        /// <summary>Altura da barra em pixels de referência (o HUD sobe o anel de fôlego acima dela).</summary>
        public float HeightPx => Shown ? _row.sizeDelta.y * _fit + _lift : 0f;
        /// <summary>Quantos lugares a barra tem desenhados.</summary>
        public int SlotCount => _slots.Count;
        /// <summary>Quantas ferramentas estão nos lugares.</summary>
        public int FilledCount { get { var n = 0; foreach (var s in _slots) if (s.Item != null) n++; return n; } }
        /// <summary>Alguma ferramenta tem o halo de "serve aqui" aceso.</summary>
        public bool AnyGlowing { get { foreach (var s in _slots) if (s.Halo != null && s.Halo.gameObject.activeSelf) return true; return false; } }

        /// <summary>Cria a barra dentro da área segura do HUD e liga ao cinto da partida.</summary>
        public static ToolBar Create(GameContext game, RectTransform safe)
        {
            var bottomLeft = Vector2.zero;
            var row = UiKit.Anchored("ToolBar", safe, bottomLeft, bottomLeft, Vector2.zero, new Vector2(400f, SlotPx + PadPx * 2f));
            var bar = row.gameObject.AddComponent<ToolBar>();
            bar._game = game;
            bar._safe = safe;
            bar._row = row;
            bar._back = Estilo.Pill(row, "Back", Estilo.Surface, Vector2.zero, Vector2.zero, Vector2.zero, row.sizeDelta, 0.94f);
            bar._sub = game.Events.Subscribe<BeltChanged>(_ => bar.Redraw());
            bar._invSub = game.Events.Subscribe<InventoryChanged>(e => { if (e.Kind != null && (e.Kind.StartsWith(ItemBelt.OffKey) || e.Kind.StartsWith(ItemBelt.BarKey))) bar.Redraw(); });
            bar._previousTap = game.Items.ScreenTap;
            game.Items.ScreenTap = bar.Tap;
            bar.Redraw();
            return bar;
        }

        private void OnDestroy()
        {
            _sub?.Dispose();
            _invSub?.Dispose();
            if (_game != null && _game.Items.ScreenTap == (System.Func<Vector2, bool>)Tap) _game.Items.ScreenTap = _previousTap;
        }

        /// <summary>Centro do ícone da ferramenta em pixels de tela (para testes de toque). Zero se não está na barra.</summary>
        public Vector2 ScreenCenterOf(string item)
        {
            foreach (var s in _slots) if (s.Item == item) return ScreenPoint(s.Chip);
            return Vector2.zero;
        }

        /// <summary>Centro do interruptor da ferramenta em pixels de tela (só no difícil). Zero se não tem.</summary>
        public Vector2 SwitchCenterOf(string item)
        {
            foreach (var s in _slots) if (s.Item == item && s.Switch != null) return ScreenPoint(s.Switch);
            return Vector2.zero;
        }

        /// <summary>O halo da ferramenta está aceso (a situação dela vale agora).</summary>
        public bool IsGlowing(string item)
        {
            foreach (var s in _slots) if (s.Item == item) return s.Halo != null && s.Halo.gameObject.activeSelf;
            return false;
        }

        /// <summary>O que o óculos desenha: ícone, se está na mão, se está desligada e se serve agora (na ordem da barra).</summary>
        public List<(string Icon, bool Selected, bool Off, bool Useful)> Chips()
        {
            var list = new List<(string, bool, bool, bool)>();
            var belt = _game.Items;
            if (belt.Mode == BarMode.Free) return list;
            foreach (var item in belt.BarItems())
                list.Add((belt.IconOf(item), belt.IsActive(item), belt.IsOff(item), belt.IsUseful(item) && !belt.IsOff(item) && belt.CanUse(item)));
            return list;
        }

        /// <summary>Quantos lugares a barra tem (5 ou 3; 0 no fácil).</summary>
        public int Slots => _game.Items.Mode == BarMode.Free ? 0 : _game.Items.Slots;

        private static Vector2 ScreenPoint(RectTransform rt) => RectTransformUtility.WorldToScreenPoint(null, rt.position);

        private void Update()
        {
            var belt = _game?.Items;
            if (belt == null) return;
            var want = belt.Mode != BarMode.Free;
            if (_row.gameObject.activeSelf != want) { _key = null; Redraw(); }
            if (!want) return;

            // O que o botão do joystick e o teclado pedem (o toque passa por Tap).
            if (_game.Input != null && _game.Player != null && !_game.Player.Frozen)
            {
                var f = _game.Input.Frame;
                if (f.ItemNextPressed) belt.Next();
                else if (f.ItemPrevPressed) belt.Previous();
                else if (f.SwitchToolPressed)
                {
                    if (belt.Mode == BarMode.BarToggle) { if (belt.ToggleActive()) _game.Audio.Play(Cue.ItemSwitch); }
                    else belt.Next();
                }
                if (f.UsePressed && belt.IsOff(belt.Active)) Wobble(belt.Active);
            }

            var pad = _game.Input != null && _game.Input.Device != InputDeviceKind.Touch;
            if (pad != _gamepad) { _gamepad = pad; _key = null; Redraw(); }

            Animate(belt);
            var edge = EdgeScreenPx();
            if (new Vector2(UnityEngine.Screen.width, UnityEngine.Screen.height) != _layoutAt || !Mathf.Approximately(edge, _layoutEdge)) Layout();
        }

        private void Wobble(string item) { _wobbleItem = item; _wobbleLeft = WobbleS; }

        // Halo que respira nas ferramentas que servem aqui; chip que balança quando se usa uma desligada.
        private void Animate(ItemBelt belt)
        {
            var breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * HaloHz * Mathf.PI * 2f);
            _wobbleLeft = Mathf.Max(0f, _wobbleLeft - Time.unscaledDeltaTime);
            foreach (var s in _slots)
            {
                if (s.Item == null) continue;
                var glow = belt.IsUseful(s.Item) && !belt.IsOff(s.Item) && belt.CanUse(s.Item);
                if (s.Halo.gameObject.activeSelf != glow) s.Halo.gameObject.SetActive(glow);
                if (glow)
                {
                    s.Halo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.12f, 1.42f, breath);
                    s.Halo.color = new Color(0.5f, 1f, 0.6f, Mathf.Lerp(0.95f, 0.45f, breath));
                }
                var shake = _wobbleLeft > 0f && s.Item == _wobbleItem ? Mathf.Sin(_wobbleLeft / WobbleS * Mathf.PI * 6f) * 7f : 0f;
                s.Chip.anchoredPosition = new Vector2(s.Center.x + shake, s.Center.y);
            }
        }

        // O toque caiu na barra? Ícone escolhe, interruptor liga e desliga; o vidro em volta engole o toque (não vira tiro).
        private bool Tap(Vector2 screen)
        {
            if (!Shown || !isActiveAndEnabled) { return _previousTap != null && _previousTap(screen); }
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null || !canvas.enabled) return false;
            var scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            foreach (var s in _slots)
            {
                if (s.Item == null) continue;
                if (s.Switch != null && Inside(s.Switch, screen, scale))
                {
                    if (_game.Items.SetOff(s.Item, !_game.Items.IsOff(s.Item))) _game.Audio.Play(Cue.ItemSwitch);
                    return true;
                }
                if (Inside(s.Chip, screen, scale))
                {
                    if (_game.Items.Select(s.Item)) return true;
                    Wobble(s.Item);   // esta fase não deixa usar: balança e não faz nada
                    return true;
                }
            }
            return RectTransformUtility.RectangleContainsScreenPoint(_back.rectTransform, screen, null);
        }

        private static bool Inside(RectTransform rt, Vector2 screen, float scale)
        {
            var center = ScreenPoint(rt);
            var half = rt.sizeDelta * rt.lossyScale.x * 0.5f + Vector2.one * TapSlackPx * scale;
            return Mathf.Abs(screen.x - center.x) <= half.x && Mathf.Abs(screen.y - center.y) <= half.y;
        }

        private void Redraw()
        {
            var belt = _game.Items;
            var want = belt.Mode != BarMode.Free;
            var key = belt.Mode + "|" + string.Join(",", belt.BarItems()) + "|" + belt.Active + "|" + (_gamepad ? "p" + PadLayouts.Current().Code : "t")
                      + "|" + OffList(belt) + "|" + string.Join(",", belt.Available);
            if (_lastActive != null && _lastActive != belt.Active && want) _game.Audio.Play(Cue.ItemSwitch);
            _lastActive = belt.Active;
            if (key == _key && _row.gameObject.activeSelf == want) return;
            _key = key;
            foreach (var s in _slots) if (s.Chip != null) UiKit.Kill(s.Chip.gameObject);
            if (_slots.Count > 0) foreach (var s in _slots) if (s.Switch != null) UiKit.Kill(s.Switch.gameObject);
            foreach (var d in _decor) if (d != null) UiKit.Kill(d);
            _slots.Clear();
            _decor.Clear();
            _row.gameObject.SetActive(want);
            if (!want) return;

            var toggle = belt.Mode == BarMode.BarToggle;
            var items = belt.BarItems();
            var n = belt.Slots;
            var h = SlotPx * SelectedScale + PadPx * 2f + (toggle ? SwitchH + 4f : 0f);
            var w = PadPx * 2f + n * SlotPx + (n - 1) * GapPx;
            _row.sizeDelta = new Vector2(w, h);
            _back.rectTransform.sizeDelta = _row.sizeDelta;
            var baseY = toggle ? SwitchH + 4f + PadPx : PadPx;
            for (var i = 0; i < n; i++)
            {
                var x = PadPx + SlotPx * 0.5f + i * (SlotPx + GapPx);
                var cy = baseY + SlotPx * SelectedScale * 0.5f;
                var slot = new Slot { Center = new Vector2(x, cy) };
                // Buraco do lugar: aparece sempre, então se vê quantos cabem.
                var well = UiKit.Picture("Well" + i, _row, Estilo.SpriteDisc(Estilo.WellColor), Vector2.zero, Mid, slot.Center, Vector2.one * SlotPx * 0.92f);
                _decor.Add(well.gameObject);
                if (i < items.Count)
                {
                    var item = items[i];
                    slot.Item = item;
                    var usable = belt.CanUse(item);
                    var off = belt.IsOff(item);
                    var active = belt.IsActive(item);
                    var size = SlotPx * (active ? SelectedScale : 1f);
                    slot.Size = size;
                    var halo = UiKit.Picture("Halo" + item, _row, Estilo.SpriteRing(14f), Vector2.zero, Mid, slot.Center, Vector2.one * size);
                    halo.color = new Color(0.5f, 1f, 0.6f, 0.9f);
                    halo.gameObject.SetActive(false);
                    _decor.Add(halo.gameObject);
                    slot.Halo = halo;
                    var color = !usable || off ? Estilo.Locked : active ? Estilo.Accent : Estilo.Cream;
                    var chip = UiKit.Picture("Tool_" + item, _row, Estilo.SpriteDisc(color), Vector2.zero, Mid, slot.Center, Vector2.one * size);
                    chip.color = Color.white;
                    slot.Chip = chip.rectTransform;
                    slot.Disc = chip;
                    var icon = UiKit.Picture("Icon", chip.transform, Estilo.Glyph(belt.IconOf(item)), Mid, Mid, new Vector2(0f, size * 0.03f), Vector2.one * size * 0.72f);
                    icon.color = !usable || off ? new Color(1f, 1f, 1f, 0.38f) : Color.white;
                    slot.Icon = icon;
                    if (off)
                    {
                        var no = UiKit.Picture("Off", chip.transform, Estilo.Glyph("no"), Mid, Mid, Vector2.zero, Vector2.one * size * 0.62f);
                        no.color = new Color(1f, 1f, 1f, 0.9f);
                    }
                    if (toggle && item != ItemBelt.Bubbler)
                    {
                        var sw = UiKit.Picture("Switch_" + item, _row, Estilo.Glyph(off ? "switch-off" : "switch-on"), Vector2.zero, Mid,
                            new Vector2(x, PadPx + SwitchH * 0.5f + 2f), new Vector2(SwitchW, SwitchH));
                        slot.Switch = sw.rectTransform;
                    }
                }
                _slots.Add(slot);
            }
            // Joystick: o controle com o ombro aceso de cada lado (L1 volta, R1 avança); no difícil, o botão de cima liga e desliga.
            if (_gamepad)
            {
                var hy = h * 0.5f;
                _decor.Add(UiKit.Picture("HintL", _row, Estilo.Glyph("bumper-l"), Vector2.zero, Mid, new Vector2(-HintPx * 0.5f - 6f, hy), Vector2.one * HintPx).gameObject);
                _decor.Add(UiKit.Picture("HintR", _row, Estilo.Glyph("bumper-r"), Vector2.zero, Mid, new Vector2(w + HintPx * 0.5f + 6f, hy), Vector2.one * HintPx).gameObject);
                if (toggle)
                    _decor.Add(UiKit.Picture("HintN", _row, Estilo.PadFace(PadLayouts.Current(), "Y"), Vector2.zero, Mid, new Vector2(w + HintPx * 1.5f + 12f, hy), Estilo.PadBox(HintPx * 1.3f)).gameObject);
            }
            Layout();
        }

        private static string OffList(ItemBelt belt)
        {
            var s = "";
            foreach (var item in belt.Registered) if (belt.IsOff(item)) s += item + ";";
            return s;
        }

        // Borda direita permitida em pixels de tela: antes dos botões de toque, quando eles aparecem.
        private float EdgeScreenPx()
        {
            var router = _game.Input as InputRouter;
            return router != null ? router.TouchControlsLeftEdgePx : float.PositiveInfinity;
        }

        // Põe a barra no meio da tela embaixo; se bater nos botões de toque, sai para a esquerda; se ainda não cabe, encolhe.
        private void Layout()
        {
            _layoutAt = new Vector2(UnityEngine.Screen.width, UnityEngine.Screen.height);
            _layoutEdge = EdgeScreenPx();
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            var corners = new Vector3[4];
            _safe.GetWorldCorners(corners);
            float left = corners[0].x, right = corners[2].x;               // pixels de tela (overlay)
            var limit = Mathf.Min(right, _layoutEdge - EdgeGapPx * scale);
            var hintExtra = _gamepad ? (HintPx + 6f) : 0f;
            var rowW = _row.sizeDelta.x;
            var total = rowW + hintExtra * 2f + (_gamepad && _game.Items.Mode == BarMode.BarToggle ? HintPx + 6f : 0f);
            // Sempre no tamanho cheio (toque mínimo). Se não cabe ao lado dos botões de toque, sobe para cima da fileira deles.
            _fit = 1f;
            var widthScr = total * scale;
            var raised = widthScr > limit - left;
            var edgeLimit = raised ? right : limit;
            var leftScr = (left + right) * 0.5f - widthScr * 0.5f;
            if (leftScr + widthScr > edgeLimit) leftScr = edgeLimit - widthScr;
            leftScr = Mathf.Max(left, leftScr);
            _row.localScale = Vector3.one;
            var x = (leftScr - left) / scale + hintExtra;
            _lift = 0f;
            if (raised && _game.Input is InputRouter router)
                _lift = Mathf.Max(0f, (router.TouchControlsTopPx - corners[0].y) / scale + Estilo.Space2);
            _row.anchoredPosition = new Vector2(x, _lift);
        }
    }
}
