using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Chama que tremula (tochas, lareiras, braseiros): dois cones que crescem e encolhem fora de compasso.</summary>
    public sealed class CastleFire : MonoBehaviour
    {
        private const float FlickerHz = 2.1f;      // ciclos por segundo da chama de fora
        private const float FlickerAmount = 0.18f; // fração que a chama varia de tamanho
        private static readonly Color Outer = new Color(1f, 0.45f, 0.12f);
        private static readonly Color Inner = new Color(1f, 0.85f, 0.30f);

        private Transform _outer, _inner;
        private float _size, _seed;

        /// <summary>Monta a chama com size metros de altura.</summary>
        public void Build(float size)
        {
            _size = size;
            _seed = (transform.position.x * 3.1f + transform.position.z * 1.7f) % 6.28f;
            _outer = Art.Cone(transform, Vector3.zero, new Vector3(size * 0.6f, size, size * 0.6f), Outer).transform;
            _inner = Art.Cone(transform, Vector3.zero, new Vector3(size * 0.35f, size * 0.65f, size * 0.35f), Inner).transform;
        }

        private void Update()
        {
            if (_outer == null) return;
            var t = Time.time * FlickerHz * Mathf.PI * 2f + _seed;
            var a = 1f + FlickerAmount * Mathf.Sin(t) + FlickerAmount * 0.5f * Mathf.Sin(t * 2.7f);
            var b = 1f + FlickerAmount * Mathf.Sin(t * 1.6f + 1f);
            _outer.localScale = new Vector3(_size * 0.6f * (2f - a), _size * a, _size * 0.6f * (2f - a));
            _inner.localScale = new Vector3(_size * 0.35f, _size * 0.65f * b, _size * 0.35f);
            _outer.localRotation = Quaternion.Euler(0f, t * 20f, Mathf.Sin(t * 0.7f) * 6f);
        }
    }
}
