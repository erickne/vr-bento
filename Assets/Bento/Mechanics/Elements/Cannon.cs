using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Canhão de brinquedo: o primeiro usar põe a bala (ela rola para dentro), o segundo dispara. A bala voa em arco
    /// até o alvo (aim=dx,dy,dz locais), faz poeira lá e publica o sinal (signal=). Dá para repetir.
    /// </summary>
    public sealed class Cannon : UseObject
    {
        private const float LoadSeconds = 0.5f;      // s da bala rolando para dentro
        private const float FlightSeconds = 1.2f;    // s de voo
        private const float ArcMeters = 4f;          // m acima da reta no meio do voo
        private const float BallSize = 0.5f;         // m

        private static readonly Color Body = new Color(0.25f, 0.26f, 0.3f);
        private static readonly Color Ball = new Color(0.15f, 0.15f, 0.18f);

        private Vector3 _aim = new Vector3(0f, 0f, 10f);
        private Transform _barrel, _ball, _flying;
        private ParticleSystem _smoke;
        private float _load = -1f, _flight = -1f;
        private Vector3 _from, _to;

        /// <summary>Verdadeiro com a bala dentro.</summary>
        public bool Loaded { get; private set; }
        /// <summary>Quantos tiros já chegaram no alvo.</summary>
        public int Hits { get; private set; }

        protected override float HintHeight => 2.2f;
        protected override bool CanUse => _load < 0f && _flight < 0f;

        protected override void Build(Params args)
        {
            var aim = BiomeArt.List(args.GetString("aim", "0,0,10"), 3);
            _aim = new Vector3(aim[0], aim[1], aim[2]);
            if (_aim.sqrMagnitude < 1f) _aim = new Vector3(0f, 0f, 10f);
            // Rodas, carreta e cano apontado para o alvo (no plano).
            var flat = new Vector3(_aim.x, 0f, _aim.z);
            var yaw = Quaternion.LookRotation(flat.sqrMagnitude > 0.01f ? flat : Vector3.forward);
            var mount = new GameObject("Mount").transform;
            mount.SetParent(transform, false);
            mount.localRotation = yaw;
            // O canhão é sólido: a criança não o atravessa (a caixa cobre carreta e rodas).
            var body = mount.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.6f, 0f);
            body.size = new Vector3(1.6f, 1.0f, 1.6f);
            Art.Part(PrimitiveType.Cube, mount, new Vector3(0f, 0.45f, -0.2f), new Vector3(0.9f, 0.3f, 1.4f), ElementArt.Wood);
            foreach (var side in new[] { -1f, 1f })
            {
                var wheel = Art.Part(PrimitiveType.Cylinder, mount, new Vector3(side * 0.55f, 0.45f, 0f), new Vector3(0.9f, 0.08f, 0.9f), ElementArt.WoodDark);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            _barrel = new GameObject("Barrel").transform;
            _barrel.SetParent(mount, false);
            _barrel.localPosition = new Vector3(0f, 0.8f, 0f);
            _barrel.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            var tube = Art.Part(PrimitiveType.Cylinder, _barrel, new Vector3(0f, 0f, 0.5f), new Vector3(0.55f, 0.75f, 0.55f), Body);
            tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var lip = Art.Part(PrimitiveType.Cylinder, _barrel, new Vector3(0f, 0f, 1.22f), new Vector3(0.7f, 0.08f, 0.7f), Body);
            lip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.Part(PrimitiveType.Sphere, _barrel, new Vector3(0f, 0f, -0.25f), Vector3.one * 0.6f, Body);
            // Pilha de balas ao lado e a bala que entra.
            for (var i = 0; i < 3; i++)
                Art.Part(PrimitiveType.Sphere, mount, new Vector3(1.2f + (i % 2) * 0.45f, BallSize * 0.5f + (i == 2 ? 0.38f : 0f), -0.4f + (i == 2 ? 0.22f : i * 0.45f)), Vector3.one * BallSize, Ball);
            _ball = Art.Part(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * BallSize, Ball).transform;
            _ball.gameObject.SetActive(false);
            _flying = Art.Part(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * BallSize, Ball).transform;
            _flying.gameObject.SetActive(false);
            // Alvo no chão: aros vermelho e branco onde a bala cai.
            for (var i = 0; i < 3; i++)
            {
                var r = 2.2f - i * 0.65f;
                Art.Part(PrimitiveType.Cylinder, transform, _aim + new Vector3(0f, 0.03f + i * 0.005f, 0f), new Vector3(r, 0.01f, r), i % 2 == 0 ? ElementArt.Stop : Color.white);
            }
            _smoke = BiomeArt.Particles(_barrel, new Vector3(0f, 0f, 1.3f), new Color(0.92f, 0.92f, 0.95f, 0.85f), 0.6f, 1.2f, 0f, new Vector3(0.8f, 1.2f, 0.8f), 0.2f, 0f, 24);
        }

        protected override void OnUse()
        {
            if (!Loaded)
            {
                _load = 0f;
                _ball.gameObject.SetActive(true);
                Game.Audio.Play(Cue.Clank, transform.position, 0.6f);
                return;
            }
            Loaded = false;
            _flight = 0f;
            _from = _barrel.TransformPoint(new Vector3(0f, 0f, 1.3f));
            _to = transform.TransformPoint(_aim) + Vector3.up * (BallSize * 0.5f);
            _flying.gameObject.SetActive(true);
            BiomeArt.Puff(_smoke, 16);
            Game.Audio.Play(Cue.Boom, transform.position);
        }

        protected override void Update()
        {
            base.Update();
            if (_load >= 0f)
            {
                _load += Time.deltaTime / LoadSeconds;
                var start = transform.InverseTransformPoint(_barrel.parent.TransformPoint(new Vector3(1.2f, 1.2f, -0.4f)));
                var end = transform.InverseTransformPoint(_barrel.TransformPoint(new Vector3(0f, 0f, 1.1f)));
                _ball.localPosition = Vector3.Lerp(start, end, BiomeArt.Smooth(_load)) + Vector3.up * Mathf.Sin(_load * Mathf.PI) * 0.5f;
                if (_load >= 1f) { _load = -1f; Loaded = true; _ball.gameObject.SetActive(false); }
            }
            // Recuo do cano logo depois do tiro.
            var kick = _flight >= 0f ? Mathf.Exp(-_flight * 8f) * 0.25f : 0f;
            _barrel.localPosition = new Vector3(0f, 0.8f, -kick);
            if (_flight < 0f) return;
            _flight += Time.deltaTime / FlightSeconds;
            var f = Mathf.Clamp01(_flight);
            _flying.position = Vector3.Lerp(_from, _to, f) + Vector3.up * (4f * ArcMeters * f * (1f - f));
            if (_flight < 1f) return;
            _flight = -1f;
            _flying.gameObject.SetActive(false);
            Hits++;
            Burst.Play(transform, _to, new Color(0.8f, 0.72f, 0.6f), 18, 4f, 0.7f, 0.22f, 8f, true);
            Game.Audio.Play(Cue.Crack, _to);
            ElementArt.Signal(Game, SignalName);
        }
    }
}
