using UnityEngine;
using UnityEngine.EventSystems;

namespace Bento.Core
{
    /// <summary>Aperto de brinquedo: o botão encolhe um pouco enquanto o dedo está nele, e "respira" enquanto tem foco (joystick).</summary>
    public sealed class PressFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float FocusAmplitude = 0.05f;   // quanto o botão em foco aumenta e diminui

        private bool _down;
        private float _k = 1f;
        private float _t;

        /// <summary>Verdadeiro enquanto o botão está com o foco do joystick.</summary>
        public bool Focused { get; set; }

        /// <summary>Escala que o botão mostra agora (para testes).</summary>
        public float Scale => _k;

        public void OnPointerDown(PointerEventData eventData) => _down = true;
        public void OnPointerUp(PointerEventData eventData) => _down = false;
        public void OnPointerExit(PointerEventData eventData) => _down = false;

        private void OnDisable() { _down = false; _k = 1f; transform.localScale = Vector3.one; }

        private void Update()
        {
            // Tempo real: a pausa não congela o relógio do jogo, mas o aperto não pode depender dele.
            var dt = Time.unscaledDeltaTime;
            _t += dt;
            var target = _down ? Estilo.PressScale : Focused ? 1f + FocusAmplitude * (0.5f + 0.5f * Mathf.Sin(_t * Estilo.FocusHz * Mathf.PI * 2f)) : 1f;
            _k = Mathf.MoveTowards(_k, target, dt / Estilo.PressSeconds * 0.5f);
            transform.localScale = new Vector3(_k, _k, 1f);
        }
    }
}
