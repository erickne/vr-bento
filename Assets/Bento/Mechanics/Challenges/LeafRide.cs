using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Folhas gigantes no vento ("leafride"): n folhas planam do começo (z=0) até o fim (z=length), ondulando para
    /// cima e para baixo e girando de leve. No fim afundam e somem; voltam a aparecer no começo. Quem está numa
    /// folha vai junto. Rajadinhas de vento (riscos brancos) mostram para onde o ar empurra.
    /// </summary>
    public sealed class LeafRide : Challenge
    {
        private const float LeafSize = 1.8f;          // m da folha
        private const float WaveMeters = 0.35f;       // m de sobe-e-desce
        private const float FadeMeters = 1.2f;        // m no começo e no fim em que a folha aparece ou some
        // Cartão 91: a folha (com ponta e cabo) para antes da margem, senão afundava dentro dela ao sumir.
        private const float EdgeMeters = LeafSize * 0.5f + 0.8f; // m entre a margem e o centro da folha nas pontas

        private static readonly Color Leaf = new Color(0.45f, 0.78f, 0.3f);
        private static readonly Color LeafAutumn = new Color(0.95f, 0.65f, 0.2f);
        private static readonly Color Vein = new Color(0.3f, 0.55f, 0.18f);

        private float _length = 12f, _speed = 1.3f, _height = 0f, _clock;
        private Pad[] _leaves;

        /// <summary>Folhas.</summary>
        public int Count => _leaves.Length;
        /// <summary>A folha i dá para pisar agora?</summary>
        public bool Solid(int i) => _leaves[i].Solid;
        /// <summary>Posição (mundo) da folha i.</summary>
        public Vector3 LeafAt(int i) => _leaves[i].T.position;

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 4), 1, 10);
            _length = Mathf.Clamp(args.GetFloat("length", 12f), 4f, 30f);
            _speed = Mathf.Clamp(args.GetFloat("speed", 1.3f), 0.3f, 3f);
            _height = Mathf.Clamp(args.GetFloat("rise", 0f), -4f, 6f);
            _clock = args.GetFloat("offset", 0f);
            _leaves = new Pad[n];
            for (var i = 0; i < n; i++)
            {
                var pad = AddPad(transform, Vector3.zero, new Vector3(LeafSize * 0.8f, 0.2f, LeafSize), true, "Leaf" + i);
                var color = i % 2 == 0 ? Leaf : LeafAutumn;
                // Folha: elipse achatada, ponta em cone, nervura central e talinho.
                if (Vida.On) PecaMesh.BallPart(pad.T, new Vector3(0f, -0.06f, 0f), new Vector3(LeafSize * 0.85f, 0.1f, LeafSize), color, 14, 6);
                else Art.Part(PrimitiveType.Sphere, pad.T, new Vector3(0f, -0.06f, 0f), new Vector3(LeafSize * 0.85f, 0.1f, LeafSize), color);
                var tip = Art.Cone(pad.T, new Vector3(0f, -0.06f, LeafSize * 0.5f), new Vector3(0.5f, 0.5f, 0.08f), color);
                tip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Art.Part(PrimitiveType.Cube, pad.T, new Vector3(0f, -0.005f, 0f), new Vector3(0.06f, 0.02f, LeafSize * 0.95f), Color.Lerp(color, Vein, 0.7f));
                for (var k = -1; k <= 1; k++)
                for (var s = -1; s <= 1; s += 2)
                {
                    var vein = Art.Part(PrimitiveType.Cube, pad.T, new Vector3(s * 0.2f, -0.005f, k * 0.4f), new Vector3(0.4f, 0.015f, 0.04f), Color.Lerp(color, Vein, 0.6f));
                    vein.transform.localRotation = Quaternion.Euler(0f, s * 35f, 0f);
                }
                Art.Part(PrimitiveType.Cylinder, pad.T, new Vector3(0f, -0.06f, -LeafSize * 0.6f), new Vector3(0.05f, 0.2f, 0.05f), Vein).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Shadow(pad.T, 0.7f);
                _leaves[i] = pad;
            }
            ElementArt.Streaks(transform, new Vector3(0f, 0.8f, _length * 0.5f), new Vector3(2f, 1.2f, _length), _speed * 3f, 6f, new Color(1f, 1f, 1f, 0.6f));
            Pose();
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            Pose();
        }

        private void Pose()
        {
            var loop = _length + FadeMeters;
            for (var i = 0; i < _leaves.Length; i++)
            {
                var d = Mathf.Repeat(_clock * _speed + i * loop / _leaves.Length, loop) - FadeMeters * 0.5f;
                var f = Mathf.Clamp01(d / _length);
                var y = _height * f + Mathf.Sin(d * 1.1f + i) * WaveMeters;
                // Nas pontas: some afundando (fim) e nasce subindo (começo).
                var fade = Mathf.Min(Mathf.Clamp01((d + FadeMeters * 0.5f) / FadeMeters), Mathf.Clamp01((_length + FadeMeters * 0.5f - d) / FadeMeters));
                var pad = _leaves[i];
                pad.T.localPosition = new Vector3(Mathf.Sin(d * 0.6f + i * 2f) * 0.4f, y - (1f - fade) * 1f, Mathf.Clamp(d, EdgeMeters, Mathf.Max(EdgeMeters, _length - EdgeMeters)));
                pad.T.localRotation = Quaternion.Euler(Mathf.Sin(d * 1.1f + i) * 4f, Mathf.Sin(d * 0.4f + i) * 15f, Mathf.Cos(d * 0.9f + i) * 4f);
                pad.T.localScale = Vector3.one * Mathf.Max(0.05f, fade);
                pad.Solid = fade > 0.7f;
            }
        }
    }
}
