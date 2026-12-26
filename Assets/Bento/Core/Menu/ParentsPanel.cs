using System;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Área dos pais (cartão 127: refeita no padrão da pausa e da lojinha): véu, palco que cabe na área segura e
    /// cinco cartões do Estilo — sons, tempo de hoje, jogo do perfil (vista e dificuldade), aparelho (visual e
    /// joystick) e perfis (apagar com dois toques). Único lugar do jogo com texto, porque é dos adultos.
    /// </summary>
    public sealed class ParentsPanel : MonoBehaviour
    {
        public const string MusicKey = "bento.music";
        public const string SfxKey = "bento.sfx";
        public const float DefaultMusic = 0.35f;
        public const float DefaultSfx = 1f;
        /// <summary>Quantos perfis existem (slots 0 a 2).</summary>
        public const int ProfileCount = 3;

        // Palco de referência (encolhe para caber, como a pausa): duas colunas de cartões e o cabeçalho.
        private static readonly Vector2 StagePx = new Vector2(1800f, 1000f);
        // O palco que encaixa na tela tem folga em volta, para os cartões não encostarem na borda.
        private static readonly Vector2 FitPx = new Vector2(1900f, 1060f);
        private const float ColumnX = 445f;            // centro de cada coluna, à esquerda e à direita
        private const float CardW = 850f;
        private const float HeaderY = 435f;
        private const float CloseY = 432f;
        private const float ClosePx = 120f;
        private const float CardPad = 32f;              // margem interna dos cartões
        private const int TitleSize = 38;             // letra do título de cada cartão
        private const int LabelSize = 34;
        private const float TitleH = 64f;
        private const float RowPx = 104f;               // botões das linhas (acima do mínimo de toque)
        private const float SliderW = 560f;
        private const float SliderH = 60f;
        private const float StepPx = 96f;
        private const int LimitStepMinutes = 10;
        private const float VisualPx = 104f;
        private const float ChipW = 238f, ChipH = 116f, ChipGap = 18f;

        // Cartões: (coluna, topo, altura) em px do palco.
        private const float SoundsTop = 370f, SoundsH = 330f;
        private const float TimeTop = 10f, TimeH = 230f;
        private const float DeviceTop = -250f, DeviceH = 250f;
        private const float GameTop = 370f, GameH = 490f;
        private const float ProfilesTop = -150f, ProfilesH = 350f;

        private static readonly Color DeleteColor = Estilo.Locked;
        private static readonly Color ConfirmColor = Estilo.Bad;
        private static readonly Color ChipOff = Estilo.WellColor;
        private static readonly Color ChipOn = Estilo.Primary;
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        private ISaveStore _store;
        private GameObject _panel;
        private GameObject _eventSystem;
        private RectTransform _stage;
        private readonly Button[] _delete = new Button[ProfileCount];
        private readonly Text[] _deleteText = new Text[ProfileCount];
        private readonly Text[] _profileState = new Text[ProfileCount];
        private readonly Image[] _viewChip = new Image[3];
        private readonly Image[] _diffChip = new Image[3];
        private Text _gameTitle;
        private int _armedSlot = -1;
        private SessionClock _clock;
        private Image _padToggleImage;

        /// <summary>Volume da música guardado (0 a 1).</summary>
        public static float SavedMusic => PlayerPrefs.GetFloat(MusicKey, DefaultMusic);
        /// <summary>Volume dos sons guardado (0 a 1).</summary>
        public static float SavedSfx => PlayerPrefs.GetFloat(SfxKey, DefaultSfx);

        /// <summary>Verdadeiro com o painel aberto.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>Disparado quando o controle da música muda.</summary>
        public event Action<float> MusicChanged;
        /// <summary>Disparado quando o controle dos sons muda.</summary>
        public event Action<float> SfxChanged;
        /// <summary>Disparado depois que um perfil foi apagado (slot).</summary>
        public event Action<int> ProfileDeleted;
        /// <summary>Controle da música (para testes).</summary>
        public Slider MusicSlider { get; private set; }
        /// <summary>Controle dos sons (para testes).</summary>
        public Slider SfxSlider { get; private set; }
        /// <summary>Minutos jogados hoje, em número (para testes).</summary>
        public Text MinutesLabel { get; private set; }
        /// <summary>Limite diário em número; traço quando não há limite (para testes).</summary>
        public Text LimitLabel { get; private set; }
        /// <summary>Botão que diminui o limite em 10 minutos (para testes).</summary>
        public Button LimitMinusButton { get; private set; }
        /// <summary>Botão que aumenta o limite em 10 minutos (para testes).</summary>
        public Button LimitPlusButton { get; private set; }
        /// <summary>Botão do visual: cada toque desce um nível do gráfico (para testes).</summary>
        public VisualButton Visual { get; private set; }
        /// <summary>Botão do layout do joystick: mostra o controle com o A aceso e troca entre A embaixo e A à direita (para testes).</summary>
        public Button PadToggle { get; private set; }
        /// <summary>Botão que refaz a calibração do joystick (para testes).</summary>
        public Button CalibrateButton { get; private set; }
        /// <summary>Disparado ao tocar no botão de calibrar.</summary>
        public event Action CalibrateRequested;
        /// <summary>Botão de fechar (para testes).</summary>
        public Button CloseButton { get; private set; }

        /// <summary>Opções de vista do perfil: atrás do robô, olhos do robô, óculos (para testes).</summary>
        public Button[] ViewButtons { get; } = new Button[3];
        /// <summary>Opções de dificuldade do perfil: fácil, normal, difícil (para testes).</summary>
        public Button[] DifficultyButtons { get; } = new Button[3];
        /// <summary>Perfil cujo jogo (vista e dificuldade) o painel mostra. Sem isto, o perfil 0.</summary>
        public Func<int> ProfileSlot { get; set; }
        /// <summary>Vista que o painel mostra marcada (Screen, FirstPerson ou Goggles). Sem isto, a guardada no perfil.</summary>
        public Func<ViewMode> CurrentView { get; set; }
        /// <summary>O aparelho tem óculos: sem isto a opção do óculos some.</summary>
        public Func<bool> GogglesSupported { get; set; }
        /// <summary>O adulto escolheu uma vista (Goggles = ligar o óculos; as outras desligam e guardam no perfil).</summary>
        public event Action<ViewMode> ViewPicked;
        /// <summary>O adulto trocou a dificuldade do perfil (já guardada; o progresso não muda).</summary>
        public event Action<int, DifficultyLevel> DifficultyChanged;

        /// <summary>Cria o painel, fechado, como filho de parent.</summary>
        public static ParentsPanel Create(ISaveStore store, Transform parent)
        {
            var canvas = UiKit.OverlayCanvas("ParentsPanel", parent, 160, true);
            var panel = canvas.gameObject.AddComponent<ParentsPanel>();
            panel.Init(store);
            return panel;
        }

        /// <summary>Liga a linha do relógio ao tempo de jogo e ao limite diário.</summary>
        public void Bind(SessionClock clock)
        {
            _clock = clock;
            RefreshClock();
        }

        /// <summary>Botão de apagar do perfil (para testes); só ativo se o perfil tem save.</summary>
        public Button DeleteButton(int slot) => _delete[slot];

        /// <summary>Quem cobre a troca de tela (cartão 122): recebe o "fechar" e o roda com a tela coberta. Null: fecha na hora.</summary>
        public System.Func<System.Action, bool> CoverClose { get; set; }

        /// <summary>Abre o painel com tudo relido (volumes, tempo, perfis, vista e dificuldade do perfil).</summary>
        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            _armedSlot = -1;
            MusicSlider.SetValueWithoutNotify(SavedMusic);
            SfxSlider.SetValueWithoutNotify(SavedSfx);
            RefreshDeleteButtons();
            RefreshClock();
            Visual.Refresh();
            RefreshPad();
            RefreshGame();
            _panel.SetActive(true);
        }

        /// <summary>Fecha o painel.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _armedSlot = -1;
            _panel.SetActive(false);
        }

        private int Slot => Mathf.Clamp(ProfileSlot?.Invoke() ?? 0, 0, ProfileCount - 1);

        private void Init(ISaveStore store)
        {
            _store = store;
            _eventSystem = MenuKit.EnsureEventSystem(transform);

            var dim = MenuKit.Stretch("Panel", transform);
            _panel = dim.gameObject;
            var scrim = _panel.AddComponent<Image>();
            scrim.color = Estilo.Scrim;
            scrim.raycastTarget = true;   // toque fora dos cartões não passa para o título
            var stage = new GameObject("Stage", typeof(RectTransform), typeof(StageFit));
            stage.transform.SetParent(_panel.transform, false);
            stage.GetComponent<StageFit>().Set(FitPx);
            _stage = (RectTransform)stage.transform;

            BuildHeader();
            BuildSounds();
            BuildTime();
            BuildDevice();
            BuildGame();
            BuildProfiles();
            _panel.SetActive(false);
        }

        // ---------------------------------------------------------------- montagem

        private void BuildHeader()
        {
            var gear = UiKit.Picture("Gear", _stage, Icons.Get("gear"), Mid, Mid, new Vector2(-StagePx.x * 0.5f + 50f, HeaderY), Vector2.one * 84f);
            gear.raycastTarget = false;
            var title = UiKit.Label("Title", _stage, Mid, new Vector2(0f, 0.5f), new Vector2(-StagePx.x * 0.5f + 110f, HeaderY),
                new Vector2(900f, 80f), TextAnchor.MiddleLeft, 52);
            title.text = "Área dos pais";
            title.color = Estilo.Cream;
            var close = Estilo.Button(_stage, "CloseButton", Estilo.Good, "check", Mid, Mid, new Vector2(StagePx.x * 0.5f - ClosePx * 0.5f, CloseY), ClosePx);
            CloseButton = close.Button;
            CloseButton.onClick.AddListener(() => { if (CoverClose == null) Close(); else CoverClose(Close); });
        }

        private void BuildSounds()
        {
            var card = Card("Sounds", -ColumnX, SoundsTop, SoundsH, "Sons");
            MusicSlider = SliderRow(card, "Music", "music", "Música", -TitleH - 40f - 45f, SavedMusic);
            MusicSlider.onValueChanged.AddListener(value =>
            {
                PlayerPrefs.SetFloat(MusicKey, value);
                MusicChanged?.Invoke(value);
            });
            SfxSlider = SliderRow(card, "Sfx", "sound", "Efeitos e vozes", -TitleH - 40f - 170f, SavedSfx);
            SfxSlider.onValueChanged.AddListener(value =>
            {
                PlayerPrefs.SetFloat(SfxKey, value);
                SfxChanged?.Invoke(value);
            });
        }

        // Relógio, minutos de hoje e o limite com - e +.
        private void BuildTime()
        {
            var card = Card("Time", -ColumnX, TimeTop, TimeH, "Tempo de jogo hoje");
            var y = -TitleH - 40f - 50f;
            var x0 = -CardW * 0.5f + CardPad;
            var clock = UiKit.Picture("ClockIcon", card, Icons.Get("clock"), Mid, Mid, new Vector2(x0 + 45f, y), Vector2.one * 90f);
            clock.raycastTarget = false;
            MinutesLabel = Estilo.Number(card, "Minutes", Mid, new Vector2(0f, 0.5f), new Vector2(x0 + 105f, y), new Vector2(120f, 80f), Estilo.NumberBig, TextAnchor.MiddleLeft);
            Label(card, "MinutesUnit", "min", new Vector2(x0 + 205f, y), 160f);
            // Limite: "-  número  +" encostado na direita do cartão.
            var plusX = CardW * 0.5f - CardPad - StepPx * 0.5f;
            var minusX = plusX - StepPx - 110f;
            Label(card, "LimitLabelText", "Limite", new Vector2(minusX - StepPx * 0.5f - 130f, y), 120f);
            LimitMinusButton = Step(card, "LimitMinus", "minus", new Vector2(minusX, y));
            LimitLabel = Estilo.Number(card, "Limit", Mid, Mid, new Vector2((minusX + plusX) * 0.5f, y), new Vector2(110f, 80f), Estilo.NumberMid);
            LimitPlusButton = Step(card, "LimitPlus", null, new Vector2(plusX, y));
            LimitMinusButton.onClick.AddListener(() => StepLimit(-LimitStepMinutes));
            LimitPlusButton.onClick.AddListener(() => StepLimit(LimitStepMinutes));
            RefreshClock();
        }

        // Visual (brilho de três raios), posição do A no joystick e calibrar de novo, cada um com o nome ao lado.
        private void BuildDevice()
        {
            var card = Card("Device", -ColumnX, DeviceTop, DeviceH, "Aparelho");
            var y = -TitleH - 40f - 60f;
            var step = (CardW - CardPad * 2f) / 3f;
            var x = -CardW * 0.5f + CardPad + VisualPx * 0.5f;
            Visual = VisualButton.Create(card, new Vector2(x, y), VisualPx);
            Label(card, "VisualText", "Visual", new Vector2(x + VisualPx * 0.5f + 14f, y), step - VisualPx - 30f);

            x += step;
            PadToggle = MenuKit.OrbButton("PadToggle", card, Mid, new Vector2(x, y), VisualPx, Estilo.Surface, null);
            _padToggleImage = UiKit.Picture("Pad", PadToggle.transform, Estilo.PadFace(PadLayouts.Current(), "A"), Mid, Mid, Vector2.zero, Estilo.PadBox(VisualPx * 0.95f));
            _padToggleImage.raycastTarget = false;
            PadToggle.onClick.AddListener(() => { PadLayouts.Toggle(); RefreshPad(); });
            Label(card, "PadText", "Botão A", new Vector2(x + VisualPx * 0.5f + 14f, y), step - VisualPx - 30f);

            x += step;
            CalibrateButton = MenuKit.OrbButton("PadCalibrate", card, Mid, new Vector2(x, y), VisualPx, Estilo.Good, null);
            var cal = UiKit.Picture("Pad", CalibrateButton.transform, Estilo.PadFace(PadMap.FromLayout(LabelLayout.AOnSouth), "", false), Mid, Mid, new Vector2(-8f, 5f), Estilo.PadBox(VisualPx * 0.85f));
            cal.raycastTarget = false;
            UiKit.Picture("A", CalibrateButton.transform, Estilo.PadLetterSprite(PadLabel.A), Mid, Mid, new Vector2(28f, -20f), Vector2.one * 46f).raycastTarget = false;
            CalibrateButton.onClick.AddListener(() => { Close(); CalibrateRequested?.Invoke(); });
            Label(card, "CalibrateText", "Calibrar", new Vector2(x + VisualPx * 0.5f + 14f, y), step - VisualPx - 30f);
        }

        // O jogo do perfil escolhido no título: como a câmera mostra o robô e quão difícil é. Muda sem mexer no progresso.
        private void BuildGame()
        {
            var card = Card("Game", ColumnX, GameTop, GameH, "Jogo do perfil");
            _gameTitle = card.Find("Title").GetComponent<Text>();

            var y = -TitleH - 40f - 20f;
            Label(card, "ViewText", "Câmera", new Vector2(-CardW * 0.5f + CardPad, y), 400f);
            y -= 20f + ChipH * 0.5f + 20f;
            string[] icons = { "robot-back", "eye", null };
            string[] names = { "Atrás do robô", "Olhos do robô", "Óculos" };
            ViewMode[] modes = { ViewMode.Screen, ViewMode.FirstPerson, ViewMode.Goggles };
            for (var i = 0; i < 3; i++)
            {
                var mode = modes[i];
                ViewButtons[i] = Chip(card, "View" + i, ChipX(i), y, out _viewChip[i], icons[i], names[i]);
                if (mode == ViewMode.Goggles) GogglesPicture(_viewChip[i].transform);
                ViewButtons[i].onClick.AddListener(() => { ViewPicked?.Invoke(mode); RefreshGame(); });
            }

            y -= ChipH * 0.5f + 40f;
            Label(card, "DifficultyText", "Dificuldade (corações)", new Vector2(-CardW * 0.5f + CardPad, y), 600f);
            y -= 20f + ChipH * 0.5f + 20f;
            Sprite[] faces = { DifficultyPicker.Calm(), DifficultyPicker.Eager(), DifficultyPicker.Fierce() };
            for (var i = 0; i < 3; i++)
            {
                var level = (DifficultyLevel)i;
                DifficultyButtons[i] = Chip(card, "Difficulty" + i, ChipX(i), y, out _diffChip[i], null, null);
                var face = UiKit.Picture("Face", _diffChip[i].transform, faces[i], Mid, Mid, new Vector2(-50f, 0f), Vector2.one * 86f);
                face.raycastTarget = false;
                UiKit.Picture("Heart", _diffChip[i].transform, Icons.Get("heart"), Mid, Mid, new Vector2(30f, 0f), Vector2.one * 56f).raycastTarget = false;
                var n = Estilo.Number(_diffChip[i].transform, "Hearts", Mid, Mid, new Vector2(80f, 0f), new Vector2(60f, 70f), Estilo.NumberMid);
                n.text = Difficulty.Hearts(level).ToString();
                DifficultyButtons[i].onClick.AddListener(() =>
                {
                    var slot = Slot;
                    Difficulty.Save(_store, slot, level);
                    RefreshGame();
                    DifficultyChanged?.Invoke(slot, level);
                });
            }
        }

        // Um perfil por linha: o número, se tem jogo guardado, e o apagar (o primeiro toque só pede confirmação).
        private void BuildProfiles()
        {
            var card = Card("Profiles", ColumnX, ProfilesTop, ProfilesH, "Perfis");
            for (var slot = 0; slot < ProfileCount; slot++)
            {
                var y = -TitleH - 40f - 38f - slot * 88f;
                var badge = Estilo.NumberBadge(card, "Profile" + slot, Estilo.Primary, Mid, Mid, new Vector2(-CardW * 0.5f + CardPad + 40f, y), 80f, slot + 1);
                badge.Back.raycastTarget = false;
                _profileState[slot] = Label(card, "State" + slot, "", new Vector2(-CardW * 0.5f + CardPad + 100f, y), 300f);
                var captured = slot;
                var button = MenuKit.ToyButton("Delete" + slot, card, DeleteColor, Mid, new Vector2(1f, 0.5f), new Vector2(CardW * 0.5f - CardPad, y), new Vector2(330f, 84f));
                _deleteText[slot] = UiKit.Label("Text", button.transform, Mid, Mid, Vector2.zero, new Vector2(330f, 84f), TextAnchor.MiddleCenter, LabelSize);
                _delete[slot] = button;
                button.onClick.AddListener(() => OnDeleteClicked(captured));
            }
        }

        // ---------------------------------------------------------------- peças

        private float ChipX(int i) => (i - 1) * (ChipW + ChipGap);

        // Cartão do Estilo com o título no alto à esquerda. Devolve um ponto no meio do topo do cartão:
        // os filhos (âncora no meio) usam x a partir do centro e y negativo descendo do topo.
        private RectTransform Card(string name, float x, float top, float height, string title)
        {
            var card = Estilo.Panel(_stage, name, Estilo.Surface, Mid, new Vector2(0.5f, 1f), new Vector2(x, top), new Vector2(CardW, height));
            card.raycastTarget = false;
            var body = UiKit.Anchored("Body", card.transform, new Vector2(0.5f, 1f), Mid, Vector2.zero, Vector2.zero);
            var head = UiKit.Label("Title", body, Mid, new Vector2(0f, 0.5f), new Vector2(-CardW * 0.5f + CardPad, -CardPad - TitleH * 0.5f + 8f),
                new Vector2(CardW - CardPad * 2f, TitleH), TextAnchor.MiddleLeft, TitleSize);
            head.text = title;
            head.color = Estilo.Accent;
            return body;
        }

        private Text Label(RectTransform parent, string name, string text, Vector2 at, float width)
        {
            var label = UiKit.Label(name, parent, Mid, new Vector2(0f, 0.5f), at, new Vector2(width, 60f), TextAnchor.MiddleLeft, LabelSize);
            label.text = text;
            label.color = Estilo.Cream;
            return label;
        }

        private Button Step(RectTransform parent, string name, string glyph, Vector2 at)
        {
            var btn = Estilo.Button(parent, name, Estilo.Primary, glyph ?? "minus", Mid, Mid, at, StepPx, 0.5f);
            // "+" é o menos com mais uma barrinha em pé.
            if (glyph == null)
            {
                var bar = UiKit.Picture("Plus", btn.Icon.transform, btn.Icon.sprite, Mid, Mid, Vector2.zero, btn.Icon.rectTransform.sizeDelta);
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                bar.raycastTarget = false;
            }
            return btn.Button;
        }

        // Ícone do som/música + nome em cima, controle deslizante embaixo.
        private Slider SliderRow(RectTransform card, string name, string glyph, string title, float y, float value)
        {
            var x0 = -CardW * 0.5f + CardPad;
            UiKit.Picture(name + "Icon", card, Estilo.Glyph(glyph), Mid, Mid, new Vector2(x0 + 40f, y), Vector2.one * 80f).raycastTarget = false;
            Label(card, name + "Label", title, new Vector2(x0 + 110f, y + 26f), 500f);
            return MakeSlider(card, name + "Slider", new Vector2(x0 + 110f + SliderW * 0.5f + 20f, y - 30f), value);
        }

        private Button Chip(RectTransform card, string name, float x, float y, out Image back, string icon, string text)
        {
            var button = MenuKit.ToyButton(name, card, ChipOff, Mid, Mid, new Vector2(x, y), new Vector2(ChipW, ChipH));
            back = (Image)button.targetGraphic;
            if (icon != null)
                UiKit.Picture("Icon", back.transform, Icons.Get(icon), Mid, Mid, new Vector2(0f, 14f), Vector2.one * 70f).raycastTarget = false;
            if (text != null)
            {
                var label = UiKit.Label("Text", back.transform, Mid, Mid, new Vector2(0f, -36f), new Vector2(ChipW, 40f), TextAnchor.MiddleCenter, 26);
                label.text = text;
            }
            return button;
        }

        // Óculos: duas lentes (o mesmo desenho que o título usava).
        private static void GogglesPicture(Transform chip)
        {
            foreach (var dx in new[] { -26f, 26f })
                UiKit.Picture("Lens", chip, Icons.Get("ring"), Mid, Mid, new Vector2(dx, 14f), Vector2.one * 52f).raycastTarget = false;
        }

        private Slider MakeSlider(RectTransform parent, string name, Vector2 at, float value)
        {
            var rt = UiKit.Anchored(name, parent, Mid, Mid, at, new Vector2(SliderW, SliderH));
            var slider = rt.gameObject.AddComponent<Slider>();
            var track = Estilo.Well(rt, "Background", Mid, Mid, Vector2.zero, new Vector2(SliderW, Estilo.BarLarge));
            track.raycastTarget = true;

            var fillArea = UiKit.Anchored("Fill Area", rt, Mid, Mid, Vector2.zero, new Vector2(SliderW - Estilo.BarInset * 2f, Estilo.BarLarge - Estilo.BarInset * 2f));
            var fill = Estilo.Pill(fillArea, "Fill", Estilo.Accent, Vector2.zero, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;
            fill.raycastTarget = false;

            var handleArea = UiKit.Anchored("Handle Slide Area", rt, Mid, Mid, Vector2.zero, new Vector2(SliderW - SliderH, SliderH));
            var handle = UiKit.Picture("Handle", handleArea, Estilo.SpriteDisc(Estilo.Cream), new Vector2(0f, 0.5f), Mid, Vector2.zero, Vector2.one * SliderH);
            // O Slider estica a alça na altura da área: o tamanho extra fica zero na vertical para ela continuar redonda.
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(SliderH, 0f);
            handle.raycastTarget = true;

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.transition = Selectable.Transition.None;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
            return slider;
        }

        // ---------------------------------------------------------------- estado

        private void RefreshPad()
        {
            if (_padToggleImage != null) _padToggleImage.sprite = Estilo.PadFace(PadLayouts.Current(), "A");
        }

        private void RefreshGame()
        {
            var slot = Slot;
            if (_gameTitle != null) _gameTitle.text = "Jogo do perfil " + (slot + 1);
            var goggles = GogglesSupported?.Invoke() ?? false;
            ViewButtons[2].gameObject.SetActive(goggles);
            // Sem óculos, as duas opções que sobram ficam no meio do cartão.
            for (var i = 0; i < 2; i++)
                ((RectTransform)ViewButtons[i].transform).anchoredPosition = new Vector2(goggles ? ChipX(i) : (i - 0.5f) * (ChipW + ChipGap), ((RectTransform)ViewButtons[i].transform).anchoredPosition.y);
            var view = CurrentView?.Invoke() ?? ViewChoice.Load(_store, slot);
            for (var i = 0; i < 3; i++)
                _viewChip[i].color = (i == 0 && view == ViewMode.Screen) || (i == 1 && view == ViewMode.FirstPerson) || (i == 2 && view == ViewMode.Goggles)
                    ? ChipOn : ChipOff;
            // Perfil que nunca escolheu fica sem marca: ele vai escolher quando for jogar.
            var chosen = Difficulty.Chosen(_store, slot);
            var level = Difficulty.Load(_store, slot);
            for (var i = 0; i < 3; i++) _diffChip[i].color = chosen && i == (int)level ? ChipOn : ChipOff;
        }

        private void StepLimit(int deltaMinutes)
        {
            if (_clock == null) return;
            _clock.LimitMinutes += deltaMinutes;
            RefreshClock();
        }

        private void RefreshClock()
        {
            if (MinutesLabel == null) return;
            var minutes = _clock == null ? 0 : Mathf.FloorToInt(_clock.TodaySeconds / 60f);
            MinutesLabel.text = minutes.ToString();
            var limit = _clock == null ? 0 : _clock.LimitMinutes;
            // Sem limite aparece um traço, não um número.
            LimitLabel.text = limit == 0 ? "-" : limit.ToString();
        }

        private void Update()
        {
            if (IsOpen) RefreshClock();
        }

        private void OnDeleteClicked(int slot)
        {
            // O primeiro toque só pede confirmação; o segundo, no mesmo perfil, apaga.
            if (_armedSlot != slot)
            {
                _armedSlot = slot;
                RefreshDeleteButtons();
                return;
            }
            _armedSlot = -1;
            _store.Delete(slot);
            RefreshDeleteButtons();
            RefreshGame();
            ProfileDeleted?.Invoke(slot);
        }

        private void RefreshDeleteButtons()
        {
            for (var slot = 0; slot < ProfileCount; slot++)
            {
                var button = _delete[slot];
                var exists = _store != null && _store.Exists(slot);
                button.gameObject.SetActive(exists);
                _profileState[slot].text = exists ? "Com jogo salvo" : "Vazio";
                var armed = slot == _armedSlot;
                _deleteText[slot].text = armed ? "Tem certeza?" : "Apagar";
                ((Image)button.targetGraphic).color = armed ? ConfirmColor : DeleteColor;
            }
        }

        private void OnDestroy()
        {
            if (_eventSystem != null) Destroy(_eventSystem);
        }
    }
}
