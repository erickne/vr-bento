using UnityEngine;

namespace Bento.Core
{
    /// <summary>Meia esfera virada para dentro, do horizonte ao zênite, que acompanha a câmera sem girar.</summary>
    public sealed class SkyDome : MonoBehaviour
    {
        /// <summary>Raio do domo, em metros. Menor que o plano de corte das câmeras (120 m), senão o céu some.</summary>
        public const float Radius = 100f;
        /// <summary>Segmentos em volta do eixo vertical.</summary>
        public const int Segments = 16;
        /// <summary>Anéis do horizonte ao zênite.</summary>
        public const int Rings = 8;
        /// <summary>Fila de desenho do fundo (Background): o céu sai antes de tudo.</summary>
        private const int BackgroundQueue = 1000;

        private Transform _target;

        /// <summary>Cria o domo sob parent. A cor vai do horizonte (embaixo) ao zênite (em cima).</summary>
        public static SkyDome Create(Transform parent, Color horizon, Color zenith)
        {
            var go = new GameObject("SkyDome", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = BuildMesh(horizon, zenith);

            // Material próprio: sem neblina (ela pintaria o céu todo de uma cor só) e sem escrever profundidade.
            var material = new Material(Resources.Load<Shader>("Shaders/LowPoly")) { color = Color.white };
            material.SetFloat("_NoFog", 1f);
            material.SetFloat("_ZWrite", 0f);
            material.renderQueue = BackgroundQueue;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.AddComponent<SkyDome>();
        }

        /// <summary>Passa a acompanhar a posição de target (a câmera), sem copiar a rotação.</summary>
        public void Follow(Transform target)
        {
            _target = target;
            if (_target != null) transform.position = _target.position;
        }

        private void LateUpdate()
        {
            if (_target != null) transform.position = _target.position;
        }

        private void OnDestroy()
        {
            // O material é só deste domo.
            var renderer = GetComponent<MeshRenderer>();
            if (renderer != null && renderer.sharedMaterial != null) Destroy(renderer.sharedMaterial);
        }

        private static Mesh BuildMesh(Color horizon, Color zenith)
        {
            var count = (Segments + 1) * (Rings + 1);
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var colors = new Color32[count];
            var triangles = new int[Segments * Rings * 6];

            for (var ring = 0; ring <= Rings; ring++)
            {
                var t = (float)ring / Rings;
                var elevation = t * Mathf.PI * 0.5f;
                var color = (Color32)Color.Lerp(horizon, zenith, t);
                for (var seg = 0; seg <= Segments; seg++)
                {
                    var angle = seg * Mathf.PI * 2f / Segments;
                    var direction = new Vector3(Mathf.Cos(elevation) * Mathf.Cos(angle), Mathf.Sin(elevation), Mathf.Cos(elevation) * Mathf.Sin(angle));
                    var i = ring * (Segments + 1) + seg;
                    vertices[i] = direction * Radius;
                    normals[i] = -direction;
                    colors[i] = color;
                }
            }

            var k = 0;
            for (var ring = 0; ring < Rings; ring++)
            {
                for (var seg = 0; seg < Segments; seg++)
                {
                    var a = ring * (Segments + 1) + seg;
                    var b = a + 1;
                    var c = a + Segments + 1;
                    var d = c + 1;
                    // Sentido horário visto de dentro.
                    triangles[k++] = a; triangles[k++] = b; triangles[k++] = c;
                    triangles[k++] = b; triangles[k++] = d; triangles[k++] = c;
                }
            }

            var mesh = new Mesh { name = "SkyDome", vertices = vertices, normals = normals, colors32 = colors, triangles = triangles };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * Radius * 2f);
            return mesh;
        }
    }
}
