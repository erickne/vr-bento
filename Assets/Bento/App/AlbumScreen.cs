using System;
using System.Collections.Generic;
using Bento.Core;
using Bento.Mechanics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Bento.App
{
    /// <summary>Álbum dos bichos em tela cheia: um quadrinho por espécie, colorido se já capturada, silhueta se falta.</summary>
    public sealed class AlbumScreen : MonoBehaviour
    {
        private const int SortingOrder = 150;            // acima do mapa (140)
        private const float MaxScale = 1.35f;           // quanto os quadrinhos podem crescer em tela larga
        private const float TilePx = 260f;
        private const float GapPx = 36f;
        /// <summary>Entradas do álbum que são vilões começam assim ("villain:deer").</summary>
        public const string VillainPrefix = "villain:";
        private const float PortraitPx = 224f;
        private const float BadgePx = 84f;
        private const float HeaderTopPx = 40f;           // distância do topo ao cabeçalho
        private const float HeaderHeightPx = 150f;
        private const float BottomMarginPx = 56f;
        private const float ReferenceHeightPx = 1080f;
        // Retrato
        private const int PortraitMinTexels = 160;      // texels: o tamanho certo é o do quadro na tela, entre estes dois
        private const int PortraitMaxTexels = 384;
        private const float PhotoY = -500f;              // longe do nível
        private const float PhotoSpacingM = 4f;          // afastamento entre bichos na linha de fotos
        private const float PhotoOrthoSize = 0.5f;       // meia-altura vista pela câmera, em metros
        private const float PhotoCenterY = 0.4f;         // altura do centro do bicho
        private const float PhotoDistanceM = 3f;
        private const float SilhouetteAlpha = 0.55f;
        private const int RoundSize = 64;
        private const int RoundBorder = 24;

        private static readonly Color Night = new Color(0.1f, 0.14f, 0.3f);
        private static readonly Color TileDone = new Color(1f, 0.96f, 0.84f);
        private static readonly Color TileMissing = new Color(0.22f, 0.24f, 0.3f);
        private static readonly Color Gold = new Color(1f, 0.78f, 0.15f);
        private static readonly Color BadgeInk = new Color(0.35f, 0.2f, 0.02f);

        private static Sprite _round;
        private static Font _font;

        private IInput _input;
        private bool _padWasDown = true;
        private Canvas _canvas;
        private RectTransform _content;
        private RectTransform _safe;
        private readonly List<RawImage> _portraits = new List<RawImage>();
        private readonly List<RenderTexture> _textures = new List<RenderTexture>();
        private readonly List<string> _species = new List<string>();
        private readonly HashSet<string> _done = new HashSet<string>();

        /// <summary>Botão redondo de voltar, no canto superior esquerdo.</summary>
        public Button BackButton { get; private set; }
        /// <summary>Disparado ao apertar o botão de voltar.</summary>
        public event Action BackRequested;

        /// <summary>Verdadeiro com o álbum visível.</summary>
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;
        /// <summary>Quantos quadrinhos há agora.</summary>
        public int TileCount => _species.Count;
        /// <summary>Quantos quadrinhos são de espécie já capturada.</summary>
        public int CapturedTiles => _done.Count;
        /// <summary>Retratos (um RawImage por quadrinho), para os testes.</summary>
        public IReadOnlyList<RawImage> Portraits => _portraits;

        /// <summary>Verdadeiro se a espécie tem quadrinho e já foi capturada.</summary>
        public bool IsCaptured(string species) => species != null && _done.Contains(species);

        /// <summary>Cria o álbum, escondido, como filho de parent.</summary>
        public static AlbumScreen Create(Transform parent, IInput input = null)
        {
            var go = new GameObject("AlbumScreen", typeof(RectTransform));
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
            var album = go.AddComponent<AlbumScreen>();
            album._input = input;
            album.Init(canvas);
            return album;
        }

        /// <summary>Monta a grade de espécies (captured: espécie → quantas vezes) e mostra o álbum.</summary>
        public void Show(string[] species, IReadOnlyDictionary<string, int> captured)
        {
            species = species ?? new string[0];
            Clear();
            _content = Stretch("Content", transform);

            for (var i = 0; i < species.Length; i++)
            {
                _species.Add(species[i]);
                if (Count(captured, species[i]) > 0) _done.Add(species[i]);
            }
            BuildHeader();
            var photos = Photograph(species);
            BuildGrid(species, captured, photos);
            _padWasDown = true;   // o botão que abriu o álbum não o fecha de volta
            _canvas.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_input == null) return;
            // O álbum só tem "voltar": A (confirma) e B (volta) fecham os dois. Só a descida do botão conta.
            var f = _input.Frame;
            var down = f.JumpPressed || f.InteractPressed;
            var pressed = down && !_padWasDown;
            _padWasDown = down;
            if (pressed) BackRequested?.Invoke();
        }

        /// <summary>Esconde o álbum e solta os retratos.</summary>
        public void Hide()
        {
            _canvas.gameObject.SetActive(false);
            ReleaseTextures();
        }

        private void OnDestroy() => ReleaseTextures();

        // ---------- Montagem ----------

        private void Init(Canvas canvas)
        {
            _canvas = canvas;
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }
            MenuKit.NightSky(transform, 11, 70);
            _safe = MenuKit.SafeArea("Safe", transform);
            BuildBack();
            canvas.gameObject.SetActive(false);
        }

        private void BuildBack()
        {
            BackButton = MenuKit.BackButton("BackButton", _safe);
            BackButton.onClick.AddListener(() => BackRequested?.Invoke());
        }

        private void BuildHeader()
        {
            // Placa de contagem no topo: pata dourada e quantos bichos já vieram.
            var top = new Vector2(0.5f, 1f);
            var plate = MenuKit.Toy("Progress", _content, MenuKit.PanelDark, top, top, new Vector2(0f, -HeaderTopPx), new Vector2(460f, 120f), false);
            var paw = Picture("Paw", plate.transform, Icons.Get("paw-mono"), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(80f, 0f), new Vector2(84f, 84f));
            paw.color = Gold;
            var label = Label("Count", plate.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-10f, 0f), new Vector2(300f, 100f), 80);
            label.text = _done.Count + " / " + _species.Count;
            MenuKit.Pop(plate.gameObject);
        }

        private void BuildGrid(string[] species, IReadOnlyDictionary<string, int> captured, RenderTexture[] photos)
        {
            var n = species.Length;
            if (n == 0) return;
            var canvas = MenuKit.CanvasSize();
            var availW = canvas.x - 2f * MenuKit.MarginPx;
            var availH = ReferenceHeightPx - HeaderTopPx - HeaderHeightPx - BottomMarginPx;
            // Escolhe a quantidade de colunas que deixa os quadrinhos maiores: tela larga usa mais colunas, tela alta usa mais linhas.
            var columns = ColumnsFor(n, availW, availH, out var scale);
            var rows = (n + columns - 1) / columns;
            var width = columns * TilePx + (columns - 1) * GapPx;
            var height = rows * TilePx + (rows - 1) * GapPx;

            var c = new Vector2(0.5f, 0.5f);
            var grid = Anchored("Grid", _content, c, c, new Vector2(0f, -(HeaderTopPx + HeaderHeightPx - BottomMarginPx) / 2f),
                new Vector2(width, height));
            grid.localScale = new Vector3(scale, scale, 1f);

            for (var i = 0; i < n; i++)
            {
                var col = i % columns;
                var row = i / columns;
                // A última linha, se incompleta, também fica centralizada.
                var inRow = Mathf.Min(columns, n - row * columns);
                var rowWidth = inRow * TilePx + (inRow - 1) * GapPx;
                var x = -rowWidth / 2f + col * (TilePx + GapPx) + TilePx / 2f;
                var py = height / 2f - row * (TilePx + GapPx) - TilePx / 2f;
                BuildTile(grid, species[i], Count(captured, species[i]), photos[i], new Vector2(x, py), i);
            }
        }

        /// <summary>Quantas colunas deixam os quadrinhos maiores numa área availW x availH (px de referência); scale sai com o aumento (até MaxScale).</summary>
        public static int ColumnsFor(int n, float availW, float availH, out float scale)
        {
            var best = 1;
            scale = 0f;
            for (var columns = 1; columns <= n; columns++)
            {
                var rows = (n + columns - 1) / columns;
                var w = columns * TilePx + (columns - 1) * GapPx;
                var h = rows * TilePx + (rows - 1) * GapPx;
                var fit = Mathf.Min(MaxScale, Mathf.Min(availW / w, availH / h));
                if (fit > scale + 0.001f) { scale = fit; best = columns; }
            }
            return best;
        }

        private void BuildTile(Transform parent, string species, int count, RenderTexture photo, Vector2 position, int index)
        {
            var c = new Vector2(0.5f, 0.5f);
            var done = count > 0;
            var tile = MenuKit.Toy("Tile_" + species, parent, done ? TileDone : TileMissing, c, c, position, new Vector2(TilePx, TilePx), false);
            MenuKit.Pop(tile.gameObject, 0.04f * index);

            var raw = Anchored("Portrait", tile.transform, c, c, Vector2.zero, new Vector2(PortraitPx, PortraitPx))
                .gameObject.AddComponent<RawImage>();
            raw.texture = photo;
            raw.raycastTarget = false;
            raw.color = done ? Color.white : new Color(0f, 0f, 0f, SilhouetteAlpha);
            _portraits.Add(raw);

            if (!done) return;
            var br = new Vector2(1f, 0f);
            var badge = Picture("Badge", tile.transform, Icons.Get("circle"), br, br, new Vector2(-8f, 8f), new Vector2(BadgePx, BadgePx));
            badge.color = Gold;
            var number = Label("Count", badge.transform, c, c, Vector2.zero, new Vector2(BadgePx, BadgePx), 52);
            number.text = count.ToString();
            number.alignment = TextAnchor.MiddleCenter;
            number.color = BadgeInk;
            number.GetComponent<Outline>().enabled = false;
        }

        // ---------- Retratos ----------

        private RenderTexture[] Photograph(string[] species)
        {
            var photos = new RenderTexture[species.Length];
            if (species.Length == 0) return photos;
            var camGo = new GameObject("AlbumPhotoCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;                          // só Render(), nunca desenha sozinha
            PreviewShot.Setup(cam, PhotoOrthoSize, 0.1f, PhotoDistanceM + 2f);
            var texels = PreviewShot.Texels(PortraitPx, ReferenceHeightPx, PortraitMinTexels, PortraitMaxTexels);

            for (var i = 0; i < species.Length; i++)
            {
                var root = new GameObject("AlbumPhoto_" + species[i]);
                root.transform.position = new Vector3(i * PhotoSpacingM, PhotoY, 0f);
                // O bicho olha para +Z; a câmera fica à frente e um pouco de lado, para mostrar o rosto de três quartos.
                if (species[i].StartsWith(VillainPrefix))
                {
                    // Vilão capturado: mesmo retrato, encolhido para caber no quadro dos bichos.
                    var villain = VillainLook.Build(root.transform, species[i].Substring(VillainPrefix.Length));
                    root.transform.localScale = Vector3.one * (2f * PhotoCenterY / Mathf.Max(0.5f, villain.HeightM));
                }
                else CreatureLook.Build(root.transform, species[i], ColorFor(species[i]));
                var focus = root.transform.position + new Vector3(0f, PhotoCenterY, 0f);
                camGo.transform.position = focus + Quaternion.Euler(0f, 25f, 0f) * new Vector3(0f, 0f, PhotoDistanceM);
                camGo.transform.rotation = Quaternion.LookRotation(focus - camGo.transform.position, Vector3.up);

                var rt = PreviewShot.Create("AlbumPortrait_" + species[i], texels, texels);
                PreviewShot.Render(cam, rt, PreviewShot.OutlinePx(texels));
                photos[i] = rt;
                _textures.Add(rt);

                root.SetActive(false);                    // sai da cena já; o Destroy só vale no fim do quadro
                Destroy(root);
            }
            Destroy(camGo);
            return photos;
        }

        private static Color ColorFor(string species)
        {
            switch (species)
            {
                case "fox": return new Color(0.95f, 0.5f, 0.12f);
                case "bunny": return new Color(0.96f, 0.96f, 0.96f);
                case "bird": return new Color(0.25f, 0.55f, 0.95f);
                case "frog": return new Color(0.3f, 0.75f, 0.3f);
                default: return new Color(0.8f, 0.6f, 0.9f);
            }
        }

        private void ReleaseTextures()
        {
            for (var i = 0; i < _portraits.Count; i++)
                if (_portraits[i] != null) _portraits[i].texture = null;
            for (var i = 0; i < _textures.Count; i++)
            {
                if (_textures[i] == null) continue;
                _textures[i].Release();
                Destroy(_textures[i]);
            }
            _textures.Clear();
        }

        private void Clear()
        {
            ReleaseTextures();
            _portraits.Clear();
            _species.Clear();
            _done.Clear();
            if (_content == null) return;
            // Sai da hierarquia na hora para não sobrar quadrinho velho até o fim do quadro.
            _content.SetParent(null, false);
            _content.gameObject.SetActive(false);
            Destroy(_content.gameObject);
            _content = null;
        }

        private static int Count(IReadOnlyDictionary<string, int> captured, string species)
        {
            if (captured == null || species == null) return 0;
            return captured.TryGetValue(species, out var n) ? n : 0;
        }

        // ---------- Interface por código ----------

        private static Font Font =>
            _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>Retângulo arredondado branco, para usar como Sliced.</summary>
        private static Sprite Round
        {
            get
            {
                if (_round != null) return _round;
                var tex = new Texture2D(RoundSize, RoundSize, TextureFormat.RGBA32, false) { name = "AlbumRound", wrapMode = TextureWrapMode.Clamp };
                var half = RoundSize / 2f;
                var radius = RoundBorder - 2f;
                var pixels = new Color32[RoundSize * RoundSize];
                for (var y = 0; y < RoundSize; y++)
                for (var x = 0; x < RoundSize; x++)
                {
                    // Distância ao retângulo arredondado; 1 px de suavização na borda.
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
