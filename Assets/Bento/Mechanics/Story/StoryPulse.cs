using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Faz um adereço de cena "viver": luz que pisca, peça que cresce e encolhe, fumaça que sobe e volta.</summary>
    public sealed class StoryPulse : MonoBehaviour
    {
        /// <summary>Luz que pisca (pode ser null).</summary>
        public Light Lamp;
        /// <summary>Brilho máximo da luz.</summary>
        public float Intensity = 2f;
        /// <summary>Peça que pulsa de tamanho (pode ser null).</summary>
        public Transform Grow;
        /// <summary>Quanto ela cresce (fração do tamanho).</summary>
        public float GrowAmount = 0.15f;
        /// <summary>Peça que sobe devagar e recomeça (fumaça).</summary>
        public Transform Rise;
        /// <summary>Velocidade da subida (m/s).</summary>
        public float RiseSpeed = 0.4f;
        /// <summary>Altura em que a subida recomeça (m).</summary>
        public float RiseHeight = 1.5f;
        /// <summary>Piscadas por segundo.</summary>
        public float Hz = 1f;
        /// <summary>Pisca liga-desliga (luz de casa) em vez de ondular.</summary>
        public bool Blink;

        private Vector3 _scale;
        private Vector3 _riseFrom;
        private float _t;

        private void Start()
        {
            if (Grow != null) _scale = Grow.localScale;
            if (Rise != null) _riseFrom = Rise.localPosition;
        }

        private void Update()
        {
            _t += Time.deltaTime;
            var wave = 0.5f + 0.5f * Mathf.Sin(_t * Mathf.PI * 2f * Hz);
            if (Blink) wave = wave > 0.5f ? 1f : 0.1f;
            if (Lamp != null) Lamp.intensity = Intensity * wave;
            if (Grow != null) Grow.localScale = _scale * (1f + GrowAmount * wave);
            if (Rise != null) Rise.localPosition = _riseFrom + Vector3.up * Mathf.Repeat(_t * RiseSpeed, RiseHeight);
        }
    }
}
