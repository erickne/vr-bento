using UnityEngine;

namespace Bento.Core
{
    /// <summary>Sombra redonda no chão sob um alvo; ajuda a criança a julgar o pulo.</summary>
    public sealed class BlobShadow : MonoBehaviour
    {
        private const float RayLift = 0.3f;        // m acima do alvo onde o raio nasce
        private const float MaxDistance = 12f;     // m de alcance do raio
        private const float Lift = 0.02f;          // m acima do chão, contra z-fighting
        private const float FarHeight = 6f;        // m de altura em que a sombra chega ao menor tamanho
        private const float FarScale = 0.45f;      // fração do raio na altura máxima
        private static readonly Color ShadowColor = new Color(0.12f, 0.14f, 0.12f);

        private Transform _target;
        private float _radius;
        private GameObject _disc;
        private readonly RaycastHit[] _hits = new RaycastHit[8];

        /// <summary>A sombra tem chão embaixo do alvo e está desenhada.</summary>
        public bool Visible => _disc != null && _disc.activeSelf;

        /// <summary>Cria a sombra (irmã do alvo, para não girar com ele) e devolve o componente.</summary>
        public static BlobShadow Attach(Transform target, float radius)
        {
            var go = new GameObject("BlobShadow");
            go.transform.SetParent(target.parent, false);
            var shadow = go.AddComponent<BlobShadow>();
            shadow._target = target;
            shadow._radius = radius;
            shadow._disc = Art.Part(PrimitiveType.Cylinder, go.transform, Vector3.zero, new Vector3(1f, 0.005f, 1f), ShadowColor);
            shadow._disc.name = "Disc";
            shadow._disc.SetActive(false);
            return shadow;
        }

        private void LateUpdate()
        {
            if (_target == null) { Destroy(gameObject); return; }

            var origin = _target.position + Vector3.up * RayLift;
            if (!FindGround(origin, out var point))
            {
                _disc.SetActive(false);
                return;
            }
            var height = Mathf.Max(0f, _target.position.y - point.y);
            var radius = _radius * Mathf.Lerp(1f, FarScale, height / FarHeight);
            transform.position = point + Vector3.up * Lift;
            transform.rotation = Quaternion.identity;
            // Escala do pai desfeita para o raio ser em metros de verdade.
            var parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(2f * radius / Mathf.Max(parentScale.x, 0.0001f), 1f, 2f * radius / Mathf.Max(parentScale.z, 0.0001f));
            _disc.SetActive(true);
        }

        // Chão mais próximo que não é gatilho nem parte do próprio alvo.
        private bool FindGround(Vector3 origin, out Vector3 point)
        {
            var count = Physics.RaycastNonAlloc(origin, Vector3.down, _hits, MaxDistance, ~0, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            point = default;
            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (hit.collider.transform.IsChildOf(_target)) continue;
                if (hit.distance < best) { best = hit.distance; point = hit.point; }
            }
            return best < float.MaxValue;
        }
    }
}
