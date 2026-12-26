using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// A lojinha da tela inicial (sem texto): abas de ícone, quadrinhos com o item girando em 3D, o robô provando o item
    /// e o botão grande de comprar. Só usa porcas e engrenagens do perfil; a conta de verdade mora em <see cref="ShopLedger"/>.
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
        private const float WideAspect = 1.8f;                // acima disto (celular): 5 colunas x 3 linhas; abaixo (tablet): 3 x 2 com páginas
        private const int WideCols = 5, WideRows = 3, NarrowCols = 3, NarrowRows = 2;
        private const float ArrowPx = 110f, ArrowSpreadPx = 170f;
        private const float InfoHeight = 0.3f, InfoWidth = 0.9f, PriceTextFill = 0.75f;   // o preço no pé do quadrinho (frações do lado)
        private const float NewPulseHz = 1.2f, NewPulseAmount = 0.14f;
        private const int TileMinTexels = 128, TileMaxTexels = 288;
        private const int AvatarMaxTexW = 576, AvatarMaxTexH = 704;
        private const float AvatarOrtho = 0.78f, AvatarFocusY = 0.64f, AvatarDistanceM = 3f, AvatarY = -580f;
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

        private static readonly string[] Slots =
            { CosmeticSlot.Head, CosmeticSlot.Back, CosmeticSlot.Feet, CosmeticSlot.Body, CosmeticSlot.Trail };
        private static readonly Color Affordable = new Color(0.36f, 0.55f, 1f);
        private static readonly Color Tight = new Color(0.55f, 0.6f, 0.86f);   // sem dinheiro: ainda claro, quem avisa é o cadeado e o preço vermelho
        private static readonly Color Gold = new Color(1f, 0.78f, 0.15f);
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        private sealed class Tile
        {
            public ShopGood Good;
            public RectTransform Root;
            public Image Ring, Back, Badge, BadgeGlyph, InfoBack, New;
            public RawImage Photo;
            public RectTransform Info;
            public Vector2 Home;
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
        private int _cols = WideCols, _rows = WideRows, _focus = -1, _page, _pages = 1;
        private readonly Dictionary<string, Estilo.Btn> _tabs = new Dictionary<string, Estilo.Btn>();
        private Button _backButton;
        private Text _nutText, _gearText;
        private Image _nutIcon, _gearIcon, _buy;
        private Button _prevPage, _nextPage;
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
        /// <summary>O item em foco, ou null.</summary>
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
        /// <summary>A página aberta da aba (0 é a primeira).</summary>
        public int Page => _page;
        /// <summary>Quantas páginas a aba tem.</summary>
        public int PageCount => _pages;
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

        /// <summary>Abre a lojinha do perfil e da historinha dados.</summary>
        public void Show(int slot, string story)
        {
            _ledger?.Dispose();
            _slot = slot;
            _story = string.IsNullOrEmpty(story) ? StoryCatalog.Default : story;
            _ledger = new ShopLedger(_store, slot, _story);
            _canvas.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            EnsureAvatar();
            _avatar.SetCharacter(CharacterRoster.ForSlot(_story, slot));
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
            _page = 0;
            foreach (var pair in _tabs)
            {
                var on = pair.Key == slot;
                pair.Value.Back.color = on ? Estilo.Accent : Estilo.Lighter(Estilo.Surface, 0.25f);
                pair.Value.SetFocus(on);
            }
            BuildGrid();
            _focus = -1;
            if (_hintStage == 0) Focus(0, false);
            else { RefreshActions(); RefreshAvatar(); }
        }

        /// <summary>Vira a página da aba (delta de -1 ou 1); o primeiro quadrinho da nova página fica em foco.</summary>
        public void FlipPage(int delta)
        {
            if (_ledger == null) return;
            var page = Mathf.Clamp(_page + delta, 0, _pages - 1);
            if (page == _page) return;
            _game.Audio?.Play(Cue.UiTap);
            ShowPage(page, delta < 0 ? int.MaxValue : 0);
        }

        /// <summary>Abre a aba e a página do item e põe o item em foco (para testes e atalhos).</summary>
        public void FocusGood(string id)
        {
            var good = CosmeticCatalog.FindGood(id);
            if (good == null || _ledger == null) return;
            if (_tab != good.Slot) SelectTab(good.Slot);
            var at = CosmeticCatalog.GoodsForSlot(_tab).IndexOf(good);
            if (at < 0) return;
            var per = _cols * _rows;
            if (at / per != _page) ShowPage(at / per, at % per);
            else Focus(at % per, false);
        }

        private void ShowPage(int page, int focus)
        {
            _page = page;
            BuildGrid();
            _focus = -1;
            Focus(Mathf.Min(focus, _tiles.Count - 1), false);
        }

        /// <summary>Põe o quadrinho em foco: o robô prova o item e os botões mostram o que dá para fazer.</summary>
        public void Focus(int index, bool sound = true)
        {
            if (index < 0 || index >= _tiles.Count) return;
            _focus = index;
            if (_hintStage == 1) _hintStage = 2;
            if (sound) _game.Audio?.Play(Cue.UiTap);
            foreach (var t in _tiles) t.Ring.gameObject.SetActive(t == _tiles[index]);
            if (sound && !_ledger.TipSeen(TriedKind(_tiles[index].Good))) { _ledger.MarkTip(TriedKind(_tiles[index].Good)); RefreshTile(_tiles[index]); }
            RefreshActions();
            RefreshAvatar();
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
            var good = Focused;
            if (good == null || _ledger == null || Time.unscaledTime < _lockUntil || !_ledger.Owns(good.Id)) return;
            _ledger.ToggleWear(good.Id);
            _game.Audio?.Play(Cue.Wardrobe);
            _punch = 0f;
            RefreshAll();
        }

        /// <summary>Fecha a lojinha e avisa quem abriu.</summary>
        public void Close()
        {
            if (!Visible) return;
            _game.Audio?.Play(Cue.UiClose);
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
            _grid = Region("Grid", _safe, MenuKit.MarginPx + _leftW + GapPx, MenuKit.MarginPx, MenuKit.MarginPx, TopReservePx);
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

        private void BuildGrid()
        {
            _previews?.Clear();
            for (var i = _grid.childCount - 1; i >= 0; i--) UiKit.Kill(_grid.GetChild(i).gameObject);
            _tiles.Clear();
            _prevPage = _nextPage = null;
            var goods = CosmeticCatalog.GoodsForSlot(_tab);
            var area = _grid.rect.size;
            var canvasSize = MenuKit.CanvasSize();
            if (area.x < 100f || area.y < 100f) area = new Vector2(canvasSize.x - _leftW - 3f * MenuKit.MarginPx, 800f);
            var wide = canvasSize.x / canvasSize.y > WideAspect;
            _cols = wide ? WideCols : NarrowCols;
            _rows = wide ? WideRows : NarrowRows;
            var per = _cols * _rows;
            _pages = Mathf.Max(1, Mathf.CeilToInt(goods.Count / (float)per));
            _page = Mathf.Clamp(_page, 0, _pages - 1);
            var reserve = _pages > 1 ? ArrowPx + GapPx : 0f;      // a faixa das setas, só quando há mais de uma página
            var size = Mathf.Min((area.x - (_cols - 1) * GapPx) / _cols, (area.y - (_rows - 1) * GapPx - reserve) / _rows);
            var first = _page * per;
            var count = Mathf.Min(per, goods.Count - first);
            var rowsUsed = Mathf.Max(1, Mathf.CeilToInt(count / (float)_cols));
            if (_pages == 1) rowsUsed = Mathf.Min(rowsUsed, _rows);
            var width = _cols * size + (_cols - 1) * GapPx;
            var blockRows = _pages > 1 ? _rows : rowsUsed;       // com páginas, todas ocupam o mesmo espaço e as setas não pulam
            var x0 = (area.x - width) * 0.5f;
            var y0 = 0f;                                          // alinhada com o topo do painel do robô; as setas descem até o pé do botão de comprar
            var texels = PreviewShot.Texels(size, MenuKit.ReferenceHeightPx, TileMinTexels, TileMaxTexels);
            if (_previews == null || _previews.Texels != texels) { _previews?.Dispose(); _previews = new ShopPreviews(texels); }
            for (var i = 0; i < count; i++)
            {
                var col = i % _cols; var row = i / _cols;
                BuildTile(goods[first + i], i, new Vector2(x0 + col * (size + GapPx), y0 - row * (size + GapPx)), size);
            }
            if (_pages > 1)
            {
                var y = -(area.y - ArrowPx * 0.5f);
                var mid = x0 + width * 0.5f;
                _prevPage = PageArrow("PrevPage", -1, new Vector2(mid - ArrowSpreadPx, y));
                _nextPage = PageArrow("NextPage", 1, new Vector2(mid + ArrowSpreadPx, y));
            }
        }

        private Button PageArrow(string name, int delta, Vector2 at)
        {
            var enabled = _page + delta >= 0 && _page + delta < _pages;
            var button = MenuKit.OrbButton(name, _grid, TopLeft, at, ArrowPx, enabled ? Gold : Estilo.Lighter(Estilo.Surface, 0.2f), "play",
                delta < 0 ? 180f : 0f, Estilo.Ink);
            button.onClick.AddListener(() => FlipPage(delta));
            return button;
        }

        private void BuildTile(ShopGood good, int index, Vector2 home, float size)
        {
            var tile = new Tile { Good = good, Home = home };
            tile.Root = UiKit.Anchored("Tile_" + good.Id, _grid, TopLeft, TopLeft, home, Vector2.one * size);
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
            button.onClick.AddListener(() => Focus(at));

            tile.Photo = UiKit.Anchored("Photo", tile.Back.transform, Mid, Mid, Vector2.zero, Vector2.one * (size - 12f)).gameObject.AddComponent<RawImage>();
            tile.Photo.texture = _previews.Add(good.Item);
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
            var own = _ledger.Owns(good.Id);
            var worn = _ledger.IsWorn(good.Id);
            var can = _ledger.CanAfford(good);
            t.Back.color = worn ? Estilo.Accent : own ? Estilo.Lighter(Estilo.Good, 0.35f) : can ? Affordable : Tight;
            t.Photo.color = Color.white;
            t.InfoBack.gameObject.SetActive(!own);
            t.New.gameObject.SetActive(!own && !_ledger.TipSeen(TriedKind(good)));
            if (!own)
            {
                var h = t.Info.rect.height * PriceTextFill;
                var room = t.Back.rectTransform.rect.width * InfoWidth;
                var pad = h * 0.9f;
                var fit = Mathf.Min(1f, room / (PriceWidth(good.Nuts, good.Gears, h, !can) + pad));
                h *= fit;
                var w = PriceWidth(good.Nuts, good.Gears, h, !can);
                t.Info.sizeDelta = new Vector2(Mathf.Max(w + pad * fit, h * 2f), t.Info.sizeDelta.y);
                BuildPrice(t.Info, good.Nuts, good.Gears, h, can ? Estilo.Good : Estilo.Bad, !can ? "lock" : null);
            }
            t.Badge.gameObject.SetActive(own);
            t.Badge.color = worn ? Estilo.Accent : Estilo.Good;
            t.BadgeGlyph.sprite = Estilo.Glyph(worn ? "star" : "check");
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
            var good = Focused;
            _buy.gameObject.SetActive(good != null);
            _equip.Root.gameObject.SetActive(good != null && _ledger.Owns(good.Id));
            if (good == null) return;
            var own = _ledger.Owns(good.Id);
            var can = _ledger.CanAfford(good);
            _buyButton.interactable = !own;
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
                var worn = _ledger.IsWorn(good.Id);
                _equip.Icon.sprite = Estilo.Glyph(worn ? "star" : "hanger");
                _equip.Back.color = worn ? Estilo.Accent : Estilo.Primary;
            }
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
            _ledger.Wardrobe.Apply(_avatar, Focused?.Item);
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
            // Passando da última linha (ou da primeira), a página vira.
            if (row > lastRow && _page < _pages - 1) { FlipPage(1); return; }
            if (row < 0 && _page > 0) { FlipPage(-1); return; }
            row = Mathf.Clamp(row, 0, lastRow);
            Focus(Mathf.Min(row * _cols + col, _tiles.Count - 1));
        }

        // Botão A: compra o que está em foco; se já é da criança, veste ou tira.
        private void Act()
        {
            var good = Focused;
            if (good == null) { if (_tiles.Count > 0) Focus(0); return; }
            if (_ledger.Owns(good.Id)) PressEquip(); else PressBuy();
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
            var on = _hintStage > 0 && _ledger != null && _tiles.Count > 0 && (_hintStage == 1 || _buy.gameObject.activeSelf);
            _hint.gameObject.SetActive(on);
            if (!on) return;
            var target = _hintStage == 1 ? _tiles[0].Back.rectTransform : _buy.rectTransform;
            // No item o dedo toca o meio; no botão ele aponta a quina de cima, longe do número.
            var spot = _hintStage == 1 ? target.rect.center + new Vector2(0f, target.rect.height * 0.3f) : new Vector2(target.rect.xMax - target.rect.width * 0.1f, target.rect.yMax);
            var point = (Vector2)_fx.InverseTransformPoint(target.TransformPoint(spot));
            var bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * HintBobHz * Mathf.PI)) * HintBobPx;
            _hint.rectTransform.anchoredPosition = point + new Vector2(HintPx * 0.15f, -HintPx * 0.35f - bob);
            _hint.transform.SetAsLastSibling();
        }
    }
}
