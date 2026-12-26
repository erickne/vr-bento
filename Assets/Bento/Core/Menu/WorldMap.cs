using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>Mapa dos mundos, sem texto: nós em zigue-zague (terminado, atual, fechado) ligados por uma trilha.</summary>
    public sealed class WorldMap : MonoBehaviour
    {
        private const float NodePx = 210f;
        private const float RingPx = 275f;
        /// <summary>Largura útil do canvas num iPad 4:3 (altura de referência 1080).</summary>
        /// <summary>Do nó da ponta até a borda da tela: folga para o anel, a beirada e o dedo.</summary>
        private const float EdgeMarginPx = 190f;
        private const float MaxSpacingPx = 430f;
        private const float ZigzagPx = 120f;
        private const float TrailDotPx = 16f;
        private const int TrailDots = 4;
        private const float NumberDownPx = 165f;
        private const float BackPx = MenuKit.OrbPx;
        private const int StarCount = 30;
        private const int StarSeed = 19;
        /// <summary>O nó atual pulsa de escala 1 até 1 + PulseAmount, PulseHz vezes por segundo.</summary>
        private const float PulseAmount = 0.12f;
        private const float PulseHz = 1.2f;
        private const float ShakePx = 10f;
        private const float ShakeSeconds = 0.25f;
        /// <summary>O eixo precisa passar daqui para andar e voltar abaixo de AxisRelease para andar de novo.</summary>
        private const float AxisPush = 0.5f;
        private const float AxisRelease = 0.3f;

        private static readonly Color Green = MenuKit.Green;
        private static readonly Color Yellow = MenuKit.Yellow;
        private static readonly Color Grey = new Color(0.55f, 0.57f, 0.65f);
        private static readonly Color DarkGrey = new Color(0.3f, 0.32f, 0.4f);
        private static readonly Color SecretYellow = new Color(0.93f, 0.84f, 0.5f);
        private const float SecretPx = 140f;

        private GameContext _game;
        private Canvas _canvas;
        private GameObject _eventSystem;
        private RectTransform _nodes;
        private RectTransform _safe;
        private RectTransform _planets;
        private string[] _themes = new string[0];
        private string[] _levels = new string[0];
        private bool[] _isOpen = new bool[0];
        private Button[] _buttons = new Button[0];
        private RectTransform[] _rects = new RectTransform[0];
        private Image[] _rings = new Image[0];
        private Vector2[] _basePos = new Vector2[0];
        private float[] _shake = new float[0];
        private int _current = -1;
        private int _pages = 1;
        private bool _canNext;
        private int _numberOffset;
        private readonly List<Image> _pageDots = new List<Image>();
        private const float PageDotPx = 26f;
        private const float ArrowPx = 140f;
        private bool _axisArmed = true;
        private bool _jumpWasDown, _interactWasDown;
        private bool _axisArmedY = true;
        /// <summary>Botão fora da trilha (os de cima ou a porta) escolhido no joystick; null = uma fase.</summary>
        private Button _extra;

        /// <summary>Evento com o id do nível tocado ou escolhido (só níveis abertos).</summary>
        public event Action<string> LevelChosen;
        /// <summary>A criança pediu para voltar.</summary>
        public event Action BackRequested;
        /// <summary>A criança pediu o mundo anterior (-1) ou o próximo (+1).</summary>
        public event Action<int> PageRequested;
        /// <summary>Setas de trocar de mundo (somem quando não há para onde ir).</summary>
        public Button PrevButton { get; private set; }
        public Button NextButton { get; private set; }
        /// <summary>Mundo mostrado agora, a partir de zero.</summary>
        public int Page { get; private set; }
        /// <summary>A criança tocou no botão do álbum dos bichos.</summary>
        public event Action AlbumRequested;
        /// <summary>A criança tocou no botão do guarda-roupa.</summary>
        public event Action WardrobeRequested;
        /// <summary>A criança tocou no botão da nave (a base).</summary>
        public event Action HubRequested;
        /// <summary>A criança tocou no botão de jogar a dois.</summary>
        public event Action FriendsRequested;
        /// <summary>A criança tocou na porta da fase escondida (só aparece depois de achada).</summary>
        public event Action SecretRequested;
        /// <summary>Botão da fase escondida: uma porta amarela, sem número, no canto de baixo.</summary>
        public Button SecretButton { get; private set; }
        /// <summary>Botão de jogar a dois (dois robôs), ao lado da nave.</summary>
        public Button FriendsButton { get; private set; }
        /// <summary>Botão da nave, ao lado do guarda-roupa.</summary>
        public Button HubButton { get; private set; }
        /// <summary>Botão do guarda-roupa (ao lado do álbum).</summary>
        public Button WardrobeButton { get; private set; }
        /// <summary>O botão do álbum (canto de cima, à direita).</summary>
        public Button AlbumButton { get; private set; }
        /// <summary>Botão de voltar (para testes).</summary>
        public Button BackButton { get; private set; }
        /// <summary>Verdadeiro com o mapa visível.</summary>
        /// <summary>Verdadeiro quando uma tela por cima (álbum, guarda-roupa) é quem ouve o joystick.</summary>
        public System.Func<bool> Blocked { get; set; }
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;
        /// <summary>Posição (na lista de níveis) do nó selecionado; -1 sem nós.</summary>
        public int Selected { get; private set; } = -1;

        /// <summary>Onde na tela (0..1) está a bolinha da fase, para o círculo da troca fechar nela. Meio da tela se não achar.</summary>
        public Vector2 NodeViewport(string levelId)
        {
            var i = System.Array.IndexOf(_levels, levelId);
            return i >= 0 && i < _rects.Length ? TransitionFocus.OfRect(_rects[i]) : TransitionFocus.Center;
        }

        /// <summary>Ids dos níveis abertos, na ordem da lista.</summary>
        public string[] Open
        {
            get
            {
                var list = new List<string>();
                for (var i = 0; i < _levels.Length; i++)
                    if (_isOpen[i]) list.Add(_levels[i]);
                return list.ToArray();
            }
        }

        /// <summary>Cria o mapa, escondido, como filho de parent.</summary>
        public static WorldMap Create(GameContext game, Transform parent)
        {
            var canvas = UiKit.OverlayCanvas("WorldMap", parent, 140, true);
            var map = canvas.gameObject.AddComponent<WorldMap>();
            map.Init(game, canvas);
            return map;
        }

        /// <summary>Botão do nó index (para testes); null se não existe.</summary>
        public Button NodeButton(int index) => index >= 0 && index < _buttons.Length ? _buttons[index] : null;

        /// <summary>Desenha os nós de levels e mostra o mapa. current nulo vale o primeiro não terminado.</summary>
        public void Show(string[] levels, string[] completed, string current)
        {
            levels = levels ?? new string[0];
            completed = completed ?? new string[0];
            Rebuild(levels, completed, current);
            _canvas.gameObject.SetActive(true);
            // Um botão que já estava apertado antes de abrir não vale como toque novo.
            var frame = ReadFrame();
            _jumpWasDown = frame.JumpPressed;
            _interactWasDown = frame.InteractPressed;
            _axisArmed = Mathf.Abs(frame.Move.x) < AxisRelease;
            _axisArmedY = Mathf.Abs(frame.Move.y) < AxisRelease;
            FocusExtra(null);
        }

        /// <summary>
        /// Diz qual mundo está na tela: page de pages, se dá para ir ao próximo, e quantas fases vêm antes
        /// (para os números continuarem de um mundo para o outro). Chame antes de Show.
        /// </summary>
        public void SetPaging(int page, int pages, bool canNext, int numberOffset)
        {
            Page = page;
            _pages = Mathf.Max(1, pages);
            _canNext = canNext && page + 1 < _pages;
            _numberOffset = numberOffset;
            PrevButton.gameObject.SetActive(page > 0);
            NextButton.gameObject.SetActive(_canNext);
            for (var i = 0; i < _pageDots.Count; i++) UiKit.Kill(_pageDots[i].gameObject);
            _pageDots.Clear();
            if (_pages < 2) return;
            var c = new Vector2(0.5f, 0.5f);
            for (var i = 0; i < _pages; i++)
            {
                var size = i == page ? PageDotPx * 1.6f : PageDotPx;
                var dot = UiKit.Picture("PageDot", transform, Icons.Get("circle"), new Vector2(0.5f, 0f), c,
                    new Vector2((i - (_pages - 1) / 2f) * PageDotPx * 2.4f, 90f), new Vector2(size, size));
                dot.color = i == page ? Yellow : new Color(1f, 1f, 1f, 0.45f);
                _pageDots.Add(dot);
            }
        }

        /// <summary>Mostra (found) ou esconde a porta da fase escondida; done troca o fundo para o verde de fase feita.</summary>
        public void SetSecret(bool found, bool done)
        {
            SecretButton.gameObject.SetActive(found);
            SecretButton.targetGraphic.color = done ? Green : SecretYellow;
        }

        /// <summary>
        /// Diz o bioma de cada fase do mundo mostrado (o id do tema de cada uma, na ordem). O fundo ganha um planeta por bioma,
        /// com as cores do tema. Chame antes de Show; sem chamar, os planetas ficam com cores neutras.
        /// </summary>
        public void SetWorld(string[] themes)
        {
            _themes = themes ?? new string[0];
            BuildPlanets();
        }

        /// <summary>Esconde o mapa.</summary>
        public void Hide() => _canvas.gameObject.SetActive(false);

        private void Init(GameContext game, Canvas canvas)
        {
            _game = game;
            _canvas = canvas;
            _eventSystem = MenuKit.EnsureEventSystem(transform);

            MenuKit.NightSky(transform, StarSeed, StarCount * 2);
            _planets = MenuKit.Stretch("Planets", transform);
            BuildPlanets();
            _safe = MenuKit.SafeArea("Safe", transform);
            BuildBack();
            BuildAlbum();
            PrevButton = BuildArrow("PrevButton", 0f, 180f, -1);
            NextButton = BuildArrow("NextButton", 1f, 0f, 1);
            PrevButton.gameObject.SetActive(false);
            NextButton.gameObject.SetActive(false);
            canvas.gameObject.SetActive(false);
        }

        // Planetas de desenho no fundo: um por bioma do mundo (cores do tema), o maior com anel; sem temas, três neutros.
        private static readonly (Vector2 at, float size, bool ring)[] PlanetSlots =
        {
            (new Vector2(0.36f, 0.93f), 330f, true), (new Vector2(0.95f, 0.17f), 290f, false), (new Vector2(0.62f, 0.97f), 170f, false),
            (new Vector2(0.04f, 0.3f), 200f, false), (new Vector2(0.7f, 0.6f), 120f, false),
        };

        private void BuildPlanets()
        {
            if (_planets == null) return;
            for (var i = _planets.childCount - 1; i >= 0; i--) UiKit.Kill(_planets.GetChild(i).gameObject);
            var seen = new List<string>();
            foreach (var theme in _themes)
                if (!string.IsNullOrEmpty(theme) && !seen.Contains(theme)) seen.Add(theme);
            var colors = new List<(Color body, Color ring)>();
            foreach (var theme in seen)
            {
                var look = ThemeRegistry.Get(theme.ToLowerInvariant()).Look;
                colors.Add((Color.Lerp(look.Top, Color.white, 0.12f), Color.Lerp(look.Sky, Color.white, 0.35f)));
            }
            if (colors.Count == 0) colors.Add((MenuKit.Green, MenuKit.Yellow));
            // Poucos biomes: os planetas que sobram repetem as cores deles, mais escuras, como luas.
            var count = Mathf.Max(3, Mathf.Min(PlanetSlots.Length, colors.Count + 2));
            for (var i = 0; i < count; i++)
            {
                var pair = colors[i % colors.Count];
                var body = i < colors.Count ? pair.body : Color.Lerp(pair.body, MenuKit.Ink, 0.35f);
                var slot = PlanetSlots[i];
                MenuKit.Planet("Planet" + i, _planets, slot.at, slot.size, body, slot.ring, pair.ring);
            }
        }

        private void BuildBack()
        {
            BackButton = MenuKit.BackButton("BackButton", _safe);
            BackButton.onClick.AddListener(() => { Sfx(Cue.UiClose); BackRequested?.Invoke(); });
        }

        private Button TopButton(string name, int slot, string icon, Color face, Color? ink = null)
        {
            var at = new Vector2(-MenuKit.MarginPx - BackPx * 0.5f - slot * (BackPx + MenuKit.GapPx), -MenuKit.MarginPx - BackPx * 0.5f);
            return MenuKit.OrbButton(name, _safe, new Vector2(1f, 1f), at, BackPx, face, icon, 0f, ink);
        }

        private void BuildAlbum()
        {
            var brown = new Color(0.55f, 0.3f, 0.12f);
            AlbumButton = TopButton("AlbumButton", 0, "paw-mono", MenuKit.White, brown);
            AlbumButton.onClick.AddListener(() => { Sfx(Cue.UiOpen); AlbumRequested?.Invoke(); });

            WardrobeButton = TopButton("WardrobeButton", 1, "hanger", MenuKit.White);
            WardrobeButton.onClick.AddListener(() => WardrobeRequested?.Invoke());

            HubButton = TopButton("HubButton", 2, "ship", MenuKit.White);
            HubButton.onClick.AddListener(() => { Sfx(Cue.UiTap); HubRequested?.Invoke(); });

            FriendsButton = TopButton("FriendsButton", 3, "friends", MenuKit.White);
            FriendsButton.onClick.AddListener(() => { Sfx(Cue.UiOpen); FriendsRequested?.Invoke(); });

            // Fase escondida: só o desenho de uma porta, no canto de baixo à esquerda; nasce escondida.
            var secret = MenuKit.Orb("SecretButton", _safe, new Vector2(0f, 0f),
                new Vector2(MenuKit.MarginPx + SecretPx * 0.5f, MenuKit.MarginPx + SecretPx * 0.5f), SecretPx, SecretYellow, "door");
            SecretButton = secret.gameObject.AddComponent<Button>();
            SecretButton.targetGraphic = secret;
            SecretButton.transition = Selectable.Transition.None;
            SecretButton.onClick.AddListener(() => { Sfx(Cue.UiOpen); SecretRequested?.Invoke(); });
            secret.gameObject.SetActive(false);
        }

        // Setas de trocar de mundo: nos cantos de baixo, longe dos nós (que usam a largura toda).
        private Button BuildArrow(string name, float anchorX, float turn, int delta)
        {
            var dir = anchorX < 0.5f ? 1f : -1f;
            var at = new Vector2(dir * (MenuKit.MarginPx + ArrowPx * 0.5f), MenuKit.MarginPx + ArrowPx * 0.5f);
            if (delta < 0) at.x += SecretPx + MenuKit.GapPx;   // a porta escondida mora no mesmo canto
            var button = MenuKit.OrbButton(name, _safe, new Vector2(anchorX, 0f), at, ArrowPx, MenuKit.Yellow, "play", turn, MenuKit.Ink);
            button.onClick.AddListener(() => { Sfx(Cue.UiTap); PageRequested?.Invoke(delta); });
            return button;
        }

        private void Rebuild(string[] levels, string[] completed, string current)
        {
            if (_nodes != null)
            {
                // Sai da hierarquia na hora para não sobrar nó antigo até o fim do quadro.
                _nodes.SetParent(null, false);
                UiKit.Kill(_nodes.gameObject);
            }
            _nodes = MenuKit.Stretch("Nodes", transform);

            var n = levels.Length;
            _levels = (string[])levels.Clone();
            _isOpen = new bool[n];
            _buttons = new Button[n];
            _rects = new RectTransform[n];
            _rings = new Image[n];
            _basePos = new Vector2[n];
            _shake = new float[n];

            var done = new bool[n];
            var firstOpen = -1;
            for (var i = 0; i < n; i++)
            {
                done[i] = Array.IndexOf(completed, levels[i]) >= 0;
                if (!done[i] && firstOpen < 0) firstOpen = i;
            }
            _current = n == 0 ? -1 : Array.IndexOf(levels, current);
            if (_current < 0) _current = firstOpen >= 0 ? firstOpen : n - 1;
            for (var i = 0; i < n; i++) _isOpen[i] = done[i] || i == firstOpen || i == _current;
            Selected = _current;

            var spacing = n > 1 ? Mathf.Min(MaxSpacingPx, (MenuKit.CanvasSize().x - 2f * EdgeMarginPx) / (n - 1)) : 0f;
            for (var i = 0; i < n; i++)
                _basePos[i] = new Vector2((i - (n - 1) / 2f) * spacing, i % 2 == 0 ? ZigzagPx : -ZigzagPx);

            BuildTrail(n);
            for (var i = 0; i < n; i++) BuildNode(i, done[i]);
            RefreshRings();
        }

        private void BuildTrail(int n)
        {
            var c = new Vector2(0.5f, 0.5f);
            for (var i = 0; i + 1 < n; i++)
                for (var d = 1; d <= TrailDots; d++)
                {
                    var p = Vector2.Lerp(_basePos[i], _basePos[i + 1], d / (TrailDots + 1f));
                    var dot = UiKit.Picture("Trail", _nodes, Icons.Get("circle"), c, c, p, new Vector2(TrailDotPx, TrailDotPx));
                    dot.color = new Color(1f, 1f, 1f, 0.85f);
                }
        }

        private void BuildNode(int i, bool done)
        {
            var c = new Vector2(0.5f, 0.5f);
            var face = UiKit.Picture("Node" + i, _nodes, Icons.Get("circle"), c, c, _basePos[i], new Vector2(NodePx, NodePx));
            face.raycastTarget = true;
            _rects[i] = face.rectTransform;

            var ring = UiKit.Picture("Ring", face.transform, Icons.Get("ring"), c, c, Vector2.zero, new Vector2(RingPx, RingPx));
            ring.color = Color.white;
            _rings[i] = ring;

            if (done)
            {
                face.color = Green;
                UiKit.Picture("Icon", face.transform, Icons.Get("star"), c, c, Vector2.zero, new Vector2(NodePx * 0.62f, NodePx * 0.62f));
            }
            else if (_isOpen[i])
            {
                face.color = Yellow;
                var icon = UiKit.Picture("Icon", face.transform, Icons.Get("play"), c, c, Vector2.zero,
                    new Vector2(NodePx * 0.5f, NodePx * 0.5f));
                icon.color = new Color(0.55f, 0.3f, 0.05f);
            }
            else
            {
                face.color = Grey;
                BuildPadlock(face.transform);
            }

            UiKit.Label("Number", face.transform, c, c, new Vector2(0f, -NumberDownPx), new Vector2(120f, 80f),
                TextAnchor.MiddleCenter).text = (_numberOffset + i + 1).ToString();

            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var index = i;
            button.onClick.AddListener(() => Choose(index));
            _buttons[i] = button;
        }

        /// <summary>Cadeado: argola em cima e corpo arredondado na frente.</summary>
        private static void BuildPadlock(Transform parent)
        {
            var c = new Vector2(0.5f, 0.5f);
            var shackle = UiKit.Picture("Shackle", parent, Icons.Get("ring"), c, c, new Vector2(0f, 20f), new Vector2(54f, 54f));
            shackle.color = DarkGrey;
            UiKit.Panel("Body", parent, DarkGrey, c, c, new Vector2(0f, -10f), new Vector2(70f, 52f));
        }

        private void Choose(int index)
        {
            if (index < 0 || index >= _levels.Length) return;
            if (_isOpen[index]) { Sfx(Cue.UiTap); LevelChosen?.Invoke(_levels[index]); }
            else { Sfx(Cue.Tick); _shake[index] = ShakeSeconds; }   // cadeado: tique e balança
        }

        private void RefreshRings()
        {
            for (var i = 0; i < _rings.Length; i++) _rings[i].enabled = _extra == null && i == Selected;
        }

        // Os botões de cima, da esquerda para a direita.
        private Button[] TopRow() => new[] { FriendsButton, HubButton, WardrobeButton, AlbumButton };

        private void FocusExtra(Button button)
        {
            if (_extra != null) _extra.transform.localScale = Vector3.one;
            _extra = button;
            RefreshRings();
        }

        // Cima: botões do alto. Baixo: a porta escondida (se achada). O sentido contrário volta para as fases.
        private void MoveVertical(bool up)
        {
            var onDoor = _extra != null && _extra == SecretButton;
            var onTop = _extra != null && !onDoor;
            if (up ? onDoor : onTop) FocusExtra(null);
            else if (up && _extra == null) FocusExtra(AlbumButton);
            else if (!up && _extra == null && SecretButton.gameObject.activeSelf) FocusExtra(SecretButton);
            else return;
            Sfx(Cue.UiTap);
        }

        private void MoveExtra(int step)
        {
            var row = TopRow();
            var next = Array.IndexOf(row, _extra) + step;
            if (_extra == SecretButton || next < 0 || next >= row.Length) return;
            FocusExtra(row[next]);
            Sfx(Cue.UiTap);
        }

        private void MoveSelection(int step)
        {
            var at = Selected;
            var next = at + step;
            while (next >= 0 && next < _levels.Length && !_isOpen[next]) next += step;
            if (next < 0 || next >= _levels.Length)
            {
                // Passou da ponta: troca de mundo, se houver para onde ir.
                if (step < 0 && Page > 0) PageRequested?.Invoke(-1);
                else if (step > 0 && _canNext) PageRequested?.Invoke(1);
                return;
            }
            Selected = next;
            Sfx(Cue.UiTap);
            RefreshRings();
        }

        // Som de botão do mapa (o mapa pode existir sem partida em testes: aí fica calado).
        private void Sfx(string cue) => _game?.Audio?.Play(cue);

        private InputFrame ReadFrame() => _game.Input != null ? _game.Input.Frame : default;

        private void Update()
        {
            Animate();

            var frame = ReadFrame();
            var jump = frame.JumpPressed && !_jumpWasDown;
            var interact = frame.InteractPressed && !_interactWasDown;
            _jumpWasDown = frame.JumpPressed;
            _interactWasDown = frame.InteractPressed;
            // Álbum ou guarda-roupa por cima: o botão que age lá não pode também escolher fase aqui.
            if (Blocked != null && Blocked()) return;

            // Uma troca por empurrão: só rearma quando o eixo volta perto do meio.
            var x = frame.Move.x;
            if (Mathf.Abs(x) < AxisRelease) _axisArmed = true;
            else if (_axisArmed && Mathf.Abs(x) >= AxisPush)
            {
                _axisArmed = false;
                if (_extra != null) MoveExtra(x > 0f ? 1 : -1);
                else MoveSelection(x > 0f ? 1 : -1);
            }

            var y = frame.Move.y;
            if (Mathf.Abs(y) < AxisRelease) _axisArmedY = true;
            else if (_axisArmedY && Mathf.Abs(y) >= AxisPush && Mathf.Abs(y) > Mathf.Abs(x))
            {
                _axisArmedY = false;
                MoveVertical(y > 0f);
            }

            if (_extra != null)
            {
                if (interact) FocusExtra(null);
                else if (jump) _extra.onClick.Invoke();
            }
            else if (interact) BackRequested?.Invoke();
            else if (jump && Selected >= 0) Choose(Selected);
        }

        private void Animate()
        {
            for (var i = 0; i < _rects.Length; i++)
            {
                var scale = 1f;
                if (i == _current) scale += PulseAmount * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * PulseHz * Time.unscaledTime));
                _rects[i].localScale = new Vector3(scale, scale, 1f);

                var dx = 0f;
                if (_shake[i] > 0f)
                {
                    _shake[i] = Mathf.Max(0f, _shake[i] - Time.unscaledDeltaTime);
                    dx = ShakePx * Mathf.Sin(2f * Mathf.PI * 2f * (1f - _shake[i] / ShakeSeconds));
                }
                _rects[i].anchoredPosition = _basePos[i] + new Vector2(dx, 0f);
            }
            if (_extra != null)
                _extra.transform.localScale = Vector3.one * (1f + PulseAmount * (1f + Mathf.Sin(2f * Mathf.PI * PulseHz * Time.unscaledTime)));
        }

        private void OnDestroy()
        {
            if (_eventSystem != null) Destroy(_eventSystem);
        }
    }
}
