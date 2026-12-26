using System;
using System.Collections.Generic;
using System.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Tela de jogar a dois, sem texto: antena (chamar, vira anfitrião) e porta (entrar, procura o amigo).
    /// Mostra o robô de cada um; o convidado ganha um botão de jogar quando acha o anfitrião.
    /// Fechada, não roda nada; a sessão continua viva na NetBridge depois que a tela fecha.
    /// </summary>
    public sealed class FriendsScreen : MonoBehaviour
    {
        private const int SortingOrder = 145; // acima do mapa (140)
        private const float BigPx = 300f;
        private const float RobotPx = 280f;
        private const float SmallPx = 120f;
        private const float PulseHz = 1.2f;
        private static readonly Color Night = new Color(0.07f, 0.1f, 0.28f);
        private static readonly Color Green = new Color(0.3f, 0.8f, 0.4f);
        private static readonly Color Blue = new Color(0.3f, 0.55f, 0.95f);
        private static readonly Color Faded = new Color(1f, 1f, 1f, 0.25f);

        private GameContext _game;
        private Transform _owner;
        private Func<string> _story;
        private Func<int> _slot;
        private Func<string> _level;
        private Canvas _canvas;
        private GameObject _eventSystem;
        private RectTransform _choice;
        private RectTransform _status;
        private Image _me;
        private Image _friend;
        private Image _hint;
        private Image _check;
        private HostFinder _finder;
        private NetRole _role;
        private const float AxisPush = 0.5f, AxisRelease = 0.3f, FocusScale = 1.15f;
        private int _focus;
        private bool _armed, _jumpWas, _interactWas;

        /// <summary>Porta do jogo (os testes trocam).</summary>
        public int Port = NetSession.DefaultPort;
        /// <summary>Onde procurar o anfitrião; null = a sub-rede deste aparelho. Os testes passam só 127.0.0.1.</summary>
        public IReadOnlyList<IPAddress> Candidates;
        /// <summary>Endereço em que o anfitrião escuta; null = todas as redes. Os testes passam o loopback.</summary>
        public IPAddress BindAddress;

        /// <summary>A ponte da sessão aberta (null jogando sozinho).</summary>
        public NetBridge Bridge { get; private set; }
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;
        public Button BackButton { get; private set; }
        public Button CallButton { get; private set; }
        public Button JoinButton { get; private set; }
        public Button PlayButton { get; private set; }
        public Button EndButton { get; private set; }
        /// <summary>Procurando o anfitrião agora.</summary>
        public bool Searching => _finder != null;

        /// <summary>O convidado deve ir para esta fase (a do anfitrião).</summary>
        public event Action<string> FollowLevel;
        /// <summary>A tela fechou (volta para o mapa).</summary>
        public event Action Closed;

        /// <summary>Cria a tela, escondida. story/slot/level dizem quem é a criança daqui e onde ela está.</summary>
        public static FriendsScreen Create(GameContext game, Transform parent, Func<string> story, Func<int> slot, Func<string> level)
        {
            var canvas = UiKit.OverlayCanvas("FriendsScreen", parent, SortingOrder, true);
            var screen = canvas.gameObject.AddComponent<FriendsScreen>();
            screen._game = game;
            screen._owner = parent;
            screen._story = story;
            screen._slot = slot;
            screen._level = level;
            screen._canvas = canvas;
            screen.Build();
            canvas.gameObject.SetActive(false);
            return screen;
        }

        private void Build()
        {
            _eventSystem = MenuKit.EnsureEventSystem(transform);
            MenuKit.NightSky(transform, 41, 60);
            var safe = MenuKit.SafeArea("Safe", transform);
            var c = new Vector2(0.5f, 0.5f);

            BackButton = MenuKit.BackButton("BackButton", safe);
            BackButton.onClick.AddListener(Hide);

            _choice = MenuKit.Stretch("Choice", transform);
            CallButton = Round("CallButton", _choice, c, new Vector2(-260f, 0f), BigPx, Green, "antenna", 0f);
            CallButton.onClick.AddListener(StartHost);
            JoinButton = Round("JoinButton", _choice, c, new Vector2(260f, 0f), BigPx, Blue, "door", 0f);
            JoinButton.onClick.AddListener(StartJoin);

            _status = MenuKit.Stretch("Status", transform);
            _me = UiKit.Picture("Me", _status, Icons.Get("robot-mono"), c, c, new Vector2(-260f, 40f), new Vector2(RobotPx, RobotPx));
            _friend = UiKit.Picture("Friend", _status, Icons.Get("robot-mono"), c, c, new Vector2(260f, 40f), new Vector2(RobotPx, RobotPx));
            _hint = UiKit.Picture("Hint", _status, Icons.Get("antenna"), c, c, new Vector2(0f, 60f), new Vector2(SmallPx * 1.2f, SmallPx * 1.2f));
            _check = UiKit.Picture("Check", _status, Icons.Get("check"), c, c, new Vector2(0f, 60f), new Vector2(SmallPx * 1.2f, SmallPx * 1.2f));
            PlayButton = Round("PlayButton", _status, c, new Vector2(0f, -300f), BigPx * 0.7f, Green, "play", 0f);
            PlayButton.onClick.AddListener(Play);
            EndButton = MenuKit.OrbButton("EndButton", safe, new Vector2(1f, 1f), new Vector2(-MenuKit.MarginPx - MenuKit.OrbPx * 0.5f, -MenuKit.MarginPx - MenuKit.OrbPx * 0.5f), MenuKit.OrbPx, MenuKit.White, "cross", 0f, MenuKit.Ink);
            EndButton.onClick.AddListener(End);
        }

        private static Button Round(string name, Transform parent, Vector2 anchor, Vector2 at, float size, Color color, string icon, float turn) =>
            MenuKit.OrbButton(name, parent, anchor, at, size, color, icon, turn);

        /// <summary>Abre a tela: escolha de antena/porta, ou o estado da sessão que já está aberta.</summary>
        public void Show()
        {
            _canvas.gameObject.SetActive(true);
            Refresh();
            // O botão que abriu a tela ainda está apertado: não vale como toque novo.
            var f = _game?.Input != null ? _game.Input.Frame : default;
            _jumpWas = f.JumpPressed;
            _interactWas = f.InteractPressed;
            _armed = false;
            _focus = 0;
        }

        // Joystick: esquerda e direita trocam de botão, A aperta, B volta.
        private void UpdatePad()
        {
            if (!Visible) return;
            var f = _game?.Input != null ? _game.Input.Frame : default;
            var jump = f.JumpPressed && !_jumpWas;
            var back = f.InteractPressed && !_interactWas;
            _jumpWas = f.JumpPressed;
            _interactWas = f.InteractPressed;
            if (back) { Hide(); return; }

            var buttons = new List<Button>();
            foreach (var b in new[] { CallButton, JoinButton, PlayButton, EndButton })
            {
                b.transform.localScale = Vector3.one;
                if (b.gameObject.activeInHierarchy) buttons.Add(b);
            }
            if (buttons.Count == 0) return;
            var x = f.Move.x;
            if (Mathf.Abs(x) < AxisRelease) _armed = true;
            else if (_armed && Mathf.Abs(x) >= AxisPush) { _armed = false; _focus += x > 0f ? 1 : -1; }
            _focus = Mathf.Clamp(_focus, 0, buttons.Count - 1);
            buttons[_focus].transform.localScale = Vector3.one * FocusScale;
            if (jump) buttons[_focus].onClick.Invoke();
        }

        /// <summary>Fecha a tela. Uma procura sem resultado para; uma sessão aberta continua.</summary>
        public void Hide()
        {
            StopFinder();
            if (Bridge != null && Bridge.Session.Role == NetRole.Guest && !Bridge.Session.IsConnected) End();
            _canvas.gameObject.SetActive(false);
            Closed?.Invoke();
        }

        /// <summary>Antena: vira anfitrião e espera o amigo.</summary>
        public void StartHost()
        {
            End();
            _role = NetRole.Host;
            var session = NetSession.Host(MyHello(), Port, BindAddress);
            OpenBridge(session);
            Refresh();
        }

        /// <summary>Porta: procura o anfitrião na rede de casa.</summary>
        public void StartJoin()
        {
            End();
            _role = NetRole.Guest;
            _finder = new HostFinder(Port, Candidates);
            _finder.Start();
            Refresh();
        }

        /// <summary>Jogar (convidado): fecha a tela e segue o anfitrião (ou espera no mapa).</summary>
        public void Play()
        {
            var bridge = Bridge;
            if (bridge == null || !bridge.Session.IsConnected) return;
            _canvas.gameObject.SetActive(false);
            Closed?.Invoke();
            bridge.Follow();
        }

        /// <summary>Acaba o jogo a dois (com despedida). O jogo segue sozinho.</summary>
        public void End()
        {
            StopFinder();
            if (Bridge == null) return;
            Bridge.FollowRequested -= OnFollow;
            Bridge.Close();
            Bridge = null;
            if (Visible) Refresh();
        }

        private void OpenBridge(NetSession session)
        {
            Bridge = NetBridge.Create(_game, session, _owner);
            Bridge.FollowRequested += OnFollow;
        }

        private void OnFollow(string level) => FollowLevel?.Invoke(level);

        private NetMessage MyHello() => NetMessage.Hello(_story?.Invoke() ?? "", _slot?.Invoke() ?? 0, _level?.Invoke() ?? "");

        private void StopFinder()
        {
            _finder?.Dispose();
            _finder = null;
        }

        private Color ColorOf(string story, int slot) => CharacterRoster.ForSlot(story, slot).Main;

        private void Refresh()
        {
            var open = Bridge != null || _finder != null;
            _choice.gameObject.SetActive(!open);
            _status.gameObject.SetActive(open);
            if (!open) return;

            _me.color = ColorOf(_story?.Invoke() ?? "", _slot?.Invoke() ?? 0);
            var hello = Bridge?.Session.FriendHello ?? _finder?.HostHello;
            var connected = Bridge != null && Bridge.Session.IsConnected;
            _friend.color = connected && hello != null ? ColorOf(hello.Story, hello.Slot) : Faded;
            _hint.sprite = Icons.Get(_role == NetRole.Host ? "antenna" : "door");
            _hint.gameObject.SetActive(!connected);
            _check.gameObject.SetActive(connected);
            // Historinhas diferentes não jogam juntas: no lugar do jogar, um x.
            var sameStory = hello != null && hello.Story == (_story?.Invoke() ?? "");
            PlayButton.gameObject.SetActive(_role == NetRole.Guest && connected && sameStory);
            if (connected && !sameStory) _check.sprite = Icons.Get("cross");
            else _check.sprite = Icons.Get("check");
        }

        private void Update()
        {
            // Convidado: achou o anfitrião, conecta de verdade.
            if (_finder != null && _finder.Found != null && Bridge == null)
            {
                var found = _finder.Found;
                StopFinder();
                OpenBridge(NetSession.Join(found, MyHello()));
            }
            Refresh();
            UpdatePad();
            // O que espera pulsa devagar.
            var s = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * PulseHz * Mathf.PI * 2f);
            _hint.rectTransform.localScale = new Vector3(s, s, 1f);
            if (Bridge == null || !Bridge.Session.IsConnected) _friend.rectTransform.localScale = new Vector3(s, s, 1f);
            else _friend.rectTransform.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            StopFinder();
            if (_eventSystem != null) Destroy(_eventSystem);
        }
    }
}
