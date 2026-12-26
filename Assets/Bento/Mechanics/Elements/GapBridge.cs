using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponte com buraco no meio (+z local): duas metades de tábuas com corrimão de corda bem visível e um vão
    /// para pular. As pontas quebradas balançam; quem cai volta ao ponto seguro pelo caminho de sempre.
    /// </summary>
    public sealed class GapBridge : MechanicBehaviour
    {
        private const float DeckThickness = 0.2f;    // m
        private const float PlankDepth = 0.45f;      // m por tábua
        private const float RailHeight = 0.9f;       // m do corrimão
        private const float PostEvery = 1.5f;        // m entre postes
        private const float SwayDeg = 6f;            // graus que as pontas quebradas balançam

        private static readonly Color Plank = new Color(0.62f, 0.42f, 0.24f);
        private static readonly Color PlankDark = new Color(0.5f, 0.33f, 0.19f);
        private static readonly Color Rope = new Color(0.86f, 0.74f, 0.5f);

        private float _length = 10f, _gap = 2f, _width = 2f;
        private Transform _stubA, _stubB;

        /// <summary>Onde começa e termina o vão (z local, metros).</summary>
        public Vector2 GapRange => new Vector2((_length - _gap) * 0.5f, (_length + _gap) * 0.5f);

        protected override void OnInit(Params args)
        {
            _length = Mathf.Max(4f, args.GetFloat("length", 10f));
            _gap = Mathf.Clamp(args.GetFloat("gap", 2f), 0.5f, _length - 2f);
            _width = Mathf.Clamp(args.GetFloat("w", 2f), 1f, 4f);
            var half = (_length - _gap) * 0.5f;
            Half(0f, half);
            Half(half + _gap, half);
            // Pontas quebradas penduradas na beira do vão.
            _stubA = Stub(half, 1f);
            _stubB = Stub(half + _gap, -1f);
        }

        private void Half(float z0, float len)
        {
            var root = new GameObject("Deck").transform;
            root.SetParent(transform, false);
            var n = Mathf.Max(1, Mathf.RoundToInt(len / PlankDepth));
            var depth = len / n;
            for (var i = 0; i < n; i++)
                Art.Part(PrimitiveType.Cube, root, new Vector3(Mathf.Sin(i * 1.7f) * 0.04f, -DeckThickness * 0.5f + 0.0175f, z0 + depth * (i + 0.5f)),   // cartão 114: tábuas 3,5 cm acima do colisor, para não brigar com o chão
                    new Vector3(_width * (0.96f + 0.04f * Mathf.Sin(i * 2.3f)), DeckThickness + 0.035f, depth * 0.9f), i % 2 == 0 ? Plank : PlankDark);
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -DeckThickness * 0.5f + 0.0175f, z0 + len * 0.5f);   // cartão 114: o colisor sobe com o desenho
            box.size = new Vector3(_width, DeckThickness + 0.035f, len);
            // Corrimão: postes grossos e corda opaca nos dois lados (sem nada transparente).
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * (_width * 0.5f - 0.06f);
                var posts = Mathf.Max(2, Mathf.CeilToInt(len / PostEvery) + 1);
                for (var i = 0; i < posts; i++)
                {
                    var z = z0 + len * i / (posts - 1);
                    Art.Part(PrimitiveType.Cube, root, new Vector3(x, RailHeight * 0.5f, z), new Vector3(0.12f, RailHeight, 0.12f), PlankDark);
                }
                var rope = Art.Part(PrimitiveType.Cylinder, root, new Vector3(x, RailHeight - 0.05f, z0 + len * 0.5f), new Vector3(0.07f, len * 0.5f, 0.07f), Rope);
                rope.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var low = Art.Part(PrimitiveType.Cylinder, root, new Vector3(x, RailHeight * 0.5f, z0 + len * 0.5f), new Vector3(0.05f, len * 0.5f, 0.05f), Rope);
                low.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var wall = root.gameObject.AddComponent<BoxCollider>();
                wall.center = new Vector3(x, RailHeight * 0.5f, z0 + len * 0.5f);
                wall.size = new Vector3(0.12f, RailHeight, len);
            }
        }

        private Transform Stub(float z, float dir)
        {
            var pivot = new GameObject("Stub").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(0f, -DeckThickness, z);
            for (var i = 0; i < 2; i++)
            {
                var p = Art.Part(PrimitiveType.Cube, pivot, new Vector3((i - 0.5f) * _width * 0.4f, -0.35f, dir * 0.08f), new Vector3(_width * 0.3f, 0.7f, 0.12f), PlankDark);
                p.transform.localRotation = Quaternion.Euler(0f, 0f, (i - 0.5f) * 18f);
            }
            return pivot;
        }

        private void Update()
        {
            var a = Mathf.Sin(Time.time * 1.8f) * SwayDeg;
            _stubA.localRotation = Quaternion.Euler(a, 0f, 0f);
            _stubB.localRotation = Quaternion.Euler(-a * 0.8f, 0f, 0f);
        }
    }
}
