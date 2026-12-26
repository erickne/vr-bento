using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Calibração do joystick (cartão 118), só com desenhos: o controle sem letras e uma letra A grande que pulsa.
    /// O botão de rosto que a pessoa apertar vira o A (embaixo e à direita dão os dois layouts; em cima e à esquerda
    /// giram as outras letras). Só abre quando os pais pedem, pelo painel deles: nunca sozinha.
    /// Nunca prende o jogo no toque: qualquer toque, ou o botão redondo, pula (e não pergunta de novo).
    /// </summary>
    public sealed class PadCalibration : MonoBehaviour
    {
        private const int CanvasOrder = 290;                 // acima do painel dos pais (160), abaixo da explicação da dificuldade (300)
        private const float IgnoreInputS = 0.5f;             // o botão que estava apertado ao abrir não conta
        private const float DoneShowS = 1.0f;                // o ✓ fica este tempo antes de fechar
        private const float PulseHz = 1.4f;
        private const float PulseAmount = 0.12f;
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        private Canvas _canvas;
        private RectTransform _card, _letter, _done;
        private Image _pad;
        private float _openedAt, _doneAt = -1f;

        /// <summary>A tela está aberta.</summary>
        public bool IsOpen => _canvas != null && _canvas.gameObject.activeSelf;
        /// <summary>Disparado quando um botão foi escolhido como A e a tabela foi guardada.</summary>
        public event Action<PadMap> Completed;
        /// <summary>Botão redondo de pular (para testes).</summary>
        public Button SkipButton { get; private set; }

        /// <summary>Cria a tela (fechada) sob parent.</summary>
        public static PadCalibration Create(Transform parent)
        {
            var host = new GameObject("PadCalibration");
            host.transform.SetParent(parent, false);
            var cal = host.AddComponent<PadCalibration>();
            cal.Build();
            return cal;
        }

        private void Build()
        {
            _canvas = UiKit.OverlayCanvas("Canvas", transform, CanvasOrder, true);
            // Cartão 127: o mesmo véu da pausa e da área dos pais, para a pergunta ficar sozinha na tela.
            var scrim = MenuKit.Stretch("Scrim", _canvas.transform).gameObject.AddComponent<Image>();
            scrim.color = Estilo.Scrim;
            scrim.raycastTarget = true;
            _card = UiKit.Anchored("Card", _canvas.transform, Mid, Mid, Vector2.zero, new Vector2(1000f, 560f));
            Estilo.Panel(_card, "Back", Estilo.Surface, Mid, Mid, Vector2.zero, new Vector2(1000f, 560f));
            _pad = UiKit.Picture("Pad", _card, Estilo.PadFace(PadMap.FromLayout(LabelLayout.AOnSouth), "", false), Mid, Mid, new Vector2(-260f, 0f), Estilo.PadBox(470f));
            _pad.raycastTarget = false;
            var disc = UiKit.Picture("LetterDisc", _card, Estilo.SpriteDisc(Estilo.Good), Mid, Mid, new Vector2(260f, 20f), Vector2.one * 300f);
            disc.raycastTarget = false;
            _letter = disc.rectTransform;
            var a = UiKit.Picture("A", disc.transform, Estilo.PadLetterSprite(PadLabel.A), Mid, Mid, Vector2.zero, Vector2.one * 230f);
            a.raycastTarget = false;
            var skip = Estilo.Button(_card, "Skip", Estilo.Locked, "play", Mid, Mid, new Vector2(400f, -200f), 130f);
            SkipButton = skip.Button;
            SkipButton.onClick.AddListener(Skip);
            var ok = Estilo.Button(_card, "Done", Estilo.Good, "check", Mid, Mid, new Vector2(0f, 0f), 260f);
            ok.Button.interactable = false;
            _done = ok.Root;
            _done.gameObject.SetActive(false);
            _canvas.gameObject.SetActive(false);
        }

        /// <summary>Abre a pergunta (só se há um controle conectado; sem ele não há o que apertar).</summary>
        public void Open()
        {
            if (Gamepad.current == null || IsOpen) return;
            _openedAt = Time.unscaledTime;
            _doneAt = -1f;
            _done.gameObject.SetActive(false);
            _letter.gameObject.SetActive(true);
            _canvas.gameObject.SetActive(true);
        }

        /// <summary>Fecha sem mudar a tabela e não pergunta de novo a este controle.</summary>
        public void Skip()
        {
            if (!IsOpen) return;
            PadLayouts.SkipCalibration();
            _canvas.gameObject.SetActive(false);
        }

        /// <summary>Escolhe a posição apertada como A (o que o botão físico faz, para testes e para o Update).</summary>
        public void Choose(FacePos pressed)
        {
            var map = PadMap.FromA(pressed);
            PadLayouts.SaveCurrent(map);
            _doneAt = Time.unscaledTime;
            _letter.gameObject.SetActive(false);
            _done.gameObject.SetActive(true);
            Completed?.Invoke(map);
        }

        private void Update()
        {
            var pad = Gamepad.current;
            // Nunca abre sozinha (pedido do pai): só o botão "recalibrar" do painel dos pais chama Open().
            if (!IsOpen) return;
            var t = Time.unscaledTime - _openedAt;
            if (_doneAt >= 0f)
            {
                if (Time.unscaledTime - _doneAt >= DoneShowS) _canvas.gameObject.SetActive(false);
                return;
            }
            _letter.localScale = Vector3.one * (1f + PulseAmount * (0.5f + 0.5f * Mathf.Sin(t * PulseHz * Mathf.PI * 2f)));
            if (pad == null) { _canvas.gameObject.SetActive(false); return; }
            if (t < IgnoreInputS) return;
            // Qualquer toque na tela pula: a calibração nunca atrapalha quem joga no toque.
            var screen = Touchscreen.current;
            var mouse = Mouse.current;
            if ((screen != null && screen.primaryTouch.press.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame))
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(SkipButton.GetComponent<RectTransform>(), screen != null ? screen.primaryTouch.position.ReadValue() : mouse.position.ReadValue())) Skip();
                return;
            }
            if (pad.buttonSouth.wasPressedThisFrame) Choose(FacePos.South);
            else if (pad.buttonEast.wasPressedThisFrame) Choose(FacePos.East);
            else if (pad.buttonWest.wasPressedThisFrame) Choose(FacePos.West);
            else if (pad.buttonNorth.wasPressedThisFrame) Choose(FacePos.North);
        }
    }
}
