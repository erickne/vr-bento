using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Travessia de troncos: cilindros sólidos em fila, cada um mais alto que o anterior se houver rise.</summary>
    public sealed class Stumps : MechanicBehaviour
    {
        /// <summary>Quantos troncos foram criados.</summary>
        public int Count { get; private set; }

        protected override void OnInit(Params args)
        {
            var count = Mathf.Max(1, args.GetInt("count", 5));
            var gap = args.GetFloat("gap", 2.2f);       // m entre centros
            var rise = args.GetFloat("rise", 0f);       // m de subida por tronco
            var radius = Mathf.Max(0.1f, args.GetFloat("radius", 0.6f));
            var height = Mathf.Max(0.2f, args.GetFloat("h", 6f)); // m do tronco, abaixo do topo
            transform.Rotate(0f, args.GetFloat("yaw", 0f), 0f);
            var bark = new Color(0.5f, 0.33f, 0.18f);
            var top = new Color(0.78f, 0.6f, 0.38f);

            for (var i = 0; i < count; i++)
            {
                var topY = i * rise;
                var stump = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, topY - height * 0.5f, i * gap),
                    new Vector3(radius * 2f, height * 0.5f, radius * 2f), bark);
                stump.name = "Stump" + i;
                // Cilindro convexo: topo plano e sem escorregar como numa cápsula.
                var mc = stump.AddComponent<MeshCollider>();
                mc.sharedMesh = stump.GetComponent<MeshFilter>().sharedMesh;
                mc.convex = true;
                Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, topY - 0.01f, i * gap),
                    new Vector3(radius * 1.8f, 0.01f, radius * 1.8f), top);
                Count++;
            }
        }
    }
}
