using System;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Escolha da historinha depois do perfil (cartão 127): um cartão grande por historinha, na cor e com o ícone dela
    /// (a nave do Bipe, a estrela da Viagem ao espaço). A última jogada pelo perfil vem marcada; tocar um cartão já
    /// escolhe e segue. A seta de voltar leva ao título. Só aparece com duas historinhas ou mais.
    /// </summary>
    public sealed class StoryScreen : MonoBehaviour
    {
        private const float CardHeightPx = 640f;
        private const float CardMaxWidthPx = 640f;
        private const float CardGapPx = 70f;
        private const float CardY = 20f;
        private const float IconPx = 360f;
        private const float IconY = 40f;

        private GameContext _game;
        private Canvas _canvas;
        private RectTransform _stage;
        private StoryInfo[] _stories = Array.Empty<StoryInfo>();
        private Image[] _cards = Array.Empty<Image>();
        private Image[] _rings = Array.Empty<Image>();
        private int _marked;
        private bool _armed, _jumpWas, _pauseWas;

        /// <summary>Verdadeiro com a tela aberta.</summary>
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;
        /// <summary>Um botão por historinha, na ordem dada em Show (para testes).</summary>
        public Button[] Buttons { get; private set; } = Array.Empty<Button>();
        /// <summary>A seta de voltar ao título (para testes).</summary>
        public Button BackButton { get; private set; }
        /// <summary>Id da historinha marcada agora.</summary>
        public string Marked => _marked >= 0 && _marked < _stories.Length ? _stories[_marked].Id : null;
        /// <summary>A criança escolheu a historinha (id).</summary>
        public event Action<string> Chosen;
        /// <summary>A criança voltou sem escolher.</summary>
        public event Action Cancelled;

        /// <summary>Cria a tela, fechada, como filha de parent.</summary>
        public static StoryScreen Create(GameContext game, Transform parent)
        {
            var host = new GameObject("StoryScreen");
            host.transform.SetParent(parent, false);
            var screen = host.AddComponent<StoryScreen>();
            screen._game = game;
            screen._stage = ChoiceKit.Build("StoryCanvas", host.transform, out screen._canvas, out var safe);
            screen.BackButton = MenuKit.BackButton("Back", safe);
            screen.BackButton.onClick.AddListener(screen.Cancel);
            return screen;
        }

        /// <summary>Abre com as historinhas dadas e a do perfil (current) marcada.</summary>
        public void Show(StoryInfo[] stories, string current)
        {
            Rebuild(stories ?? Array.Empty<StoryInfo>());
            Mark(Mathf.Max(0, Array.FindIndex(_stories, s => s.Id == current)));
            _canvas.gameObject.SetActive(true);
            var f = Frame();
            _jumpWas = f.JumpPressed;
            _pauseWas = f.PausePressed;
            _armed = false;
        }

        /// <summary>Fecha.</summary>
        public void Hide() => _canvas.gameObject.SetActive(false);

        /// <summary>Escolhe a historinha de índice i (como tocar no cartão dela).</summary>
        public void Choose(int i)
        {
            if (i < 0 || i >= _stories.Length) return;
            Mark(i);
            _game?.Audio?.Play(Cue.UiTap);
            Chosen?.Invoke(_stories[i].Id);
        }

        private void Rebuild(StoryInfo[] stories)
        {
            foreach (var c in _cards) if (c != null) UiKit.Kill(c.gameObject);
            foreach (var r in _rings) if (r != null) UiKit.Kill(r.gameObject);
            _stories = stories;
            var n = stories.Length;
            _cards = new Image[n];
            _rings = new Image[n];
            Buttons = new Button[n];
            if (n == 0) return;
            // Cartões tão largos quanto cabem (dois: 640 px cada; mais historinhas, mais estreitos).
            var width = Mathf.Min(CardMaxWidthPx, (ChoiceKit.StagePx.x - CardGapPx * (n - 1)) / n);
            for (var i = 0; i < n; i++)
            {
                var info = stories[i];
                var x = (i - (n - 1) * 0.5f) * (width + CardGapPx);
                Buttons[i] = ChoiceKit.Card(_stage, "Story" + i, info.Color, new Vector2(x, CardY), new Vector2(width, CardHeightPx), out _cards[i], out _rings[i]);
                var index = i;
                Buttons[i].onClick.AddListener(() => Choose(index));
                // Um disco claro atrás do ícone, para a nave e a estrela lerem bem sobre qualquer cor.
                var disc = ChoiceKit.Art(_cards[i].transform, "Disc", Estilo.SpriteDisc(Estilo.Cream), new Vector2(0f, IconY), Mathf.Min(IconPx * 1.25f, width * 0.86f));
                ChoiceKit.Art(disc.transform, "Icon", Icons.Get(info.Icon), Vector2.zero, disc.rectTransform.sizeDelta.x * 0.72f);
                // Embaixo, o "jogar" amarelo: tocar em qualquer lugar do cartão já vale.
                var play = ChoiceKit.Art(_cards[i].transform, "Play", Estilo.SpriteDisc(Estilo.Accent), new Vector2(0f, -CardHeightPx * 0.5f + 95f), 130f);
                ChoiceKit.Art(play.transform, "Arrow", Icons.Get("play"), new Vector2(4f, 3f), 80f);
            }
        }

        private void Mark(int i)
        {
            _marked = i;
            for (var k = 0; k < _cards.Length; k++) ChoiceKit.Mark(_cards[k], _rings[k], k == i);
        }

        private void Cancel()
        {
            _game?.Audio?.Play(Cue.UiClose);
            Cancelled?.Invoke();
        }

        private InputFrame Frame() => _game?.Input != null ? _game.Input.Frame : default;

        // Joystick: esquerda e direita trocam o cartão, A escolhe, pausa volta.
        private void Update()
        {
            if (!Visible || _stories.Length == 0) return;
            var f = Frame();
            var jump = f.JumpPressed && !_jumpWas;
            var back = f.PausePressed && !_pauseWas;
            _jumpWas = f.JumpPressed;
            _pauseWas = f.PausePressed;
            var x = f.Move.x;
            if (Mathf.Abs(x) < ChoiceKit.AxisRelease) _armed = true;
            else if (_armed && Mathf.Abs(x) >= ChoiceKit.AxisPush)
            {
                _armed = false;
                Mark(Mathf.Clamp(_marked + (x > 0f ? 1 : -1), 0, _stories.Length - 1));
            }
            if (jump) Choose(_marked);
            else if (back) Cancel();
        }
    }
}
