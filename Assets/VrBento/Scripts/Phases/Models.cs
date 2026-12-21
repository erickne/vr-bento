using System.Collections.Generic;
using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Modelos 3D do Kenney (CC0, ver docs/licenses). Cada modelo é redesenhado com o shader do jogo
    /// (luz fixa e neblina próprias), usando a cor original do material, e ajustado a um tamanho em metros.
    /// </summary>
    public static class Models
    {
        /// <summary>Instancia o modelo com a maior dimensão igual a <paramref name="size"/>, com a base em <paramref name="position"/>.</summary>
        /// <param name="tint">Mistura a cor original com tint.rgb na proporção tint.a (null = cores originais).</param>
        /// <param name="solid">Adiciona um colisor no pé, para a criança não atravessar.</param>
        public static GameObject Place(string name, Transform parent, Vector3 position, float size,
            float yaw = 0f, Color? tint = null, bool solid = false)
        {
            var prefab = Resources.Load<GameObject>("Kenney/" + name);
            if (prefab == null)
            {
                Debug.LogError($"VrBento: modelo '{name}' não encontrado.");
                return null;
            }

            var model = Object.Instantiate(prefab, parent, false);
            model.name = name;
            model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Recolor(model, tint);

            var bounds = Bounds(model);
            var scale = size / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z, 0.001f);
            model.transform.localScale = Vector3.one * scale;
            bounds = Bounds(model);
            // Base do modelo (centro do pé) no ponto pedido, em relação ao pai.
            var target = parent.TransformPoint(position);
            model.transform.position += target - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            if (solid)
            {
                var body = model.AddComponent<CapsuleCollider>();
                body.radius = Mathf.Min(bounds.size.x, bounds.size.z) * 0.15f / scale;
                body.height = bounds.size.y / scale;
                body.center = new Vector3(0f, body.height * 0.5f, 0f);
            }
            return model;
        }

        private static void Recolor(GameObject model, Color? tint)
        {
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var originals = renderer.sharedMaterials;
                var paints = new Material[originals.Length];
                for (var i = 0; i < originals.Length; i++)
                {
                    var color = originals[i] != null && originals[i].HasProperty("_Color") ? originals[i].color : Color.gray;
                    if (tint.HasValue) color = Color.Lerp(color, new Color(tint.Value.r, tint.Value.g, tint.Value.b), tint.Value.a);
                    color.a = 1f;
                    paints[i] = LowPoly.Paint(color);
                }
                renderer.sharedMaterials = paints;
            }
        }

        private static Bounds Bounds(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        /// <summary>Espalha modelos sorteados da lista, cada um com tamanho entre min e max.</summary>
        public static void Props(Transform parent, System.Random random, int count, float minRadius, float maxRadius,
            IReadOnlyList<string> names, float minSize, float maxSize, Color? tint = null, bool solid = false)
        {
            for (var i = 0; i < count; i++)
            {
                var spot = Placement.Spot(random, minRadius, maxRadius);
                Place(names[random.Next(names.Count)], parent, spot, Placement.Range(random, minSize, maxSize),
                    Placement.Range(random, 0f, 360f), tint, solid);
            }
        }
    }
}
