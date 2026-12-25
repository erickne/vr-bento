using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Ajusta um retângulo para a área segura do aparelho mais uma margem. Âncoras nos cantos do filho valem então
    /// para qualquer tela, de 4:3 a 21:9, sem ficar embaixo do entalhe nem da barra de início.
    /// </summary>
    public sealed class SafeArea : MonoBehaviour
    {
        private Rect _last;
        private Vector2 _lastScreen;
        private float _marginRef = Estilo.Margin;

        /// <summary>Margem extra, em pixels de referência, além da área segura.</summary>
        public float MarginRef { get => _marginRef; set { _marginRef = value; _last = default; } }

        /// <summary>O retângulo (em frações da tela) que a última conta deu.</summary>
        public Rect Applied => _last;

        private void OnEnable() => Apply();
        private void Update() => Apply();

        private void Apply()
        {
            var safe = Screen.safeArea;
            var screen = new Vector2(Screen.width, Screen.height);
            if (screen.x <= 0f || screen.y <= 0f) return;
            if (safe == _last && screen == _lastScreen) return;
            _last = safe; _lastScreen = screen;
            var rt = (RectTransform)transform;
            // A margem de referência vira pixels de tela pela altura (o canvas casa com a altura).
            var margin = _marginRef * screen.y / 1080f;
            var min = new Vector2((safe.xMin + margin) / screen.x, (safe.yMin + margin) / screen.y);
            var max = new Vector2((safe.xMax - margin) / screen.x, (safe.yMax - margin) / screen.y);
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
