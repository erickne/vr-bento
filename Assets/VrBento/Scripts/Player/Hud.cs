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

        private readonly System.Collections.Generic.Dictionary<Color, Material> _materials =
            new System.Collections.Generic.Dictionary<Color, Material>();
        private GameObject[] _slots = new GameObject[0];

        private const float RadarRange = 14f;
        private const float RadarRadius = 0.075f;
        private static readonly Vector3 RadarCenter = new Vector3(0.36f, 0.02f, 0f);
        private static readonly Color RadarBack = new Color(0.08f, 0.12f, 0.2f);
        private static readonly Color RadarDot = new Color(1f, 0.9f, 0.2f);
        private const int MaxDots = 8;

        private Phase _phase;
        private Transform _head;
        private readonly GameObject[] _dots = new GameObject[MaxDots];

        public static Hud Create(Transform head)
        {
            var hud = new GameObject("Hud").AddComponent<Hud>();
            hud.transform.SetParent(head, false);
            hud.transform.localPosition = new Vector3(0f, -0.33f, Distance);
            hud._head = head;
            hud.BuildRadar();
            return hud;
        }

        /// <summary>Radar: disco com a criança no centro e a frente para cima; pontos mostram o que falta achar.</summary>
        private void BuildRadar()
        {
            var disc = LowPoly.Part(PrimitiveType.Cylinder, transform, RadarCenter, new Vector3(RadarRadius * 2f, 0.002f, RadarRadius * 2f), RadarBack);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Paint(disc, RadarBack, 4001);
            var me = LowPoly.Part(PrimitiveType.Sphere, transform, RadarCenter, Vector3.one * 0.014f, Color.white);
            Paint(me, Color.white, 4002);
            for (var i = 0; i < MaxDots; i++)
            {
                _dots[i] = LowPoly.Part(PrimitiveType.Sphere, transform, RadarCenter, Vector3.one * 0.016f, RadarDot);
                Paint(_dots[i], RadarDot, 4002);
                _dots[i].SetActive(false);
            }
        }

        private void Update()
        {
            if (_phase == null) return;
            var yaw = Quaternion.Euler(0f, -_head.eulerAngles.y, 0f);
            var targets = _phase.Targets;
            for (var i = 0; i < MaxDots; i++)
            {
                _dots[i].SetActive(i < targets.Count);
                if (i >= targets.Count) continue;
                var offset = yaw * (targets[i].position - _head.position);
                var flat = Vector2.ClampMagnitude(new Vector2(offset.x, offset.z) / RadarRange, 1f) * RadarRadius;
                _dots[i].transform.localPosition = RadarCenter + new Vector3(flat.x, flat.y, -0.003f);
            }
        }

        public void Bind(Phase phase, Color piece)
        {
            _phase = phase;
            var progress = phase.Progress;
            foreach (var slot in _slots) Destroy(slot);
            _slots = new GameObject[progress.Total];
            for (var i = 0; i < _slots.Length; i++)
            {
                var x = (i - (_slots.Length - 1) * 0.5f) * Spacing;
                _slots[i] = LowPoly.Part(PrimitiveType.Sphere, transform, new Vector3(x, 0f, 0f), Vector3.one * 0.045f, Empty);
                Paint(_slots[i], Empty, 4001);
            }
            var filled = 0;
            progress.TargetFound += _ =>
            {
                var slot = _slots[filled++];
                slot.transform.localScale = Vector3.one * 0.065f;
                Paint(slot, piece, 4001);
            };
        }

        // Cópia do material do cenário, desenhada por cima de tudo (inclusive da vinheta).
        private void Paint(GameObject part, Color color, int queue)
        {
            var key = new Color(color.r, color.g, color.b, queue);
            if (!_materials.TryGetValue(key, out var material))
            {
                material = new Material(LowPoly.Paint(color)) { renderQueue = queue };
                material.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
                _materials[key] = material;
            }
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
