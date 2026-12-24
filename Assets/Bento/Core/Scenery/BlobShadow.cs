using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Sombra redonda e macia no chão sob um alvo; ajuda a criança a julgar onde o pulo cai.
    /// Clara e de borda esfumaçada (não uma bolacha preta), menor e mais fraca quanto mais alto o alvo está.
    /// </summary>
    public sealed class BlobShadow : MonoBehaviour
    {
        private const float RayLift = 0.3f;        // m acima do alvo onde o raio nasce
        private const float MaxDistance = 12f;     // m de alcance do raio
        private const float Lift = 0.02f;          // m acima do chão, contra z-fighting
        private const float FarHeight = 6f;        // m de altura em que a sombra chega ao menor tamanho
        private const float FarScale = 0.45f;      // fração do raio na altura máxima
        private const float NearAlpha = 0.55f;     // escuridão no meio, com o alvo no chão
        private const float FarAlpha = 0.25f;      // escuridão no meio, com o alvo lá no alto
        private const int TextureSize = 64;        // px da textura da mancha
        private static readonly Color ShadowColor = new Color(0.05f, 0.06f, 0.08f);
        private static Texture2D _soft;
        private static Shader _shader;

        private Transform _target;
        private float _radius;
        private GameObject _disc;
        private Material _material;
        private readonly RaycastHit[] _hits = new RaycastHit[8];

        /// <summary>A sombra tem chão embaixo do alvo e está desenhada.</summary>
        public bool Visible => _disc != null && _disc.activeSelf;
        /// <summary>Escuridão no meio da sombra agora, de 0 (some) a 1 (preta).</summary>
        public float Darkness { get; private set; }
        /// <summary>Raio da sombra agora, em metros.</summary>
        public float Radius { get; private set; }

        /// <summary>Cria a sombra (irmã do alvo, para não girar com ele) e devolve o componente.</summary>
        public static BlobShadow Attach(Transform target, float radius)
        {
            var go = new GameObject("BlobShadow");
            go.transform.SetParent(target.parent, false);
            var shadow = go.AddComponent<BlobShadow>();
            shadow._target = target;
            shadow._radius = radius;
            // Quadrado deitado com uma mancha que esmaece até a borda, em material transparente próprio.
            shadow._disc = Art.Part(PrimitiveType.Quad, go.transform, Vector3.zero, Vector3.one, Color.white);
            shadow._disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow._disc.name = "Disc";
            if (_shader == null) _shader = Shader.Find("Sprites/Default");
            shadow._material = new Material(_shader) { name = "BlobShadow", mainTexture = SoftTexture() };
            var renderer = shadow._disc.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = shadow._material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            shadow._disc.SetActive(false);
            return shadow;
        }

        // Mancha redonda: cheia no meio e caindo suave até zero na borda (cache estático de textura pode).
        private static Texture2D SoftTexture()
        {
            if (_soft != null) return _soft;
            _soft = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
                name = "BlobShadowSoft",
            };
            var pixels = new Color[TextureSize * TextureSize];
            for (var y = 0; y < TextureSize; y++)
                for (var x = 0; x < TextureSize; x++)
                {
                    var dx = (x + 0.5f) / TextureSize * 2f - 1f;
                    var dy = (y + 0.5f) / TextureSize * 2f - 1f;
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    var t = Mathf.Clamp01((d - 0.35f) / 0.65f); // meio cheio até 35% do raio, depois esfuma
                    var a = 1f - t * t * (3f - 2f * t);
                    pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, a);
                }
            _soft.SetPixels(pixels);
            _soft.Apply();
            return _soft;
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
            var far = Mathf.Clamp01(height / FarHeight);
            Radius = _radius * Mathf.Lerp(1f, FarScale, far);
            Darkness = Mathf.Lerp(NearAlpha, FarAlpha, far);
            var color = ShadowColor;
            color.a = Darkness;
            _material.color = color;
            transform.position = point + Vector3.up * Lift;
            transform.rotation = Quaternion.identity;
            // Escala do pai desfeita para o raio ser em metros de verdade.
            var parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(2f * Radius / Mathf.Max(parentScale.x, 0.0001f), 1f, 2f * Radius / Mathf.Max(parentScale.z, 0.0001f));
            _disc.SetActive(true);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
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
