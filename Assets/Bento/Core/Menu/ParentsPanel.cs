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

        // Palco de referência (cartão 127, segunda volta): quase a tela toda do iPad em escala 1, letras e toques
        // do tamanho da pausa. O que não cabe na altura rola (arrastar para cima).
        private static readonly Vector2 StagePx = new Vector2(1500f, 1040f);
        private const float HeaderH = 130f;             // faixa do título e do ✓, fora da rolagem
        private const float HeaderY = 520f - 66f;
        private const float ClosePx = 150f;             // ✓ do tamanho dos botões da pausa
        private const float ColumnX = 375f;             // centro de cada coluna, à esquerda e à direita
        private const float CardW = 720f;
        private const float CardGap = 28f;              // entre um cartão e o de baixo
        private const float CardPad = 36f;              // margem interna dos cartões
        private const int TitleSize = 50;               // letra do título de cada cartão
        private const int LabelSize = 44;               // letra das linhas
        private const int LabelMin = 32;                // menor letra quando o texto encolhe para caber
        private const int ValueSize = 38;               // letra do valor escolhido (amarela)
        private const float TitleH = 76f;
        private const float TouchPx = 150f;             // todo botão tem pelo menos o lado dos botões da pausa
        private const float SliderH = 90f;
        private const float TrackH = 40f;
        private const float RowGap = 170f;              // distância entre linhas de botões
        private const int LimitStepMinutes = 10;
        private const float ChipGap = 20f;
        private const float ChipH = TouchPx;
        private const float DeleteW = 260f;
        private const float ScrollBarW = 14f;

        // Altura de cada cartão, em px do palco.
        private const float SoundsH = 480f, TimeH = 455f, DeviceH = 640f, GameH = 605f, ProfilesH = 660f;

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
        private RectTransform _content;
        private Text _visualValue, _padValue;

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
        /// <summary>Rolagem dos cartões (para testes e fotos: 1 = topo, 0 = fim).</summary>
        public ScrollRect Scroll { get; private set; }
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
            RefreshDevice();
            Scroll.verticalNormalizedPosition = 1f;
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
            stage.GetComponent<StageFit>().Set(StagePx);
            _stage = (RectTransform)stage.transform;

            BuildHeader();
            BuildScroll();
            var left = 0f;
            var right = 0f;
            BuildSounds(ref left);
            BuildTime(ref left);
            BuildDevice(ref left);
            BuildGame(ref right);
            BuildProfiles(ref right);
            _content.sizeDelta = new Vector2(StagePx.x, Mathf.Max(left, right) - CardGap);
            _panel.SetActive(false);
        }

        // ---------------------------------------------------------------- montagem

        private void BuildHeader()
        {
            var y = StagePx.y * 0.5f - HeaderH * 0.5f;
            var gear = UiKit.Picture("Gear", _stage, Icons.Get("gear"), Mid, Mid, new Vector2(-StagePx.x * 0.5f + 55f, y), Vector2.one * 96f);
            gear.raycastTarget = false;
            var title = UiKit.Label("Title", _stage, Mid, new Vector2(0f, 0.5f), new Vector2(-StagePx.x * 0.5f + 125f, y),
                new Vector2(900f, 90f), TextAnchor.MiddleLeft, 60);
            title.text = "Área dos pais";
            title.color = Estilo.Cream;
            var close = Estilo.Button(_stage, "CloseButton", Estilo.Good, "check", Mid, Mid, new Vector2(StagePx.x * 0.5f - ClosePx * 0.5f, y), ClosePx);
            CloseButton = close.Button;
            CloseButton.onClick.AddListener(() => { if (CoverClose == null) Close(); else CoverClose(Close); });
        }

        // Os cartões ficam num conteúdo que rola na vertical, abaixo do título; a barrinha à direita mostra onde está.
        private void BuildScroll()
        {
            var viewH = StagePx.y - HeaderH;
            var viewport = UiKit.Anchored("Viewport", _stage, Mid, new Vector2(0.5f, 1f), new Vector2(0f, StagePx.y * 0.5f - HeaderH), new Vector2(StagePx.x, viewH));
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = Color.clear;   // arrastar no vão entre os cartões também rola
            catcher.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            _content = UiKit.Anchored("Content", viewport, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(StagePx.x, viewH));
            Scroll = viewport.gameObject.AddComponent<ScrollRect>();
            Scroll.viewport = viewport;
            Scroll.content = _content;
            Scroll.horizontal = false;
            Scroll.vertical = true;
            Scroll.movementType = ScrollRect.MovementType.Elastic;
            Scroll.scrollSensitivity = 40f;

            var track = Estilo.Well(_stage, "ScrollBar", Mid, new Vector2(1f, 1f), new Vector2(StagePx.x * 0.5f + ScrollBarW + 6f, StagePx.y * 0.5f - HeaderH), new Vector2(ScrollBarW, viewH));
            track.raycastTarget = false;
            var area = UiKit.Anchored("Sliding Area", track.transform, Mid, Mid, Vector2.zero, Vector2.zero);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            var handle = Estilo.Pill(area, "Handle", Estilo.Accent, Mid, Mid, Vector2.zero, Vector2.zero);
            handle.rectTransform.anchorMin = Vector2.zero;
            handle.rectTransform.anchorMax = Vector2.one;
            handle.raycastTarget = false;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.interactable = false;
            Scroll.verticalScrollbar = bar;
            Scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        }

        private void BuildSounds(ref float top)
        {
            var card = Card("Sounds", -ColumnX, ref top, SoundsH, "Sons");
            var y = -CardPad - TitleH - 30f;
            MusicSlider = SliderRow(card, "Music", "music", "Música", y, SavedMusic);
            MusicSlider.onValueChanged.AddListener(value =>
            {
                PlayerPrefs.SetFloat(MusicKey, value);
                MusicChanged?.Invoke(value);
            });
            SfxSlider = SliderRow(card, "Sfx", "sound", "Efeitos e vozes", y - 180f, SavedSfx);
            SfxSlider.onValueChanged.AddListener(value =>
            {
                PlayerPrefs.SetFloat(SfxKey, value);
                SfxChanged?.Invoke(value);
            });
        }

        // Relógio e minutos de hoje numa linha; embaixo, o limite por dia com - e +.
        private void BuildTime(ref float top)
        {
            var card = Card("Time", -ColumnX, ref top, TimeH, "Tempo de jogo hoje");
            var x0 = -CardW * 0.5f + CardPad;
            var y = -CardPad - TitleH - 60f;
            var clock = UiKit.Picture("ClockIcon", card, Icons.Get("clock"), Mid, Mid, new Vector2(x0 + 50f, y), Vector2.one * 100f);
            clock.raycastTarget = false;
            MinutesLabel = Estilo.Number(card, "Minutes", Mid, new Vector2(0f, 0.5f), new Vector2(x0 + 120f, y), new Vector2(140f, 90f), Estilo.NumberBig, TextAnchor.MiddleLeft);
            Label(card, "MinutesUnit", "minutos", new Vector2(x0 + 260f, y), 300f);

            y -= RowGap;
            var plusX = CardW * 0.5f - CardPad - TouchPx * 0.5f;
            var minusX = plusX - TouchPx - 110f;
            var limit = Label(card, "LimitLabelText", "Limite por dia", new Vector2(x0, y), minusX - TouchPx * 0.5f - 20f - x0, 2);
            limit.lineSpacing = 0.9f;
            LimitMinusButton = Step(card, "LimitMinus", "minus", new Vector2(minusX, y));
            LimitLabel = Estilo.Number(card, "Limit", Mid, Mid, new Vector2((minusX + plusX) * 0.5f, y), new Vector2(110f, 90f), Estilo.NumberMid);
            LimitPlusButton = Step(card, "LimitPlus", null, new Vector2(plusX, y));
            LimitMinusButton.onClick.AddListener(() => StepLimit(-LimitStepMinutes));
            LimitPlusButton.onClick.AddListener(() => StepLimit(LimitStepMinutes));
            RefreshClock();
        }

        // Qualidade da imagem, posição do botão de pular no controle e calibrar: um botão grande e o que ele faz ao lado.
        private void BuildDevice(ref float top)
        {
            var card = Card("Device", -ColumnX, ref top, DeviceH, "Aparelho");
            var x = -CardW * 0.5f + CardPad + TouchPx * 0.5f;
            var textX = x + TouchPx * 0.5f + 24f;
            var textW = CardW * 0.5f - CardPad - textX;
            var y = -CardPad - TitleH - 20f - TouchPx * 0.5f;

            Visual = VisualButton.Create(card, new Vector2(x, y), TouchPx);
            Visual.Button.onClick.AddListener(RefreshDevice);
            Label(card, "VisualText", "Qualidade da imagem", new Vector2(textX, y + 28f), textW);
            _visualValue = Value(card, "VisualValue", new Vector2(textX, y - 30f), textW);

            y -= RowGap;
            PadToggle = MenuKit.OrbButton("PadToggle", card, Mid, new Vector2(x, y), TouchPx, Estilo.Surface, null);
            _padToggleImage = UiKit.Picture("Pad", PadToggle.transform, Estilo.PadFace(PadLayouts.Current(), "A"), Mid, Mid, Vector2.zero, Estilo.PadBox(TouchPx * 0.95f));
            _padToggleImage.raycastTarget = false;
            PadToggle.onClick.AddListener(() => { PadLayouts.Toggle(); RefreshDevice(); });
            Label(card, "PadText", "Controle: botão de pular", new Vector2(textX, y + 28f), textW);
            _padValue = Value(card, "PadValue", new Vector2(textX, y - 30f), textW);

            y -= RowGap;
            CalibrateButton = MenuKit.OrbButton("PadCalibrate", card, Mid, new Vector2(x, y), TouchPx, Estilo.Good, null);
            var cal = UiKit.Picture("Pad", CalibrateButton.transform, Estilo.PadFace(PadMap.FromLayout(LabelLayout.AOnSouth), "", false), Mid, Mid, new Vector2(-12f, 7f), Estilo.PadBox(TouchPx * 0.85f));
            cal.raycastTarget = false;
            UiKit.Picture("A", CalibrateButton.transform, Estilo.PadLetterSprite(PadLabel.A), Mid, Mid, new Vector2(40f, -30f), Vector2.one * 66f).raycastTarget = false;
            CalibrateButton.onClick.AddListener(() => { Close(); CalibrateRequested?.Invoke(); });
            Label(card, "CalibrateText", "Calibrar botões do controle", new Vector2(textX, y), textW, 2);
        }

        // O jogo do perfil escolhido no título: como a câmera mostra o robô e quão difícil é. Muda sem mexer no progresso.
        private void BuildGame(ref float top)
        {
            var card = Card("Game", ColumnX, ref top, GameH, "Jogo do perfil");
            _gameTitle = card.Find("Title").GetComponent<Text>();

            var y = -CardPad - TitleH - 30f;
            Label(card, "ViewText", "Câmera", new Vector2(-CardW * 0.5f + CardPad, y), 600f);
            y -= 30f + 20f + ChipH * 0.5f;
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

            y -= ChipH * 0.5f + 50f;
            Label(card, "DifficultyText", "Dificuldade (corações)", new Vector2(-CardW * 0.5f + CardPad, y), 600f);
            y -= 30f + 20f + ChipH * 0.5f;
            Sprite[] faces = { DifficultyPicker.Calm(), DifficultyPicker.Eager(), DifficultyPicker.Fierce() };
            for (var i = 0; i < 3; i++)
            {
                var level = (DifficultyLevel)i;
                DifficultyButtons[i] = Chip(card, "Difficulty" + i, ChipX(i), y, out _diffChip[i], null, null);
                var face = UiKit.Picture("Face", _diffChip[i].transform, faces[i], Mid, Mid, new Vector2(-50f, 0f), Vector2.one * 96f);
                face.raycastTarget = false;
                UiKit.Picture("Heart", _diffChip[i].transform, Icons.Get("heart"), Mid, Mid, new Vector2(28f, 0f), Vector2.one * 56f).raycastTarget = false;
                var n = Estilo.Number(_diffChip[i].transform, "Hearts", Mid, Mid, new Vector2(74f, 0f), new Vector2(56f, 80f), Estilo.NumberMid);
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
        private void BuildProfiles(ref float top)
        {
            var card = Card("Profiles", ColumnX, ref top, ProfilesH, "Perfis");
            var x0 = -CardW * 0.5f + CardPad;
            for (var slot = 0; slot < ProfileCount; slot++)
            {
                var y = -CardPad - TitleH - 20f - TouchPx * 0.5f - slot * RowGap;
                var badge = Estilo.NumberBadge(card, "Profile" + slot, Estilo.Primary, Mid, Mid, new Vector2(x0 + 45f, y), 90f, slot + 1);
                badge.Back.raycastTarget = false;
                _profileState[slot] = Label(card, "State" + slot, "", new Vector2(x0 + 110f, y), CardW - CardPad * 2f - 110f - DeleteW - 20f);
                var captured = slot;
                var size = new Vector2(DeleteW, TouchPx);
                var button = MenuKit.ToyButton("Delete" + slot, card, DeleteColor, Mid, new Vector2(1f, 0.5f), new Vector2(CardW * 0.5f - CardPad, y), size);
                _deleteText[slot] = UiKit.Label("Text", button.transform, Mid, Mid, Vector2.zero, size - new Vector2(24f, 0f), TextAnchor.MiddleCenter, LabelSize);
                Fit(_deleteText[slot], 1);
                _delete[slot] = button;
                button.onClick.AddListener(() => OnDeleteClicked(captured));
            }
        }

        // ---------------------------------------------------------------- peças

        private static float ChipW => (CardW - CardPad * 2f - ChipGap * 2f) / 3f;

        private static float ChipX(int i) => (i - 1) * (ChipW + ChipGap);

        // Cartão do Estilo com o título no alto à esquerda, empilhado na coluna (top desce). Devolve um ponto no meio
        // do topo do cartão: os filhos (âncora no meio) usam x a partir do centro e y negativo descendo do topo.
        private RectTransform Card(string name, float x, ref float top, float height, string title)
        {
            var card = Estilo.Panel(_content, name, Estilo.Surface, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, -top), new Vector2(CardW, height));
            card.raycastTarget = false;
            top += height + CardGap;
            var body = UiKit.Anchored("Body", card.transform, new Vector2(0.5f, 1f), Mid, Vector2.zero, Vector2.zero);
            var head = UiKit.Label("Title", body, Mid, new Vector2(0f, 0.5f), new Vector2(-CardW * 0.5f + CardPad, -CardPad - TitleH * 0.5f + 8f),
                new Vector2(CardW - CardPad * 2f, TitleH), TextAnchor.MiddleLeft, TitleSize);
            head.text = title;
            head.color = Estilo.Accent;
            return body;
        }

        // Texto que encolhe (até LabelMin) para caber na largura dada, em até lines linhas.
        private static void Fit(Text label, int lines)
        {
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Min(LabelMin, label.fontSize);
            label.resizeTextMaxSize = label.fontSize;
            var rt = label.rectTransform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, label.fontSize * 1.25f * lines);
        }

        private Text Label(RectTransform parent, string name, string text, Vector2 at, float width, int lines = 1)
        {
            var label = UiKit.Label(name, parent, Mid, new Vector2(0f, 0.5f), at, new Vector2(width, 60f), TextAnchor.MiddleLeft, LabelSize);
            label.text = text;
            label.color = Estilo.Cream;
            Fit(label, lines);
            return label;
        }

        // O valor escolhido agora (amarelo, embaixo do nome da linha).
        private Text Value(RectTransform parent, string name, Vector2 at, float width)
        {
            var label = UiKit.Label(name, parent, Mid, new Vector2(0f, 0.5f), at, new Vector2(width, 50f), TextAnchor.MiddleLeft, ValueSize);
            label.color = Estilo.Accent;
            Fit(label, 1);
            return label;
        }

        private Button Step(RectTransform parent, string name, string glyph, Vector2 at)
        {
            var btn = Estilo.Button(parent, name, Estilo.Primary, glyph ?? "minus", Mid, Mid, at, TouchPx, 0.5f);
            // "+" é o menos com mais uma barrinha em pé.
            if (glyph == null)
            {
                var bar = UiKit.Picture("Plus", btn.Icon.transform, btn.Icon.sprite, Mid, Mid, Vector2.zero, btn.Icon.rectTransform.sizeDelta);
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                bar.raycastTarget = false;
            }
            return btn.Button;
        }

        // Ícone do som/música + nome em cima, controle deslizante embaixo, na largura toda do cartão.
        private Slider SliderRow(RectTransform card, string name, string glyph, string title, float y, float value)
        {
            var x0 = -CardW * 0.5f + CardPad;
            UiKit.Picture(name + "Icon", card, Estilo.Glyph(glyph), Mid, Mid, new Vector2(x0 + 45f, y - 40f), Vector2.one * 90f).raycastTarget = false;
            Label(card, name + "Label", title, new Vector2(x0 + 120f, y), CardW - CardPad * 2f - 120f);
            var width = CardW - CardPad * 2f - 120f - 10f;
            return MakeSlider(card, name + "Slider", new Vector2(x0 + 120f + width * 0.5f, y - 80f), width, value);
        }

        private Button Chip(RectTransform card, string name, float x, float y, out Image back, string icon, string text)
        {
            var button = MenuKit.ToyButton(name, card, ChipOff, Mid, Mid, new Vector2(x, y), new Vector2(ChipW, ChipH));
            back = (Image)button.targetGraphic;
            if (icon != null)
                UiKit.Picture("Icon", back.transform, Icons.Get(icon), Mid, Mid, new Vector2(0f, 32f), Vector2.one * 66f).raycastTarget = false;
            if (text != null)
            {
                var label = UiKit.Label("Text", back.transform, Mid, Mid, new Vector2(0f, -36f), new Vector2(ChipW - 16f, 70f), TextAnchor.MiddleCenter, 34);
                label.text = text;
                Fit(label, 2);
                label.resizeTextMinSize = 26;
                label.lineSpacing = 0.85f;
            }
            return button;
        }

        // Óculos: duas lentes (o mesmo desenho que o título usava).
        private static void GogglesPicture(Transform chip)
        {
            foreach (var dx in new[] { -28f, 28f })
                UiKit.Picture("Lens", chip, Icons.Get("ring"), Mid, Mid, new Vector2(dx, 32f), Vector2.one * 54f).raycastTarget = false;
        }

        private Slider MakeSlider(RectTransform parent, string name, Vector2 at, float width, float value)
        {
            var rt = UiKit.Anchored(name, parent, Mid, Mid, at, new Vector2(width, SliderH));
            // Área de toque da altura toda (não só o trilho fino).
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var slider = rt.gameObject.AddComponent<Slider>();
            var track = Estilo.Well(rt, "Background", Mid, Mid, Vector2.zero, new Vector2(width, TrackH));
            track.raycastTarget = true;

            var fillArea = UiKit.Anchored("Fill Area", rt, Mid, Mid, Vector2.zero, new Vector2(width - Estilo.BarInset * 2f, TrackH - Estilo.BarInset * 2f));
            var fill = Estilo.Pill(fillArea, "Fill", Estilo.Accent, Vector2.zero, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;
            fill.raycastTarget = false;

            var handleArea = UiKit.Anchored("Handle Slide Area", rt, Mid, Mid, Vector2.zero, new Vector2(width - SliderH, SliderH));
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

        // Nomes que o adulto entende para o nível do visual (Grafico) e para onde fica o A no controle.
        private static string QualityName(int raysLit) =>
            raysLit >= 3 ? "Alta" : raysLit == 2 ? "Média" : raysLit == 1 ? "Baixa" : "Mínima";

        private void RefreshDevice()
        {
            var map = PadLayouts.Current();
            if (_padToggleImage != null) _padToggleImage.sprite = Estilo.PadFace(map, "A");
            if (_padValue != null)
            {
                var a = map.PositionOf(PadLabel.A);
                _padValue.text = a == FacePos.East ? "A à direita (toque para trocar)" : a == FacePos.South ? "A embaixo (toque para trocar)" : "Calibrado";
            }
            if (_visualValue != null && Visual != null) _visualValue.text = QualityName(Visual.RaysLit) + " (toque para trocar)";
        }

        private void RefreshGame()
        {
            var slot = Slot;
            if (_gameTitle != null) _gameTitle.text = "Jogo do perfil " + (slot + 1);
            var goggles = GogglesSupported?.Invoke() ?? false;
            ViewButtons[2].gameObject.SetActive(goggles);
            // Sem óculos, as duas opções que sobram ficam no meio do cartão.
            for (var i = 0; i < 2; i++)
                ((RectTransform)ViewButtons[i].transform).anchoredPosition = new Vector2(goggles ? ChipX(i) : (i - 0.5f) * (ChipW + ChipGap) * 1.3f, ((RectTransform)ViewButtons[i].transform).anchoredPosition.y);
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
