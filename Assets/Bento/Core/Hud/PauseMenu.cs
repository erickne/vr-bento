using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>Menu de pausa só com ícones: continuar, voltar ao título e trocar a vista. A pausa congela a criança, não o tempo.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        private const float ButtonPx = 320f;
        private const float ButtonGapPx = 140f;
        // Botão de vista embaixo dos dois grandes, no meio.
        private static readonly Vector2 ViewPx = new Vector2(220f, 170f);
        private const float ViewDownPx = 320f;

        private GameContext _game;
        private GameObject _panel;
        private GameObject _eventSystem;
        private bool _pauseWasDown, _jumpWasDown, _interactWasDown;

        /// <summary>Verdadeiro com o menu aberto.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>Disparado quando a criança escolhe sair para o título.</summary>
        public event Action HomeRequested;
        /// <summary>Botão de continuar (para testes).</summary>
        public Button PlayButton { get; private set; }
        /// <summary>Botão de sair (para testes).</summary>
        public Button HomeButton { get; private set; }
        /// <summary>Botão de vista: mostra a vista atual; o toque pede a outra (para testes).</summary>
        public ViewButton ViewButton { get; private set; }
        /// <summary>A criança pediu a outra vista (Screen ou FirstPerson); quem ouve troca a câmera e guarda no perfil.</summary>
        public event Action<ViewMode> ViewRequested;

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

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            _panel.SetActive(true);
            ViewButton.Show(CurrentView);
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

            var stretch = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            _panel = stretch;
            var rt = (RectTransform)stretch.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            stretch.GetComponent<Image>().color = new Color(0.05f, 0.03f, 0.1f, 0.7f);

            var center = new Vector2(0.5f, 0.5f);
            var half = (ButtonPx + ButtonGapPx) * 0.5f;
            PlayButton = MakeButton("PlayButton", "play", new Vector2(-half, 0f), new Color(0.3f, 0.75f, 0.4f), center);
            HomeButton = MakeButton("HomeButton", "home", new Vector2(half, 0f), new Color(0.95f, 0.6f, 0.25f), center);
            PlayButton.onClick.AddListener(Close);
            HomeButton.onClick.AddListener(() => { _game.Audio?.Play(Cue.UiTap); HomeRequested?.Invoke(); });
            ViewButton = ViewButton.Create("ViewButton", _panel.transform, center, new Vector2(0f, -ViewDownPx), ViewPx);
            ViewButton.Button.onClick.AddListener(() =>
            {
                _game.Audio?.Play(Cue.UiTap);
                ViewRequested?.Invoke(ViewChoice.Other(CurrentView));
            });
            _panel.SetActive(false);
        }

        private Button MakeButton(string name, string icon, Vector2 position, Color color, Vector2 center)
        {
            var back = UiKit.Panel(name, _panel.transform, color, center, center, position, new Vector2(ButtonPx, ButtonPx));
            back.raycastTarget = true;
            UiKit.Picture("Icon", back.transform, Icons.Get(icon), center, center, Vector2.zero, new Vector2(ButtonPx * 0.62f, ButtonPx * 0.62f));
            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            return button;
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

            if (pausePressed)
            {
                if (IsOpen) Close(); else Open();
                return;
            }
            if (!IsOpen) return;
            // A troca vale na hora: o desenho acompanha a câmera nova.
            if (ViewButton.Shown != CurrentView) ViewButton.Show(CurrentView);
            if (jumpPressed) PlayButton.onClick.Invoke();
            else if (interactPressed) HomeButton.onClick.Invoke();
        }

        private void OnDestroy()
        {
            // Não deixa a criança congelada se o menu sumir aberto.
            if (IsOpen && _game.Player != null) _game.Player.Frozen = false;
            if (_eventSystem != null) Destroy(_eventSystem);
        }
    }
}
