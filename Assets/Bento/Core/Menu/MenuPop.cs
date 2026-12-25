using UnityEngine;

namespace Bento.Core
{
    /// <summary>Chega quicando: cada vez que o objeto liga, a escala sai de zero e passa um pouco de 1 antes de assentar.</summary>
    public sealed class MenuPop : MonoBehaviour
    {
        private const float DefaultSeconds = 0.4f;

        private Vector3 _target = Vector3.one;
        private float _time;
        private bool _done = true;

        /// <summary>Espera antes de começar (s).</summary>
        public float Delay { get; set; }
        /// <summary>Duração da chegada (s).</summary>
        public float Seconds { get; set; } = DefaultSeconds;

        private void Awake() => _target = transform.localScale;

        private void OnEnable()
        {
            _time = 0f;
            _done = false;
            transform.localScale = Vector3.zero;
        }

        private void Update()
        {
            if (_done) return;
            _time += Time.unscaledDeltaTime;
            var t = (_time - Delay) / Mathf.Max(0.05f, Seconds);
            if (t >= 1f)
            {
                _done = true;
                transform.localScale = _target;
                return;
            }
            transform.localScale = _target * MenuKit.BackOut(t);
        }

        private void OnDisable()
        {
            if (!_done) transform.localScale = _target;
            _done = true;
        }
    }
}
