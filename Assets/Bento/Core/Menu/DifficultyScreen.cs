using System;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Escolha da dificuldade depois do perfil (cartão 127), só para o perfil que nunca escolheu: três cartões grandes
    /// (verde, amarelo, vermelho) com o vilão cada vez mais bravo e os corações da fase (5, 4, 3), e o ✓ grande.
    /// Tocar um cartão escolhe (e pede a fala dele); o ✓ guarda no perfil. A seta de voltar leva ao título.
    /// </summary>
    public sealed class DifficultyScreen : MonoBehaviour
    {
        private static readonly Vector2 CardPx = new Vector2(520f, 620f);
        private const float CardGapPx = 50f;
        private const float CardY = 70f;
        private const float FacePx = 250f;
        private const float FaceY = 140f;
        private const float HeartPx = 84f;
        private const float HeartGapPx = 6f;
        private const float HeartY = -120f;
        private const float OkPx = 190f;
        private const float OkY = -365f;
        private static readonly Color[] Backs = { Estilo.Good, Estilo.Accent, Estilo.Bad };

        private GameContext _game;
        private ISaveStore _store;
        private Canvas _canvas;
        private readonly Image[] _cards = new Image[3];
        private readonly Image[] _rings = new Image[3];
        private Estilo.Btn _ok;
        private bool _armed, _jumpWas, _pauseWas;

        /// <summary>Perfil que está escolhendo.</summary>
        public int Slot { get; private set; }
        /// <summary>Nível marcado agora (ainda não guardado até o ✓).</summary>
        public DifficultyLevel Level { get; private set; }
        /// <summary>Verdadeiro com a tela aberta.</summary>
        public bool Visible => _canvas != null && _canvas.gameObject.activeSelf;
        /// <summary>Os três cartões, na ordem fácil, normal, difícil (para testes).</summary>
        public Button[] Cards { get; } = new Button[3];
        /// <summary>O ✓ que guarda a escolha (para testes).</summary>
        public Button OkButton => _ok.Button;
        /// <summary>A seta de voltar ao título (para testes).</summary>
        public Button BackButton { get; private set; }
        /// <summary>A criança marcou um cartão: quem ouve toca a fala dele (veja VoiceLine).</summary>
        public event Action<DifficultyLevel> CardTapped;
        /// <summary>A escolha foi guardada no perfil.</summary>
        public event Action<DifficultyLevel> Confirmed;
        /// <summary>A criança voltou sem escolher.</summary>
        public event Action Cancelled;

        /// <summary>
        /// Nome da fala gravada de cada cartão em Resources/Voice (gancho: os arquivos ainda não existem; sem eles nada toca).
        /// </summary>
        public static string VoiceLine(DifficultyLevel level) =>
            level == DifficultyLevel.Hard ? "difficulty_hard" : level == DifficultyLevel.Normal ? "difficulty_normal" : "difficulty_easy";

        /// <summary>Cria a tela, fechada, como filha de parent.</summary>
        public static DifficultyScreen Create(GameContext game, ISaveStore store, Transform parent)
        {
            var host = new GameObject("DifficultyScreen");
            host.transform.SetParent(parent, false);
            var screen = host.AddComponent<DifficultyScreen>();
            screen.Build(game, store);
            return screen;
        }

        /// <summary>Abre para o perfil slot, com o nível que ele já tem (Fácil para perfil novo) marcado.</summary>
        public void Show(int slot)
        {
            Slot = slot;
            Mark(Difficulty.Load(_store, slot));
            _canvas.gameObject.SetActive(true);
            // O botão que abriu a tela não vale como toque aqui.
            var f = Frame();
            _jumpWas = f.JumpPressed;
            _pauseWas = f.PausePressed;
            _armed = false;
        }

        /// <summary>Fecha sem guardar.</summary>
        public void Hide() => _canvas.gameObject.SetActive(false);

        /// <summary>Marca um nível (e pede a fala dele).</summary>
        public void Pick(DifficultyLevel level)
        {
            Mark(level);
            CardTapped?.Invoke(level);
        }

        /// <summary>Guarda o nível marcado no perfil (só o contador da dificuldade: o progresso fica como está) e avisa.</summary>
        public void Confirm()
        {
            Difficulty.Save(_store, Slot, Level);
            // A explicação antiga (cartão 112) não abre mais sozinha para quem já escolheu aqui.
            Difficulty.SaveCounter(_store, Slot, Difficulty.GuideKind, Math.Max(1, Difficulty.LoadCounter(_store, Slot, Difficulty.GuideKind)));
            _game?.Audio?.Play(Cue.UiTap);
            Confirmed?.Invoke(Level);
        }

        private void Mark(DifficultyLevel level)
        {
            Level = level;
            for (var i = 0; i < 3; i++) ChoiceKit.Mark(_cards[i], _rings[i], i == (int)level);
            _ok.SetFocus(true);
        }

        private void Build(GameContext game, ISaveStore store)
        {
            _game = game;
            _store = store;
            var stage = ChoiceKit.Build("DifficultyCanvas", transform, out _canvas, out var safe);
            for (var i = 0; i < 3; i++)
            {
                var level = (DifficultyLevel)i;
                var at = new Vector2((i - 1) * (CardPx.x + CardGapPx), CardY);
                Cards[i] = ChoiceKit.Card(stage, "Card" + i, Backs[i], at, CardPx, out _cards[i], out _rings[i]);
                Cards[i].onClick.AddListener(() => { _game?.Audio?.Play(Cue.UiTap); Pick(level); });
                Decorate(_cards[i].transform, level);
            }
            _ok = Estilo.Button(stage, "Ok", Estilo.Good, "check", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, OkY), OkPx);
            _ok.Button.onClick.AddListener(Confirm);
            BackButton = MenuKit.BackButton("Back", safe);
            BackButton.onClick.AddListener(Cancel);
            Mark(DifficultyLevel.Easy);
        }

        private void Cancel()
        {
            _game?.Audio?.Play(Cue.UiClose);
            Cancelled?.Invoke();
        }

        // O vilão (carinha tranquila, animada, brava) em cima; embaixo, numa faixa escura, os corações da fase.
        private static void Decorate(Transform card, DifficultyLevel level)
        {
            var face = level == DifficultyLevel.Easy ? DifficultyPicker.Calm() : level == DifficultyLevel.Normal ? DifficultyPicker.Eager() : DifficultyPicker.Fierce();
            ChoiceKit.Art(card, "Face", face, new Vector2(0f, FaceY), FacePx);
            var hearts = Difficulty.Hearts(level);
            var stripW = Difficulty.EasyHearts * (HeartPx + HeartGapPx) + Estilo.Space4 * 2f;
            var strip = Estilo.Pill(card, "Hearts", Estilo.WellColor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, HeartY),
                new Vector2(stripW, HeartPx + Estilo.Space4), 0.9f);
            strip.raycastTarget = false;
            for (var h = 0; h < hearts; h++)
                ChoiceKit.Art(strip.transform, "Heart" + h, Icons.Get("heart"), new Vector2((h - (hearts - 1) * 0.5f) * (HeartPx + HeartGapPx), 0f), HeartPx);
            // O número grande embaixo repete a conta, para quem já conhece os números.
            var n = Estilo.Number(card, "Count", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, HeartY - 120f), new Vector2(200f, 90f), Estilo.NumberBig);
            n.text = hearts.ToString();
        }

        private InputFrame Frame() => _game?.Input != null ? _game.Input.Frame : default;

        // Joystick: esquerda e direita trocam o cartão, A guarda, pausa volta.
        private void Update()
        {
            if (!Visible) return;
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
                Pick((DifficultyLevel)Mathf.Clamp((int)Level + (x > 0f ? 1 : -1), 0, 2));
            }
            if (jump) Confirm();
            else if (back) Cancel();
        }
    }
}
