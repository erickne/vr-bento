using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Travessia de troncos: cilindros sólidos em fila, cada um mais alto que o anterior se houver rise.</summary>
    public sealed class Stumps : MechanicBehaviour
    {
        private const float LiftM = 0.03f;           // m que o toco sobe sobre o chão: o topo rente brigava com o terreno (cartão 114)
        private const float StepDip = 1.2f;          // fração da afundadinha do toco ao ser pisado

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
                var stump = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, (topY + LiftM) - height * 0.5f, i * gap),
                    new Vector3(radius * 2f, height * 0.5f, radius * 2f), bark);
                stump.name = "Stump" + i;
                // Cilindro convexo: topo plano e sem escorregar como numa cápsula.
                var mc = stump.AddComponent<MeshCollider>();
                mc.sharedMesh = stump.GetComponent<MeshFilter>().sharedMesh;
                mc.convex = true;
                if (Vida.On)
                {
                    // O cilindro fica só de colisor; o desenho é um toco de torno (casca, beirada redonda, anéis) que afunda ao pisar.
                    DestroyImmediate(stump.GetComponent<MeshRenderer>());
                    DestroyImmediate(stump.GetComponent<MeshFilter>());
                    var bark01 = new Color(bark.r / top.r, bark.g / top.g, bark.b / top.b);
                    var log = Art.Soft(PecaMesh.Log(radius, height, bark01), transform, new Vector3(0f, (topY + LiftM), i * gap), top);
                    Pisada.Watch(log.transform, Game, new Vector3(0f, (topY + LiftM), i * gap), new Vector2(radius, radius), StepDip);
                }
                else Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, (topY + LiftM) - 0.01f, i * gap),
                    new Vector3(radius * 1.8f, 0.01f, radius * 1.8f), top);
                Count++;
            }
        }
    }
}
