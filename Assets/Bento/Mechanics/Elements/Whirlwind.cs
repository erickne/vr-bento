using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Redemoinho: quem entra sobe girando em volta do funil até o topo e sai lá em cima.</summary>
    public sealed class Whirlwind : MechanicBehaviour
    {
        private const int Rings = 6;                 // anéis do funil
        private const float RingSpinDegPerS = 220f;  // giro dos anéis
        private const float Pull = 1.2f;             // m/s puxando para o meio
        private const int LeafCount = 14;            // folhas girando no funil
        private static readonly Color MistLight = new Color(1f, 1f, 1f, 0.42f);
        private static readonly Color MistDark = new Color(0.86f, 0.9f, 0.95f, 0.32f);

        private static readonly Color Air = new Color(0.9f, 0.95f, 1f);
        private static readonly Color AirDark = new Color(0.74f, 0.84f, 0.92f);
        private static readonly Color[] Leaf = { new Color(0.55f, 0.75f, 0.25f), new Color(0.9f, 0.6f, 0.2f), new Color(0.8f, 0.4f, 0.2f) };

        private float _radius = 1.6f, _height = 6f, _rise = 5f, _spin = 3f;
        private Transform[] _rings;
        private Transform[] _leaves;
        private ParticleSystem _dust;

        /// <summary>Verdadeiro com a criança dentro do funil.</summary>
        public bool Inside { get; private set; }

        protected override void OnInit(Params args)
        {
            _radius = Mathf.Clamp(args.GetFloat("r", 1.6f), 0.6f, 4f);
            _height = Mathf.Max(2f, args.GetFloat("height", 6f));
            _rise = Mathf.Max(1f, args.GetFloat("rise", 5f));
            _spin = args.GetFloat("spin", 3f);
            Game.Audio.Loop("gust", transform, 0.7f);   // o redemoinho assobia de perto
            // Funil de anéis finos, mais largos em cima; cada um gira num ritmo.
            _rings = new Transform[Rings];
            for (var i = 0; i < Rings; i++)
            {
                var f = i / (float)(Rings - 1);
                var r = _radius * Mathf.Lerp(0.55f, 1.25f, f);
                var ring = BiomeArt.NoShadow(BiomeArt.Lathe("Ring", BiomeArt.RingProfile, transform, new Vector3(0f, 0.3f + f * _height, 0f), new Vector3(r * 2f, 1f, r * 2f), i % 2 == 0 ? Air : AirDark));
                // Ar é transparente: anel de névoa clara, não aro de metal.
                ring.GetComponent<Renderer>().sharedMaterial = BiomeArt.Mist(i % 2 == 0 ? MistLight : MistDark);
                _rings[i] = ring.transform;
            }
            _leaves = new Transform[LeafCount];
            for (var i = 0; i < LeafCount; i++)
                _leaves[i] = Art.Part(PrimitiveType.Cube, transform, Vector3.zero, new Vector3(0.18f, 0.03f, 0.12f), Leaf[i % Leaf.Length]).transform;
            _dust = BiomeArt.Particles(transform, new Vector3(0f, 0.1f, 0f), new Color(0.85f, 0.8f, 0.7f, 0.8f), 0.3f, 2.2f, 14f, new Vector3(0.3f, _height / 2.2f, 0.3f), _radius * 0.7f, 0f, 30);
            // A poeira sobe girando: desenha a espiral do redemoinho.
            var swirl = _dust.velocityOverLifetime;
            // Unity pede o mesmo modo (dois valores) em todas as curvas do módulo.
            swirl.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            swirl.orbitalY = new ParticleSystem.MinMaxCurve(_spin * 1.1f, _spin * 1.3f);
            swirl.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            swirl.radial = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        }

        private void Update()
        {
            for (var i = 0; i < _rings.Length; i++)
            {
                _rings[i].localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2f + i) * 6f, Time.time * RingSpinDegPerS * (1f + i * 0.15f), 0f);
                _rings[i].localPosition = new Vector3(Mathf.Sin(Time.time * 1.3f + i * 0.8f) * 0.15f, _rings[i].localPosition.y, Mathf.Cos(Time.time * 1.1f + i * 0.8f) * 0.15f);
            }
            for (var i = 0; i < _leaves.Length; i++)
            {
                var f = Mathf.Repeat(Time.time * 0.25f + i / (float)_leaves.Length, 1f);
                var a = Time.time * 4f + i * 2.3f;
                var r = _radius * Mathf.Lerp(0.5f, 1.15f, f);
                _leaves[i].localPosition = new Vector3(Mathf.Cos(a) * r, 0.2f + f * _height, Mathf.Sin(a) * r);
                _leaves[i].localRotation = Quaternion.Euler(a * 60f, -a * Mathf.Rad2Deg, a * 40f);
            }

            Inside = false;
            if (Player == null || Player.Held) return;
            var rel = Player.Body.position - transform.position;
            var flat = new Vector3(rel.x, 0f, rel.z);
            if (flat.magnitude > _radius || rel.y < -0.5f || rel.y > _height) return;
            Inside = true;
            Player.RequestRise(_rise);
            // Gira em volta do eixo e puxa um pouco para o meio, para não escapar pelo lado.
            var tangent = flat.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, flat.normalized) : Vector3.right;
            var toCenter = flat.sqrMagnitude > 0.04f ? -flat.normalized * Pull : Vector3.zero;
            ElementArt.Push(Player, (tangent * _spin + toCenter) * Time.deltaTime);
        }
    }
}
