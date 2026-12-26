using System;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Escolha da historinha depois do perfil (cartão 127): um cartão grande por historinha, na cor e com o ícone dela
    /// (a nave do Bipe, a estrela da Viagem ao espaço) e o nome embaixo. A última jogada pelo perfil vem marcada.
    /// O primeiro toque num cartão marca e diz o nome (fala gravada); o segundo toque nele, ou o ✓, começa.
    /// A seta de voltar leva ao título. Só aparece com duas historinhas ou mais.
    /// </summary>
    public sealed class StoryScreen : MonoBehaviour
    {
        private const float CardHeightPx = 580f;
        private const float CardMaxWidthPx = 640f;
        private const float CardGapPx = 70f;
        private const float CardY = 75f;
        private const float DiscPx = 340f;
        private const float IconY = 70f;
        private static readonly Vector2 NamePx = new Vector2(560f, 104f);
        private const float NameY = -205f;
        private const int NameSize = 48;
        private const float OkPx = 190f;               // o mesmo ✓ da escolha da dificuldade
        private const float OkY = -365f;

        private GameContext _game;
        private Canvas _canvas;
        private RectTransform _stage;
        private StoryInfo[] _stories = Array.Empty<StoryInfo>();
        private Image[] _cards = Array.Empty<Image>();
        private Image[] _rings = Array.Empty<Image>();
        private int _marked;
        private int _heard = -1;   // cartão cujo nome já foi dito: o próximo toque nele começa
        private Estilo.Btn _ok;
        private bool _armed, _jumpWas, _pauseWas, _interactWas;

        /// <summary>Verdadeiro com a tela aberta.</summary>
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;
        /// <summary>Um botão por historinha, na ordem dada em Show (para testes).</summary>
        public Button[] Buttons { get; private set; } = Array.Empty<Button>();
        /// <summary>A seta de voltar ao título (para testes).</summary>
        public Button BackButton { get; private set; }
        /// <summary>Id da historinha marcada agora.</summary>
        public string Marked => _marked >= 0 && _marked < _stories.Length ? _stories[_marked].Id : null;
        /// <summary>O ✓ que começa a historinha marcada (para testes).</summary>
        public Button OkButton => _ok.Button;
        /// <summary>A criança marcou um cartão: quem ouve toca a fala dele (veja VoiceLine).</summary>
        public event Action<string> CardTapped;
        /// <summary>A criança escolheu a historinha (id).</summary>
        public event Action<string> Chosen;
        /// <summary>A criança voltou sem escolher.</summary>
        public event Action Cancelled;

        /// <summary>Nome da fala gravada com o nome da historinha, em Resources/Voice (sem o arquivo, nada toca).</summary>
        public static string VoiceLine(string storyId) => "story_" + storyId;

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
            screen._ok = Estilo.Button(screen._stage, "Ok", Estilo.Good, "check", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, OkY), OkPx);
            screen._ok.Button.onClick.AddListener(() => screen.Choose(screen._marked));
            screen._ok.SetFocus(true);
            return screen;
        }

        /// <summary>Abre com as historinhas dadas e a do perfil (current) marcada.</summary>
        public void Show(StoryInfo[] stories, string current)
        {
            Rebuild(stories ?? Array.Empty<StoryInfo>());
            Mark(Mathf.Max(0, Array.FindIndex(_stories, s => s.Id == current)));
            _heard = -1;
            _canvas.gameObject.SetActive(true);
            var f = Frame();
            _jumpWas = f.JumpPressed;
            _pauseWas = f.PausePressed;
            _interactWas = f.InteractPressed;
            _armed = false;
        }

        /// <summary>Toque no cartão i: o primeiro marca e diz o nome; o segundo no mesmo cartão começa.</summary>
        public void Tap(int i)
        {
            if (i < 0 || i >= _stories.Length) return;
            if (i == _marked && i == _heard) { Choose(i); return; }
            Say(i);
        }

        private void Say(int i)
        {
            Mark(i);
            _heard = i;
            _game?.Audio?.Play(Cue.UiTap);
            CardTapped?.Invoke(_stories[i].Id);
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
                Buttons[i].onClick.AddListener(() => Tap(index));
                // Um disco claro atrás do ícone, para a nave e a estrela lerem bem sobre qualquer cor.
                var disc = ChoiceKit.Art(_cards[i].transform, "Disc", Estilo.SpriteDisc(Estilo.Cream), new Vector2(0f, IconY), Mathf.Min(DiscPx, width * 0.86f));
                ChoiceKit.Art(disc.transform, "Icon", Icons.Get(info.Icon), Vector2.zero, disc.rectTransform.sizeDelta.x * 0.72f);
                // Embaixo, o nome numa faixa escura (para o adulto ler; a criança ouve a fala ao tocar).
                ChoiceKit.Caption(_cards[i].transform, "Name", info.Title, new Vector2(0f, NameY), new Vector2(Mathf.Min(NamePx.x, width - 40f), NamePx.y), NameSize, null, 0);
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

        // Joystick: esquerda e direita trocam o cartão, A escolhe, B ou pausa volta.
        private void Update()
        {
            if (!Visible || _stories.Length == 0) return;
            var f = Frame();
            var jump = f.JumpPressed && !_jumpWas;
            var back = (f.PausePressed && !_pauseWas) || (f.InteractPressed && !_interactWas);
            _jumpWas = f.JumpPressed;
            _pauseWas = f.PausePressed;
            _interactWas = f.InteractPressed;
            var x = f.Move.x;
            if (Mathf.Abs(x) < ChoiceKit.AxisRelease) _armed = true;
            else if (_armed && Mathf.Abs(x) >= ChoiceKit.AxisPush)
            {
                _armed = false;
                var next = Mathf.Clamp(_marked + (x > 0f ? 1 : -1), 0, _stories.Length - 1);
                if (next != _marked) Say(next);
            }
            if (jump) Choose(_marked);
            else if (back) Cancel();
        }
    }
}
