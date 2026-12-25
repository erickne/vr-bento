using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// As duas faixas escuras de cinema (em cima e embaixo) que entram durante a cena de história na tela.
    /// Sem texto. No óculos não aparecem (a borda do óculos já é escura e a faixa incomoda o olho).
    /// </summary>
    public sealed class CutsceneFrame
    {
        private const float BarHeightPx = 120f;   // na referência 1920x1080
        /// <summary>Fração da altura da tela que cada faixa ocupa quando aberta (a tela casa pela altura: vale em qualquer formato).</summary>
        public const float BarFraction = BarHeightPx / 1080f;
        private static readonly Color BarColor = new Color(0.03f, 0.02f, 0.06f, 0.82f);
        private const int SortingOrder = 40;      // acima do HUD, abaixo do menu de pausa e dos cartões

        private readonly Canvas _canvas;
        private readonly RectTransform _top;
        private readonly RectTransform _bottom;

        /// <summary>Monta as faixas (fechadas) sob parent.</summary>
        public CutsceneFrame(Transform parent)
        {
            _canvas = UiKit.OverlayCanvas("CutsceneFrame", parent, SortingOrder, false);
            _top = Bar("Top", 1f);
            _bottom = Bar("Bottom", 0f);
            Show(0f);
        }

        /// <summary>Quanto as faixas estão abertas (0 = sumidas, 1 = inteiras).</summary>
        public float Amount { get; private set; }

        /// <summary>Abre as faixas até amount (0..1).</summary>
        public void Show(float amount)
        {
            Amount = Mathf.Clamp01(amount);
            var h = BarHeightPx * Mathf.SmoothStep(0f, 1f, Amount);
            _top.sizeDelta = new Vector2(0f, h);
            _bottom.sizeDelta = new Vector2(0f, h);
            _canvas.enabled = Amount > 0f;
        }

        /// <summary>Apaga tudo.</summary>
        public void Destroy()
        {
            if (_canvas != null) Object.Destroy(_canvas.gameObject);
        }

        private RectTransform Bar(string name, float y)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_canvas.transform, false);
            var image = go.AddComponent<Image>();
            image.color = BarColor;
            image.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, y);
            rect.anchorMax = new Vector2(1f, y);
            rect.pivot = new Vector2(0.5f, y);
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }
    }
}
