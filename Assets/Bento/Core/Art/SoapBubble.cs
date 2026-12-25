using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Bolha de sabão que prende o bicho (cartão 82): casca transparente do shader Bento/Bubble (borda clara, um pouco
    /// de cor, reflexos e balanço), do tamanho que cobre o bicho inteiro, para a criança ver quem está preso lá dentro.
    /// Um material só para todas as bolhas; sem sombra e sem colisor.
    /// </summary>
    public static class SoapBubble
    {
        /// <summary>Nome do objeto da bolha (os testes e as fotos procuram por ele).</summary>
        public const string Name = "SoapBubble";
        /// <summary>Folga em volta do bicho: o maior lado do bicho vezes isto.</summary>
        public const float FitMargin = 1.15f;
        /// <summary>A bolha não passa disto vezes o diâmetro mínimo pedido (bicho comprido não vira bolha gigante).</summary>
        public const float MaxGrow = 2.2f;
        /// <summary>Azul-claro de sabão.</summary>
        public static readonly Color Tint = new Color(0.62f, 0.86f, 1f);

        private static Material _material;

        /// <summary>
        /// Monta a bolha (desligada é com quem chama) como filha de parent, cobrindo o que já está desenhado sob parent.
        /// minDiameterM e centerY valem quando não há o que medir.
        /// </summary>
        public static GameObject Build(Transform parent, float minDiameterM, float centerY)
        {
            var center = new Vector3(0f, centerY, 0f);
            var diameter = minDiameterM;
            if (Measure(parent, out var bounds))
            {
                center = bounds.center;
                var side = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                diameter = Mathf.Clamp(side * FitMargin, minDiameterM, minDiameterM * MaxGrow);
            }
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = Name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = Vector3.one * diameter;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Material();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        /// <summary>O material compartilhado das bolhas.</summary>
        public static Material Material()
        {
            if (_material != null) return _material;
            var shader = Resources.Load<Shader>("Shaders/Bubble");
            _material = new Material(shader) { name = "SoapBubble", enableInstancing = true, color = Tint };
            return _material;
        }

        // Caixa do que está desenhado sob parent, no espaço de parent (a pose de pé, antes da bolha existir).
        private static bool Measure(Transform parent, out Bounds bounds)
        {
            bounds = default;
            var any = false;
            // Pela malha e não por Renderer.bounds: sem placa de vídeo (testes) a caixa do desenho vem vazia na origem.
            foreach (var f in parent.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null) continue;
                var b = f.sharedMesh.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var local = parent.InverseTransformPoint(f.transform.TransformPoint(corner));
                    if (!any) { bounds = new Bounds(local, Vector3.zero); any = true; }
                    else bounds.Encapsulate(local);
                }
            }
            return any;
        }
    }
}
