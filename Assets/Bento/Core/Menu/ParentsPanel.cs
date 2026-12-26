using System;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>Área dos pais: volumes, visual, tempo jogado hoje com limite e apagar perfis. Único lugar com texto.</summary>
    public sealed class ParentsPanel : MonoBehaviour
    {
        public const string MusicKey = "bento.music";
        public const string SfxKey = "bento.sfx";
        public const float DefaultMusic = 0.35f;
        public const float DefaultSfx = 1f;
        /// <summary>Quantos perfis existem (slots 0 a 2).</summary>
        public const int ProfileCount = 3;

        private const float PanelWidthPx = 1100f;
        private const float PanelHeightPx = 1040f;
        private const float RowWidthPx = 760f;
        private const float RowHeightPx = 96f;
        private const float ClockRowY = 440f;
        private const float StepButtonPx = 96f;
        private const int LimitStepMinutes = 10;
        private const float VisualPx = 130f;                              // botão do visual (brilho de três raios)
        private static readonly Vector2 VisualAtPx = new Vector2(455f, 200f); // à direita dos volumes

        private static readonly Vector2 PadToggleAtPx = new Vector2(455f, 350f);   // acima do visual
        private static readonly Vector2 PadCalibrateAtPx = new Vector2(455f, 60f);   // coluna dos botões do visual e do layout, longe da linha de apagar perfil

        private static readonly Color DeleteColor = MenuKit.Slate;
        private static readonly Color ConfirmColor = MenuKit.Red;
        private static readonly Color DividerColor = new Color(1f, 1f, 1f, 0.12f);
        private static readonly float[] DividerY = { 392f, 8f };

        private ISaveStore _store;
        private GameObject _panel;
        private GameObject _eventSystem;
        private readonly Button[] _delete = new Button[ProfileCount];
        private readonly Text[] _deleteText = new Text[ProfileCount];
        private int _armedSlot = -1;
        private SessionClock _clock;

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
            _panel.SetActive(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _armedSlot = -1;
            _panel.SetActive(false);
        }

        private void Init(ISaveStore store)
        {
            _store = store;
            _eventSystem = MenuKit.EnsureEventSystem(transform);

            var dim = MenuKit.Stretch("Panel", transform);
            _panel = dim.gameObject;
            var dimImage = _panel.AddComponent<Image>();
            dimImage.color = new Color(0.05f, 0.03f, 0.1f, 0.8f);

            var center = new Vector2(0.5f, 0.5f);
            var card = MenuKit.Toy("Card", _panel.transform, MenuKit.PanelDark, center, center, Vector2.zero,
                new Vector2(PanelWidthPx, PanelHeightPx), false);
            // Faixas finas separam os três blocos: tempo, sons e perfis.
            foreach (var y in DividerY)
                UiKit.Panel("Divider", _panel.transform, DividerColor, center, center, new Vector2(0f, y), new Vector2(RowWidthPx, 4f));

            BuildClockRow();

            AddLabel("MusicLabel", "Música", 340f);
            MusicSlider = MakeSlider("MusicSlider", 250f, SavedMusic);
            MusicSlider.onValueChanged.AddListener(value =>
            {
                PlayerPrefs.SetFloat(MusicKey, value);
                MusicChanged?.Invoke(value);
            });

            AddLabel("SfxLabel", "Sons", 150f);
            SfxSlider = MakeSlider("SfxSlider", 60f, SavedSfx);
            SfxSlider.onValueChanged.AddListener(value =>
            {
                PlayerPrefs.SetFloat(SfxKey, value);
                SfxChanged?.Invoke(value);
            });

            Visual = VisualButton.Create(_panel.transform, VisualAtPx, VisualPx);
            BuildPadButtons();

            for (var slot = 0; slot < ProfileCount; slot++)
            {
                var captured = slot;
                _delete[slot] = MakeButton("Delete" + slot, "Apagar perfil " + (slot + 1), -70f - slot * 120f,
                    DeleteColor, out _deleteText[slot]);
                _delete[slot].onClick.AddListener(() => OnDeleteClicked(captured));
            }

            CloseButton = MakeButton("CloseButton", "Fechar", -430f, MenuKit.Green, out _);
            CloseButton.onClick.AddListener(() => { if (CoverClose == null) Close(); else CoverClose(Close); });
            _panel.SetActive(false);
        }

        private Image _padToggleImage;

        // Joystick: o desenho do controle com a letra A acesa na posição de agora (toque troca embaixo/direita) e o botão de calibrar.
        private void BuildPadButtons()
        {
            var center = new Vector2(0.5f, 0.5f);
            PadToggle = MenuKit.OrbButton("PadToggle", _panel.transform, center, PadToggleAtPx, VisualPx, MenuKit.PanelDark, null);
            var picture = UiKit.Picture("Pad", PadToggle.transform, Estilo.PadFace(PadLayouts.Current(), "A"), center, center, Vector2.zero, Estilo.PadBox(VisualPx * 0.95f));
            picture.raycastTarget = false;
            _padToggleImage = picture;
            PadToggle.onClick.AddListener(() => { PadLayouts.Toggle(); RefreshPad(); });
            CalibrateButton = MenuKit.OrbButton("PadCalibrate", _panel.transform, center, PadCalibrateAtPx, VisualPx, MenuKit.Green, null);
            var cal = UiKit.Picture("Pad", CalibrateButton.transform, Estilo.PadFace(PadMap.FromLayout(LabelLayout.AOnSouth), "", false), center, center, new Vector2(-8f, 5f), Estilo.PadBox(VisualPx * 0.85f));
            cal.raycastTarget = false;
            var letter = UiKit.Picture("A", CalibrateButton.transform, Estilo.PadLetterSprite(PadLabel.A), center, center, new Vector2(38f, -27f), Vector2.one * 64f);
            letter.raycastTarget = false;
            CalibrateButton.onClick.AddListener(() => { Close(); CalibrateRequested?.Invoke(); });
        }

        private void RefreshPad()
        {
            if (_padToggleImage != null) _padToggleImage.sprite = Estilo.PadFace(PadLayouts.Current(), "A");
        }

        // Linha dos pais: relógio, minutos jogados hoje e o limite com - e +. Só ícones e números.
        private void BuildClockRow()
        {
            var center = new Vector2(0.5f, 0.5f);
            var face = UiKit.Picture("ClockIcon", _panel.transform, Icons.Get("circle"), center, center,
                new Vector2(-330f, ClockRowY), new Vector2(84f, 84f));
            face.color = Color.white;
            var ink = new Color(0.14f, 0.12f, 0.24f);
            UiKit.Panel("MinuteHand", face.transform, ink, center, new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(8f, 32f));
            var hourHand = UiKit.Panel("HourHand", face.transform, ink, center, new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(8f, 22f));
            hourHand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);

            MinutesLabel = UiKit.Label("Minutes", _panel.transform, center, center, new Vector2(-200f, ClockRowY),
                new Vector2(200f, 80f), TextAnchor.MiddleLeft, 56);

            LimitMinusButton = MakeStepButton("LimitMinus", "-", 40f);
            LimitLabel = UiKit.Label("Limit", _panel.transform, center, center, new Vector2(200f, ClockRowY),
                new Vector2(140f, 80f), TextAnchor.MiddleCenter, 56);
            LimitPlusButton = MakeStepButton("LimitPlus", "+", 360f);
            LimitMinusButton.onClick.AddListener(() => StepLimit(-LimitStepMinutes));
            LimitPlusButton.onClick.AddListener(() => StepLimit(LimitStepMinutes));
            RefreshClock();
        }

        private Button MakeStepButton(string name, string text, float x)
        {
            var center = new Vector2(0.5f, 0.5f);
            var back = MenuKit.Orb(name, _panel.transform, center, new Vector2(x, ClockRowY), StepButtonPx, DeleteColor);
            var label = UiKit.Label("Text", back.transform, center, center, Vector2.zero,
                new Vector2(StepButtonPx, StepButtonPx), TextAnchor.MiddleCenter, 60);
            label.text = text;
            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;
            return button;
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
            ProfileDeleted?.Invoke(slot);
        }

        private void RefreshDeleteButtons()
        {
            for (var slot = 0; slot < ProfileCount; slot++)
            {
                var button = _delete[slot];
                button.gameObject.SetActive(_store != null && _store.Exists(slot));
                var armed = slot == _armedSlot;
                _deleteText[slot].text = armed ? "Tem certeza?" : "Apagar perfil " + (slot + 1);
                ((Image)button.targetGraphic).color = armed ? ConfirmColor : DeleteColor;
            }
        }

        private void AddLabel(string name, string text, float y)
        {
            var center = new Vector2(0.5f, 0.5f);
            var label = UiKit.Label(name, _panel.transform, center, center, new Vector2(0f, y),
                new Vector2(RowWidthPx, 70f), TextAnchor.MiddleLeft, 46);
            label.text = text;
            label.rectTransform.anchoredPosition = new Vector2(0f, y);
        }

        private Button MakeButton(string name, string text, float y, Color color, out Text label)
        {
            var center = new Vector2(0.5f, 0.5f);
            var button = MenuKit.ToyButton(name, _panel.transform, color, center, center, new Vector2(0f, y),
                new Vector2(RowWidthPx, RowHeightPx));
            label = UiKit.Label("Text", button.transform, center, center, Vector2.zero,
                new Vector2(RowWidthPx, RowHeightPx), TextAnchor.MiddleCenter, 44);
            label.text = text;
            return button;
        }

        private Slider MakeSlider(string name, float y, float value)
        {
            var center = new Vector2(0.5f, 0.5f);
            var rt = UiKit.Anchored(name, _panel.transform, center, center, new Vector2(0f, y), new Vector2(RowWidthPx, 56f));
            var slider = rt.gameObject.AddComponent<Slider>();

            var back = UiKit.Panel("Background", rt, new Color(0.3f, 0.28f, 0.45f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RowWidthPx, 28f));
            back.raycastTarget = true;

            var fillArea = MenuKit.Stretch("Fill Area", rt);
            fillArea.offsetMin = new Vector2(0f, 14f);
            fillArea.offsetMax = new Vector2(0f, -14f);
            var fill = UiKit.Panel("Fill", fillArea, new Color(1f, 0.82f, 0.2f), Vector2.zero, new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(10f, 0f));
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

            var handleArea = MenuKit.Stretch("Handle Slide Area", rt);
            handleArea.offsetMin = new Vector2(28f, 0f);
            handleArea.offsetMax = new Vector2(-28f, 0f);
            var handle = UiKit.Picture("Handle", handleArea, Icons.Get("circle"), new Vector2(0f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            handle.raycastTarget = true;

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
            return slider;
        }

        private void OnDestroy()
        {
            if (_eventSystem != null) Destroy(_eventSystem);
        }
    }
}
