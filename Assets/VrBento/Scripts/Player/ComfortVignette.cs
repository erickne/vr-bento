using UnityEngine;

namespace VrBento
{
    /// <summary>Escurece as bordas enquanto anda, para reduzir enjoo.</summary>
    public sealed class ComfortVignette : MonoBehaviour
    {
        private const float FadeSpeed = 3f;
        private static readonly int Strength = Shader.PropertyToID("_Strength");

        private Material _material;
        private float _target;
        private float _current;

        public static ComfortVignette Create(Transform head)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Vignette";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(head, false);
            quad.transform.localPosition = new Vector3(0f, 0f, 0.2f);
            quad.transform.localScale = Vector3.one * 0.8f;

            var vignette = quad.AddComponent<ComfortVignette>();
            vignette._material = new Material(Resources.Load<Shader>("Shaders/Vignette"));
            quad.GetComponent<MeshRenderer>().sharedMaterial = vignette._material;
            return vignette;
        }

        public void SetStrength(float value) => _target = Mathf.Clamp01(value);

        private void Update()
        {
            _current = Mathf.MoveTowards(_current, _target, FadeSpeed * Time.deltaTime);
            _material.SetFloat(Strength, _current);
        }
    }
}
