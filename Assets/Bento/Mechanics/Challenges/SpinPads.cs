using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Carrossel de plataformas ("spinpads"): n discos giram devagar em volta de um mastro, a 0,4 m acima do chão
    /// das margens. Pula-se num disco de um lado e desce do outro; quem está em cima gira junto. Não machuca.
    /// </summary>
    public sealed class SpinPads : Challenge
    {
        private const float PadRadius = 0.85f;        // m de cada disco
        private const float Lift = 0.4f;              // m acima do chão
        private const float HubRadius = 0.35f;        // m do mastro

        private static readonly Color[] Colors =
        {
            new Color(0.98f, 0.5f, 0.45f), new Color(1f, 0.82f, 0.3f), new Color(0.5f, 0.85f, 0.55f), new Color(0.5f, 0.7f, 1f), new Color(0.8f, 0.55f, 0.95f),
        };

        private float _speed = 30f, _angle;
        private Transform _spin;

        /// <summary>Ângulo do carrossel agora (graus).</summary>
        public float Angle => _angle;

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 4), 2, 8);
            var radius = Mathf.Clamp(args.GetFloat("r", 2.4f), 1.6f, 5f);
            _speed = Mathf.Clamp(args.GetFloat("speed", 30f), 5f, 90f);
            _angle = args.GetFloat("offset", 0f);
            var hub = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, -1.5f, 0f), new Vector3(HubRadius * 2f, 2.4f, HubRadius * 2f), ChallengeArt.Iron);
            // Eixo firme: o topo dele aparece entre os discos e segura quem pula nele.
            var axle = hub.AddComponent<MeshCollider>();
            axle.sharedMesh = hub.GetComponent<MeshFilter>().sharedMesh;
            axle.convex = true;
            _spin = new GameObject("Spin").transform;
            _spin.SetParent(transform, false);
            Art.Cone(_spin, new Vector3(0f, 0.9f, 0f), new Vector3(0.9f, 0.6f, 0.9f), ChallengeArt.Danger);
            for (var i = 0; i < n; i++)
            {
                var a = i * Mathf.PI * 2f / n;
                var at = new Vector3(Mathf.Sin(a) * radius, Lift, Mathf.Cos(a) * radius);
                var pad = AddPad(_spin, at, new Vector3(PadRadius * 1.6f, 0.25f, PadRadius * 1.6f), true, "Spin" + i);
                Round(pad, PadRadius);   // o disco inteiro segura, até a borda
                var color = Colors[i % Colors.Length];
                Art.Part(PrimitiveType.Cylinder, pad.T, new Vector3(0f, -0.125f, 0f), new Vector3(PadRadius * 2f, 0.125f, PadRadius * 2f), color);
                Art.Part(PrimitiveType.Cylinder, pad.T, new Vector3(0f, 0.005f, 0f), new Vector3(PadRadius, 0.01f, PadRadius), Color.Lerp(color, Color.white, 0.5f));
                // Braço do mastro até o disco, para ler como carrossel.
                ChallengeArt.Line(_spin, new Vector3(0f, 0.7f, 0f), at + Vector3.down * 0.1f, 0.08f, ChallengeArt.Iron);
            }
        }

        protected override void Tick(float dt)
        {
            _angle += _speed * dt;
            _spin.localRotation = Quaternion.Euler(0f, _angle, 0f);
        }
    }
}
