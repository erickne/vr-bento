using UnityEngine;

namespace Bento.Core
{
    /// <summary>Movimento de enfeite que não mexe no jogo: balançar (capim, bandeira), girar (cata-vento) ou flutuar (borboleta).</summary>
    public sealed class SceneryMotion : MonoBehaviour
    {
        /// <summary>Tipo de movimento.</summary>
        public enum Kind { Sway, Spin, Hover }

        /// <summary>Qual movimento.</summary>
        public Kind Mode;
        /// <summary>Graus de balanço (Sway), graus por segundo (Spin) ou metros de voo (Hover).</summary>
        public float Amount = 8f;
        /// <summary>Batidas por segundo.</summary>
        public float Speed = 1f;
        /// <summary>Eixo local do balanço ou do giro.</summary>
        public Vector3 Axis = Vector3.forward;

        private Quaternion _rest;
        private Vector3 _home;
        private float _phase;

        private void Start()
        {
            _rest = transform.localRotation;
            _home = transform.localPosition;
            _phase = (transform.position.x * 0.37f + transform.position.z * 0.61f) % 6.28f;
        }

        private void Update()
        {
            var t = Time.time * Speed + _phase;
            switch (Mode)
            {
                case Kind.Sway:
                    transform.localRotation = _rest * Quaternion.AngleAxis(Mathf.Sin(t * 6.28f) * Amount + Mathf.Sin(t * 2.7f) * Amount * 0.3f, Axis);
                    break;
                case Kind.Spin:
                    transform.localRotation = _rest * Quaternion.AngleAxis(Time.time * Amount, Axis);
                    break;
                case Kind.Hover:
                    // Voltinha preguiçosa com subidas e descidas (borboleta, pipa).
                    transform.localPosition = _home + new Vector3(Mathf.Cos(t) * Amount, Mathf.Sin(t * 2.3f) * Amount * 0.25f, Mathf.Sin(t) * Amount);
                    transform.localRotation = _rest * Quaternion.Euler(0f, -t * Mathf.Rad2Deg, 0f);
                    break;
            }
        }
    }
}
