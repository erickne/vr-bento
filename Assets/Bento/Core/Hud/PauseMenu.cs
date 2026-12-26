using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Pausa em tela cheia, só com ícones: a fase (tarefas, achados, segredos, itens, mapa, tempo) em cima e as ações
    /// grandes embaixo (sair, recomeçar, ajuda, continuar, som, música, vista). A pausa congela a criança, não o tempo.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        private const float StageW = 1400f, StageH = 920f, StageMaxW = 2300f, StageMargin = 40f;
        private static Vector2 StagePx => new Vector2(StageW, StageH);
        private const float ActionY = -325f, ActionPx = 150f, PlayPx = 196f;
        private const float StickDeadzone = 0.6f;
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        private GameContext _game;
        private GameObject _panel;
        private RectTransform _stage;
        private RectTransform _infoHost;
        private PauseInfo _info;
        private LevelBrief _brief;
        private float _stageW = StageW, _stageHigh = StageH;
        private readonly List<(RectTransform Rect, float X)> _actionSpots = new List<(RectTransform, float)>();
        private GameObject _eventSystem;
        private bool _pauseWasDown, _jumpWasDown, _interactWasDown, _stickHeld;
        private Estilo.Btn _exit, _restart, _help, _play, _sound, _music, _cancel, _confirm, _helpClose;
        private GameObject _confirmPanel, _helpPanel;
        private RectTransform _touchHelp, _padHelp;
        private readonly List<Action<bool>> _focusables = new List<Action<bool>>();
        private readonly List<Button> _focusButtons = new List<Button>();
        private int _focus;
        private int _infoFocusCount;

        /// <summary>Verdadeiro com o menu aberto.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>Disparado quando a criança confirma sair para o título.</summary>
        public event Action HomeRequested;
        /// <summary>Disparado quando a criança pede para voltar ao último ponto salvo da fase (sem perder coração).</summary>
        public event Action RestartRequested;
        /// <summary>Som dos efeitos ligado (true) ou desligado (false) pela criança.</summary>
        public event Action<bool> SoundToggled;
        /// <summary>Música ligada (true) ou desligada (false) pela criança.</summary>
        public event Action<bool> MusicToggled;
        /// <summary>Botão de continuar (para testes).</summary>
        public Button PlayButton { get; private set; }
        /// <summary>O "sim" da pergunta de sair: dispara HomeRequested (para testes).</summary>
        public Button HomeButton { get; private set; }
        /// <summary>O botão de sair, que abre a pergunta (para testes).</summary>
        public Button ExitButton => _exit.Button;
        /// <summary>O botão de recomeçar do ponto salvo (para testes).</summary>
        public Button RestartButton => _restart.Button;
        /// <summary>O botão de ajuda dos controles (para testes).</summary>
        public Button HelpButton => _help.Button;
        /// <summary>O botão de som dos efeitos (para testes).</summary>
        public Button SoundButton => _sound.Button;
        /// <summary>O botão da música (para testes).</summary>
        public Button MusicButton => _music.Button;
        /// <summary>Botão de vista: mostra a vista atual; o toque pede a outra (para testes).</summary>
        public ViewButton ViewButton { get; private set; }
        /// <summary>A criança pediu a outra vista (Screen ou FirstPerson); quem ouve troca a câmera e guarda no perfil.</summary>
        public event Action<ViewMode> ViewRequested;
        /// <summary>Efeitos ligados agora.</summary>
        public bool SoundOn { get; private set; } = true;
        /// <summary>Música ligada agora.</summary>
        public bool MusicOn { get; private set; } = true;
        /// <summary>A pergunta de sair está na tela (para testes).</summary>
        public bool ConfirmShown => _confirmPanel != null && _confirmPanel.activeSelf;
        /// <summary>A ajuda dos controles está na tela (para testes).</summary>
        public bool HelpShown => _helpPanel != null && _helpPanel.activeSelf;
        /// <summary>Índice do botão com foco do joystick, na ordem sair, recomeçar, ajuda, continuar, som, música, vista (para testes).</summary>
        public int FocusIndex => _focus;
        /// <summary>As informações da fase estão montadas na pausa (para testes).</summary>
        public bool InfoShown => _info != null;
        /// <summary>Quantas barras de progresso a pausa mostra: tarefas e achados (para testes).</summary>
        public int InfoBarCount => _info != null ? _info.BarCount : 0;
        /// <summary>O mapa da fase foi montado (para testes).</summary>
        public bool MapShown => _info != null && _info.Map != null;
        /// <summary>Escala que o palco da pausa usa para caber na tela, 0 a 1 (para testes).</summary>
        public float StageScale => _stage != null ? _stage.localScale.x : 1f;

        // A vista atual sai da câmera: óculos, primeira pessoa na tela ou terceira pessoa.
        private ViewMode CurrentView
        {
            get
            {
                var cam = _game.Camera;
                if (cam == null || !cam.FirstPerson) return ViewMode.Screen;
                return cam.Goggles ? ViewMode.Goggles : ViewMode.FirstPerson;
            }
        }

        /// <summary>Cria o menu, fechado, como filho de parent.</summary>
        public static PauseMenu Create(GameContext game, Transform parent)
        {
            var canvas = UiKit.OverlayCanvas("PauseMenu", parent, 200, true);
            var menu = canvas.gameObject.AddComponent<PauseMenu>();
            menu.Init(game);
            return menu;
        }

        /// <summary>Liga a pausa ao resumo da fase de agora (chamar a cada fase nova). Null apaga as informações.</summary>
        public void Bind(LevelBrief brief)
        {
            _brief = brief;
            // Os chips da caixa de ferramentas moram no fim da ordem do foco: saem com a fase e voltam com a nova.
            if (_infoFocusCount > 0)
            {
                _focusButtons.RemoveRange(_focusButtons.Count - _infoFocusCount, _infoFocusCount);
                _focusables.RemoveRange(_focusables.Count - _infoFocusCount, _infoFocusCount);
                _infoFocusCount = 0;
                if (_focus >= _focusables.Count) _focus = Mathf.Max(0, _focusables.Count - 1);
            }
            if (_info != null) { _info.Dispose(); UiKit.Kill(_info.Root.gameObject); _info = null; }
            if (brief != null) _info = new PauseInfo(_game, brief, _infoHost, _stageW);
            if (_info != null)
                foreach (var f in _info.Focusables) { AddFocus(f.Button, f.Focus); _infoFocusCount++; }
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            _panel.SetActive(true);
            FitStage();
            HideOverlays();
            ViewButton.Show(CurrentView);
            SetFocus(_focusButtons.IndexOf(PlayButton));
            _info?.Refresh(0f, true);
            _game.Audio?.Play(Cue.UiOpen);
            if (_game.Player != null) _game.Player.Frozen = true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _panel.SetActive(false);
            _game.Audio?.Play(Cue.UiClose);
            if (_game.Player != null) _game.Player.Frozen = false;
        }

        private void Init(GameContext game)
        {
            _game = game;
            if (EventSystem.current == null)
            {
                _eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                _eventSystem.transform.SetParent(transform, false);
            }

            _panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)_panel.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            _panel.GetComponent<Image>().color = Estilo.Scrim;

            var stage = new GameObject("Stage", typeof(RectTransform), typeof(StageFit));
            stage.transform.SetParent(_panel.transform, false);
            _stage = (RectTransform)stage.transform;
            stage.GetComponent<StageFit>().Set(StagePx);
            _infoHost = UiKit.Anchored("InfoHost", _stage, Mid, Mid, Vector2.zero, StagePx);

            BuildActions();
            BuildConfirm();
            BuildHelp();
            _panel.SetActive(false);
        }

        // Os botões grandes de baixo: sair e recomeçar e ajuda à esquerda, continuar no meio, som, música e vista à direita.
        private void BuildActions()
        {
            _exit = Estilo.Button(_stage, "ExitButton", Estilo.Bad, "home", Mid, Mid, new Vector2(-585f, ActionY), ActionPx);
            _restart = Estilo.Button(_stage, "RestartButton", Estilo.Warn, "restart", Mid, Mid, new Vector2(-405f, ActionY), ActionPx);
            _help = Estilo.Button(_stage, "HelpButton", Estilo.Primary, "pad", Mid, Mid, new Vector2(-225f, ActionY), ActionPx);
            _play = Estilo.Button(_stage, "PlayButton", Estilo.Good, "play", Mid, Mid, new Vector2(0f, ActionY), PlayPx);
            _sound = Estilo.Button(_stage, "SoundButton", Estilo.Primary, "sound", Mid, Mid, new Vector2(225f, ActionY), ActionPx);
            _music = Estilo.Button(_stage, "MusicButton", Estilo.Primary, "music", Mid, Mid, new Vector2(405f, ActionY), ActionPx);
            ViewButton = ViewButton.Create("ViewButton", _stage, Mid, new Vector2(585f, ActionY), Vector2.one * ActionPx);
            PlayButton = _play.Button;
            _actionSpots.Add((_exit.Root, -585f)); _actionSpots.Add((_restart.Root, -405f)); _actionSpots.Add((_help.Root, -225f));
            _actionSpots.Add((_sound.Root, 225f)); _actionSpots.Add((_music.Root, 405f)); _actionSpots.Add((ViewButton.Rect, 585f));

            _play.Button.onClick.AddListener(Close);
            _exit.Button.onClick.AddListener(() => { Tap(); ShowConfirm(); });
            _restart.Button.onClick.AddListener(() => { Tap(); Close(); RestartRequested?.Invoke(); });
            _help.Button.onClick.AddListener(() => { Tap(); ShowHelp(); });
            _sound.Button.onClick.AddListener(() => { Tap(); SoundOn = !SoundOn; Paint(_sound, SoundOn, "sound", "sound-off"); SoundToggled?.Invoke(SoundOn); });
            _music.Button.onClick.AddListener(() => { Tap(); MusicOn = !MusicOn; Paint(_music, MusicOn, "music", "music-off"); MusicToggled?.Invoke(MusicOn); });
            ViewButton.Button.onClick.AddListener(() =>
            {
                Tap();
                ViewRequested?.Invoke(ViewChoice.Other(CurrentView));
            });

            // Ordem do foco do joystick, da esquerda para a direita.
            AddFocus(_exit.Button, on => _exit.SetFocus(on));
            AddFocus(_restart.Button, on => _restart.SetFocus(on));
            AddFocus(_help.Button, on => _help.SetFocus(on));
            AddFocus(_play.Button, on => _play.SetFocus(on));
            AddFocus(_sound.Button, on => _sound.SetFocus(on));
            AddFocus(_music.Button, on => _music.SetFocus(on));
            AddFocus(ViewButton.Button, on => ViewButton.SetFocus(on));
        }

        private void AddFocus(Button button, Action<bool> focus) { _focusButtons.Add(button); _focusables.Add(focus); }

        // Liga/desliga a cara do botão: azul aceso ou lilás apagado, com o ícone de cada estado.
        private static void Paint(Estilo.Btn btn, bool on, string onIcon, string offIcon)
        {
            btn.Back.sprite = Estilo.SpriteDisc(on ? Estilo.Primary : Estilo.Locked);
            btn.Icon.sprite = Estilo.Glyph(on ? onIcon : offIcon);
        }

        private void Tap() => _game.Audio?.Play(Cue.UiTap);

        // Pergunta de sair: casa ao lado de um "não" vermelho e um "sim" verde. O foco começa no "não".
        // Telas largas (21:9): o palco ocupa a largura da área segura e os painéis dos lados crescem; os botões se afastam um pouco.
        private void FitStage()
        {
            var safe = Screen.width > 0 ? Screen.safeArea.width / Screen.width : 1f;
            var wanted = Mathf.Clamp(MenuKit.CanvasSize().x * safe - StageMargin, StageW, StageMaxW);
            // Normal e difícil ganham uma fileira de ferramentas embaixo: o palco cresce (e encolhe para caber no 4:3).
            var high = StageH + (_game.Items.Mode != BarMode.Free ? PauseInfo.ToolStripExtra : 0f);
            if (Mathf.Abs(wanted - _stageW) < 1f && Mathf.Abs(high - _stageHigh) < 1f) return;
            _stageW = wanted;
            _stageHigh = high;
            _stage.GetComponent<StageFit>().Set(new Vector2(_stageW, high));
            _infoHost.sizeDelta = new Vector2(_stageW, high);
            var k = Mathf.Min(1.3f, _stageW / StageW);
            foreach (var spot in _actionSpots) spot.Rect.anchoredPosition = new Vector2(spot.X * k, spot.Rect.anchoredPosition.y);
            if (_brief != null) Bind(_brief);
        }

        private void BuildConfirm()
        {
            _confirmPanel = new GameObject("Confirm", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)_confirmPanel.transform;
            rt.SetParent(_stage, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Mid;
            rt.sizeDelta = StagePx * 2f;
            _confirmPanel.GetComponent<Image>().color = new Color(Estilo.Ink.r, Estilo.Ink.g, Estilo.Ink.b, 0.72f);
            Estilo.Panel(rt, "Card", Estilo.Surface, Mid, Mid, Vector2.zero, new Vector2(640f, 460f));
            UiKit.Picture("Home", rt, Icons.Get("home"), Mid, Mid, new Vector2(0f, 95f), Vector2.one * 150f).raycastTarget = false;
            _cancel = Estilo.Button(rt, "CancelButton", Estilo.Bad, "cross", Mid, Mid, new Vector2(-140f, -105f), ActionPx);
            _confirm = Estilo.Button(rt, "ConfirmButton", Estilo.Good, "check", Mid, Mid, new Vector2(140f, -105f), ActionPx);
            HomeButton = _confirm.Button;
            _cancel.Button.onClick.AddListener(() => { Tap(); _confirmPanel.SetActive(false); });
            HomeButton.onClick.AddListener(() => { Tap(); HomeRequested?.Invoke(); });
            _confirmPanel.SetActive(false);
        }

        private void ShowConfirm()
        {
            _confirmPanel.SetActive(true);
            SetConfirmFocus(false);
        }

        private void SetConfirmFocus(bool yes)
        {
            _cancel.SetFocus(!yes);
            _confirm.SetFocus(yes);
        }

        // Ajuda dos controles: seis cartões com o desenho de cada botão da tela de toque.
        private void BuildHelp()
        {
            _helpPanel = new GameObject("Help", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)_helpPanel.transform;
            rt.SetParent(_stage, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Mid;
            rt.sizeDelta = StagePx * 2f;
            _helpPanel.GetComponent<Image>().color = new Color(Estilo.Ink.r, Estilo.Ink.g, Estilo.Ink.b, 0.8f);
            // Dois jogos de cartões: o do toque (abaixo) e o do joystick, refeito a cada abertura com a tabela de letras de agora.
            _touchHelp = UiKit.Anchored("TouchCard", rt, Mid, Mid, Vector2.zero, Vector2.zero);
            _padHelp = UiKit.Anchored("PadCard", rt, Mid, Mid, Vector2.zero, Vector2.zero);
            var touchRoot = _touchHelp;
            Estilo.Panel(touchRoot, "Card", Estilo.Surface, Mid, Mid, Vector2.zero, new Vector2(1240f, 780f));
            var icons = new[] { "swipe", "jump", "bolt", "hand", "speed", "backpack" };
            var colors = new[] { Estilo.WellColor, Estilo.Good, Estilo.Accent, Estilo.Primary, Estilo.Warn, Estilo.Cream };
            for (var i = 0; i < icons.Length; i++)
            {
                var x = (i % 3 - 1) * 390f;
                var y = i < 3 ? 195f : -45f;
                var cell = Estilo.Well(touchRoot, "Cell" + i, Mid, Mid, new Vector2(x, y), new Vector2(360f, 220f));
                var disc = UiKit.Picture("Disc", cell.transform, Estilo.SpriteDisc(i == 0 ? Estilo.Locked : colors[i]), Mid, Mid, new Vector2(0f, 2f), Vector2.one * 150f);
                var sprite = icons[i] == "bolt" ? TouchSprites.Bolt : Estilo.Glyph(icons[i]);
                var glyph = UiKit.Picture("Glyph", disc.transform, sprite, Mid, Mid, new Vector2(0f, 4f), Vector2.one * 96f);
                glyph.raycastTarget = false;
                if (icons[i] == "bolt") glyph.color = Estilo.Ink;
            }
            BuildPadHelp();
            _helpClose = Estilo.Button(rt, "CloseHelp", Estilo.Good, "check", Mid, Mid, new Vector2(0f, -280f), 120f);
            _helpClose.SetFocus(true);
            _helpClose.Button.onClick.AddListener(() => { Tap(); _helpPanel.SetActive(false); });
            _helpPanel.SetActive(false);
        }

        /// <summary>Ajuda do joystick: cada peça acesa no controle e, ao lado, o que ela faz (nove cartões, só desenhos).</summary>
        private void BuildPadHelp()
        {
            foreach (Transform old in _padHelp) UiKit.Kill(old.gameObject);
            var map = PadLayouts.Current();
            Estilo.Panel(_padHelp, "Card", Estilo.Surface, Mid, Mid, new Vector2(0f, 60f), new Vector2(1240f, 640f));
            // peça acesa, desenho da função, cor do disco
            var cells = new[]
            {
                ("MOVE", "swipe", Estilo.Locked), ("A", "jump", Estilo.Good), ("B", "hand", Estilo.Primary),
                ("X", "bolt", Estilo.Accent), ("Y", "backpack", Estilo.Cream), ("RT", "hand", Estilo.Primary),
                ("LT", "speed", Estilo.Warn), ("L1", "backpack", Estilo.Cream), ("R1", "backpack", Estilo.Cream),
            };
            for (var i = 0; i < cells.Length; i++)
            {
                var x = (i % 3 - 1) * 390f;
                var y = 260f - (i / 3) * 190f;
                var cell = Estilo.Well(_padHelp, "PadCell" + i, Mid, Mid, new Vector2(x, y), new Vector2(360f, 170f));
                var pic = UiKit.Picture("Pad", cell.transform, Estilo.PadFace(map, cells[i].Item1), Mid, Mid, new Vector2(-85f, 0f), Estilo.PadBox(200f));
                pic.raycastTarget = false;
                var disc = UiKit.Picture("Disc", cell.transform, Estilo.SpriteDisc(cells[i].Item3), Mid, Mid, new Vector2(125f, 0f), Vector2.one * 100f);
                var sprite = cells[i].Item2 == "bolt" ? TouchSprites.Bolt : Estilo.Glyph(cells[i].Item2);
                var glyph = UiKit.Picture("Glyph", disc.transform, sprite, Mid, Mid, new Vector2(0f, 3f), Vector2.one * 64f);
                glyph.raycastTarget = false;
                if (cells[i].Item2 == "bolt") glyph.color = Estilo.Ink;
            }
        }

        // Mostra o cartão do joystick (refeito com as letras de agora) quando é o joystick que manda; senão o do toque.
        private void ShowHelp()
        {
            var pad = _game.Input != null && _game.Input.Device == InputDeviceKind.Gamepad;
            if (pad) BuildPadHelp();
            _padHelp.gameObject.SetActive(pad);
            _touchHelp.gameObject.SetActive(!pad);
            _helpPanel.SetActive(true);
        }

        /// <summary>A ajuda está mostrando o cartão do joystick (para testes e fotos).</summary>
        public bool PadHelpShown => HelpShown && _padHelp.gameObject.activeSelf;

        /// <summary>Abre a ajuda dos controles; <paramref name="pad"/> escolhe o cartão do joystick ou do toque (fotos e testes).</summary>
        public void OpenHelp(bool pad)
        {
            if (pad) BuildPadHelp();
            _padHelp.gameObject.SetActive(pad);
            _touchHelp.gameObject.SetActive(!pad);
            _helpPanel.SetActive(true);
        }

        private void HideOverlays()
        {
            _confirmPanel.SetActive(false);
            _helpPanel.SetActive(false);
        }

        private void SetFocus(int index)
        {
            if (_focusables.Count == 0) return;
            _focus = ((index % _focusables.Count) + _focusables.Count) % _focusables.Count;
            for (var i = 0; i < _focusables.Count; i++) _focusables[i](i == _focus);
        }

        private void Update()
        {
            var frame = _game.Input != null ? _game.Input.Frame : default;
            // Só a descida do botão conta, mesmo que a fonte de comandos o mantenha por vários quadros.
            var pausePressed = frame.PausePressed && !_pauseWasDown;
            var jumpPressed = frame.JumpPressed && !_jumpWasDown;
            var interactPressed = frame.InteractPressed && !_interactWasDown;
            _pauseWasDown = frame.PausePressed;
            _jumpWasDown = frame.JumpPressed;
            _interactWasDown = frame.InteractPressed;
            // O direcional também conta só na descida: um empurrão, um passo do foco.
            var held = Mathf.Abs(frame.Move.x) > StickDeadzone;
            var step = held && !_stickHeld ? (frame.Move.x > 0f ? 1 : -1) : 0;
            _stickHeld = held;

            if (!IsOpen)
            {
                _brief?.Tick(Time.deltaTime);
                if (pausePressed) Open();
                return;
            }
            if (pausePressed)
            {
                if (ConfirmShown || HelpShown) HideOverlays(); else Close();
                return;
            }
            // A troca vale na hora: o desenho acompanha a câmera nova.
            if (ViewButton.Shown != CurrentView) ViewButton.Show(CurrentView);
            _info?.Refresh(Time.unscaledDeltaTime, false);

            if (HelpShown)
            {
                if (jumpPressed || interactPressed) _helpClose.Button.onClick.Invoke();
                return;
            }
            if (ConfirmShown)
            {
                if (step != 0) SetConfirmFocus(step > 0);
                if (jumpPressed) (_confirm.Fx.Focused ? _confirm : _cancel).Button.onClick.Invoke();
                else if (interactPressed) _cancel.Button.onClick.Invoke();
                return;
            }
            if (step != 0) SetFocus(_focus + step);
            if (jumpPressed) _focusButtons[_focus].onClick.Invoke();
            else if (interactPressed) _exit.Button.onClick.Invoke();
        }

        private void OnDestroy()
        {
            // Não deixa a criança congelada se o menu sumir aberto.
            if (IsOpen && _game.Player != null) _game.Player.Frozen = false;
            _info?.Dispose();
            if (_eventSystem != null) Destroy(_eventSystem);
        }
    }
}
