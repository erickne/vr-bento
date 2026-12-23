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
        private const float BackPx = 120f;
        private const float TabPx = 130f;
        private const float TabGapPx = 24f;
        private const float TabsX = 120f;
        private const float TabsTopPx = 260f;
        private const float TilePx = 210f;
        private const float TileGapPx = 34f;
        private const int GridColumns = 3;
        private const float GridCenterX = 540f;
        private const float GridCenterY = -80f;
        private const float BorderPx = 16f;
        private const float CursorScale = 1.1f;
        private const float CounterWidthPx = 300f;
        private const float StickThreshold = 0.6f;
        // Retrato do boneco
        private const int AvatarTexW = 512;
        private const int AvatarTexH = 768;
        private const float AvatarPanelW = 560f;
        private const float AvatarPanelH = 840f;
        private const float AvatarCenterX = -170f;
        private const float AvatarCenterY = -80f;
        private const float AvatarOrthoSize = 0.85f;
        private const float AvatarFocusY = 0.62f;
        private const float AvatarSpinDegPerSec = 25f;
        // Retratos dos itens
        private const int ItemTexels = 160;
        private const float PhotoY = -500f;              // longe do nível
        private const float PhotoOrthoSize = 0.55f;
        private const float PhotoDistanceM = 3f;
        private const float PhotoYawDegrees = 35f;
        private const int RoundSize = 64;
        private const int RoundBorder = 24;

        private static readonly Color Night = new Color(0.1f, 0.14f, 0.3f);
        private static readonly Color TileOwned = new Color(1f, 0.96f, 0.84f);
        private static readonly Color TileMissing = new Color(0.22f, 0.24f, 0.3f);
        private static readonly Color Gold = new Color(1f, 0.78f, 0.15f);
        private static readonly Color TabIdle = new Color(1f, 1f, 1f, 0.22f);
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
        /// <summary>O boneco que aparece no meio (para os testes).</summary>
        public PlayerAvatar Avatar => _avatar;

        /// <summary>Cria a sala, escondida, como filha de parent. input é opcional (joystick/teclado).</summary>
        public static WardrobeScreen Create(Transform parent, IInput input = null)
        {
            var canvas = UiKitCanvas(parent);
            var screen = canvas.gameObject.AddComponent<WardrobeScreen>();
            screen._input = input;
            screen.Init(canvas);
            return screen;
        }

        /// <summary>Monta a sala com o guarda-roupa dado e mostra.</summary>
        public void Show(Wardrobe wardrobe)
        {
            _wardrobe = wardrobe;
            Clear();
            _content = Stretch("Content", transform);
            BuildCounters();
            BuildTabs();
            BuildAvatar();
            _canvas.gameObject.SetActive(true);
            SelectSlot(SelectedSlot);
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
            if (_wardrobe == null || _content == null) return;
            for (var i = 0; i < _tabs.Count; i++)
                _tabs[i].color = CosmeticSlot.All[i] == slot ? Gold : TabIdle;
            BuildGrid();
        }

        private void OnDestroy() => Clear();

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
            var bg = Stretch("Night", transform).gameObject.AddComponent<Image>();
            bg.color = Night;
            bg.raycastTarget = true;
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
            var c = new Vector2(0.5f, 0.5f);
            var back = Picture("BackButton", transform, Icons.Get("circle"), new Vector2(0f, 1f), c,
                new Vector2(110f, -110f), new Vector2(BackPx, BackPx));
            back.color = new Color(1f, 1f, 1f, 0.35f);
            back.raycastTarget = true;
            var icon = Picture("Icon", back.transform, Icons.Get("play"), c, c, Vector2.zero, new Vector2(BackPx * 0.6f, BackPx * 0.6f));
            icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            icon.color = Ink;
            BackButton = back.gameObject.AddComponent<Button>();
            BackButton.targetGraphic = back;
            BackButton.onClick.AddListener(() => BackRequested?.Invoke());
        }

        private static string WorldIcon(string world)
        {
            switch (world)
            {
                case CosmeticWorld.Forest: return "nut";
                case CosmeticWorld.Cave: return "gear";
                case CosmeticWorld.Lake: return "bubble";
                default: return "star";
            }
        }

        private static Color WorldColor(string world)
        {
            switch (world)
            {
                case CosmeticWorld.Forest: return new Color(0.4f, 0.85f, 0.4f);
                case CosmeticWorld.Cave: return new Color(0.7f, 0.7f, 0.78f);
                case CosmeticWorld.Lake: return new Color(0.35f, 0.75f, 1f);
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
            var top = new Vector2(0.5f, 1f);
            var n = CosmeticWorld.All.Length;
            for (var i = 0; i < n; i++)
            {
                var world = CosmeticWorld.All[i];
                var x = (i - (n - 1) / 2f) * CounterWidthPx + 120f;
                var icon = Picture("World_" + world, _content, Icons.Get(WorldIcon(world)), top, new Vector2(0.5f, 1f), new Vector2(x - 90f, -40f), new Vector2(90f, 90f));
                icon.color = WorldColor(world);
                var label = Label("Count_" + world, _content, top, new Vector2(0f, 1f), new Vector2(x - 35f, -42f), new Vector2(200f, 90f), 64);
                _counters.Add(label);
            }
            RefreshCounters();
        }

        private void RefreshCounters()
        {
            for (var i = 0; i < _counters.Count; i++)
            {
                var world = CosmeticWorld.All[i];
                _counters[i].text = _wardrobe.OwnedCount(world) + "/" + _wardrobe.TotalCount(world);
            }
        }

        private void BuildTabs()
        {
            _tabs.Clear();
            var tl = new Vector2(0f, 1f);
            for (var i = 0; i < CosmeticSlot.All.Length; i++)
            {
                var slot = CosmeticSlot.All[i];
                var tab = Panel("Tab_" + slot, _content, TabIdle, tl, tl, new Vector2(TabsX - TabPx / 2f + 40f, -TabsTopPx - i * (TabPx + TabGapPx)), new Vector2(TabPx, TabPx));
                tab.raycastTarget = true;
                var icon = Picture("Icon", tab.transform, Icons.Get(SlotIcon(slot)), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TabPx * 0.6f, TabPx * 0.6f));
                icon.color = Ink;
                var button = tab.gameObject.AddComponent<Button>();
                button.targetGraphic = tab;
                var s = slot;
                button.onClick.AddListener(() => SelectSlot(s));
                _tabs.Add(tab);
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

            var items = CosmeticCatalog.ForSlot(SelectedSlot);
            var columns = Mathf.Min(GridColumns, items.Count);
            var rows = (items.Count + columns - 1) / columns;
            var c = new Vector2(0.5f, 0.5f);
            var width = columns * TilePx + (columns - 1) * TileGapPx;
            var height = rows * TilePx + (rows - 1) * TileGapPx;
            _grid = Anchored("Grid", _content, c, c, new Vector2(GridCenterX, GridCenterY), new Vector2(width, height));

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
                var dark = owned ? 1f : 0.2f;
                var a = Picture("Main", pic, Icons.Get("circle"), c, c, new Vector2(-30f, 0f), new Vector2(110f, 110f));
                a.color = owned ? item.Main : Color.black;
                var b = Picture("Accent", pic, Icons.Get("circle"), c, c, new Vector2(40f, -20f), new Vector2(70f, 70f));
                b.color = owned ? item.Accent : new Color(0f, 0f, 0f, dark);
            }
            else
            {
                var raw = pic.gameObject.AddComponent<RawImage>();
                raw.texture = Photograph(photoCam, item);
                raw.raycastTarget = false;
                raw.color = owned ? Color.white : new Color(0f, 0f, 0f, 0.7f);
            }
            if (owned) return;
            // Cadeado: corpo e argola.
            var ring = Picture("LockRing", tile.transform, Icons.Get("ring"), c, c, new Vector2(0f, 28f), new Vector2(64f, 64f));
            ring.color = Gold;
            var body = Panel("LockBody", tile.transform, Gold, c, c, new Vector2(0f, -14f), new Vector2(64f, 50f));
            body.raycastTarget = false;
        }

        private void Tap(int index)
        {
            if (_wardrobe == null || index < 0 || index >= _tileIds.Count) return;
            var id = _tileIds[index];
            if (!_wardrobe.Owns(id)) return;
            if (_wardrobe.Worn(SelectedSlot) == id) _wardrobe.Clear(SelectedSlot);
            else _wardrobe.Wear(id);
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
            _avatarTexture = new RenderTexture(AvatarTexW, AvatarTexH, 16, RenderTextureFormat.ARGB32) { name = "WardrobeAvatar" };
            _avatarTexture.Create();
            var panel = Panel("AvatarPanel", _content, new Color(1f, 1f, 1f, 0.08f), c, c, new Vector2(AvatarCenterX, AvatarCenterY), new Vector2(AvatarPanelW, AvatarPanelH));
            var raw = Anchored("Avatar", panel.transform, c, c, Vector2.zero, new Vector2(AvatarPanelW, AvatarPanelH)).gameObject.AddComponent<RawImage>();
            raw.texture = _avatarTexture;
            raw.raycastTarget = false;

            var root = new GameObject("WardrobeAvatarRoot");
            root.transform.position = new Vector3(0f, PhotoY - 20f, 0f);
            _avatarRoot = root.transform;
            _avatar = PlayerAvatar.Create(_avatarRoot);
            _wardrobe.Apply(_avatar);

            var camGo = new GameObject("WardrobeAvatarCamera");
            camGo.transform.SetParent(_avatarRoot.parent, false);
            _avatarCamera = camGo.AddComponent<Camera>();
            _avatarCamera.orthographic = true;
            _avatarCamera.orthographicSize = AvatarOrthoSize;
            _avatarCamera.clearFlags = CameraClearFlags.SolidColor;
            _avatarCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _avatarCamera.nearClipPlane = 0.1f;
            _avatarCamera.farClipPlane = PhotoDistanceM + 2f;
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
            cam.orthographic = true;
            cam.orthographicSize = PhotoOrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = PhotoDistanceM + 2f;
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
            var rt = new RenderTexture(ItemTexels, ItemTexels, 16, RenderTextureFormat.ARGB32) { name = "WardrobeItem_" + item.Id };
            rt.Create();
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            _textures.Add(rt);
            root.SetActive(false);
            Destroy(root);
            return rt;
        }

        private void ReleaseItemTextures()
        {
            foreach (var raw in GetComponentsInChildren<RawImage>(true))
                if (raw.texture != _avatarTexture) raw.texture = null;
            foreach (var rt in _textures)
            {
                if (rt == null) continue;
                rt.Release();
                Destroy(rt);
            }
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
            if (_avatarTexture != null)
            {
                _avatarTexture.Release();
                Destroy(_avatarTexture);
                _avatarTexture = null;
            }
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
