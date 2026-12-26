using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// O guarda-roupa com a lojinha, numa tela só (sem texto), aberta pelo título, pelo mapa e pelo espelho da nave: abas de
    /// ícone, quadrinhos com o item girando em 3D, o robô provando e o botão grande. Cada item é da criança (veste), está à
    /// venda (preço) ou está escondido numa fase (mundo e número). A conta de verdade mora em <see cref="ShopLedger"/>.
    /// </summary>
    public sealed class ShopScreen : MonoBehaviour
    {
        private const int SortingOrder = 160;                 // acima do título (150)
        private const float GapPx = 24f;
        private const float TopReservePx = MenuKit.MarginPx + MenuKit.OrbPx + GapPx;
        private const float TabPx = 100f;
        private const float TabGapPx = 12f;
        private const float BalanceWidthPx = 560f;
        private const float BalanceHeightPx = 100f;
        private const float LeftShare = 0.3f, LeftMinPx = 460f, LeftMaxPx = 620f;
        private const float BuyHeightPx = 170f;
        private const float EquipPx = 170f;
        private const float WideAspect = 1.8f;                // acima disto (celular): 5 colunas; abaixo (tablet): 3 colunas; a lista rola para baixo
        private const int WideCols = 5, NarrowCols = 3;
        private const float WideRowsVisible = 2.6f, NarrowRowsVisible = 3.35f;   // linhas à vista: a última aparece pela metade, mostrando que tem mais
        private const float ListPadPx = 14f;                  // folga em volta das peças (o anel de foco passa da borda)
        private const float FadeHeightPx = 200f, MoreArrowPx = 96f, MoreArrowBobPx = 14f, MoreArrowHz = 1.3f, MoreFadeSpeed = 6f;
        private const float BarWidthPx = 12f, BarMinHandlePx = 60f;
        private const float ScrollFollow = 14f;               // o quão rápido a lista segue o foco do controle
        private const float LiveMarginRows = 0.6f;            // peças até esta fração de linha fora da tela ainda giram
        private const float InfoHeight = 0.3f, InfoWidth = 0.9f, PriceTextFill = 0.75f;   // o preço no pé do quadrinho (frações do lado)
        private const float NewPulseHz = 1.2f, NewPulseAmount = 0.14f;
        private const int TileMinTexels = 128, TileMaxTexels = 288;
        private const int AvatarMaxTexW = 576, AvatarMaxTexH = 704;
        private const float AvatarOrtho = 0.9f, AvatarFocusY = 0.72f, AvatarDistanceM = 3f, AvatarY = -580f;
        private const float AutoSpinDegPerSec = 28f, DragDegPerPx = 0.45f, StickDegPerSec = 170f, SpinResumeSeconds = 1.6f;
        private const float BuyLockSeconds = 0.7f;            // depois de comprar, nada vale por um instante (toque duplo não cobra nem tira)
        private const float CountSeconds = 0.8f;              // o contador desce em tanto tempo
        private const int CoinsMin = 3, CoinsMax = 9;
        private const float CoinPx = 62f, CoinSeconds = 0.65f, CoinStagger = 0.05f, CoinLiftPx = 140f;
        private const float PopDelay = 0.55f, PopSeconds = 0.5f;
        private const float ShakeSeconds = 0.45f, ShakePx = 16f, ShakeHz = 14f;
        private const float FlashSeconds = 1.1f, FlashHz = 4f;
        private const float AxisPush = 0.5f, AxisRelease = 0.3f;
        private const float HintPx = 130f, HintBobPx = 16f, HintBobHz = 1.6f;
        private const float AvatarPunchSeconds = 0.5f;
        // Itens de uso (só na partida): duas fileiras de seis embaixo do robô.
        private const float ShelfChipPx = 58f, ShelfGapPx = 8f;
        private const int ShelfPerRow = 6;
        private const float ShelfHeightPx = 2f * ShelfChipPx + ShelfGapPx + GapPx;

        private static readonly string[] Slots =
            { CosmeticSlot.Head, CosmeticSlot.Back, CosmeticSlot.Feet, CosmeticSlot.Body, CosmeticSlot.Trail };
        private static readonly Color Affordable = new Color(0.36f, 0.55f, 1f);
        private static readonly Color Tight = new Color(0.55f, 0.6f, 0.86f);   // sem dinheiro: ainda claro, quem avisa é o cadeado e o preço vermelho
        private static readonly Color Gold = new Color(1f, 0.78f, 0.15f);
        private static readonly Color Hidden = new Color(0.36f, 0.4f, 0.5f);          // ainda escondido numa fase
        private static readonly Color HiddenTint = new Color(0.62f, 0.62f, 0.68f, 0.9f); // mesma cor, mais apagada: nada fica preto
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        private sealed class Tile
        {
            public Cosmetic Item;
            public ShopGood Good;            // null: não se compra (achado nas fases)
            public RectTransform Root;
            public Image Ring, Back, Badge, BadgeGlyph, InfoBack, New;
            public RawImage Photo;
            public RectTransform Info;
            public Vector2 Home;
            public bool Live;                // tem mostruário 3D girando agora
            public float PopClock = 1f;      // negativo = esperando as moedas chegarem
        }

        private struct Coin { public Image Image; public Vector2 From, To; public float Start; }

        private GameContext _game;
        private ISaveStore _store;
        private Canvas _canvas;
        private RectTransform _safe, _left, _grid, _fx, _buyContent;
        private float _leftW;
        private ShopLedger _ledger;
        private ShopPreviews _previews;
        private string _tab = CosmeticSlot.Head, _story = StoryCatalog.Default;
        private int _slot;
        private readonly List<Tile> _tiles = new List<Tile>();
        private int _cols = WideCols, _focus = -1;
        private RectTransform _shelf;
        private Image _previewPanel;
        private readonly List<string> _shelfItems = new List<string>();
        private readonly Dictionary<string, Estilo.Btn> _tabs = new Dictionary<string, Estilo.Btn>();
        private Button _backButton;
        private Text _nutText, _gearText;
        private Image _nutIcon, _gearIcon, _buy;
        private ScrollRect _scroll;
        private RectTransform _content;
        private Image _bar, _barHandle, _fade, _more;
        private float _contentH, _tileSize, _goal = -1f, _moreAlpha = 1f;
        private bool _settingScroll;
        private static Sprite _fadeSprite;
        private Button _buyButton;
        private Estilo.Btn _equip;
        private RawImage _avatarRaw;
        private RenderTexture _avatarTexture;
        private Transform _avatarRoot;
        private Camera _avatarCamera;
        private PlayerAvatar _avatar;
        private float _yaw, _spinAt, _punch = 1f;
        private float _shownNuts, _shownGears, _nutRate, _gearRate;
        private float _lockUntil, _shakeClock = 1f, _flashClock = 1f;
        private int _hintStage;
        private Image _hint;
        private readonly List<Coin> _coins = new List<Coin>();
        private bool _jumpWas, _backWas, _prevWas, _nextWas, _armX = true, _armY = true;

        /// <summary>Verdadeiro com a lojinha aberta.</summary>
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;
        /// <summary>A criança voltou (botão de voltar ou B).</summary>
        public event Action Closed;
        /// <summary>Uma compra deu certo (id do item).</summary>
        public event Action<string> Bought;
        /// <summary>A conta aberta (para testes).</summary>
        public ShopLedger Ledger => _ledger;
        /// <summary>O item em foco (à venda ou não), ou null.</summary>
        public Cosmetic FocusedItem => _focus >= 0 && _focus < _tiles.Count ? _tiles[_focus].Item : null;
        /// <summary>Os ids dos quadrinhos da aba, na ordem da lista.</summary>
        public IReadOnlyList<string> TileIds => _tiles.ConvertAll(t => t.Item.Id);
        /// <summary>O robô que prova os itens (para testes).</summary>
        public PlayerAvatar Avatar => _avatar;
        /// <summary>Os itens de uso mostrados embaixo do robô (vazio fora da partida).</summary>
        public IReadOnlyList<string> ShelfItems => _shelfItems;
        /// <summary>O produto à venda em foco, ou null.</summary>
        public ShopGood Focused => _focus >= 0 && _focus < _tiles.Count ? _tiles[_focus].Good : null;
        /// <summary>A aba aberta (um CosmeticSlot).</summary>
        public string Tab => _tab;
        /// <summary>Quantos quadrinhos a aba mostra.</summary>
        public int TileCount => _tiles.Count;
        /// <summary>Botão de comprar (para testes).</summary>
        public Button BuyButton => _buyButton;
        /// <summary>Botão de vestir e tirar (para testes).</summary>
        public Button EquipButton => _equip?.Button;
        /// <summary>Botão de voltar (para testes).</summary>
        public Button BackButton => _backButton;
        /// <summary>Botão de uma aba (para testes); null se o slot não existe.</summary>
        public Button TabButton(string slot) => _tabs.TryGetValue(slot, out var b) ? b.Button : null;
        /// <summary>Altura (px) de toda a lista da aba e da janela por onde ela aparece (para testes de "dá para chegar em tudo").</summary>
        public Vector2 ListHeights => new Vector2(_contentH, _grid != null ? _grid.rect.height : 0f);
        /// <summary>Quantos mostruários 3D estão girando agora (só os que aparecem).</summary>
        public int LiveCount => _tiles.FindAll(t => t.Live).Count;
        /// <summary>Quantos itens a aba mostra, rolando até o fim: os quadrinhos cujo lugar cabe dentro da lista.</summary>
        public int ReachableCount => _tiles.FindAll(t => -t.Home.y + _tileSize <= _contentH + 0.5f).Count;
        /// <summary>Posição da rolagem: 0 no topo, 1 no fim.</summary>
        public float Scroll => _scroll != null ? 1f - _scroll.verticalNormalizedPosition : 0f;
        /// <summary>Rola a lista (0 topo, 1 fim) sem animação.</summary>
        public void ScrollTo(float t)
        {
            if (_scroll == null) return;
            _goal = -1f;
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(t);
            UpdateLive();
        }
        /// <summary>Botão de um quadrinho (para testes).</summary>
        public Button TileButton(int index) => _tiles[index].Back.GetComponent<Button>();
        /// <summary>Bytes aproximados de placa de vídeo dos mostruários e do robô grande (0 com a lojinha fechada).</summary>
        public long PreviewBytes => (_previews != null ? _previews.ApproxBytes : 0L)
            + (_avatarTexture != null ? (long)_avatarTexture.width * _avatarTexture.height * 4 * (_avatarTexture.antiAliasing * 2 + 1) : 0L);

        /// <summary>Cria a lojinha, fechada, como filha de parent.</summary>
        public static ShopScreen Create(GameContext game, ISaveStore store, Transform parent)
        {
            var canvas = UiKit.OverlayCanvas("ShopScreen", parent, SortingOrder, true);
            var screen = canvas.gameObject.AddComponent<ShopScreen>();
            screen.Init(game, store, canvas);
            canvas.gameObject.SetActive(false);
            return screen;
        }

        /// <summary>Abre o guarda-roupa do perfil e da historinha. live é a partida em andamento (null quando vem do título).</summary>
        public void Show(int slot, string story, GameContext live = null)
        {
            _ledger?.Dispose();
            _slot = slot;
            _story = string.IsNullOrEmpty(story) ? StoryCatalog.Default : story;
            _ledger = new ShopLedger(_store, slot, _story, live);
            _canvas.gameObject.SetActive(true);
            BuildShelf(live?.Items);
            Canvas.ForceUpdateCanvases();
            EnsureAvatar();
            // Quem a criança é dentro das fases da historinha (null: o robô azul).
            var hero = CharacterRoster.InGame(_story, slot);
            if (hero != null) _avatar.SetCharacter(hero);
            _shownNuts = _ledger.Nuts; _shownGears = _ledger.Gears;
            _nutRate = _gearRate = 1000f;
            _hintStage = _ledger.TipSeen(CosmeticCatalog.ShopTipKind) ? 0 : 1;
            _lockUntil = 0f; _punch = 1f; _shakeClock = _flashClock = 1f;
            var frame = ReadFrame();
            _jumpWas = frame.JumpPressed; _backWas = frame.InteractPressed;
            _prevWas = frame.ItemPrevPressed; _nextWas = frame.ItemNextPressed;
            _armX = _armY = false;
            SelectTab(CosmeticSlot.Head);
        }

        /// <summary>Fecha e solta os mostruários (a memória volta).</summary>
        public void Hide()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
            ReleaseWorld();
            _ledger?.Dispose();
            _ledger = null;
        }

        /// <summary>Abre uma aba (um CosmeticSlot); o primeiro quadrinho fica em foco, menos na primeira visita.</summary>
        public void SelectTab(string slot)
        {
            if (_ledger == null || Array.IndexOf(Slots, slot) < 0) return;
            _tab = slot;
            foreach (var pair in _tabs)
            {
                var on = pair.Key == slot;
                pair.Value.Back.color = on ? Estilo.Accent : Estilo.Lighter(Estilo.Surface, 0.25f);
                pair.Value.SetFocus(on);
            }
            BuildGrid();
            _focus = -1;
            if (_hintStage > 0 && HintTile() == null) _hintStage = 0;
            // Abre mostrando o que está vestido; sem nada vestido, o primeiro à venda. O que já é da criança não é
            // posto no robô sozinho, para ele não parecer vestido.
            var at = _tiles.FindIndex(t => _ledger.IsWorn(t.Item.Id));
            if (at < 0 && _tiles.Count > 0 && !_ledger.Owns(_tiles[0].Item.Id)) at = 0;
            if (_hintStage == 0 && at >= 0) Focus(at, false);
            else
            {
                foreach (var t in _tiles) t.Ring.gameObject.SetActive(false);
                RefreshActions();
                RefreshAvatar();
            }
        }

        /// <summary>Abre a aba do item e põe o item em foco, rolando a lista até ele (para testes e atalhos).</summary>
        public void FocusGood(string id)
        {
            var item = CosmeticCatalog.Find(id);
            if (item == null || _ledger == null) return;
            if (_tab != item.Slot) SelectTab(item.Slot);
            var at = _tiles.FindIndex(t => t.Item.Id == id);
            if (at >= 0) Focus(at, false);
        }

        /// <summary>Põe o quadrinho em foco: o robô prova o item e os botões mostram o que dá para fazer.</summary>
        public void Focus(int index, bool sound = true)
        {
            if (index < 0 || index >= _tiles.Count) return;
            _focus = index;
            if (_hintStage == 1) _hintStage = 2;
            if (sound) _game.Audio?.Play(Cue.UiTap);
            foreach (var t in _tiles) t.Ring.gameObject.SetActive(t == _tiles[index]);
            EnsureVisible(index);
            var good = _tiles[index].Good;
            if (sound && good != null && !_ledger.TipSeen(TriedKind(good))) { _ledger.MarkTip(TriedKind(good)); RefreshTile(_tiles[index]); }
            RefreshActions();
            RefreshAvatar();
        }

        // Toque no quadrinho: foca e, se o item já é da criança, veste ou tira na hora.
        private void Tap(int index)
        {
            Focus(index);
            PressEquip();
        }

        /// <summary>Compra o item em foco (o botão grande). Devolve o resultado.</summary>
        public BuyResult PressBuy()
        {
            var good = Focused;
            if (good == null || _ledger == null || Time.unscaledTime < _lockUntil) return BuyResult.Unknown;
            if (_hintStage > 0) EndHint();
            var nuts = _ledger.Nuts; var gears = _ledger.Gears;
            var result = _ledger.Buy(good.Id);
            if (result == BuyResult.NotEnough) Reject();
            else if (result == BuyResult.Bought) Celebrate(good, nuts - _ledger.Nuts, gears - _ledger.Gears);
            return result;
        }

        /// <summary>Veste ou tira o item em foco (o botão pequeno), se já é da criança.</summary>
        public void PressEquip()
        {
            var item = FocusedItem;
            if (item == null || _ledger == null || Time.unscaledTime < _lockUntil || !_ledger.Owns(item.Id)) return;
            _ledger.ToggleWear(item.Id);
            _game.Audio?.Play(Cue.Wardrobe);
            _punch = 0f;
            RefreshAll();
        }

        /// <summary>Fecha a lojinha e avisa quem abriu.</summary>
        public void Close()
        {
            if (!Visible) return;
            // Cartão 122: a cortina cobre a troca; toque durante outra troca não fecha duas vezes.
            if (_game.Transit(TransitionKind.MenuBack, CloseNow)) _game.Audio?.Play(Cue.UiClose);
        }

        private void CloseNow()
        {
            if (!Visible) return;
            Hide();
            Closed?.Invoke();
        }

        // O brilhinho de "novo" some quando o item já foi provado (a marca fica no perfil, como a dica da lojinha).
        private static string TriedKind(ShopGood good) => CosmeticCatalog.ShopTipKind + ":" + good.Id;

        // ---------- Montagem ----------

        private void Init(GameContext game, ISaveStore store, Canvas canvas)
        {
            _game = game;
            _store = store;
            _canvas = canvas;
            MenuKit.EnsureEventSystem(transform);
            MenuKit.NightSky(transform, 116, 70);
            _safe = MenuKit.SafeArea("Safe", transform);
            _leftW = Mathf.Clamp(MenuKit.CanvasSize().x * LeftShare, LeftMinPx, LeftMaxPx);
            BuildTopBar();
            BuildLeft();
            BuildList();
            _fx = MenuKit.Stretch("Fx", _safe);
            _hint = UiKit.Picture("Hint", _fx, Estilo.Glyph("finger"), Mid, Mid, Vector2.zero, Vector2.one * HintPx);
            _hint.raycastTarget = false;
            _hint.gameObject.SetActive(false);
        }

        // Retângulo que enche o pai com as margens dadas (esquerda, baixo, direita, cima).
        private static RectTransform Region(string name, Transform parent, float left, float bottom, float right, float top)
        {
            var rt = MenuKit.Stretch(name, parent);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        private static void Inset(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = Mid;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private void BuildTopBar()
        {
            _backButton = MenuKit.BackButton("Back", _safe);
            _backButton.onClick.AddListener(Close);

            var at = new Vector2(MenuKit.MarginPx + MenuKit.OrbPx + GapPx, -MenuKit.MarginPx - MenuKit.OrbPx * 0.5f);
            var pill = Estilo.Pill(_safe, "Balance", Estilo.Ink, TopLeft, new Vector2(0f, 0.5f), at, new Vector2(BalanceWidthPx, BalanceHeightPx));
            var half = BalanceWidthPx * 0.5f;
            _nutIcon = UiKit.Picture("NutIcon", pill.transform, Icons.Get("nut"), Mid, Mid, new Vector2(-half + 62f, 0f), Vector2.one * 78f);
            _nutText = Estilo.Number(pill.transform, "Nuts", Mid, new Vector2(0f, 0.5f), new Vector2(-half + 112f, 0f), new Vector2(150f, 80f),
                Estilo.NumberBig, TextAnchor.MiddleLeft);
            _gearIcon = UiKit.Picture("GearIcon", pill.transform, Icons.Get("gear"), Mid, Mid, new Vector2(30f, 0f), Vector2.one * 78f);
            _gearText = Estilo.Number(pill.transform, "Gears", Mid, new Vector2(0f, 0.5f), new Vector2(80f, 0f), new Vector2(150f, 80f),
                Estilo.NumberBig, TextAnchor.MiddleLeft);

            // Saldo grande encolhe para caber na sua metade, sem passar por cima do ícone ao lado.
            foreach (var number in new[] { _nutText, _gearText })
            {
                number.horizontalOverflow = HorizontalWrapMode.Wrap;
                number.resizeTextForBestFit = true;
                number.resizeTextMaxSize = Estilo.NumberBig;
            }

            for (var i = 0; i < Slots.Length; i++)
            {
                var slot = Slots[i];
                var x = -MenuKit.MarginPx - TabPx * 0.5f - (Slots.Length - 1 - i) * (TabPx + TabGapPx);
                var tab = Estilo.Button(_safe, "Tab_" + slot, Color.white, TabGlyph(slot), Vector2.one, Mid,
                    new Vector2(x, -MenuKit.MarginPx - MenuKit.OrbPx * 0.5f), TabPx, 0.66f);
                tab.Button.onClick.AddListener(() => { _game.Audio?.Play(Cue.UiTap); SelectTab(slot); });
                _tabs[slot] = tab;
            }
        }

        private static string TabGlyph(string slot)
        {
            switch (slot)
            {
                case CosmeticSlot.Head: return "hat";
                case CosmeticSlot.Back: return "backpack";
                case CosmeticSlot.Feet: return "boot";
                case CosmeticSlot.Body: return "shirt";
                default: return "comet";
            }
        }

        private void BuildLeft()
        {
            _left = MenuKit.Stretch("Left", _safe);
            _left.anchorMin = Vector2.zero; _left.anchorMax = new Vector2(0f, 1f);
            _left.offsetMin = new Vector2(MenuKit.MarginPx, MenuKit.MarginPx);
            _left.offsetMax = new Vector2(MenuKit.MarginPx + _leftW, -TopReservePx);

            var panel = MenuKit.Toy("Preview", _left, Estilo.WithAlpha(Estilo.Lighter(Estilo.WellColor, 0.1f), 0.92f), Mid, Mid, Vector2.zero, Vector2.one * 100f);
            _previewPanel = panel;
            Inset(panel.rectTransform, 0f, BuyHeightPx + GapPx, 0f, 0f);
            // Luz de palco atrás do robô e um pedestal embaixo dos pés (as frações casam com o enquadramento do robô).
            var glow = UiKit.Picture("Spotlight", panel.transform, Estilo.SpriteDisc(Color.white), Mid, Mid, Vector2.zero, Vector2.one * 100f);
            glow.color = new Color(1f, 1f, 1f, 0.13f);
            glow.raycastTarget = false;
            Inset(glow.rectTransform, 40f, 120f, 40f, 40f);
            var stand = UiKit.Picture("Pedestal", panel.transform, Estilo.SpriteDisc(Color.white), Mid, Mid, Vector2.zero, Vector2.one * 100f);
            stand.color = Estilo.Lighter(Estilo.Surface, 0.4f);
            stand.raycastTarget = false;
            stand.rectTransform.anchorMin = new Vector2(0.14f, 0.03f);
            stand.rectTransform.anchorMax = new Vector2(0.86f, 0.15f);
            stand.rectTransform.offsetMin = stand.rectTransform.offsetMax = Vector2.zero;
            _avatarRaw = UiKit.Anchored("Avatar", panel.transform, Mid, Mid, Vector2.zero, Vector2.one * 100f).gameObject.AddComponent<RawImage>();
            Inset(_avatarRaw.rectTransform, 10f, 10f, 10f, 10f);
            _avatarRaw.raycastTarget = true;
            var trigger = _avatarRaw.gameObject.AddComponent<EventTrigger>();
            var drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            drag.callback.AddListener(e =>
            {
                _yaw -= ((PointerEventData)e).delta.x * DragDegPerPx;
                _spinAt = Time.unscaledTime + SpinResumeSeconds;
            });
            trigger.triggers.Add(drag);

            _buy = Estilo.Pill(_left, "Buy", Color.white, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(_leftW - EquipPx - GapPx, BuyHeightPx));
            _buy.raycastTarget = true;
            _buy.gameObject.AddComponent<MenuPress>();
            _buyButton = _buy.gameObject.AddComponent<Button>();
            _buyButton.targetGraphic = _buy;
            _buyButton.transition = Selectable.Transition.None;
            _buyButton.onClick.AddListener(() => PressBuy());
            _buyContent = UiKit.Anchored("Content", _buy.transform, Mid, Mid, Vector2.zero, new Vector2(_leftW - EquipPx - GapPx, BuyHeightPx));

            _equip = Estilo.Button(_left, "Equip", Color.white, "hanger", new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, EquipPx, 0.62f);
            _equip.Button.onClick.AddListener(PressEquip);
            _buy.gameObject.SetActive(false);
            _equip.Root.gameObject.SetActive(false);
        }

        // Itens de uso: um ícone por item do cinto. O que falta achar fica apagado e com cadeado.
        private void BuildShelf(ItemBelt belt)
        {
            if (_shelf != null) UiKit.Kill(_shelf.gameObject);
            _shelf = null;
            _shelfItems.Clear();
            if (belt != null)
                foreach (var item in belt.Registered)
                    if (item != ItemBelt.Bubbler) _shelfItems.Add(item);
            var height = _shelfItems.Count > 0 ? ShelfHeightPx : 0f;
            Inset(_previewPanel.rectTransform, 0f, BuyHeightPx + GapPx + height, 0f, 0f);
            if (height <= 0f) return;
            var bottom = new Vector2(0.5f, 0f);
            _shelf = UiKit.Anchored("Shelf", _left, bottom, bottom, new Vector2(0f, BuyHeightPx + GapPx), new Vector2(_leftW, height - GapPx));
            for (var i = 0; i < _shelfItems.Count; i++)
            {
                var item = _shelfItems[i];
                var owned = belt.Owns(item);
                var inRow = Mathf.Min(ShelfPerRow, _shelfItems.Count - i / ShelfPerRow * ShelfPerRow);
                var x = (i % ShelfPerRow - (inRow - 1) * 0.5f) * (ShelfChipPx + ShelfGapPx);
                var y = (ShelfChipPx + ShelfGapPx) * (i < ShelfPerRow ? 0.5f : -0.5f);
                var chip = MenuKit.Toy("Tool_" + item, _shelf, owned ? Estilo.Lighter(Estilo.Good, 0.35f) : Hidden, Mid, Mid, new Vector2(x, y), Vector2.one * ShelfChipPx);
                chip.raycastTarget = false;
                var icon = UiKit.Picture("Icon", chip.transform, Icons.Get(belt.IconOf(item)), Mid, Mid, Vector2.zero, Vector2.one * ShelfChipPx * 0.8f);
                icon.raycastTarget = false;
                if (owned) continue;
                icon.color = HiddenTint;
                UiKit.Picture("Lock", chip.transform, Estilo.Glyph("lock"), Mid, Mid, new Vector2(ShelfChipPx * 0.3f, -ShelfChipPx * 0.28f),
                    Vector2.one * ShelfChipPx * 0.4f).raycastTarget = false;
            }
        }

        // ---------- Mundo 3D (só enquanto aberta) ----------

        private void EnsureAvatar()
        {
            if (_avatarTexture != null) return;
            var size = _avatarRaw.rectTransform.rect.size;
            var w = PreviewShot.Texels(size.x, MenuKit.ReferenceHeightPx, 256, AvatarMaxTexW);
            var h = PreviewShot.Texels(size.y, MenuKit.ReferenceHeightPx, 320, AvatarMaxTexH);
            _avatarTexture = PreviewShot.Create("ShopAvatar", w, h);
            _avatarRaw.texture = _avatarTexture;
            var root = new GameObject("ShopAvatarRoot");
            root.transform.position = new Vector3(0f, AvatarY, 0f);
            _avatarRoot = root.transform;
            _avatar = PlayerAvatar.Create(_avatarRoot);
            var cam = new GameObject("ShopAvatarCamera");
            cam.transform.SetParent(_avatarRoot.parent, false);
            _avatarCamera = cam.AddComponent<Camera>();
            _avatarCamera.enabled = false;               // só Render()
            PreviewShot.Setup(_avatarCamera, AvatarOrtho, 0.1f, AvatarDistanceM + 2f);
            var focus = root.transform.position + new Vector3(0f, AvatarFocusY, 0f);
            cam.transform.position = focus + new Vector3(0f, 0f, AvatarDistanceM);
            cam.transform.rotation = Quaternion.LookRotation(focus - cam.transform.position, Vector3.up);
            _yaw = 0f;
        }

        private void ReleaseWorld()
        {
            _previews?.Dispose();
            _previews = null;
            _tiles.Clear();
            if (_avatarCamera != null) Destroy(_avatarCamera.gameObject);
            if (_avatarRoot != null) { _avatarRoot.gameObject.SetActive(false); Destroy(_avatarRoot.gameObject); }
            _avatarCamera = null; _avatarRoot = null; _avatar = null;
            if (_avatarRaw != null) _avatarRaw.texture = null;
            PreviewShot.Release(_avatarTexture);
            _avatarTexture = null;
            foreach (var coin in _coins) if (coin.Image != null) UiKit.Kill(coin.Image.gameObject);
            _coins.Clear();
            if (_hint != null) _hint.gameObject.SetActive(false);
        }

        private void OnDestroy() => ReleaseWorld();

        // ---------- Grade ----------

        // A janela da lista: vai do alto até a beirada de baixo da tela; a lista rola dentro dela com o dedo (com inércia).
        private void BuildList()
        {
            var frame = Region("Grid", _safe, MenuKit.MarginPx + _leftW + GapPx, 0f, MenuKit.MarginPx * 0.5f, TopReservePx);
            _scroll = frame.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.elasticity = 0.1f;
            _scroll.inertia = true;
            _scroll.decelerationRate = 0.12f;
            _scroll.scrollSensitivity = 40f;
            _grid = MenuKit.Stretch("Viewport", frame);
            _grid.gameObject.AddComponent<RectMask2D>();
            var hit = _grid.gameObject.AddComponent<Image>();      // pega o dedo também no vão entre as peças
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            _content = UiKit.Anchored("Content", _grid, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(100f, 100f));
            _content.anchorMin = new Vector2(0f, 1f); _content.anchorMax = new Vector2(1f, 1f); _content.pivot = new Vector2(0.5f, 1f);
            _content.anchoredPosition = Vector2.zero;
            _scroll.viewport = _grid;
            _scroll.content = _content;
            _scroll.onValueChanged.AddListener(_ => { if (!_settingScroll) _goal = -1f; });

            // Trilho fininho na direita, sombra embaixo e uma seta pulando: "tem mais para baixo".
            _bar = Estilo.Pill(frame, "Bar", Estilo.Ink, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-2f, 0f), new Vector2(BarWidthPx, 100f), 0.4f);
            _bar.raycastTarget = false;
            _barHandle = Estilo.Pill(_bar.transform, "Handle", Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(BarWidthPx, 100f), 0.85f);
            _barHandle.raycastTarget = false;
            _fade = UiKit.Picture("Fade", frame, FadeSprite(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(100f, FadeHeightPx));
            _fade.rectTransform.anchorMin = new Vector2(0f, 0f); _fade.rectTransform.anchorMax = new Vector2(1f, 0f);
            _fade.rectTransform.sizeDelta = new Vector2(0f, FadeHeightPx);
            _fade.raycastTarget = false;
            _more = MenuKit.Orb("More", frame, new Vector2(0.5f, 0f), new Vector2(0f, MenuKit.MarginPx + MoreArrowPx * 0.5f), MoreArrowPx, Gold, "play", -90f, Estilo.Ink);
            _more.raycastTarget = false;
        }

        // Degradê da cor da noite, de nada (em cima) a quase cheio (embaixo).
        private static Sprite FadeSprite()
        {
            if (_fadeSprite != null) return _fadeSprite;
            const int h = 64;
            var texture = new Texture2D(1, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "ShopFade" };
            for (var y = 0; y < h; y++)
            {
                var k = 1f - y / (h - 1f);                      // y = 0 é a base da imagem
                texture.SetPixel(0, y, new Color(0.13f, 0.08f, 0.3f, 0.92f * k * k));
            }
            texture.Apply(false, true);
            _fadeSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, h), new Vector2(0.5f, 0.5f), 100f);
            return _fadeSprite;
        }

        private void BuildGrid()
        {
            _previews?.Clear();
            for (var i = _content.childCount - 1; i >= 0; i--) UiKit.Kill(_content.GetChild(i).gameObject);
            _tiles.Clear();
            _goal = -1f;
            var items = ItemsFor(_tab);
            var canvasSize = MenuKit.CanvasSize();
            var area = _grid.rect.size;
            if (area.x < 100f || area.y < 100f) area = new Vector2(canvasSize.x - _leftW - 2.5f * MenuKit.MarginPx, canvasSize.y - TopReservePx);
            var wide = canvasSize.x / canvasSize.y > WideAspect;
            _cols = wide ? WideCols : NarrowCols;
            var visibleRows = wide ? WideRowsVisible : NarrowRowsVisible;
            var inner = area.x - 2f * ListPadPx - (BarWidthPx + 6f);
            var size = Mathf.Min((inner - (_cols - 1) * GapPx) / _cols, (area.y + GapPx) / visibleRows - GapPx);
            _tileSize = size;
            var rows = Mathf.Max(1, Mathf.CeilToInt(items.Count / (float)_cols));
            var width = _cols * size + (_cols - 1) * GapPx;
            var x0 = ListPadPx + (inner - width) * 0.5f;
            _contentH = ListPadPx + rows * size + (rows - 1) * GapPx + MenuKit.MarginPx;
            _content.sizeDelta = new Vector2(0f, _contentH);
            _content.anchoredPosition = Vector2.zero;
            var texels = PreviewShot.Texels(size, MenuKit.ReferenceHeightPx, TileMinTexels, TileMaxTexels);
            if (_previews == null || _previews.Texels != texels) { _previews?.Dispose(); _previews = new ShopPreviews(texels); }
            for (var i = 0; i < items.Count; i++)
            {
                var col = i % _cols; var row = i / _cols;
                BuildTile(items[i], i, new Vector2(x0 + col * (size + GapPx), -(ListPadPx + row * (size + GapPx))), size);
            }
            UpdateLive();
            UpdateMore(1f);
        }

        // Tudo o que existe na aba: primeiro o que já é da criança, depois o que se compra, por fim o que se acha nas fases.
        // O prêmio da fase secreta só aparece depois de achado.
        private List<Cosmetic> ItemsFor(string slot)
        {
            var all = CosmeticCatalog.ForSlot(_story, slot);
            all.AddRange(CosmeticCatalog.Secret.Where(c => c.Slot == slot && _ledger.Owns(c.Id)));
            all.AddRange(CosmeticCatalog.GoodsForSlot(slot).Select(g => g.Item));
            return all.OrderBy(c => _ledger.Owns(c.Id) ? 0 : CosmeticCatalog.FindGood(c.Id) != null ? 1 : 2).ToList();   // ordem estável
        }

        // O item à venda mais à frente da lista: é nele que o dedo aponta na primeira visita.
        private Tile HintTile() => _tiles.Find(t => t.Good != null && !_ledger.Owns(t.Item.Id));

        // Só as peças que aparecem (e uma meia linha de folga) têm mostruário 3D: o resto espera sem gastar memória nem foto.
        private void UpdateLive()
        {
            if (_previews == null || _content == null) return;
            var s = _content.anchoredPosition.y;
            var viewH = _grid.rect.height;
            var margin = _tileSize * LiveMarginRows;
            foreach (var t in _tiles)
            {
                var top = -t.Home.y - s;
                var on = top < viewH + margin && top + _tileSize > -margin;
                if (on == t.Live) continue;
                t.Live = on;
                if (on) { t.Photo.texture = _previews.Add(t.Item); t.Photo.enabled = true; }
                else { _previews.Remove(t.Photo.texture as RenderTexture); t.Photo.texture = null; t.Photo.enabled = false; }
            }
        }

        // O foco do controle (ou um toque) leva a lista até a peça aparecer inteira, com folga.
        private void EnsureVisible(int index)
        {
            if (index < 0 || index >= _tiles.Count || _scroll == null) return;
            var t = _tiles[index];
            var s = _content.anchoredPosition.y;
            var viewH = _grid.rect.height;
            var top = -t.Home.y;
            var want = s;
            var peek = _tileSize * 0.3f;                          // sobra um pedaço da linha de baixo à vista, para mostrar que tem mais
            if (top - ListPadPx < s) want = top - ListPadPx;
            else if (top + _tileSize + peek > s + viewH) want = top + _tileSize + peek - viewH;
            _goal = Mathf.Clamp(want, 0f, Mathf.Max(0f, _contentH - viewH));
            if (Mathf.Abs(_goal - s) < 1f) _goal = -1f;
        }

        // Rolagem suave até o foco, o trilho e a seta de "tem mais".
        private void UpdateList(float dt)
        {
            if (_scroll == null || _content == null) return;
            var viewH = _grid.rect.height;
            var maxS = Mathf.Max(0f, _contentH - viewH);
            if (_goal >= 0f)
            {
                var s = _content.anchoredPosition.y;
                var next = Mathf.Lerp(s, _goal, 1f - Mathf.Exp(-ScrollFollow * dt));
                if (Mathf.Abs(next - _goal) < 0.5f) { next = _goal; _goal = -1f; }
                _settingScroll = true;
                _scroll.velocity = Vector2.zero;
                _content.anchoredPosition = new Vector2(0f, next);
                _settingScroll = false;
            }
            UpdateLive();
            var now = _content.anchoredPosition.y;
            var scrollable = maxS > 1f;
            _bar.gameObject.SetActive(scrollable);
            if (scrollable)
            {
                var frame = (RectTransform)_bar.transform.parent;
                var barH = frame.rect.height - 2f * MenuKit.MarginPx;
                _bar.rectTransform.anchoredPosition = new Vector2(-2f, 0f);
                _bar.rectTransform.sizeDelta = new Vector2(BarWidthPx, barH);
                var handleH = Mathf.Max(BarMinHandlePx, barH * viewH / _contentH);
                _barHandle.rectTransform.sizeDelta = new Vector2(BarWidthPx, handleH);
                _barHandle.rectTransform.anchoredPosition = new Vector2(0f, -(barH - handleH) * Mathf.Clamp01(now / maxS));
            }
            var more = scrollable && now < maxS - 6f;
            UpdateMore(Mathf.Clamp01(dt * MoreFadeSpeed), more);
        }

        private void UpdateMore(float step, bool more = true)
        {
            _moreAlpha = Mathf.MoveTowards(_moreAlpha, more ? 1f : 0f, step);
            var c = _fade.color; c.a = _moreAlpha; _fade.color = c;
            var m = _more.color; m.a = _moreAlpha; _more.color = m;
            foreach (var g in _more.GetComponentsInChildren<Image>(true)) { var gc = g.color; gc.a = _moreAlpha; g.color = gc; }
            _more.gameObject.SetActive(_moreAlpha > 0.01f);
            var bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * MoreArrowHz * Mathf.PI)) * MoreArrowBobPx;
            _more.rectTransform.anchoredPosition = new Vector2(0f, MenuKit.MarginPx + MoreArrowPx * 0.5f + bob);
        }

        private void BuildTile(Cosmetic item, int index, Vector2 home, float size)
        {
            var tile = new Tile { Item = item, Good = CosmeticCatalog.FindGood(item.Id), Home = home };
            tile.Root = UiKit.Anchored("Tile_" + item.Id, _content, TopLeft, TopLeft, home, Vector2.one * size);
            tile.Ring = MenuKit.Toy("Ring", tile.Root, Estilo.Accent, Mid, Mid, Vector2.zero, Vector2.one * (size + 22f));
            tile.Ring.raycastTarget = false;
            tile.Ring.gameObject.SetActive(false);
            tile.Back = MenuKit.Toy("Back", tile.Root, Affordable, Mid, Mid, Vector2.zero, Vector2.one * size);
            tile.Back.raycastTarget = true;
            tile.Back.gameObject.AddComponent<MenuPress>();
            var button = tile.Back.gameObject.AddComponent<Button>();
            button.targetGraphic = tile.Back;
            button.transition = Selectable.Transition.None;
            var at = index;
            button.onClick.AddListener(() => Tap(at));

            tile.Photo = UiKit.Anchored("Photo", tile.Back.transform, Mid, Mid, Vector2.zero, Vector2.one * (size - 12f)).gameObject.AddComponent<RawImage>();
            tile.Photo.enabled = false;                        // UpdateLive liga o mostruário quando a peça aparece
            tile.Photo.raycastTarget = false;

            tile.InfoBack = Estilo.Pill(tile.Back.transform, "Info", Estilo.Ink, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 10f), new Vector2(size * InfoWidth, size * InfoHeight), 0.94f);
            tile.InfoBack.raycastTarget = false;
            tile.Info = tile.InfoBack.rectTransform;

            tile.New = UiKit.Picture("New", tile.Back.transform, Estilo.Glyph("sparkle"), TopLeft, TopLeft, new Vector2(4f, -4f), Vector2.one * size * 0.3f);
            tile.New.raycastTarget = false;
            tile.Badge = UiKit.Picture("Badge", tile.Back.transform, Estilo.SpriteDisc(Color.white), Vector2.one, Vector2.one,
                new Vector2(-6f, -6f), Vector2.one * size * 0.32f);
            tile.Badge.raycastTarget = false;
            tile.BadgeGlyph = UiKit.Picture("Glyph", tile.Badge.transform, Icons.Get("check"), Mid, Mid, Vector2.zero, Vector2.one * size * 0.2f);
            _tiles.Add(tile);
            RefreshTile(tile);
        }

        private void RefreshTile(Tile t)
        {
            var good = t.Good;
            var own = _ledger.Owns(t.Item.Id);
            var worn = _ledger.IsWorn(t.Item.Id);
            var can = good != null && _ledger.CanAfford(good);
            var hidden = !own && good == null;
            t.Back.color = worn ? Estilo.Accent : own ? Estilo.Lighter(Estilo.Good, 0.35f) : hidden ? Hidden : can ? Affordable : Tight;
            t.Photo.color = hidden ? HiddenTint : Color.white;
            t.InfoBack.gameObject.SetActive(!own);
            t.New.gameObject.SetActive(!own && good != null && !_ledger.TipSeen(TriedKind(good)));
            if (!own)
            {
                var h = t.Info.rect.height * PriceTextFill;
                var room = t.Back.rectTransform.rect.width * InfoWidth;
                var pad = h * 0.9f;
                var width = good != null ? PriceWidth(good.Nuts, good.Gears, h, !can) : PlaceWidth(_ledger.Wardrobe.LevelNumber(t.Item.Id), h);
                var fit = Mathf.Min(1f, room / (width + pad));
                h *= fit;
                t.Info.sizeDelta = new Vector2(Mathf.Max(width * fit + pad * fit, h * 2f), t.Info.sizeDelta.y);
                if (good != null) BuildPrice(t.Info, good.Nuts, good.Gears, h, can ? Estilo.Good : Estilo.Bad, !can ? "lock" : null);
                else BuildPlace(t.Info, t.Item, _ledger.Wardrobe.LevelNumber(t.Item.Id), h);
            }
            t.Badge.gameObject.SetActive(own);
            t.Badge.color = worn ? Estilo.Accent : Estilo.Good;
            t.BadgeGlyph.sprite = Estilo.Glyph(worn ? "star" : "check");
        }

        // Onde achar, sem texto: cadeado, o ícone do mundo e o número da fase no mapa.
        private static float PlaceWidth(int number, float h) =>
            h * 0.8f + h * 0.25f + h + h * 0.08f + Mathf.Max(1, number.ToString().Length) * h * 0.5f;

        private static void BuildPlace(RectTransform parent, Cosmetic item, int number, float h)
        {
            for (var i = parent.childCount - 1; i >= 0; i--) UiKit.Kill(parent.GetChild(i).gameObject);
            var x = -PlaceWidth(number, h) * 0.5f;
            var left = new Vector2(0f, 0.5f);
            UiKit.Picture("Lead", parent, Estilo.Glyph("lock"), Mid, left, new Vector2(x, 0f), Vector2.one * h * 0.8f).raycastTarget = false;
            x += h * 1.05f;
            if (number <= 0) return;
            var icon = UiKit.Picture("World", parent, Icons.Get(WorldIcon(item.World)), Mid, left, new Vector2(x, 0f), Vector2.one * h);
            icon.color = WorldColor(item.World);
            icon.raycastTarget = false;
            x += h * 1.08f;
            Estilo.Number(parent, "Level", Mid, left, new Vector2(x, 0f), new Vector2(number.ToString().Length * h * 0.6f + 4f, h * 1.2f),
                Mathf.RoundToInt(h * 0.82f), TextAnchor.MiddleLeft, Color.white).text = number.ToString();
        }

        private static string WorldIcon(string world)
        {
            switch (world)
            {
                case CosmeticWorld.Forest: return "nut";
                case CosmeticWorld.Cave: return "gear";
                case CosmeticWorld.Lake: return "bubble";
                case CosmeticWorld.Mountain: return "star";
                case CosmeticWorld.Desert: return "paw";
                case CosmeticWorld.Volcano: return "heart";
                case CosmeticWorld.Ice: return "ring";
                case CosmeticWorld.Swamp: return "flag";
                case CosmeticWorld.Clouds: return "wing";
                case CosmeticWorld.Moon: return "crystal";
                case CosmeticWorld.Mars: return "firestone";
                case CosmeticWorld.Candy: return "candy";
                default: return "circle";
            }
        }

        private static Color WorldColor(string world)
        {
            switch (world)
            {
                case CosmeticWorld.Forest: return new Color(0.4f, 0.85f, 0.4f);
                case CosmeticWorld.Cave: return new Color(0.7f, 0.7f, 0.78f);
                case CosmeticWorld.Lake: return new Color(0.35f, 0.75f, 1f);
                case CosmeticWorld.Desert: return new Color(0.95f, 0.78f, 0.45f);
                case CosmeticWorld.Volcano: return new Color(1f, 0.4f, 0.2f);
                case CosmeticWorld.Ice: return new Color(0.7f, 0.95f, 1f);
                case CosmeticWorld.Swamp: return new Color(0.55f, 0.75f, 0.25f);
                case CosmeticWorld.Clouds: return new Color(1f, 0.75f, 0.9f);
                case CosmeticWorld.Moon: return new Color(0.8f, 0.85f, 1f);
                case CosmeticWorld.Mars: return new Color(1f, 0.5f, 0.3f);
                case CosmeticWorld.Candy: return new Color(1f, 0.55f, 0.8f);
                default: return Color.white;
            }
        }

        // Largura que o preço ocupa com letras de altura h: [cadeado ou menos] [porca] 120 [engrenagem] 3.
        private static float PriceWidth(int nuts, int gears, float h, bool lead)
        {
            var gap = h * 0.25f;
            var total = lead ? h * 0.8f + gap : 0f;
            if (nuts > 0) total += h + h * 0.08f + nuts.ToString().Length * h * 0.5f + gap;
            if (gears > 0) total += h + h * 0.08f + gears.ToString().Length * h * 0.5f + gap;
            return total - gap;
        }

        // Desenha o preço (ícone e número, sem palavras) centrado em parent; lead é um desenho antes dos números (cadeado ou menos). Se não cabe em maxWidth, encolhe tudo junto.
        private static void BuildPrice(RectTransform parent, int nuts, int gears, float h, Color numberColor, string lead, float maxWidth = 0f)
        {
            for (var i = parent.childCount - 1; i >= 0; i--) UiKit.Kill(parent.GetChild(i).gameObject);
            var total = PriceWidth(nuts, gears, h, lead != null);
            if (maxWidth > 0f && total > maxWidth) { h *= maxWidth / total; total = maxWidth; }
            var gap = h * 0.25f;
            var x = -total * 0.5f;
            if (lead != null)
            {
                UiKit.Picture("Lead", parent, Estilo.Glyph(lead), Mid, new Vector2(0f, 0.5f), new Vector2(x, 0f), Vector2.one * h * 0.8f).raycastTarget = false;
                x += h * 0.8f + gap;
            }
            if (nuts > 0) x = PricePart(parent, "nut", nuts, x, h, numberColor);
            if (gears > 0) PricePart(parent, "gear", gears, x, h, numberColor);
        }

        private static float PricePart(RectTransform parent, string icon, int amount, float x, float h, Color color)
        {
            UiKit.Picture("Icon", parent, Icons.Get(icon), Mid, new Vector2(0f, 0.5f), new Vector2(x, 0f), Vector2.one * h).raycastTarget = false;
            x += h + h * 0.08f;
            var digits = amount.ToString().Length;
            var text = Estilo.Number(parent, "Amount", Mid, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(digits * h * 0.6f + 4f, h * 1.2f),
                Mathf.RoundToInt(h * 0.82f), TextAnchor.MiddleLeft, color);
            text.text = amount.ToString();
            return x + digits * h * 0.5f + h * 0.25f;
        }

        // ---------- Botões e robô ----------

        private void RefreshAll()
        {
            foreach (var t in _tiles) RefreshTile(t);
            RefreshActions();
            RefreshAvatar();
        }

        private void RefreshActions()
        {
            var item = FocusedItem;
            var good = Focused;
            _buy.gameObject.SetActive(item != null);
            var own = item != null && _ledger.Owns(item.Id);
            _equip.Root.gameObject.SetActive(own);
            if (item == null) return;
            var can = good != null && _ledger.CanAfford(good);
            _buyButton.interactable = !own && good != null;
            _buy.color = own ? Estilo.Lighter(Estilo.Good, 0.2f) : can ? Estilo.Good : Estilo.Ink;
            // Sem o botão de vestir ao lado, a pílula de comprar usa a largura toda (cabem preços com porca e engrenagem).
            var buyWidth = own ? _leftW - EquipPx - GapPx : _leftW;
            _buy.rectTransform.sizeDelta = new Vector2(buyWidth, BuyHeightPx);
            _buyContent.sizeDelta = new Vector2(buyWidth, BuyHeightPx);
            for (var i = _buyContent.childCount - 1; i >= 0; i--) UiKit.Kill(_buyContent.GetChild(i).gameObject);
            _buyContent.gameObject.SetActive(true);
            if (own)
            {
                UiKit.Picture("Done", _buyContent, Icons.Get("check"), Mid, Mid, Vector2.zero, Vector2.one * BuyHeightPx * 0.62f).raycastTarget = false;
                var worn = _ledger.IsWorn(item.Id);
                _equip.Icon.sprite = Estilo.Glyph(worn ? "star" : "hanger");
                _equip.Back.color = worn ? Estilo.Accent : Estilo.Primary;
            }
            else if (good == null) BuildPlace(_buyContent, item, _ledger.Wardrobe.LevelNumber(item.Id), BuyHeightPx * 0.5f);
            else if (can) BuildPrice(_buyContent, good.Nuts, good.Gears, BuyHeightPx * 0.5f, Color.white, null, buyWidth - 50f);
            else
            {
                _ledger.Missing(good, out var missingNuts, out var missingGears);
                BuildPrice(_buyContent, missingNuts, missingGears, BuyHeightPx * 0.5f, Estilo.Bad, "minus", buyWidth - 50f);
            }
        }

        private void RefreshAvatar()
        {
            if (_avatar == null || _ledger == null) return;
            _ledger.Wardrobe.Apply(_avatar, FocusedItem);
        }

        // ---------- Compra ----------

        private void Celebrate(ShopGood good, int spentNuts, int spentGears)
        {
            _lockUntil = Time.unscaledTime + BuyLockSeconds;
            _nutRate = Mathf.Abs(_shownNuts - _ledger.Nuts) / CountSeconds;
            _gearRate = Mathf.Abs(_shownGears - _ledger.Gears) / CountSeconds;
            var tile = _tiles[_focus];
            var target = _fx.InverseTransformPoint(tile.Back.rectTransform.position);
            SpawnCoins(_nutIcon, "nut", spentNuts, target);
            SpawnCoins(_gearIcon, "gear", spentGears, target);
            _game.Audio?.Play(Cue.PowerUp);
            tile.PopClock = -PopDelay;
            _punch = 0f;
            RefreshAll();
            Bought?.Invoke(good.Id);
        }

        private void SpawnCoins(Image from, string icon, int amount, Vector3 target)
        {
            if (amount <= 0) return;
            var count = Mathf.Clamp(amount / 25 + CoinsMin, CoinsMin, CoinsMax);
            var origin = _fx.InverseTransformPoint(from.rectTransform.position);
            for (var i = 0; i < count; i++)
            {
                var image = UiKit.Picture("Coin", _fx, Icons.Get(icon), Mid, Mid, origin, Vector2.one * CoinPx);
                image.raycastTarget = false;
                _coins.Add(new Coin { Image = image, From = origin, To = target, Start = Time.unscaledTime + i * CoinStagger });
            }
        }

        private void Reject()
        {
            _shakeClock = 0f;
            _flashClock = 0f;
            _game.Audio?.Play(Cue.UiClose);
        }

        private void EndHint()
        {
            _hintStage = 0;
            _hint.gameObject.SetActive(false);
            _ledger.MarkTip(CosmeticCatalog.ShopTipKind);
        }

        // ---------- Quadro a quadro ----------

        private InputFrame ReadFrame() => _game.Input != null ? _game.Input.Frame : default;

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            ReadPad(dt);
            _previews?.Tick(dt);
            UpdateBalance(dt);
            UpdateAvatar(dt);
            UpdateTiles(dt);
            UpdateList(dt);
            UpdateCoins();
            UpdateShake(dt);
            UpdateHint();
        }

        private void ReadPad(float dt)
        {
            var f = ReadFrame();
            var jump = f.JumpPressed && !_jumpWas;
            var back = f.InteractPressed && !_backWas;
            var prev = f.ItemPrevPressed && !_prevWas;
            var next = f.ItemNextPressed && !_nextWas;
            _jumpWas = f.JumpPressed; _backWas = f.InteractPressed; _prevWas = f.ItemPrevPressed; _nextWas = f.ItemNextPressed;
            if (Mathf.Abs(f.Look.x) > 0.15f)
            {
                _yaw -= f.Look.x * StickDegPerSec * dt;
                _spinAt = Time.unscaledTime + SpinResumeSeconds;
            }
            if (_ledger == null || Time.unscaledTime < _lockUntil) return;
            if (back) { Close(); return; }
            if (prev || next)
            {
                var i = Array.IndexOf(Slots, _tab) + (next ? 1 : -1);
                _game.Audio?.Play(Cue.UiTap);
                SelectTab(Slots[(i + Slots.Length) % Slots.Length]);
                return;
            }
            Step(f.Move);
            if (jump) Act();
        }

        // Uma casa por empurrão: o eixo só arma de novo quando volta perto do meio.
        private void Step(Vector2 move)
        {
            var dx = 0; var dy = 0;
            if (Mathf.Abs(move.x) < AxisRelease) _armX = true;
            else if (_armX && Mathf.Abs(move.x) >= AxisPush) { _armX = false; dx = move.x > 0f ? 1 : -1; }
            if (Mathf.Abs(move.y) < AxisRelease) _armY = true;
            else if (_armY && Mathf.Abs(move.y) >= AxisPush) { _armY = false; dy = move.y > 0f ? -1 : 1; }
            if ((dx == 0 && dy == 0) || _tiles.Count == 0) return;
            if (_focus < 0) { Focus(0); return; }
            var col = Mathf.Clamp(_focus % _cols + dx, 0, _cols - 1);
            var row = _focus / _cols + dy;
            var lastRow = (_tiles.Count - 1) / _cols;
            row = Mathf.Clamp(row, 0, lastRow);
            Focus(Mathf.Min(row * _cols + col, _tiles.Count - 1));
        }

        // Botão A: compra o que está em foco; se já é da criança, veste ou tira.
        private void Act()
        {
            var item = FocusedItem;
            if (item == null) { if (_tiles.Count > 0) Focus(0); return; }
            if (_ledger.Owns(item.Id)) PressEquip(); else PressBuy();
        }

        private void UpdateBalance(float dt)
        {
            _shownNuts = Mathf.MoveTowards(_shownNuts, _ledger != null ? _ledger.Nuts : 0, _nutRate * dt);
            _shownGears = Mathf.MoveTowards(_shownGears, _ledger != null ? _ledger.Gears : 0, _gearRate * dt);
            _nutText.text = Mathf.RoundToInt(_shownNuts).ToString();
            _gearText.text = Mathf.RoundToInt(_shownGears).ToString();
        }

        private void UpdateAvatar(float dt)
        {
            if (_avatarRoot == null) return;
            if (Time.unscaledTime >= _spinAt) _yaw += AutoSpinDegPerSec * dt;
            _avatarRoot.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _punch = Mathf.Min(1f, _punch + dt / AvatarPunchSeconds);
            _avatarRoot.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(_punch * Mathf.PI) * (1f - _punch));
            PreviewShot.Render(_avatarCamera, _avatarTexture, PreviewShot.OutlinePx(_avatarTexture.height));
        }

        private void UpdateTiles(float dt)
        {
            var pulse = 1f + NewPulseAmount * Mathf.Sin(Time.unscaledTime * NewPulseHz * Mathf.PI * 2f);
            foreach (var t in _tiles)
            {
                if (t.New != null && t.New.gameObject.activeSelf)
                {
                    t.New.rectTransform.localScale = Vector3.one * pulse;
                    t.New.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 12f * Mathf.Sin(Time.unscaledTime * NewPulseHz * Mathf.PI));
                }
                if (t.PopClock >= PopSeconds) continue;
                var before = t.PopClock;
                t.PopClock += dt;
                if (before < 0f && t.PopClock >= 0f) _game.Audio?.Play(Cue.Chime);
                var k = t.PopClock < 0f ? 0f : MenuKit.BackOut(t.PopClock / PopSeconds);
                t.Badge.rectTransform.localScale = Vector3.one * (t.PopClock >= PopSeconds ? 1f : k);
                t.Photo.rectTransform.localScale = Vector3.one * (t.PopClock < 0f || t.PopClock >= PopSeconds ? 1f : 1f + 0.18f * Mathf.Sin(t.PopClock / PopSeconds * Mathf.PI));
            }
        }

        private void UpdateCoins()
        {
            for (var i = _coins.Count - 1; i >= 0; i--)
            {
                var c = _coins[i];
                var k = (Time.unscaledTime - c.Start) / CoinSeconds;
                if (k >= 1f) { UiKit.Kill(c.Image.gameObject); _coins.RemoveAt(i); continue; }
                c.Image.enabled = k >= 0f;
                var e = Mathf.Clamp01(k);
                var smooth = e * e * (3f - 2f * e);
                var pos = Vector2.Lerp(c.From, c.To, smooth) + Vector2.up * (Mathf.Sin(e * Mathf.PI) * CoinLiftPx);
                c.Image.rectTransform.anchoredPosition = pos;
                c.Image.rectTransform.localScale = Vector3.one * (1f - 0.4f * e);
            }
        }

        // Sem dinheiro: o botão e o quadrinho balançam de leve e o que falta pisca.
        private void UpdateShake(float dt)
        {
            if (_shakeClock < ShakeSeconds && _focus >= 0 && _focus < _tiles.Count)
            {
                _shakeClock += dt;
                var decay = Mathf.Clamp01(1f - _shakeClock / ShakeSeconds);
                var dx = Mathf.Sin(_shakeClock * ShakeHz * Mathf.PI * 2f) * ShakePx * decay;
                _tiles[_focus].Root.anchoredPosition = _tiles[_focus].Home + new Vector2(dx, 0f);
                _buy.rectTransform.anchoredPosition = new Vector2(dx, 0f);
                if (_shakeClock >= ShakeSeconds)
                {
                    _tiles[_focus].Root.anchoredPosition = _tiles[_focus].Home;
                    _buy.rectTransform.anchoredPosition = Vector2.zero;
                }
            }
            if (_flashClock < FlashSeconds)
            {
                _flashClock += dt;
                _buyContent.gameObject.SetActive(_flashClock >= FlashSeconds || Mathf.Sin(_flashClock * FlashHz * Mathf.PI * 2f) > -0.2f);
            }
        }

        // Primeira visita: o dedo aponta o item mais barato e depois o botão de comprar.
        private void UpdateHint()
        {
            if (_hint == null) return;
            var tile = _hintStage > 0 && _ledger != null ? HintTile() : null;
            var on = tile != null && (_hintStage == 1 || (_buy.gameObject.activeSelf && Focused != null));
            _hint.gameObject.SetActive(on);
            if (!on) return;
            var target = _hintStage == 1 ? tile.Back.rectTransform : _buy.rectTransform;
            // No item o dedo toca o meio; no botão ele aponta a quina de cima, longe do número.
            var spot = _hintStage == 1 ? target.rect.center + new Vector2(0f, target.rect.height * 0.3f) : new Vector2(target.rect.xMax - target.rect.width * 0.1f, target.rect.yMax);
            var point = (Vector2)_fx.InverseTransformPoint(target.TransformPoint(spot));
            var bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * HintBobHz * Mathf.PI)) * HintBobPx;
            _hint.rectTransform.anchoredPosition = point + new Vector2(HintPx * 0.15f, -HintPx * 0.35f - bob);
            _hint.transform.SetAsLastSibling();
        }
    }
}
