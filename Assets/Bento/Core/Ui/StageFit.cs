using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Palco de tamanho fixo no meio da tela: encolhe para caber quando a tela é mais estreita (4:3) e nunca passa de 1.
    /// Serve para a pausa ficar igual do iPad ao celular comprido, sem nada saindo da área segura.
    /// </summary>
    public sealed class StageFit : MonoBehaviour
    {
        private Vector2 _stage;
        private RectTransform _self;

        /// <summary>Escala aplicada agora (para testes).</summary>
        public float Scale { get; private set; } = 1f;

        /// <summary>Define o tamanho do palco em pixels de referência e o aplica.</summary>
        public void Set(Vector2 stage)
        {
            _stage = stage;
            _self = (RectTransform)transform;
            _self.anchorMin = _self.anchorMax = _self.pivot = new Vector2(0.5f, 0.5f);
            _self.anchoredPosition = Vector2.zero;
            _self.sizeDelta = stage;
            Apply();
        }

        private void LateUpdate() => Apply();

        private void Apply()
        {
            if (_self == null || _self.parent == null) return;
            var parent = ((RectTransform)_self.parent).rect;
            if (parent.width <= 0f || parent.height <= 0f) return;
            // A área segura do aparelho (barra de início, entalhe) também entra na conta.
            var safe = Screen.safeArea;
            var sw = Screen.width > 0 ? safe.width / Screen.width : 1f;
            var sh = Screen.height > 0 ? safe.height / Screen.height : 1f;
            Scale = Mathf.Min(1f, Mathf.Min(parent.width * sw / _stage.x, parent.height * sh / _stage.y));
            _self.localScale = new Vector3(Scale, Scale, 1f);
        }
    }
}
