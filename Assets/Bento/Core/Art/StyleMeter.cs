using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Medição do custo do visual (cartão 70): quantas peças, triângulos, materiais e malhas uma fase tem, e quanto
    /// a câmera leva para desenhar um quadro. No editor também lê as chamadas de desenho (batches) do Unity.
    /// </summary>
    public static class StyleMeter
    {
        /// <summary>Números de uma medição.</summary>
        public struct Report
        {
            /// <summary>Renderers ligados.</summary>
            public int Renderers;
            /// <summary>Triângulos somados de todas as malhas ligadas.</summary>
            public int Triangles;
            /// <summary>Materiais e malhas diferentes.</summary>
            public int Materials, Meshes;
            /// <summary>Chamadas de desenho do último quadro (só no editor; -1 fora dele).</summary>
            public int Batches;
            /// <summary>Milissegundos médios de camera.Render() (CPU do editor ou do aparelho).</summary>
            public float RenderMs;

            /// <summary>Uma linha para o log.</summary>
            public override string ToString() =>
                $"pecas={Renderers} tris={Triangles} materiais={Materials} malhas={Meshes} batches={Batches} render={RenderMs:0.00}ms";
        }

        /// <summary>Conta o que está sob root. Com camera, desenha frames vezes para medir o tempo.</summary>
        public static Report Measure(Transform root, Camera camera = null, int frames = 0)
        {
            var report = new Report { Batches = -1 };
            var materials = new HashSet<Material>();
            var meshes = new HashSet<Mesh>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                report.Renderers++;
                foreach (var m in renderer.sharedMaterials) if (m != null) materials.Add(m);
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh : (renderer as SkinnedMeshRenderer)?.sharedMesh;
                if (mesh == null) continue;
                meshes.Add(mesh);
                for (var s = 0; s < mesh.subMeshCount; s++) report.Triangles += (int)mesh.GetIndexCount(s) / 3;
            }
            report.Materials = materials.Count;
            report.Meshes = meshes.Count;
            if (camera != null && frames > 0)
            {
                camera.Render();   // o primeiro quadro paga compilação de shader: fica fora da média
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (var i = 0; i < frames; i++) camera.Render();
                report.RenderMs = (float)watch.Elapsed.TotalMilliseconds / frames;
                report.Batches = EditorBatches();
            }
            return report;
        }

        // UnityStats mora no editor: lido por reflexão para este arquivo compilar também no aparelho.
        private static int EditorBatches()
        {
#if UNITY_EDITOR
            var type = System.Type.GetType("UnityEditor.UnityStats, UnityEditor");
            var prop = type?.GetProperty("batches");
            return prop != null ? (int)prop.GetValue(null) : -1;
#else
            return -1;
#endif
        }
    }
}
