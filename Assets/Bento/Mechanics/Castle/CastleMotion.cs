using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Movimento de enfeite: gira sem parar (pás, engrenagens, farol), balança (lustre) ou sobe e desce (boia).</summary>
    public sealed class CastleMotion : MonoBehaviour
    {
        /// <summary>Tipo do movimento.</summary>
        public enum Kind { Spin, Swing, Bob }

        public Kind Mode = Kind.Spin;
        /// <summary>Eixo local do giro ou do balanço.</summary>
        public Vector3 Axis = Vector3.up;
        /// <summary>Spin: graus por segundo. Swing/Bob: ciclos por segundo.</summary>
        public float Speed = 30f;
        /// <summary>Swing: graus de cada lado. Bob: metros.</summary>
        public float Amount = 5f;

        private Quaternion _rest;
        private Vector3 _home;
        private float _phase;

        private void Start()
        {
            _rest = transform.localRotation;
            _home = transform.localPosition;
            _phase = (transform.position.x + transform.position.z) * 0.37f;
        }

        private void Update()
        {
            switch (Mode)
            {
                case Kind.Spin:
                    transform.localRotation *= Quaternion.AngleAxis(Speed * Time.deltaTime, Axis);
                    break;
                case Kind.Swing:
                    transform.localRotation = _rest * Quaternion.AngleAxis(Mathf.Sin((Time.time * Speed + _phase) * Mathf.PI * 2f) * Amount, Axis);
                    break;
                default:
                    transform.localPosition = _home + Axis * (Mathf.Sin((Time.time * Speed + _phase) * Mathf.PI * 2f) * Amount);
                    break;
            }
        }
    }
}
