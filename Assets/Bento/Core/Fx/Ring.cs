using UnityEngine;

namespace Bento.Core
{
    /// <summary>Anel de esferinhas que se afasta do centro, encolhe e some.</summary>
    public sealed class Ring : MonoBehaviour
    {
        private const int Beads = 12;
        private const float BeadSize = 0.14f; // metros

        private Transform[] _beads;
        private float _radius;
        private float _seconds;
        private float _age;

        /// <summary>Verdadeiro quando a animação acabou.</summary>
        public bool Finished { get; private set; }

        /// <summary>Cria o anel em position (mundo); radius é o raio final em metros.</summary>
        public static Ring Play(Transform parent, Vector3 position, Color color, float radius, float seconds)
        {
            var go = new GameObject("Ring");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            var ring = go.AddComponent<Ring>();
            ring._radius = radius;
            ring._seconds = Mathf.Max(0.05f, seconds);
            ring._beads = new Transform[Beads];
            for (var i = 0; i < Beads; i++)
                ring._beads[i] = Art.Part(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * BeadSize, color).transform;
            ring.Layout(0f);
            return ring;
        }

        private void Layout(float t)
        {
            var r = _radius * (0.2f + 0.8f * t);
            var scale = BeadSize * (1f - t);
            for (var i = 0; i < Beads; i++)
            {
                var a = i * Mathf.PI * 2f / Beads;
                _beads[i].localPosition = new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r);
                _beads[i].localScale = Vector3.one * scale;
            }
        }

        private void Update()
        {
            if (Finished) return;
            _age += Time.deltaTime;
            if (_age >= _seconds) { Finished = true; Destroy(gameObject); return; }
            Layout(_age / _seconds);
        }
    }
}
