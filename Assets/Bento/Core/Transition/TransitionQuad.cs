using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// O véu do óculos: uma placa preta colada na frente da câmera. A tela-por-cima não aparece na imagem dividida;
    /// uma placa no mundo aparece igual nos dois olhos.
    /// </summary>
    public sealed class TransitionQuad
    {
        private const float DistanceM = 0.15f;       // mais perto que o painel do óculos (0,8 m), depois do plano de corte
        private const float SideM = 1.8f;            // cobre o campo de visão dos dois olhos com folga
        private const int Queue = 4600;              // depois do painel do óculos (4001)

        private static Material _material;

        private GameObject _go;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;

        /// <summary>A placa existe (e está presa a uma câmera).</summary>
        public bool Alive => _go != null;

        /// <summary>Prende a placa à câmera, transparente.</summary>
        public void Begin(Transform camera)
        {
            End();
            if (camera == null) return;
            _go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _go.name = "TransitionQuad";
            var collider = _go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
            _go.transform.SetParent(camera, false);
            _go.transform.localPosition = new Vector3(0f, 0f, DistanceM);
            _go.transform.localScale = new Vector3(SideM, SideM, 1f);
            _renderer = _go.GetComponent<MeshRenderer>();
            _renderer.sharedMaterial = SharedMaterial();
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _block = new MaterialPropertyBlock();
            Draw(Color.clear, 0f);
        }

        /// <summary>Muda a cor e a transparência.</summary>
        public void Draw(Color color, float alpha)
        {
            if (_go == null) return;
            _renderer.enabled = alpha > 0f;
            _renderer.GetPropertyBlock(_block);
            _block.SetColor("_Color", new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha)));
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>Tira a placa.</summary>
        public void End()
        {
            if (_go != null) Object.Destroy(_go);
            _go = null;
            _renderer = null;
        }

        private static Material SharedMaterial()
        {
            if (_material == null)
                _material = new Material(Shader.Find("Sprites/Default")) { name = "TransicaoVeu", renderQueue = Queue, hideFlags = HideFlags.DontSave };
            return _material;
        }
    }
}
