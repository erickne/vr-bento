using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Inventário na base do campo de visão: um espaço por peça, que acende ao coletar.
    /// Sem texto, para uma criança que ainda não lê.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        private const float Distance = 1.2f;
        private const float Spacing = 0.09f;
        private static readonly Color Empty = new Color(0.25f, 0.25f, 0.3f);
        private static readonly Color Full = new Color(1f, 0.82f, 0.15f);

        private readonly System.Collections.Generic.Dictionary<Color, Material> _materials =
            new System.Collections.Generic.Dictionary<Color, Material>();
        private GameObject[] _slots = new GameObject[0];

        public static Hud Create(Transform head)
        {
            var hud = new GameObject("Hud").AddComponent<Hud>();
            hud.transform.SetParent(head, false);
            hud.transform.localPosition = new Vector3(0f, -0.33f, Distance);
            return hud;
        }

        public void Bind(PhaseProgress progress)
        {
            foreach (var slot in _slots) Destroy(slot);
            _slots = new GameObject[progress.Total];
            for (var i = 0; i < _slots.Length; i++)
            {
                var x = (i - (_slots.Length - 1) * 0.5f) * Spacing;
                _slots[i] = LowPoly.Part(PrimitiveType.Sphere, transform, new Vector3(x, 0f, 0f), Vector3.one * 0.045f, Empty);
                Paint(_slots[i], Empty);
            }
            var filled = 0;
            progress.TargetFound += _ =>
            {
                var slot = _slots[filled++];
                slot.transform.localScale = Vector3.one * 0.065f;
                Paint(slot, Full);
            };
        }

        // Cópia do material do cenário, desenhada por cima de tudo (inclusive da vinheta).
        private void Paint(GameObject part, Color color)
        {
            if (!_materials.TryGetValue(color, out var material))
            {
                material = new Material(LowPoly.Paint(color)) { renderQueue = 4001 };
                material.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
                _materials[color] = material;
            }
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
