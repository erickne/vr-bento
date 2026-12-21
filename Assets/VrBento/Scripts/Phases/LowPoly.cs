using System.Collections.Generic;
using UnityEngine;

namespace VrBento
{
    /// <summary>Peças low-poly com um material por cor, para o celular aguentar.</summary>
    public static class LowPoly
    {
        private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();
        private static Mesh _cone;

        public static Material Paint(Color color)
        {
            if (!Materials.TryGetValue(color, out var material) || material == null)
            {
                material = new Material(Resources.Load<Shader>("Shaders/LowPoly")) { color = color, enableInstancing = true };
                Materials[color] = material;
            }
            return material;
        }

        public static GameObject Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(type);
            Object.Destroy(part.GetComponent<Collider>());
            return Place(part, parent, position, scale, color);
        }

        public static GameObject Cone(Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var cone = new GameObject("Cone", typeof(MeshFilter), typeof(MeshRenderer));
            cone.GetComponent<MeshFilter>().sharedMesh = _cone != null ? _cone : (_cone = ConeMesh(7));
            return Place(cone, parent, position, scale, color);
        }

        private static GameObject Place(GameObject go, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Paint(color);
            return go;
        }

        /// <summary>Cone de altura 1 e raio 0,5, com faces chapadas.</summary>
        private static Mesh ConeMesh(int sides)
        {
            var vertices = new Vector3[sides * 3];
            var triangles = new int[sides * 3];
            var apex = new Vector3(0f, 1f, 0f);
            for (var i = 0; i < sides; i++)
            {
                var a = i * Mathf.PI * 2f / sides;
                var b = (i + 1) * Mathf.PI * 2f / sides;
                vertices[i * 3] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.5f;
                vertices[i * 3 + 1] = apex;
                vertices[i * 3 + 2] = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 0.5f;
                for (var v = 0; v < 3; v++) triangles[i * 3 + v] = i * 3 + v;
            }
            var mesh = new Mesh { name = "cone", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
