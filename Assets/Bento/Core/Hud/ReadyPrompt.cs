using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// O convite "aperte quando estiver pronto" da entrada do chefão (cartão 113), sem texto: um botão grande e redondo com o
    /// ícone de jogar que respira, o controle com o botão aceso de um lado e a mãozinha que toca do outro. Ao apertar,
    /// <see cref="Go"/> troca tudo por um "vai!" que estoura e some. Tempo real (a pausa do mundo não o congela).
    /// </summary>
    public sealed class ReadyPrompt : MonoBehaviour
    {
        // Medidas em pixels da tela de referência 1920x1080.
        private const float ButtonPx = 280f;
        private const float PadPx = 180f;
        private const float FingerPx = 230f;
        private const float BottomPx = 200f;           // do chão da tela ao meio do botão
        private const float SidePx = 280f;             // do meio do botão ao meio de cada desenho do lado
        private const float PulseHz = 1.6f;
        private const float PulseAmount = 0.07f;
        private const float TapHz = 0.9f;
        private const float FingerTravelPx = 50f;
        private const float GoPx = 400f;
        private const float GoSeconds = 0.8f;
        private const int CanvasOrder = 260;

        private Canvas _canvas;
        private RectTransform _group, _finger, _pad;
        private Estilo.Btn _button;
        private Estilo.Btn _go;
        private CanvasGroup _goFade;
        private float _t;
        private float _goT = -1f;

        /// <summary>O convite está à mostra.</summary>
        public bool Shown => _group != null && _group.gameObject.activeSelf;
        /// <summary>O "vai!" está estourando.</summary>
        public bool Going => _goT >= 0f && _goT < GoSeconds;

        /// <summary>Cria o convite (escondido) sob parent.</summary>
        public static ReadyPrompt Create(Transform parent)
        {
            var canvas = UiKit.OverlayCanvas("ReadyPrompt", parent, CanvasOrder, false);
            var prompt = canvas.gameObject.AddComponent<ReadyPrompt>();
            prompt._canvas = canvas;
            prompt.Build();
            return prompt;
        }

        private void Build()
        {
            var bottom = new Vector2(0.5f, 0f);
            var mid = new Vector2(0.5f, 0.5f);
            _group = UiKit.Anchored("Prompt", _canvas.transform, bottom, mid, new Vector2(0f, BottomPx), new Vector2(ButtonPx, ButtonPx));
            _button = Estilo.Button(_group, "Ready", Estilo.Good, "play", mid, mid, Vector2.zero, ButtonPx, 0.55f);
            _button.SetFocus(true);   // o aro amarelo e o respiro do foco
            _pad = UiKit.Picture("Pad", _group, Estilo.PadFace(PadLayouts.Current(), "A"), mid, mid, new Vector2(-SidePx, 0f), Estilo.PadBox(PadPx * 1.3f)).rectTransform;
            _finger = UiKit.Picture("Finger", _group, Estilo.Glyph("finger"), mid, mid, new Vector2(SidePx, -10f), Vector2.one * FingerPx).rectTransform;
            _go = Estilo.Button(_canvas.transform, "Go", Estilo.Good, "play", mid, mid, Vector2.zero, GoPx, 0.6f);
            _go.Button.interactable = false;
            _goFade = _go.Root.gameObject.AddComponent<CanvasGroup>();
            _goFade.blocksRaycasts = false;
            _go.Root.gameObject.SetActive(false);
            _group.gameObject.SetActive(false);
        }

        /// <summary>Mostra ou esconde o convite.</summary>
        public void Show(bool on)
        {
            if (_group == null) return;
            if (on && !_group.gameObject.activeSelf) _t = 0f;
            // A letra A acesa vale em qualquer layout: redesenha com a tabela de agora.
            if (on) _pad.GetComponent<Image>().sprite = Estilo.PadFace(PadLayouts.Current(), "A");
            _group.gameObject.SetActive(on);
        }

        /// <summary>O "vai!": o convite some e o botão grande estoura crescendo e apagando.</summary>
        public void Go()
        {
            Show(false);
            _goT = 0f;
            _go.Root.gameObject.SetActive(true);
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            if (Shown) Pulse(dt);
            if (_goT < 0f) return;
            _goT += dt;
            var k = Mathf.Clamp01(_goT / GoSeconds);
            _go.Root.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.6f, 1f - (1f - k) * (1f - k));
            _goFade.alpha = 1f - Mathf.SmoothStep(0.4f, 1f, k);
            if (k < 1f) return;
            _goT = -1f;
            _go.Root.gameObject.SetActive(false);
        }

        // O botão respira; o controle acende junto; a mão desce em cima do botão de tempos em tempos.
        private void Pulse(float dt)
        {
            _t += dt;
            var beat = 0.5f + 0.5f * Mathf.Sin(_t * PulseHz * Mathf.PI * 2f);
            _group.localScale = Vector3.one * (1f + PulseAmount * beat);
            _pad.localScale = Vector3.one * (1f + 0.12f * beat);
            var tap = Mathf.Max(0f, Mathf.Sin(_t * TapHz * Mathf.PI * 2f));
            _finger.anchoredPosition = new Vector2(SidePx - FingerTravelPx * 1.5f * tap, -10f - FingerTravelPx * tap);
        }
    }
}
