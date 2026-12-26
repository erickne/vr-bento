using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Bento.App
{
    /// <summary>Sala de personalização em tela cheia: o boneco no meio, abas de slot e a grade de itens (achados, faltando, em uso).</summary>
    public sealed class WardrobeScreen : MonoBehaviour
    {
        private const int SortingOrder = 150;
        private const float ReferenceHeightPx = 1080f;
        // A tela tem 1080 px de altura e de 1440 (iPad 4:3) a 2340 px (21:9) de largura: o miolo (abas, boneco, grade) é medido por Layout().
        private const float TabPx = 112f;
        private const float TabGapPx = 18f;
        private const float TabsTopY = 330f;
        private const float TilePx = 170f;
        private const float TileGapPx = 22f;
        private const int MinColumns = 3;
        private const int MaxColumns = 6;
        private const float ClusterGapMinPx = 36f;
        private const float ClusterGapMaxPx = 240f;
        private const int GridRows = 4;
        private const float GridCenterY = -60f;
        private const float ArrowPx = 110f;
        private const float ArrowY = -480f;
        private const float ArrowSpreadX = 210f;
        private const float BorderPx = 14f;
        private const float CursorScale = 1.1f;
        // Placa do item bloqueado: onde conseguir
        private const float WhereWidthPx = 106f;
        private const float WhereHeightPx = 52f;
        private const float WhereIconPx = 36f;
        private const int WhereFontPx = 36;
        // Contadores por mundo: duas fileiras (5 e 4) no alto
        private const int CountersPerRow = 5;
        private const float CounterWidthPx = 150f;
        private const float CounterRowPx = 70f;
        private const float CountersTopPx = 28f;
        private const float CounterIconPx = 56f;
        private const int CounterFontPx = 44;
        private const float PlatePadPx = 22f;
        private const float StickThreshold = 0.6f;
        // Prateleira dos itens de uso (cartão 105), embaixo do boneco: até duas fileiras de seis.
        private const float ShelfChipPx = 58f;
        private const float ShelfGapPx = 8f;
        private const int ShelfPerRow = 6;
        private const float ShelfTopY = -396f;
        // Retrato do boneco
        private const int AvatarMaxTexW = 768;           // texels: teto do retrato grande (o tamanho certo vem da tela)
        private const int AvatarMaxTexH = 1152;
        private const float AvatarPanelW = 467f;         // 2:3, como a textura
        private const float AvatarPanelH = 700f;
        private const float AvatarCenterY = -25f;
        private const float AvatarOrthoSize = 0.85f;
        private const float AvatarFocusY = 0.62f;
        private const float AvatarSpinDegPerSec = 25f;
        // Retratos dos itens
        private const int ItemMinTexels = 128;          // texels: o tamanho certo é o do quadro na tela, entre estes dois
        private const int ItemMaxTexels = 320;
        private const float PhotoY = -500f;              // longe do nível
        private const float PhotoOrthoSize = 0.55f;
        private const float PhotoDistanceM = 3f;
        private const float PhotoYawDegrees = 35f;
        private const int RoundSize = 64;
        private const int RoundBorder = 24;

        private static readonly Color TileOwned = new Color(1f, 0.96f, 0.84f);
        private static readonly Color TileMissing = new Color(0.36f, 0.4f, 0.5f);
        private static readonly Color Gold = new Color(1f, 0.78f, 0.15f);
        private static readonly Color TabIdle = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color Ink = new Color(0.1f, 0.12f, 0.3f);

        private static Sprite _round;
        private static Font _font;

        private Canvas _canvas;
        private RectTransform _content;
        private RectTransform _grid;
        private Wardrobe _wardrobe;
        private IInput _input;
        private PlayerAvatar _avatar;
        private Transform _avatarRoot;
        private Camera _avatarCamera;
        private RenderTexture _avatarTexture;
        private readonly List<Button> _tiles = new List<Button>();
        private readonly List<string> _tileIds = new List<string>();
        private readonly List<Image> _borders = new List<Image>();
        private readonly List<RenderTexture> _textures = new List<RenderTexture>();
        private readonly List<Image> _tabs = new List<Image>();
        private readonly List<Text> _counters = new List<Text>();
        private readonly List<string> _counterWorlds = new List<string>();
        // Medidas do miolo, escolhidas por Layout() conforme a largura da tela.
        private int _columns = MinColumns;
        private float _tabsX = -600f, _avatarX = -250f, _gridX = 370f, _countersX = 80f;
        private RectTransform _safe;
        private int _page;
        private int _cursor;
        private int _stickX;
        private int _stickY;

        /// <summary>Botão redondo de voltar, no canto superior esquerdo.</summary>
        public Button BackButton { get; private set; }
        /// <summary>Disparado ao apertar voltar.</summary>
        public event Action BackRequested;
        /// <summary>Verdadeiro com a sala visível.</summary>
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;
        /// <summary>Os quadrinhos do slot escolhido (um por item do slot), para os testes.</summary>
        public IReadOnlyList<Button> Tiles => _tiles;
        /// <summary>O slot escolhido agora.</summary>
        public string SelectedSlot { get; private set; } = CosmeticSlot.Head;
        /// <summary>Página da grade mostrada agora (0 na primeira).</summary>
        public int Page => _page;
        /// <summary>Quantas páginas a grade do slot escolhido tem.</summary>
        public int PageCount => Mathf.Max(1, (SlotItems().Count + TilesPerPage - 1) / TilesPerPage);
        /// <summary>Quantos contadores de mundo estão na tela.</summary>
        public int CounterCount => _counters.Count;
        /// <summary>O boneco que aparece no meio (para os testes).</summary>
        public PlayerAvatar Avatar => _avatar;
        /// <summary>O herói da historinha no meio da sala (null é o robô azul de sempre).</summary>
        public CharacterDef Hero { get; private set; }
        /// <summary>Os ids dos quadrinhos da página mostrada, na ordem da grade.</summary>
        public IReadOnlyList<string> TileIds => _tileIds;
        /// <summary>Os mundos dos contadores no alto, na ordem da tela.</summary>
        public IReadOnlyList<string> CounterWorlds => _counterWorlds;
        /// <summary>O cinto da partida. Com ele a sala mostra a prateleira dos itens de uso: achados acesos, os outros apagados e com cadeado.</summary>
        public ItemBelt Belt { get; set; }
        /// <summary>Os itens de uso mostrados na prateleira, na ordem do cinto (sem a bolha, que é de sempre).</summary>
        public IReadOnlyList<string> ShelfItems => _shelfItems;
        private readonly List<string> _shelfItems = new List<string>();

        /// <summary>Cria a sala, escondida, como filha de parent. input é opcional (joystick/teclado).</summary>
        public static WardrobeScreen Create(Transform parent, IInput input = null)
        {
            var canvas = UiKitCanvas(parent);
            var screen = canvas.gameObject.AddComponent<WardrobeScreen>();
            screen._input = input;
            screen.Init(canvas);
            return screen;
        }

        /// <summary>Monta a sala com o guarda-roupa dado e mostra. hero é quem a criança é na historinha (null: o robô azul).</summary>
        public void Show(Wardrobe wardrobe, CharacterDef hero = null)
        {
            _wardrobe = wardrobe;
            Hero = hero;
            Clear();
            Layout();
            _content = Stretch("Content", transform);
            BuildCounters();
            BuildTabs();
            BuildAvatar();
            BuildShelf();
            _canvas.gameObject.SetActive(true);
            SelectSlot(SelectedSlot);
        }

        /// <summary>Quantos quadrinhos cabem numa página (colunas dependem da largura da tela, 4 fileiras).</summary>
        public int TilesPerPage => _columns * GridRows;

        /// <summary>
        /// Quantas colunas a grade ganha numa tela de largura canvasWidth (px de referência): a maior quantidade (de 3 a 6) em que
        /// abas, boneco e grade ainda cabem com respiro entre eles.
        /// </summary>
        public static int ColumnsFor(float canvasWidth)
        {
            var usable = canvasWidth - 2f * MenuKit.MarginPx;
            var fixedPx = TabPx + AvatarPanelW + 2f * ClusterGapMinPx;
            var columns = Mathf.FloorToInt((usable - fixedPx + TileGapPx) / (TilePx + TileGapPx));
            return Mathf.Clamp(columns, MinColumns, MaxColumns);
        }

        // Reparte a largura da tela entre abas, boneco e grade: o respiro que sobra vai igual para os dois vãos e o conjunto fica centrado.
        private void Layout()
        {
            var canvasW = MenuKit.CanvasSize().x;
            _columns = ColumnsFor(canvasW);
            var gridW = _columns * TilePx + (_columns - 1) * TileGapPx;
            var content = TabPx + AvatarPanelW + gridW;
            var free = canvasW - 2f * MenuKit.MarginPx - content;
            var gap = Mathf.Clamp(free / 2f, ClusterGapMinPx, ClusterGapMaxPx);
            var start = -(content + 2f * gap) / 2f;
            _tabsX = start + TabPx / 2f;
            _avatarX = start + TabPx + gap + AvatarPanelW / 2f;
            _gridX = start + TabPx + gap + AvatarPanelW + gap + gridW / 2f;
            _countersX = (_avatarX - AvatarPanelW / 2f + _gridX + gridW / 2f) / 2f;
        }

        /// <summary>Esconde a sala e solta os retratos.</summary>
        public void Hide()
        {
            _canvas.gameObject.SetActive(false);
            Clear();
        }

        /// <summary>Escolhe a aba do slot e refaz a grade.</summary>
        public void SelectSlot(string slot)
        {
            if (Array.IndexOf(CosmeticSlot.All, slot) < 0) return;
            SelectedSlot = slot;
            _cursor = 0;
            _page = 0;
            if (_wardrobe == null || _content == null) return;
            for (var i = 0; i < _tabs.Count; i++)
                _tabs[i].color = CosmeticSlot.All[i] == slot ? Gold : TabIdle;
            BuildGrid();
        }

        /// <summary>Vira a página da grade (delta = +1 ou -1), dando a volta no fim.</summary>
        public void FlipPage(int delta)
        {
            var n = PageCount;
            _page = ((_page + delta) % n + n) % n;
            _cursor = 0;
            if (_wardrobe != null && _content != null) BuildGrid();
        }

        private void OnDestroy() => Clear();

        // Os itens do slot escolhido na historinha do guarda-roupa (antes de abrir, os da nave do Bipe).
        private List<Cosmetic> SlotItems() => _wardrobe != null ? _wardrobe.ForSlot(SelectedSlot) : CosmeticCatalog.ForSlot(SelectedSlot);

        // ---------- Entrada por joystick/teclado ----------

        private void Update()
        {
            if (_avatarRoot != null) _avatarRoot.Rotate(0f, AvatarSpinDegPerSec * Time.deltaTime, 0f, Space.World);
            if (_input == null || !Visible || _wardrobe == null) return;
            var f = _input.Frame;
            var x = Direction(f.Move.x);
            var y = Direction(f.Move.y);
            if (x != _stickX && x != 0 && _tiles.Count > 0) _cursor = (_cursor + x + _tiles.Count) % _tiles.Count;
            if (y != _stickY && y != 0)
            {
                var at = Array.IndexOf(CosmeticSlot.All, SelectedSlot);
                SelectSlot(CosmeticSlot.All[(at - y + CosmeticSlot.All.Length) % CosmeticSlot.All.Length]);
            }
            _stickX = x;
            _stickY = y;
            if (f.JumpPressed && _cursor < _tiles.Count) Tap(_cursor);
            if (f.InteractPressed) BackRequested?.Invoke();
            for (var i = 0; i < _tiles.Count; i++)
                _tiles[i].transform.localScale = Vector3.one * (i == _cursor && _input.Device != InputDeviceKind.Touch ? CursorScale : 1f);
        }

        private static int Direction(float v) => v > StickThreshold ? 1 : v < -StickThreshold ? -1 : 0;

        // ---------- Montagem ----------

        private void Init(Canvas canvas)
        {
            _canvas = canvas;
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }
            MenuKit.NightSky(transform, 23, 70);
            _safe = MenuKit.SafeArea("Safe", transform);
            BuildBack();
            canvas.gameObject.SetActive(false);
        }

        private static Canvas UiKitCanvas(Transform parent)
        {
            var go = new GameObject("WardrobeScreen", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, ReferenceHeightPx);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private void BuildBack()
        {
            BackButton = MenuKit.BackButton("BackButton", _safe);
            BackButton.onClick.AddListener(() => BackRequested?.Invoke());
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

        private static string SlotIcon(string slot)
        {
            switch (slot)
            {
                case CosmeticSlot.Head: return "home";
                case CosmeticSlot.Back: return "wing";
                case CosmeticSlot.Feet: return "jump";
                case CosmeticSlot.Body: return "circle";
                default: return "speed";
            }
        }

        private void BuildCounters()
        {
            _counters.Clear();
            _counterWorlds.Clear();
            var top = new Vector2(0.5f, 1f);
            // Os mundos da historinha da partida: na Viagem ao espaço são lua, marte e doces.
            var worlds = _wardrobe.Worlds;
            var n = worlds.Length;
            if (n == 0) return;
            // Uma placa só, com os contadores em colunas alinhadas: tudo numa fileira se couber, senão em duas.
            var regionW = _gridX + (_columns * TilePx + (_columns - 1) * TileGapPx) / 2f - (_avatarX - AvatarPanelW / 2f);
            var perRow = Mathf.Min(n, Mathf.Max(1, Mathf.FloorToInt((regionW - 2f * PlatePadPx) / CounterWidthPx)));
            var rows = (n + perRow - 1) / perRow;
            perRow = (n + rows - 1) / rows;
            var plateW = perRow * CounterWidthPx + 2f * PlatePadPx;
            var plateH = rows * CounterRowPx + 2f * PlatePadPx * 0.6f;
            var plate = MenuKit.Toy("Counters", _content, new Color(MenuKit.PanelDark.r, MenuKit.PanelDark.g, MenuKit.PanelDark.b, 0.85f), top, top,
                new Vector2(_countersX, -CountersTopPx + 8f), new Vector2(plateW, plateH), false);
            var topLeft = new Vector2(0f, 1f);
            for (var i = 0; i < n; i++)
            {
                var world = worlds[i];
                _counterWorlds.Add(world);
                var x = PlatePadPx + (i % perRow) * CounterWidthPx;
                var y = -PlatePadPx * 0.6f - (i / perRow) * CounterRowPx - CounterRowPx / 2f;
                var icon = Picture("World_" + world, plate.transform, Icons.Get(WorldIcon(world)), topLeft, new Vector2(0f, 0.5f),
                    new Vector2(x, y), new Vector2(CounterIconPx, CounterIconPx));
                icon.color = WorldColor(world);
                var label = Label("Count_" + world, plate.transform, topLeft, new Vector2(0f, 0.5f), new Vector2(x + CounterIconPx + 6f, y),
                    new Vector2(CounterWidthPx - CounterIconPx - 10f, CounterIconPx), CounterFontPx);
                _counters.Add(label);
            }
            RefreshCounters();
        }

        private void RefreshCounters()
        {
            for (var i = 0; i < _counters.Count; i++)
            {
                var world = _counterWorlds[i];
                _counters[i].text = _wardrobe.OwnedCount(world) + "/" + _wardrobe.TotalCount(world);
            }
        }

        private void BuildTabs()
        {
            _tabs.Clear();
            var c = new Vector2(0.5f, 0.5f);
            var pivot = new Vector2(0.5f, 1f);
            for (var i = 0; i < CosmeticSlot.All.Length; i++)
            {
                var slot = CosmeticSlot.All[i];
                var tab = MenuKit.Toy("Tab_" + slot, _content, TabIdle, c, pivot, new Vector2(_tabsX, TabsTopY - i * (TabPx + TabGapPx)), new Vector2(TabPx, TabPx), false);
                tab.raycastTarget = true;
                tab.gameObject.AddComponent<MenuPress>();
                var icon = Picture("Icon", tab.transform, Icons.Get(SlotIcon(slot)), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TabPx * 0.6f, TabPx * 0.6f));
                icon.color = Ink;
                var button = tab.gameObject.AddComponent<Button>();
                button.targetGraphic = tab;
                var s = slot;
                button.onClick.AddListener(() => SelectSlot(s));
                _tabs.Add(tab);
            }
        }

        // Itens de uso: um ícone por item do cinto. O que falta achar fica apagado e com cadeado, como as roupas.
        private void BuildShelf()
        {
            _shelfItems.Clear();
            if (Belt == null) return;
            foreach (var item in Belt.Registered)
                if (item != ItemBelt.Bubbler) _shelfItems.Add(item);
            var c = new Vector2(0.5f, 0.5f);
            for (var i = 0; i < _shelfItems.Count; i++)
            {
                var item = _shelfItems[i];
                var owned = Belt.Owns(item);
                var inRow = Mathf.Min(ShelfPerRow, _shelfItems.Count - (i / ShelfPerRow) * ShelfPerRow);
                var rowWidth = inRow * ShelfChipPx + (inRow - 1) * ShelfGapPx;
                var x = _avatarX - rowWidth / 2f + (i % ShelfPerRow) * (ShelfChipPx + ShelfGapPx) + ShelfChipPx / 2f;
                var y = ShelfTopY - (i / ShelfPerRow) * (ShelfChipPx + ShelfGapPx) - ShelfChipPx / 2f;
                var chip = Panel("Tool_" + item, _content, owned ? TileOwned : TileMissing, c, c, new Vector2(x, y), new Vector2(ShelfChipPx, ShelfChipPx));
                var icon = Picture("Icon", chip.transform, Icons.Get(Belt.IconOf(item)), c, c, Vector2.zero, Vector2.one * ShelfChipPx * 0.8f);
                if (owned) continue;
                icon.color = MissingTint;
                var corner = new Vector2(ShelfChipPx * 0.3f, -ShelfChipPx * 0.26f);
                var ring = Picture("LockRing", chip.transform, Icons.Get("ring"), c, c, corner + new Vector2(0f, 6f), new Vector2(14f, 14f));
                ring.color = Gold;
                Panel("LockBody", chip.transform, Gold, c, c, corner + new Vector2(0f, -3f), new Vector2(16f, 12f));
            }
        }

        private void BuildGrid()
        {
            ReleaseItemTextures();
            if (_grid != null)
            {
                _grid.SetParent(null, false);
                _grid.gameObject.SetActive(false);
                Destroy(_grid.gameObject);
            }
            _tiles.Clear();
            _tileIds.Clear();
            _borders.Clear();

            // Só a página atual: no máximo colunas x GridRows quadrinhos, sempre do mesmo tamanho.
            var all = SlotItems();
            var start = Mathf.Min(_page * TilesPerPage, Mathf.Max(0, all.Count - 1));
            var items = all.GetRange(start, Mathf.Min(TilesPerPage, all.Count - start));
            var columns = Mathf.Max(1, Mathf.Min(_columns, items.Count));
            var rows = Mathf.Max(1, (items.Count + columns - 1) / columns);
            var c = new Vector2(0.5f, 0.5f);
            var width = columns * TilePx + (columns - 1) * TileGapPx;
            var height = rows * TilePx + (rows - 1) * TileGapPx;
            _grid = Anchored("Grid", _content, c, c, new Vector2(_gridX, GridCenterY), new Vector2(width, height));
            BuildArrows();

            var photoCam = NewPhotoCamera();
            for (var i = 0; i < items.Count; i++)
            {
                var col = i % columns;
                var row = i / columns;
                var pos = new Vector2(-width / 2f + col * (TilePx + TileGapPx) + TilePx / 2f, height / 2f - row * (TilePx + TileGapPx) - TilePx / 2f);
                BuildTile(items[i], pos, photoCam, i);
            }
            Destroy(photoCam.gameObject);
            RefreshBorders();
        }

        private void BuildArrows()
        {
            // Setas grandes só quando o slot não cabe numa página; ficam dentro da grade para sumirem com ela.
            if (PageCount < 2) return;
            Arrow("PrevPage", -1);
            Arrow("NextPage", 1);
        }

        private Button Arrow(string name, int delta)
        {
            var y = ArrowY - GridCenterY;
            var button = MenuKit.OrbButton(name, _grid, new Vector2(0.5f, 0.5f), new Vector2(delta * ArrowSpreadX, y), ArrowPx, Gold, "play",
                delta < 0 ? 180f : 0f, Ink);
            button.onClick.AddListener(() => FlipPage(delta));
            return button;
        }

        private void BuildTile(Cosmetic item, Vector2 pos, Camera photoCam, int index)
        {
            var c = new Vector2(0.5f, 0.5f);
            var owned = _wardrobe.Owns(item.Id);
            var border = Panel("Border_" + item.Id, _grid, Gold, c, c, pos, new Vector2(TilePx + BorderPx, TilePx + BorderPx));
            _borders.Add(border);
            var tile = Panel("Tile_" + item.Id, _grid, owned ? TileOwned : TileMissing, c, c, pos, new Vector2(TilePx, TilePx));
            tile.raycastTarget = true;
            var button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = tile;
            var i = index;
            button.onClick.AddListener(() => Tap(i));
            _tiles.Add(button);
            _tileIds.Add(item.Id);

            var pic = Anchored("Portrait", tile.transform, c, c, Vector2.zero, new Vector2(TilePx * 0.82f, TilePx * 0.82f));
            if (item.Slot == CosmeticSlot.Body)
            {
                // Item só de cor: duas bolas, a cor do macacão e a do acabamento.
                var a = Picture("Main", pic, Icons.Get("circle"), c, c, new Vector2(-22f, 4f), new Vector2(84f, 84f));
                a.color = owned ? item.Main : Missing(item.Main);
                var b = Picture("Accent", pic, Icons.Get("circle"), c, c, new Vector2(32f, -18f), new Vector2(54f, 54f));
                b.color = owned ? item.Accent : Missing(item.Accent);
            }
            else
            {
                var raw = pic.gameObject.AddComponent<RawImage>();
                raw.texture = Photograph(photoCam, item);
                raw.raycastTarget = false;
                raw.color = owned ? Color.white : MissingTint;
            }
            if (owned) return;
            // Cadeado pequeno no canto: o item aparece com as cores dele, só mais apagado.
            var corner = new Vector2(TilePx * 0.32f, -TilePx * 0.3f);
            var ring = Picture("LockRing", tile.transform, Icons.Get("ring"), c, c, corner + new Vector2(0f, 12f), new Vector2(26f, 26f));
            ring.color = Gold;
            var body = Panel("LockBody", tile.transform, Gold, c, c, corner + new Vector2(0f, -5f), new Vector2(28f, 22f));
            body.raycastTarget = false;
            BuildWhere(tile.transform, item);
        }

        // Como conseguir, sem texto: o mundo (o mesmo ícone do contador) e o número da fase no mapa que esconde o item.
        private void BuildWhere(Transform tile, Cosmetic item)
        {
            var number = _wardrobe.LevelNumber(item.Id);
            if (number <= 0) return;
            var c = new Vector2(0.5f, 0.5f);
            var left = new Vector2(0f, 0.5f);
            var plate = Panel("Where", tile, MenuKit.PanelDark, c, left, new Vector2(-TilePx / 2f + 8f, -TilePx / 2f + 8f + WhereHeightPx / 2f),
                new Vector2(WhereWidthPx, WhereHeightPx));
            var icon = Picture("World", plate.transform, Icons.Get(WorldIcon(item.World)), left, left, new Vector2(8f, 0f), new Vector2(WhereIconPx, WhereIconPx));
            icon.color = WorldColor(item.World);
            Label("Level", plate.transform, left, left, new Vector2(WhereIconPx + 14f, 0f), new Vector2(WhereWidthPx - WhereIconPx - 14f, WhereHeightPx), WhereFontPx)
                .text = number.ToString();
        }

        // Item ainda não achado: mesma cor, mais apagada (antes era uma silhueta preta e a tela ficava toda escura).
        private static readonly Color MissingTint = new Color(0.62f, 0.62f, 0.68f, 0.9f);
        private static Color Missing(Color c) => new Color(c.r * MissingTint.r, c.g * MissingTint.g, c.b * MissingTint.b, MissingTint.a);

        /// <summary>Quem toca o "ta-dã" da roupa nova (o app liga ao abrir).</summary>
        public IAudio Audio { get; set; }

        private void Tap(int index)
        {
            if (_wardrobe == null || index < 0 || index >= _tileIds.Count) return;
            var id = _tileIds[index];
            if (!_wardrobe.Owns(id)) return;
            if (_wardrobe.Worn(SelectedSlot) == id) _wardrobe.Clear(SelectedSlot);
            else _wardrobe.Wear(id);
            Audio?.Play(Cue.Wardrobe);
            _wardrobe.Apply(_avatar);
            RefreshBorders();
        }

        private void RefreshBorders()
        {
            var worn = _wardrobe.Worn(SelectedSlot);
            for (var i = 0; i < _borders.Count; i++) _borders[i].enabled = _tileIds[i] == worn;
        }

        // ---------- Retratos ----------

        private void BuildAvatar()
        {
            var c = new Vector2(0.5f, 0.5f);
            // O retrato tem os pixels que aparecem na tela (antes: 512x768 esticados, sem serrilhado e com 16 bits de profundidade).
            var texW = PreviewShot.Texels(AvatarPanelW, ReferenceHeightPx, 256, AvatarMaxTexW);
            var texH = PreviewShot.Texels(AvatarPanelH, ReferenceHeightPx, 384, AvatarMaxTexH);
            _avatarTexture = PreviewShot.Create("WardrobeAvatar", texW, texH);
            var panel = Panel("AvatarPanel", _content, new Color(1f, 1f, 1f, 0.08f), c, c, new Vector2(_avatarX, AvatarCenterY), new Vector2(AvatarPanelW, AvatarPanelH));
            var raw = Anchored("Avatar", panel.transform, c, c, Vector2.zero, new Vector2(AvatarPanelW, AvatarPanelH)).gameObject.AddComponent<RawImage>();
            raw.texture = _avatarTexture;
            raw.raycastTarget = false;

            var root = new GameObject("WardrobeAvatarRoot");
            root.transform.position = new Vector3(0f, PhotoY - 20f, 0f);
            _avatarRoot = root.transform;
            _avatar = PlayerAvatar.Create(_avatarRoot);
            // O herói da historinha primeiro; as roupas vão por cima (Apply volta às cores dele).
            if (Hero != null) _avatar.SetCharacter(Hero);
            _wardrobe.Apply(_avatar);

            var camGo = new GameObject("WardrobeAvatarCamera");
            camGo.transform.SetParent(_avatarRoot.parent, false);
            _avatarCamera = camGo.AddComponent<Camera>();
            PreviewShot.Setup(_avatarCamera, AvatarOrthoSize, 0.1f, PhotoDistanceM + 2f);
            _avatarCamera.targetTexture = _avatarTexture;
            var focus = root.transform.position + new Vector3(0f, AvatarFocusY, 0f);
            camGo.transform.position = focus + new Vector3(0f, 0f, PhotoDistanceM);
            camGo.transform.rotation = Quaternion.LookRotation(focus - camGo.transform.position, Vector3.up);
        }

        private static Camera NewPhotoCamera()
        {
            var camGo = new GameObject("WardrobePhotoCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;                          // só Render()
            PreviewShot.Setup(cam, PhotoOrthoSize, 0.1f, PhotoDistanceM + 2f);
            return cam;
        }

        private RenderTexture Photograph(Camera cam, Cosmetic item)
        {
            var root = new GameObject("WardrobePhoto_" + item.Id);
            root.transform.position = new Vector3(40f, PhotoY, 0f);
            item.Build?.Invoke(root.transform);
            var focus = root.transform.position + new Vector3(0f, 0.1f, -0.1f);
            cam.transform.position = focus + Quaternion.Euler(0f, PhotoYawDegrees, 0f) * new Vector3(0f, 0f, PhotoDistanceM);
            cam.transform.rotation = Quaternion.LookRotation(focus - cam.transform.position, Vector3.up);
            var texels = PreviewShot.Texels(TilePx * 0.82f, ReferenceHeightPx, ItemMinTexels, ItemMaxTexels);
            var rt = PreviewShot.Create("WardrobeItem_" + item.Id, texels, texels);
            PreviewShot.Render(cam, rt, PreviewShot.OutlinePx(texels));
            _textures.Add(rt);
            root.SetActive(false);
            Destroy(root);
            return rt;
        }

        private void ReleaseItemTextures()
        {
            // Só os retratos: o conteúdo da sala (o fundo de céu fica fora dele e mantém a textura).
            if (_content != null)
                foreach (var raw in _content.GetComponentsInChildren<RawImage>(true))
                    if (raw.texture != _avatarTexture) raw.texture = null;
            foreach (var rt in _textures) PreviewShot.Release(rt);
            _textures.Clear();
        }

        private void Clear()
        {
            ReleaseItemTextures();
            if (_avatarCamera != null)
            {
                _avatarCamera.targetTexture = null;
                _avatarCamera.gameObject.SetActive(false);
                Destroy(_avatarCamera.gameObject);
                _avatarCamera = null;
            }
            if (_avatarRoot != null)
            {
                _avatarRoot.gameObject.SetActive(false);
                Destroy(_avatarRoot.gameObject);
                _avatarRoot = null;
                _avatar = null;
            }
            PreviewShot.Release(_avatarTexture);
            _avatarTexture = null;
            _tiles.Clear();
            _tileIds.Clear();
            _borders.Clear();
            _grid = null;
            if (_content == null) return;
            _content.SetParent(null, false);
            _content.gameObject.SetActive(false);
            Destroy(_content.gameObject);
            _content = null;
        }

        // ---------- Interface por código ----------

        private static Font Font =>
            _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        private static Sprite Round
        {
            get
            {
                if (_round != null) return _round;
                var tex = new Texture2D(RoundSize, RoundSize, TextureFormat.RGBA32, false) { name = "WardrobeRound", wrapMode = TextureWrapMode.Clamp };
                var half = RoundSize / 2f;
                var radius = RoundBorder - 2f;
                var pixels = new Color32[RoundSize * RoundSize];
                for (var y = 0; y < RoundSize; y++)
                for (var x = 0; x < RoundSize; x++)
                {
                    var dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - (half - radius), 0f);
                    var dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - (half - radius), 0f);
                    var d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    pixels[y * RoundSize + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                _round = Sprite.Create(tex, new Rect(0, 0, RoundSize, RoundSize), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(RoundBorder, RoundBorder, RoundBorder, RoundBorder));
                return _round;
            }
        }

        private static RectTransform Stretch(string name, Transform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static RectTransform Anchored(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var image = Anchored(name, parent, anchor, pivot, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static Image Panel(string name, Transform parent, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var image = Picture(name, parent, Round, anchor, pivot, position, size);
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        private static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, int fontSize)
        {
            var text = Anchored(name, parent, anchor, pivot, position, size).gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontStyle = FontStyle.Bold;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.08f, 0.05f, 0.12f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);
            return text;
        }
    }
}
