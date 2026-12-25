using UnityEngine;
using UnityEngine.EventSystems;

namespace Bento.Core
{
    /// <summary>Botão de brinquedo: amassa ao apertar e volta quicando ao soltar. Respeita quem mexe na escala do mesmo objeto.</summary>
    public sealed class MenuPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        /// <summary>Escala enquanto apertado (achata e alarga um pouco, como massinha).</summary>
        private static readonly Vector3 Squash = new Vector3(1.07f, 0.88f, 1f);
        private const float Stiffness = 520f;   // 1/s²: quanto a mola puxa de volta
        private const float Damping = 13f;      // 1/s: quanto ela freia (pouco = quica)
        private const float MaxStep = 0.033f;   // s: passo máximo da conta, para um quadro lento não explodir a mola

        private Vector3 _factor = Vector3.one;
        private Vector3 _speed;
        private bool _down;
        // O que a mola pôs na escala no quadro passado, para saber se outro script mexeu depois.
        private Vector3 _applied, _base = Vector3.one;
        private bool _hasApplied;

        /// <summary>Quanto a mola multiplica a escala agora (1 em repouso).</summary>
        public Vector3 Factor => _factor;
        /// <summary>Verdadeiro com o dedo em cima.</summary>
        public bool Pressed => _down;

        /// <summary>Dedo desceu.</summary>
        public void OnPointerDown(PointerEventData eventData) => _down = true;
        /// <summary>Dedo subiu.</summary>
        public void OnPointerUp(PointerEventData eventData) => _down = false;
        /// <summary>Dedo saiu do botão.</summary>
        public void OnPointerExit(PointerEventData eventData) => _down = false;

        private void OnDisable()
        {
            _down = false;
            _factor = Vector3.one;
            _speed = Vector3.zero;
            _hasApplied = false;
        }

        private void LateUpdate()
        {
            var rest = !_down && (_factor - Vector3.one).sqrMagnitude < 1e-6f && _speed.sqrMagnitude < 1e-6f;
            if (rest && !_hasApplied) return;
            var scale = transform.localScale;
            if (!_hasApplied || scale != _applied) _base = scale;
            var dt = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            var target = _down ? Squash : Vector3.one;
            _speed += (target - _factor) * Stiffness * dt;
            _speed *= Mathf.Exp(-Damping * dt);
            _factor += _speed * dt;
            if (rest) { _factor = Vector3.one; _speed = Vector3.zero; }
            _applied = Vector3.Scale(_base, _factor);
            _hasApplied = !rest;
            transform.localScale = rest ? _base : _applied;
        }
    }
}
