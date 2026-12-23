using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>Primeira tela, sem texto: jogar, três perfis, botão do óculos e a engrenagem dos pais.</summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        private const int ProfileCount = ParentsPanel.ProfileCount;
        private const float ProfilePx = 260f;
        private const float ProfileGapPx = 340f;
        private const float ProfileBottomPx = 210f;
        private const float PlayPx = 480f;
        private const float PlayUpPx = 90f;
        private const float GogglesWidthPx = 280f;
        private const float GogglesHeightPx = 170f;
        private const float GearPx = 110f;
        private const float GearRingPx = 160f;
        /// <summary>Quanto tempo a engrenagem precisa ficar apertada para abrir a área dos pais.</summary>
        private const float GearHoldSeconds = 2f;
        /// <summary>O eixo precisa passar daqui para trocar de perfil e voltar abaixo de AxisRelease para trocar de novo.</summary>
        private const float AxisPush = 0.5f;
        private const float AxisRelease = 0.3f;

        private static readonly Color Sky = new Color(0.45f, 0.78f, 0.98f);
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
        private readonly Image[] _selectRing = new Image[ProfileCount];
        private readonly Image[] _star = new Image[ProfileCount];
        private Image _gogglesBack;
        private Image _gogglesRing;
        private Image _gearFill;
        private bool _showGoggles = true;
        private bool _gearHeld;
        private float _gearTime;
        private bool _axisArmed = true;
        private bool _jumpWasDown, _toolWasDown;

        /// <summary>Perfil escolhido (0 a 2).</summary>
        public int Slot { get; private set; }
        /// <summary>Verdadeiro se a criança ligou o óculos.</summary>
        public bool Goggles { get; private set; }
        /// <summary>Verdadeiro com a tela visível.</summary>
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;
        /// <summary>Slot e modo de visão escolhidos quando a criança aperta jogar.</summary>
        public event Action<int, ViewMode> PlayRequested;
        /// <summary>Botão de jogar (para testes).</summary>
        public Button PlayButton { get; private set; }
        /// <summary>Botão do óculos (para testes).</summary>
        public Button GogglesButton { get; private set; }
        /// <summary>Botão de cada perfil (para testes).</summary>
        public Button[] ProfileButtons { get; } = new Button[ProfileCount];
        /// <summary>Área dos pais (para testes).</summary>
        public ParentsPanel Parents => _parents;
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

        public void Show()
        {
            RefreshStars();
            _canvas.gameObject.SetActive(true);
            // Um botão que já estava apertado antes de abrir não vale como toque novo.
            var frame = ReadFrame();
            _jumpWasDown = frame.JumpPressed;
            _toolWasDown = frame.SwitchToolPressed;
            _axisArmed = false;
            ResetGear();
        }

        public void Hide()
        {
            _parents.Close();
            ResetGear();
            _canvas.gameObject.SetActive(false);
        }

        /// <summary>Escolhe o perfil (0 a 2); valor fora disso é ignorado.</summary>
        public void Select(int slot)
        {
            if (slot < 0 || slot >= ProfileCount) return;
            Slot = slot;
            for (var i = 0; i < ProfileCount; i++) _selectRing[i].enabled = i == slot;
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

            var sky = MenuKit.Stretch("Sky", transform).gameObject.AddComponent<Image>();
            sky.color = Sky;
            sky.raycastTarget = true;

            BuildPlay();
            BuildProfiles();
            BuildGoggles();
            BuildGear();

            // O painel dos pais é irmão (tem canvas próprio, por cima do título).
            _parents = ParentsPanel.Create(store, transform.parent);
            _parents.ProfileDeleted += _ => RefreshStars();

            Select(FirstSavedSlot());
            RefreshStars();
        }

        private void BuildPlay()
        {
            var center = new Vector2(0.5f, 0.5f);
            var back = UiKit.Picture("PlayButton", transform, Icons.Get("circle"), center, center,
                new Vector2(0f, PlayUpPx), new Vector2(PlayPx, PlayPx));
            back.color = Yellow;
            back.raycastTarget = true;
            var icon = UiKit.Picture("Icon", back.transform, Icons.Get("play"), center, center, Vector2.zero,
                new Vector2(PlayPx * 0.55f, PlayPx * 0.55f));
            icon.color = new Color(0.55f, 0.3f, 0.05f);
            PlayButton = back.gameObject.AddComponent<Button>();
            PlayButton.targetGraphic = back;
            PlayButton.onClick.AddListener(RequestPlay);
        }

        private void BuildProfiles()
        {
            var anchor = new Vector2(0.5f, 0f);
            for (var i = 0; i < ProfileCount; i++)
            {
                var x = (i - 1) * ProfileGapPx;
                var pos = new Vector2(x, ProfileBottomPx);
                var ring = UiKit.Picture("Selected" + i, transform, Icons.Get("ring"), anchor, new Vector2(0.5f, 0.5f), pos,
                    new Vector2(ProfilePx + 70f, ProfilePx + 70f));
                ring.color = Yellow;
                _selectRing[i] = ring;

                var face = UiKit.Picture("Profile" + i, transform, Icons.Get("circle"), anchor, new Vector2(0.5f, 0.5f), pos,
                    new Vector2(ProfilePx, ProfilePx));
                face.color = ProfileColors[i];
                face.raycastTarget = true;
                // Rostinho de robô: dois olhos brancos.
                var eye = ProfilePx * 0.2f;
                var c = new Vector2(0.5f, 0.5f);
                UiKit.Picture("EyeL", face.transform, Icons.Get("circle"), c, c, new Vector2(-ProfilePx * 0.18f, ProfilePx * 0.08f),
                    new Vector2(eye, eye));
                UiKit.Picture("EyeR", face.transform, Icons.Get("circle"), c, c, new Vector2(ProfilePx * 0.18f, ProfilePx * 0.08f),
                    new Vector2(eye, eye));
                var star = UiKit.Picture("Star", face.transform, Icons.Get("star-mono"), c, c,
                    new Vector2(ProfilePx * 0.36f, ProfilePx * 0.36f), new Vector2(ProfilePx * 0.34f, ProfilePx * 0.34f));
                star.color = Yellow;
                _star[i] = star;

                var button = face.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                var slot = i;
                button.onClick.AddListener(() => Select(slot));
                ProfileButtons[i] = button;
            }
        }

        private void BuildGoggles()
        {
            var anchor = new Vector2(1f, 0f);
            var pivot = new Vector2(0.5f, 0.5f);
            var pos = new Vector2(-190f, 140f);
            _gogglesRing = UiKit.Panel("GogglesOn", transform, Yellow, anchor, pivot, pos,
                new Vector2(GogglesWidthPx + 40f, GogglesHeightPx + 40f));
            _gogglesRing.enabled = false;
            _gogglesBack = UiKit.Panel("GogglesButton", transform, new Color(0.25f, 0.2f, 0.45f), anchor, pivot, pos,
                new Vector2(GogglesWidthPx, GogglesHeightPx));
            _gogglesBack.raycastTarget = true;
            var c = new Vector2(0.5f, 0.5f);
            var lens = GogglesHeightPx * 0.78f;
            UiKit.Picture("LensL", _gogglesBack.transform, Icons.Get("ring"), c, c, new Vector2(-GogglesWidthPx * 0.23f, 0f),
                new Vector2(lens, lens));
            UiKit.Picture("LensR", _gogglesBack.transform, Icons.Get("ring"), c, c, new Vector2(GogglesWidthPx * 0.23f, 0f),
                new Vector2(lens, lens));
            GogglesButton = _gogglesBack.gameObject.AddComponent<Button>();
            GogglesButton.targetGraphic = _gogglesBack;
            GogglesButton.onClick.AddListener(() => SetGoggles(!Goggles));
        }

        private void BuildGear()
        {
            var anchor = new Vector2(1f, 1f);
            var pivot = new Vector2(0.5f, 0.5f);
            var pos = new Vector2(-110f, -110f);
            var back = UiKit.Picture("GearButton", transform, Icons.Get("circle"), anchor, pivot, pos, new Vector2(GearPx, GearPx));
            back.color = new Color(1f, 1f, 1f, 0.35f);
            back.raycastTarget = true;
            var c = new Vector2(0.5f, 0.5f);
            var icon = UiKit.Picture("Icon", back.transform, Icons.Get("gear-mono"), c, c, Vector2.zero,
                new Vector2(GearPx * 0.7f, GearPx * 0.7f));
            icon.color = new Color(0.25f, 0.2f, 0.45f);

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

        private void RefreshStars()
        {
            for (var i = 0; i < ProfileCount; i++) _star[i].enabled = _store != null && _store.Exists(i);
        }

        private void RequestPlay() =>
            PlayRequested?.Invoke(Slot, Goggles && _showGoggles ? ViewMode.Goggles : ViewMode.Screen);

        private void ResetGear()
        {
            _gearHeld = false;
            _gearTime = 0f;
            if (_gearFill != null) _gearFill.fillAmount = 0f;
        }

        private InputFrame ReadFrame() => _game.Input != null ? _game.Input.Frame : default;

        private void Update()
        {
            UpdateGear();
            if (_parents.IsOpen) return;

            var frame = ReadFrame();
            var jump = frame.JumpPressed && !_jumpWasDown;
            var tool = frame.SwitchToolPressed && !_toolWasDown;
            _jumpWasDown = frame.JumpPressed;
            _toolWasDown = frame.SwitchToolPressed;

            // Uma troca por empurrão: só rearma quando o eixo volta perto do meio.
            var x = frame.Move.x;
            if (Mathf.Abs(x) < AxisRelease) _axisArmed = true;
            else if (_axisArmed && Mathf.Abs(x) >= AxisPush)
            {
                _axisArmed = false;
                Select(Mathf.Clamp(Slot + (x > 0f ? 1 : -1), 0, ProfileCount - 1));
            }

            if (tool && _showGoggles) SetGoggles(!Goggles);
            if (jump) PlayButton.onClick.Invoke();
        }

        private void UpdateGear()
        {
            if (!_gearHeld) return;
            _gearTime += Time.unscaledDeltaTime;
            _gearFill.fillAmount = GearProgress;
            if (_gearTime < GearHoldSeconds) return;
            ResetGear();
            _parents.Open();
        }

        private void OnDestroy()
        {
            if (_parents != null) Destroy(_parents.gameObject);
            if (_eventSystem != null) Destroy(_eventSystem);
        }
    }
}
