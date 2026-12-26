using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>Primeira tela, sem texto: jogar, três perfis, botão de vista, botão do óculos e a engrenagem dos pais.</summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        private const int ProfileCount = ParentsPanel.ProfileCount;
        /// <summary>Área de toque de cada pedestal (robô e pedestal), em px da tela de referência.</summary>
        private static readonly Vector2 ProfileHitPx = new Vector2(300f, 400f);
        private static readonly Vector2 BadgePx = new Vector2(190f, 84f);
        /// <summary>Quanto o selo de estrelas fica abaixo do meio do robô.</summary>
        private const float BadgeDownPx = 110f;
        private const float PlayPx = 300f;
        private static readonly Vector2 PlayAtPx = new Vector2(400f, 150f);   // a partir do meio da tela
        /// <summary>Pulso do botão de jogar: quanto cresce e quantas vezes por segundo.</summary>
        private const float PlayPulse = 0.06f;
        private const float PlayPulseHz = 1.1f;
        /// <summary>O botão de jogar chega quicando depois do palco.</summary>
        private const float PlayPopDelay = 1.1f;
        private const float PlayPopSeconds = 0.5f;
        /// <summary>Lugar livre embaixo dos pedestais (o seletor de dificuldade de outro cartão).</summary>
        private static readonly Vector2 ExtraSlotPx = new Vector2(600f, 180f);
        private const float ExtraSlotUpPx = 102f;
        private const float GogglesWidthPx = 210f;
        private const float GogglesHeightPx = 130f;
        // Botão de vista: no canto de baixo à direita; com o óculos visível, fica à esquerda dele.
        private static readonly Vector2 ViewPx = new Vector2(170f, 130f);
        private static readonly Vector2 CornerAtPx = new Vector2(-150f, 105f);
        private const float ViewGapPx = 40f;
        // Botão da lojinha: no alto, à esquerda da engrenagem (o céu ali está livre), com as porcas e as engrenagens do perfil ao lado do desenho.
        private const float ShopOrbPx = 150f;               // mesma classe dos botões redondos do título
        private static readonly Vector2 ShopPillPx = new Vector2(250f, 130f);
        private const float ShopGearGapPx = 50f;
        private const float ShopPulse = 0.035f;
        private const float ShopPulseHz = 0.8f;
        private const float GearPx = 120f;
        /// <summary>Botão do filme da abertura (cartão 121): no canto de baixo à esquerda, para os pais mostrarem de novo.</summary>
        private const float FilmPx = 130f;
        private const float FilmStripPx = 110f;             // as bolinhas da fileira do cinema
        private const float FilmStripGapPx = 24f;
        private static readonly Color FilmFace = new Color(0.36f, 0.3f, 0.62f);
        private const float GearRingPx = 160f;
        /// <summary>Quanto tempo a engrenagem precisa ficar apertada para abrir a área dos pais.</summary>
        private const float GearHoldSeconds = 2f;
        /// <summary>O eixo precisa passar daqui para trocar de perfil e voltar abaixo de AxisRelease para trocar de novo.</summary>
        private const float AxisPush = 0.5f;
        private const float AxisRelease = 0.3f;
        /// <summary>Seletor de historinhas (só com duas ou mais): botões redondos no alto, no meio.</summary>
        private const float StoryPx = 130f;
        private const float StoryGapPx = 40f;
        private const float StoryDownPx = 110f;
        private const float StoryRingPx = 28f;

        /// <summary>Quanto dura o clarear da tela na entrada (s), depois que o primeiro quadro já apareceu parado.</summary>
        private const float FadeInSeconds = 0.35f;
        /// <summary>A cor do fundo do logo do Unity: a tela sai dele sem piscar.</summary>
        private static readonly Color FadeColor = new Color(0.12f, 0.12f, 0.125f);
        private static readonly Color Yellow = new Color(1f, 0.85f, 0.2f);
        private static readonly Color[] ProfileColors =
        {
            new Color(1f, 0.6f, 0.2f), new Color(0.3f, 0.55f, 0.95f), new Color(0.65f, 0.4f, 0.85f),
        };

        private GameContext _game;
        private ISaveStore _store;
        private Canvas _canvas;
        private ParentsPanel _parents;
        private GameObject _eventSystem;
        private TitleStage _stage;
        private RawImage _backdrop;
        // Área segura da tela: os botões de canto ficam dentro dela (entalhe e barra do iPhone/iPad).
        private RectTransform _safe;
        private readonly RectTransform[] _hit = new RectTransform[ProfileCount];
        private readonly Image[] _badge = new Image[ProfileCount];
        private readonly Image[] _star = new Image[ProfileCount];
        private readonly Text[] _count = new Text[ProfileCount];
        private readonly GameObject[] _plus = new GameObject[ProfileCount];
        private float _playTime;
        // Relógio da entrada (botão de jogar e clarear): só anda quando a tela aparece de verdade.
        private readonly IntroClock _playClock = new IntroClock();
        private Image _fade;
        private Image _gogglesBack;
        private Image _gogglesRing;
        private ViewButton _view;
        private Image _gearFill;
        private Image _shopBack, _shopRing;
        private Text _shopNuts, _shopGears;
        private bool _shopFocus, _nextWasDown;
        private bool _showGoggles = true;
        private bool _gearHeld;
        private float _gearTime;
        private bool _axisArmed = true, _yArmed = true;
        private bool _jumpWasDown, _toolWasDown;
        private StoryInfo[] _stories = Array.Empty<StoryInfo>();
        private RectTransform _storyRow;
        private Image[] _storyRing = Array.Empty<Image>();

        /// <summary>Historinha escolhida (id do story.json).</summary>
        public string Story { get; private set; } = StoryCatalog.Default;
        /// <summary>Botão de cada historinha, na ordem de SetStories; vazio com uma historinha só.</summary>
        public Button[] StoryButtons { get; private set; } = Array.Empty<Button>();
        /// <summary>A criança trocou de historinha (id novo).</summary>
        public event Action<string> StoryChanged;
        /// <summary>Perfil escolhido (0 a 2).</summary>
        public int Slot { get; private set; }
        /// <summary>Verdadeiro se a criança ligou o óculos.</summary>
        public bool Goggles { get; private set; }
        /// <summary>Vista de tela escolhida pelo perfil (Screen ou FirstPerson); o óculos ligado vale no lugar dela.</summary>
        public ViewMode View { get; private set; } = ViewMode.Screen;
        /// <summary>Botão de vista (para testes).</summary>
        public ViewButton ViewButton => _view;
        /// <summary>Verdadeiro com a tela visível.</summary>
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;
        /// <summary>Slot e modo de visão escolhidos quando a criança aperta jogar.</summary>
        public event Action<int, ViewMode> PlayRequested;
        /// <summary>A criança tocou na lojinha (o perfil e a historinha escolhidos estão em Slot e Story).</summary>
        public event Action ShopRequested;
        /// <summary>O botão do filme foi tocado: passar a abertura da historinha de novo.</summary>
        public event Action FilmRequested;
        /// <summary>Botão do filme da abertura.</summary>
        public Button FilmButton { get; private set; }
        /// <summary>Cinema (cartão 126): os filmes que o perfil já viu, como (id, ícone); com mais de um, o botão abre a fileira.</summary>
        public Func<int, string, IList<KeyValuePair<string, string>>> FilmList { get; set; }
        /// <summary>Um filme da fileira do cinema foi tocado (id do filme).</summary>
        public event Action<string> FilmChosen;
        /// <summary>A fileira do cinema está aberta.</summary>
        public bool FilmStripOpen => _filmStrip != null;
        /// <summary>Os botões da fileira do cinema (para testes), na ordem.</summary>
        public IReadOnlyList<Button> FilmStripButtons => _filmStripButtons;
        /// <summary>Mostra o botão do filme (só historinha com abertura).</summary>
        public bool ShowFilm
        {
            get => FilmButton != null && FilmButton.gameObject.activeSelf;
            set { if (FilmButton != null) FilmButton.gameObject.SetActive(value); }
        }
        /// <summary>Botão da lojinha (para testes).</summary>
        public Button ShopButton { get; private set; }
        /// <summary>Botão de jogar (para testes).</summary>
        public Button PlayButton { get; private set; }
        /// <summary>Botão do óculos (para testes).</summary>
        public Button GogglesButton { get; private set; }
        /// <summary>Botão de cada perfil (para testes).</summary>
        public Button[] ProfileButtons { get; } = new Button[ProfileCount];
        /// <summary>Área dos pais (para testes).</summary>
        public ParentsPanel Parents => _parents;
        /// <summary>Quando devolve verdadeiro, o joystick não mexe na tela (há uma explicação na frente).</summary>
        public System.Func<bool> Blocked { get; set; }
        /// <summary>Lugar livre de 420x110 px embaixo dos pedestais, para outro controle (dificuldade).</summary>
        public RectTransform ExtraSlot { get; private set; }
        /// <summary>O palco 3D de fundo (para testes).</summary>
        public TitleStage Stage => _stage;
        /// <summary>Quanto da engrenagem já encheu, de 0 a 1 (para testes).</summary>
        public float GearProgress => Mathf.Clamp01(_gearTime / GearHoldSeconds);

        /// <summary>Mostra o botão do óculos. Desligar também desliga o óculos.</summary>
        public bool ShowGoggles
        {
            get => _showGoggles;
            set
            {
                _showGoggles = value;
                GogglesButton.gameObject.SetActive(value);
                if (!value) SetGoggles(false);
                PlaceView();
            }
        }

        /// <summary>Cria a tela, visível, como filho de parent.</summary>
        public static TitleScreen Create(GameContext game, ISaveStore store, Transform parent)
        {
            var canvas = UiKit.OverlayCanvas("TitleScreen", parent, 150, true);
            var screen = canvas.gameObject.AddComponent<TitleScreen>();
            screen.Init(game, store, canvas);
            return screen;
        }

        /// <summary>Mostra a tela, liga o palco e toca a entrada.</summary>
        public void Show()
        {
            RefreshStars();
            // A vista pode ter mudado na pausa: volta a mostrar a guardada no perfil.
            View = ViewChoice.Load(_store, Slot);
            _view.Show(View);
            _canvas.gameObject.SetActive(true);
            _stage.gameObject.SetActive(true);
            _stage.PlayIntro();
            _backdrop.color = Color.clear;
            if (DebugCapture.On)
            {
                DebugCapture.Info("título na tela " + DebugCapture.CameraLine("palco", _stage.Camera) + " | " + DebugCapture.CameraLine("jogo", _game.Camera?.Camera));
                DebugCapture.BootShot("título na tela");
                DebugCapture.BootShot("título +1 s", 1f);
            }
            _playTime = 0f;
            _playClock.Restart();
            Fade(0f);
            // Um botão que já estava apertado antes de abrir não vale como toque novo.
            var frame = ReadFrame();
            _jumpWasDown = frame.JumpPressed;
            _toolWasDown = frame.SwitchToolPressed;
            _nextWasDown = frame.ItemNextPressed;
            _axisArmed = false;
            _yArmed = false;
            _shopFocus = false;
            ResetGear();
        }

        /// <summary>Esconde a tela e desliga o palco (a câmera dele para de desenhar).</summary>
        public void Hide()
        {
            CloseFilmStrip();
            _parents.Close();
            ResetGear();
            _canvas.gameObject.SetActive(false);
            _stage.gameObject.SetActive(false);
        }

        /// <summary>Relê o save: o robô de cada pedestal e as porcas do botão da lojinha (depois de comprar).</summary>
        public void Refresh() => RefreshStars();

        /// <summary>Com a lojinha por cima, o palco 3D de trás para de desenhar (e volta quando ela fecha).</summary>
        public void SetCovered(bool covered)
        {
            if (_stage != null && _canvas.gameObject.activeSelf) _stage.gameObject.SetActive(!covered);
            if (_stage != null && _backdrop != null) _backdrop.color = covered ? _stage.Backdrop : Color.clear;
        }

        /// <summary>
        /// As historinhas que a criança pode escolher. Com uma só nada muda na tela; com duas ou mais aparece
        /// uma fileira de botões (ícone e cor, sem texto) e a escolha fica no perfil.
        /// </summary>
        public void SetStories(StoryInfo[] stories)
        {
            _stories = stories ?? Array.Empty<StoryInfo>();
            if (_storyRow != null) Destroy(_storyRow.gameObject);
            _storyRow = null;
            StoryButtons = Array.Empty<Button>();
            _storyRing = Array.Empty<Image>();
            if (_stories.Length == 1) Story = _stories[0].Id;
            if (_stories.Length >= 2) BuildStories();
            FollowProfileStory();
            RefreshStars();
        }

        /// <summary>Escolhe a historinha pelo id e guarda no perfil atual (se ele existe); id fora da lista é ignorado.</summary>
        public void SelectStory(string id)
        {
            if (Array.FindIndex(_stories, s => s.Id == id) < 0 || id == Story) return;
            Story = id;
            StoryProgress.Switch(_store, Slot, id);
            HighlightStory();
            RefreshStars();
            StoryChanged?.Invoke(id);
        }

        // A historinha do perfil é a que ele jogou por último (o topo do save).
        private void FollowProfileStory()
        {
            if (_stories.Length < 2) return;
            var saved = _store != null && _store.Exists(Slot) ? _store.Load(Slot) : null;
            var id = saved != null && Array.FindIndex(_stories, s => s.Id == saved.story) >= 0 ? saved.story : _stories[0].Id;
            HighlightStory();
            if (id == Story) return;
            Story = id;
            HighlightStory();
            RefreshStars();
            StoryChanged?.Invoke(id);
        }

        private void BuildStories()
        {
            var width = _stories.Length * StoryPx + (_stories.Length - 1) * StoryGapPx;
            // No canto de cima à esquerda da área segura, longe do robô grande e dos botões do canto direito.
            _storyRow = UiKit.Anchored("Stories", _safe, new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(MenuKit.MarginPx + StoryRingPx * 0.5f, -MenuKit.MarginPx - (StoryPx + StoryRingPx) * 0.5f),
                new Vector2(width, StoryPx));
            var c = new Vector2(0.5f, 0.5f);
            StoryButtons = new Button[_stories.Length];
            _storyRing = new Image[_stories.Length];
            for (var i = 0; i < _stories.Length; i++)
            {
                var info = _stories[i];
                var x = -width * 0.5f + StoryPx * 0.5f + i * (StoryPx + StoryGapPx);
                var ring = UiKit.Picture("Story" + i, _storyRow, Icons.Get("circle"), c, c, new Vector2(x, 0f),
                    new Vector2(StoryPx + StoryRingPx, StoryPx + StoryRingPx));
                ring.color = Yellow;
                _storyRing[i] = ring;
                var back = MenuKit.Orb("Button", ring.transform, c, Vector2.zero, StoryPx, info.Color, info.Icon);
                var button = back.gameObject.AddComponent<Button>();
                button.targetGraphic = back;
                var id = info.Id;
                button.onClick.AddListener(() =>
                {
                    _game.Audio?.Play(Cue.UiTap);
                    SelectStory(id);
                });
                StoryButtons[i] = button;
            }
            HighlightStory();
        }

        private void HighlightStory()
        {
            for (var i = 0; i < _storyRing.Length; i++)
            {
                var on = _stories[i].Id == Story;
                _storyRing[i].color = on ? Yellow : new Color(1f, 1f, 1f, 0f);
                _storyRing[i].transform.localScale = Vector3.one * (on ? 1.1f : 0.9f);
            }
        }

        /// <summary>Escolhe o perfil (0 a 2); valor fora disso é ignorado.</summary>
        public void Select(int slot) => Select(slot, true);

        private void Select(int slot, bool animate)
        {
            if (slot < 0 || slot >= ProfileCount) return;
            if (animate && _stage != null && slot != Slot) _game.Audio?.Play(Cue.Jump);
            Slot = slot;
            _stage.Select(slot, animate);
            View = ViewChoice.Load(_store, slot);
            _view.Show(View);
            FollowProfileStory();
            RefreshShopCounters();
            for (var i = 0; i < ProfileCount; i++)
            {
                var on = i == slot;
                _badge[i].color = on ? Yellow : new Color(1f, 1f, 1f, 0.8f);
                _badge[i].transform.localScale = Vector3.one * (on ? 1.1f : 0.9f);
            }
        }

        /// <summary>Troca a vista de tela do perfil atual e guarda no save dele.</summary>
        public void SetView(ViewMode mode)
        {
            View = ViewChoice.Clean(mode);
            ViewChoice.Save(_store, Slot, View);
            _view.Show(View);
        }

        /// <summary>Liga ou desliga o óculos (só vale se o botão está visível).</summary>
        public void SetGoggles(bool on)
        {
            Goggles = on && _showGoggles;
            _gogglesRing.enabled = Goggles;
        }

        private void Init(GameContext game, ISaveStore store, Canvas canvas)
        {
            _game = game;
            _store = store;
            _canvas = canvas;
            _eventSystem = MenuKit.EnsureEventSystem(transform);

            // O palco fica fora do canvas (o canvas mexe na escala dos filhos); a tela mostra a foto dele.
            _stage = TitleStage.Create(transform.parent, ProfileColors);
            // O palco desenha direto na tela, atrás desta tela (cartão 117): o fundo fica transparente e só segura o toque.
            // Com o palco desligado (loja por cima), vira a cor do céu dele, para nada do jogo aparecer por trás.
            _backdrop = UiKit.Backdrop("Stage", transform, null);
            _backdrop.raycastTarget = true;   // toque fora dos botões não passa para o jogo
            _safe = MenuKit.SafeArea("Safe", transform);

            BuildProfiles();
            BuildExtraSlot();
            BuildPlay();
            BuildGoggles();
            BuildView();
            BuildShop();
            BuildFilm();
            BuildGear();
            BuildFade();

            // O painel dos pais é irmão (tem canvas próprio, por cima do título).
            _parents = ParentsPanel.Create(store, transform.parent);
            _parents.ProfileDeleted += _ => RefreshStars();
            _parents.CoverClose = close => _game.Transit(TransitionKind.MenuBack, close);

            RefreshStars();
            Select(FirstSavedSlot(), false);
            _stage.PlayIntro();
        }

        // Véu por cima de tudo do título: o primeiro quadro fica parado embaixo dele e depois clareia.
        private void BuildFade()
        {
            _fade = MenuKit.Stretch("Fade", transform).gameObject.AddComponent<Image>();
            _fade.color = FadeColor;
            _fade.raycastTarget = false;
        }

        private void Fade(float shown)
        {
            if (_fade == null) return;
            var alpha = 1f - Mathf.Clamp01(shown / FadeInSeconds);
            var on = alpha > 0f;
            if (_fade.gameObject.activeSelf != on) _fade.gameObject.SetActive(on);
            if (on) _fade.transform.SetAsLastSibling();   // o que foi montado depois (historinhas) também fica embaixo
            var c = FadeColor;
            c.a = alpha;
            _fade.color = c;
        }

        private void BuildPlay()
        {
            var center = new Vector2(0.5f, 0.5f);
            var halo = UiKit.Picture("PlayHalo", transform, Icons.Get("circle"), center, center, PlayAtPx,
                new Vector2(PlayPx + 44f, PlayPx + 44f));
            halo.color = new Color(1f, 1f, 1f, 0.55f);
            var back = MenuKit.Orb("PlayButton", halo.transform, center, Vector2.zero, PlayPx, Yellow, "play", 0f, new Color(0.55f, 0.3f, 0.05f));
            PlayButton = back.gameObject.AddComponent<Button>();
            PlayButton.targetGraphic = back;
            PlayButton.onClick.AddListener(RequestPlay);
            _playHalo = halo.rectTransform;
        }

        private RectTransform _playHalo;

        private void BuildExtraSlot()
        {
            ExtraSlot = UiKit.Anchored("ExtraSlot", transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, ExtraSlotUpPx), ExtraSlotPx);
        }

        private void BuildProfiles()
        {
            var c = new Vector2(0.5f, 0.5f);
            for (var i = 0; i < ProfileCount; i++)
            {
                // Área de toque invisível por cima do robô do pedestal; anda com a câmera do palco (Update).
                var hit = UiKit.Picture("Profile" + i, transform, null, c, c, Vector2.zero, ProfileHitPx);
                hit.color = new Color(1f, 1f, 1f, 0f);
                hit.raycastTarget = true;
                _hit[i] = hit.rectTransform;

                var badge = MenuKit.Toy("Badge", hit.transform, Color.white, c, c, new Vector2(0f, -BadgeDownPx), BadgePx);
                _badge[i] = badge;
                var star = UiKit.Picture("Star", badge.transform, Icons.Get("star"), c, c, new Vector2(-40f, 4f), new Vector2(62f, 62f));
                _star[i] = star;
                _count[i] = UiKit.Label("Count", badge.transform, c, c, new Vector2(34f, 4f), new Vector2(80f, 70f), TextAnchor.MiddleCenter, 50);
                // Perfil vazio: um "+" (duas barrinhas), no lugar da estrela e do número.
                var plus = UiKit.Anchored("Plus", badge.transform, c, c, new Vector2(0f, 4f), new Vector2(60f, 60f));
                UiKit.Panel("H", plus, new Color(0.3f, 0.75f, 0.35f), c, c, Vector2.zero, new Vector2(56f, 16f));
                UiKit.Panel("V", plus, new Color(0.3f, 0.75f, 0.35f), c, c, Vector2.zero, new Vector2(16f, 56f));
                _plus[i] = plus.gameObject;

                var button = hit.gameObject.AddComponent<Button>();
                button.targetGraphic = badge;
                var slot = i;
                button.onClick.AddListener(() =>
                {
                    _game.Audio?.Play(Cue.UiTap);
                    Select(slot);
                });
                ProfileButtons[i] = button;
            }
        }

        private void BuildGoggles()
        {
            var anchor = new Vector2(1f, 0f);
            var pivot = new Vector2(0.5f, 0.5f);
            var pos = CornerAtPx;
            _gogglesRing = MenuKit.Toy("GogglesOn", _safe, Yellow, anchor, pivot, pos,
                new Vector2(GogglesWidthPx + 36f, GogglesHeightPx + 36f));
            _gogglesRing.enabled = false;
            _gogglesBack = MenuKit.Toy("GogglesButton", _safe, new Color(0.36f, 0.3f, 0.62f), anchor, pivot, pos,
                new Vector2(GogglesWidthPx, GogglesHeightPx));
            _gogglesBack.raycastTarget = true;
            _gogglesBack.gameObject.AddComponent<MenuPress>();
            var c = new Vector2(0.5f, 0.5f);
            var lens = GogglesHeightPx * 0.78f;
            UiKit.Picture("LensL", _gogglesBack.transform, Icons.Get("ring"), c, c, new Vector2(-GogglesWidthPx * 0.23f, 0f),
                new Vector2(lens, lens));
            UiKit.Picture("LensR", _gogglesBack.transform, Icons.Get("ring"), c, c, new Vector2(GogglesWidthPx * 0.23f, 0f),
                new Vector2(lens, lens));
            GogglesButton = _gogglesBack.gameObject.AddComponent<Button>();
            GogglesButton.targetGraphic = _gogglesBack;
            GogglesButton.onClick.AddListener(() =>
            {
                _game.Audio?.Play(Cue.UiTap);
                SetGoggles(!Goggles);
            });
        }

        private void BuildView()
        {
            _view = ViewButton.Create("ViewButton", _safe, new Vector2(1f, 0f), CornerAtPx, ViewPx);
            _view.Button.onClick.AddListener(() =>
            {
                _game.Audio?.Play(Cue.UiTap);
                SetView(ViewChoice.Other(View));
            });
            PlaceView();
        }

        private void PlaceView()
        {
            if (_view == null) return;
            var left = _showGoggles ? GogglesWidthPx * 0.5f + ViewGapPx + ViewPx.x * 0.5f : 0f;
            _view.Rect.anchoredPosition = CornerAtPx - new Vector2(left, 0f);
        }

        private void BuildShop()
        {
            var anchor = Vector2.one;
            var orbAt = new Vector2(-MenuKit.MarginPx - GearPx - ShopGearGapPx - ShopOrbPx * 0.5f, -MenuKit.MarginPx - GearPx * 0.5f);
            var c = new Vector2(0.5f, 0.5f);
            _shopRing = UiKit.Picture("ShopFocus", _safe, Estilo.SpriteDisc(Color.white), anchor, c, orbAt, Vector2.one * (ShopOrbPx + 36f));
            _shopRing.color = Yellow;
            _shopRing.raycastTarget = false;
            _shopRing.gameObject.SetActive(false);
            _shopBack = MenuKit.Orb("ShopButton", _safe, anchor, orbAt, ShopOrbPx, new Color(1f, 0.62f, 0.25f));
            UiKit.Picture("Shop", _shopBack.transform, Estilo.Glyph("shop"), c, c, new Vector2(0f, ShopOrbPx * 0.02f), Vector2.one * ShopOrbPx * 0.72f).raycastTarget = false;
            ShopButton = _shopBack.gameObject.AddComponent<Button>();
            ShopButton.targetGraphic = _shopBack;
            ShopButton.transition = Selectable.Transition.None;
            ShopButton.onClick.AddListener(RequestShop);

            // Os dois contadores ao lado do botão, numa pílula que também abre a lojinha.
            var pillAt = orbAt - new Vector2(ShopOrbPx * 0.5f + 14f + ShopPillPx.x * 0.5f, 0f);
            var pill = Estilo.Pill(_safe, "ShopCounters", Estilo.Ink, anchor, c, pillAt, ShopPillPx, 0.92f);
            pill.raycastTarget = true;
            var pillButton = pill.gameObject.AddComponent<Button>();
            pillButton.targetGraphic = pill;
            pillButton.transition = Selectable.Transition.None;
            pillButton.onClick.AddListener(RequestShop);
            var half = ShopPillPx.x * 0.5f;
            UiKit.Picture("NutIcon", pill.transform, Icons.Get("nut"), c, c, new Vector2(-half + 44f, 29f), Vector2.one * 52f).raycastTarget = false;
            _shopNuts = Estilo.Number(pill.transform, "Nuts", c, new Vector2(0f, 0.5f), new Vector2(-half + 76f, 29f), new Vector2(150f, 56f),
                Estilo.NumberSmall + 8, TextAnchor.MiddleLeft);
            UiKit.Picture("GearIcon", pill.transform, Icons.Get("gear"), c, c, new Vector2(-half + 44f, -29f), Vector2.one * 52f).raycastTarget = false;
            _shopGears = Estilo.Number(pill.transform, "Gears", c, new Vector2(0f, 0.5f), new Vector2(-half + 76f, -29f), new Vector2(150f, 56f),
                Estilo.NumberSmall + 8, TextAnchor.MiddleLeft);
        }

        // Bolinha roxa com a nave e uma setinha de "passar": aperta e a abertura passa de novo.
        private void BuildFilm()
        {
            var anchor = Vector2.zero;
            var at = new Vector2(MenuKit.MarginPx + FilmPx * 0.5f, MenuKit.MarginPx + FilmPx * 0.5f);
            var c = new Vector2(0.5f, 0.5f);
            var orb = MenuKit.Orb("FilmButton", _safe, anchor, at, FilmPx, FilmFace, "ship");
            var badge = MenuKit.Orb("Play", orb.transform, c, new Vector2(FilmPx * 0.34f, -FilmPx * 0.34f), FilmPx * 0.42f, Yellow, "play", 0f, new Color(0.55f, 0.3f, 0.05f));
            badge.raycastTarget = false;
            FilmButton = orb.gameObject.AddComponent<Button>();
            FilmButton.targetGraphic = orb;
            FilmButton.transition = Selectable.Transition.None;
            FilmButton.onClick.AddListener(() =>
            {
                if (Blocked != null && Blocked()) return;
                _game.Audio?.Play(Cue.UiTap);
                var list = FilmList?.Invoke(Slot, Story);
                if (list == null || list.Count <= 1) { FilmRequested?.Invoke(); return; }
                if (_filmStrip != null) CloseFilmStrip(); else OpenFilmStrip(list);
            });
            FilmButton.gameObject.SetActive(false);
        }

        private RectTransform _filmStrip;
        private readonly List<Button> _filmStripButtons = new List<Button>();

        // Fileira do cinema: uma bolinha por filme visto, com o desenho dele, ao lado do botão do filme (em duas linhas se precisar).
        private void OpenFilmStrip(IList<KeyValuePair<string, string>> list)
        {
            CloseFilmStrip();
            _filmStrip = MenuKit.Stretch("FilmStrip", _safe);
            var perRow = Mathf.Max(1, Mathf.FloorToInt((MenuKit.CanvasSize().x * 0.62f) / (FilmStripPx + FilmStripGapPx * 0.5f)));
            for (var i = 0; i < list.Count; i++)
            {
                var id = list[i].Key;
                var col = i % perRow;
                var row = i / perRow;
                var x = MenuKit.MarginPx + FilmPx + FilmStripGapPx + FilmStripPx * 0.5f + col * (FilmStripPx + FilmStripGapPx * 0.5f);
                var y = MenuKit.MarginPx + FilmPx * 0.5f + row * (FilmStripPx + FilmStripGapPx * 0.5f);
                var b = MenuKit.OrbButton("Film-" + id, _filmStrip, Vector2.zero, new Vector2(x, y), FilmStripPx, FilmFace, list[i].Value);
                b.onClick.AddListener(() =>
                {
                    if (Blocked != null && Blocked()) return;
                    _game.Audio?.Play(Cue.UiTap);
                    CloseFilmStrip();
                    FilmChosen?.Invoke(id);
                });
                MenuKit.Pop(b.gameObject, i * 0.05f);
                _filmStripButtons.Add(b);
            }
        }

        private void CloseFilmStrip()
        {
            _filmStripButtons.Clear();
            if (_filmStrip != null) Destroy(_filmStrip.gameObject);
            _filmStrip = null;
        }

        private void RequestShop()
        {
            _game.Audio?.Play(Cue.UiOpen);
            ShopRequested?.Invoke();
        }

        private void RefreshShopCounters()
        {
            if (_shopNuts == null) return;
            ShopLedger.Peek(_store, Slot, Story, out var nuts, out var gears);
            _shopNuts.text = nuts.ToString();
            _shopGears.text = gears.ToString();
        }

        private void BuildGear()
        {
            var c = new Vector2(0.5f, 0.5f);
            var at = new Vector2(-MenuKit.MarginPx - GearPx * 0.5f, -MenuKit.MarginPx - GearPx * 0.5f);
            var back = MenuKit.Orb("GearButton", _safe, new Vector2(1f, 1f), at, GearPx, MenuKit.White, "gear-mono", 0f, new Color(0.25f, 0.2f, 0.45f));
            _gearFill = UiKit.Picture("GearFill", back.transform, Icons.Get("ring"), c, c, Vector2.zero,
                new Vector2(GearRingPx, GearRingPx));
            _gearFill.color = Yellow;
            _gearFill.type = Image.Type.Filled;
            _gearFill.fillMethod = Image.FillMethod.Radial360;
            _gearFill.fillAmount = 0f;

            var trigger = back.gameObject.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.PointerDown, () => _gearHeld = true);
            AddTrigger(trigger, EventTriggerType.PointerUp, ResetGear);
            AddTrigger(trigger, EventTriggerType.PointerExit, ResetGear);
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        private int FirstSavedSlot()
        {
            for (var i = 0; i < ProfileCount; i++)
                if (_store != null && _store.Exists(i)) return i;
            return 0;
        }

        // Cada pedestal mostra o robô vestido do perfil e quantas fases ele já fez; perfil vazio dorme com um "+".
        private void RefreshStars()
        {
            for (var i = 0; i < ProfileCount; i++)
            {
                var data = _store != null && _store.Exists(i) ? _store.Load(i) ?? new SaveData() : null;
                // Com várias historinhas, cada pedestal mostra o progresso da escolhida (vazio se nunca jogou).
                if (data != null && _stories.Length >= 2) data = StoryProgress.ForStory(data, Story) ?? new SaveData { story = Story };
                _stage.SetProfile(i, data, CharacterRoster.ForSlot(Story, i));
                var saved = data != null;
                _star[i].enabled = saved;
                _count[i].enabled = saved;
                _count[i].text = saved ? (data.completedLevels?.Length ?? 0).ToString() : "";
                _plus[i].SetActive(!saved);
            }
            RefreshShopCounters();
        }

        private void RequestPlay()
        {
            _game.Audio?.Play(Cue.UiTap);
            PlayRequested?.Invoke(Slot, Goggles && _showGoggles ? ViewMode.Goggles : View);
        }

        // Os botões dos pedestais seguem o palco (a câmera dele vai e vem); o de jogar chega quicando e pulsa.
        private void Follow()
        {
            var backdrop = _stage.gameObject.activeInHierarchy ? Color.clear : _stage.Backdrop;
            if (_backdrop.color != backdrop) _backdrop.color = backdrop;
            var area = (RectTransform)transform;
            for (var i = 0; i < ProfileCount; i++)
                _hit[i].anchoredPosition = MenuKit.ViewportToLocal(area, _stage.PedestalViewport(i));
            _playTime += _playClock.Tick(Time.unscaledDeltaTime, IntroClock.ScreenReady);
            Fade(_playTime);
            var pop = MenuKit.BackOut((_playTime - PlayPopDelay) / PlayPopSeconds);
            var pulse = 1f + PlayPulse * Mathf.Sin(_playTime * PlayPulseHz * Mathf.PI * 2f);
            _playHalo.localScale = Vector3.one * (pop * pulse);
            // O botão da lojinha respira devagar quando o joystick está nele.
            _shopRing.gameObject.SetActive(_shopFocus);
            _shopBack.rectTransform.localScale = Vector3.one * (_shopFocus ? 1f + ShopPulse * Mathf.Sin(_playTime * ShopPulseHz * Mathf.PI * 2f) : 1f);
        }

        private void ResetGear()
        {
            _gearHeld = false;
            _gearTime = 0f;
            if (_gearFill != null) _gearFill.fillAmount = 0f;
        }

        private InputFrame ReadFrame() => _game.Input != null ? _game.Input.Frame : default;

        private void Update()
        {
            Follow();
            UpdateGear();
            if (_parents.IsOpen) return;

            var frame = ReadFrame();
            var jump = frame.JumpPressed && !_jumpWasDown;
            var tool = frame.SwitchToolPressed && !_toolWasDown;
            _jumpWasDown = frame.JumpPressed;
            _toolWasDown = frame.SwitchToolPressed;
            // A explicação da dificuldade fica na frente: o botão que a fecha não pode também começar o jogo.
            if (Blocked != null && Blocked()) return;

            // Uma troca por empurrão: só rearma quando o eixo volta perto do meio.
            var x = frame.Move.x;
            if (Mathf.Abs(x) < AxisRelease) _axisArmed = true;
            else if (_axisArmed && Mathf.Abs(x) >= AxisPush)
            {
                _axisArmed = false;
                Select(Mathf.Clamp(Slot + (x > 0f ? 1 : -1), 0, ProfileCount - 1));
            }

            // Empurrar para cima leva o foco à lojinha, para baixo volta ao jogar; o ombro direito abre direto.
            var y = frame.Move.y;
            if (Mathf.Abs(y) < AxisRelease) _yArmed = true;
            else if (_yArmed && Mathf.Abs(y) >= AxisPush)
            {
                _yArmed = false;
                _shopFocus = y > 0f;
            }
            var next = frame.ItemNextPressed && !_nextWasDown;
            _nextWasDown = frame.ItemNextPressed;
            if (next) { ShopButton.onClick.Invoke(); return; }

            if (tool && _showGoggles) SetGoggles(!Goggles);
            if (jump) (_shopFocus ? ShopButton : PlayButton).onClick.Invoke();
        }

        private void UpdateGear()
        {
            if (!_gearHeld) return;
            _gearTime += Time.unscaledDeltaTime;
            _gearFill.fillAmount = GearProgress;
            if (_gearTime < GearHoldSeconds) return;
            ResetGear();
            _game.Transit(TransitionKind.Menu, _parents.Open);
        }

        private void OnDestroy()
        {
            if (_parents != null) Destroy(_parents.gameObject);
            if (_stage != null) Destroy(_stage.gameObject);
            if (_eventSystem != null) Destroy(_eventSystem);
        }
    }
}
