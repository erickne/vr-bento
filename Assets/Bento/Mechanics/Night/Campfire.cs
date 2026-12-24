using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Fogueira que a criança mantém acesa entregando lenha (kind "wood").</summary>
    public sealed class Campfire : MechanicBehaviour
    {
        private const int DefaultNeed = 6;
        private const float DefaultRadiusM = 2.5f;
        private const float FeedIntervalS = 0.25f;       // uma lenha por vez
        private const float MinLightM = 2f;
        private const float MaxLightM = 7f;
        private const float MinFlameScale = 0.45f;       // tamanho da chama sem lenha (fração do máximo)
        private const int StoneCount = 8;
        private const float StoneRingM = 0.8f;
        private const string WoodKind = "wood";
        private const int MaxSparks = 20;
        private const float MinSparkRate = 2f;          // faíscas por segundo com a fogueira fraca
        private const float MaxSparkRate = 7f;          // e com ela forte
        private const float SparkLifeS = 1.4f;
        private const float SparkRiseMps = 1.6f;

        private int _need;
        private float _radius;
        private float _cooldown;
        private float _flameSize = MinFlameScale;
        private Transform _flames;
        private Transform _light;
        private ParticleSystem _sparks;
        private const float CrackleEveryS = 1.1f;       // s entre dois estalos, com a criança perto
        private const float HearM = 7f;                 // m até onde se ouve o estalar
        private FlameDance _dance;
        private GlowSource _glow;
        private float _crackle;

        /// <summary>Lenhas entregues até agora.</summary>
        public int Fed { get; private set; }
        /// <summary>Verdadeiro quando a fogueira já ficou forte.</summary>
        public bool Strong { get; private set; }
        /// <summary>Raio atual do círculo de luz no chão, em metros.</summary>
        public float LightRadius { get; private set; } = MinLightM;

        protected override void OnInit(Params args)
        {
            _need = Mathf.Max(1, args.GetInt("need", DefaultNeed));
            _radius = Mathf.Max(0.5f, args.GetFloat("radius", DefaultRadiusM));
            BuildVisual();
            ApplyGrowth();
            Game.Audio.Loop("fire", transform, 0.7f);
        }

        public override bool Answers(string goal) =>
            GoalKey.Matches(goal, "collect:fire") && Fed < _need && Game.Inventory.Get(WoodKind) > 0;

        public override string NeedsFirst(string goal) =>
            GoalKey.Matches(goal, "collect:fire") && Fed < _need && Game.Inventory.Get(WoodKind) <= 0 ? "collect:wood" : null;

        private void BuildVisual()
        {
            var stone = new Color(0.55f, 0.55f, 0.58f);
            var log = new Color(0.4f, 0.24f, 0.12f);
            _light = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.02f, 0f), new Vector3(1f, 0.01f, 1f),
                new Color(1f, 0.9f, 0.3f, 0.35f)).transform;
            for (var i = 0; i < StoneCount; i++)
            {
                var a = i * Mathf.PI * 2f / StoneCount;
                Art.Part(PrimitiveType.Sphere, transform, new Vector3(Mathf.Cos(a), 0.12f, Mathf.Sin(a)) * StoneRingM,
                    new Vector3(0.32f, 0.22f, 0.3f), stone);
            }
            for (var i = 0; i < 3; i++)
            {
                var log3 = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.14f, 0.5f, 0.14f), log);
                log3.transform.localRotation = Quaternion.Euler(0f, i * 60f, 90f);
            }
            _flames = new GameObject("Flames").transform;
            _flames.SetParent(transform, false);
            _flames.localPosition = new Vector3(0f, 0.2f, 0f);
            // Chama em camadas que dança (cartão 60): vermelho por fora, amarelo por dentro.
            _dance = FlameDance.Create(_flames, Vector3.zero, 0.95f, 4);
            // Luz quente no escuro: a noite já sabe acender o chão em volta de quem tem GlowSource.
            _glow = new GameObject("Glow").AddComponent<GlowSource>();
            _glow.transform.SetParent(transform, false);
            _glow.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            BuildSparks();
        }

        // Faíscas laranja subindo da chama; quanto mais lenha, mais faíscas.
        private void BuildSparks()
        {
            var go = new GameObject("Sparks", typeof(ParticleSystem));
            go.transform.SetParent(_flames, false);
            _sparks = go.GetComponent<ParticleSystem>();
            _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _sparks.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = MaxSparks;
            main.startLifetime = new ParticleSystem.MinMaxCurve(SparkLifeS * 0.6f, SparkLifeS);
            main.startSpeed = new ParticleSystem.MinMaxCurve(SparkRiseMps * 0.6f, SparkRiseMps * 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.9f, 0.3f));
            var shape = _sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.2f;
            shape.rotation = new Vector3(-90f, 0f, 0f);   // cone aponta para cima
            var fade = _sparks.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var noise = _sparks.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.8f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var size = _sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var renderer = _sparks.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Ambient.ParticleMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _sparks.Play();
        }

        private void Update()
        {
            _cooldown -= Time.deltaTime;
            if (!Strong && _cooldown <= 0f && Fed < _need && PlayerWithin(_radius) && Game.Inventory.Get(WoodKind) > 0)
            {
                _cooldown = FeedIntervalS;
                Feed();
            }
            Flicker();
        }

        private void Feed()
        {
            if (!Game.Inventory.Spend(WoodKind, 1)) return;
            Fed++;
            ApplyGrowth();
            var at = transform.position + Vector3.up * 0.5f;
            Game.Audio.Play(Cue.Collect, at);
            Burst.Play(transform, at, new Color(1f, 0.7f, 0.2f), 8, 2.5f, 0.6f, 0.08f, 4f);
            Game.Events.Publish(new Collected { Kind = "fire", Amount = 1, Position = at });
            if (Fed >= _need)
            {
                Strong = true;
                Game.Audio.Play(Cue.PowerUp, at);
                Game.Events.Publish(new Signal { Name = "fire_strong" });
            }
        }

        private void ApplyGrowth()
        {
            var t = Mathf.Clamp01((float)Fed / _need);
            LightRadius = Mathf.Lerp(MinLightM, MaxLightM, t);
            _flameSize = Mathf.Lerp(MinFlameScale, 1f, t);
            _light.localScale = new Vector3(LightRadius * 2f, 0.01f, LightRadius * 2f);
            if (_glow != null) _glow.Radius = LightRadius;
            if (_sparks != null)
            {
                var emission = _sparks.emission;
                emission.rateOverTime = Mathf.Lerp(MinSparkRate, MaxSparkRate, t);
            }
        }

        private void Flicker()
        {
            _dance.Target = _flameSize;
            _crackle -= Time.deltaTime;
            if (_crackle > 0f || !PlayerWithin(HearM)) return;
            _crackle = CrackleEveryS * (0.6f + 0.8f * Mathf.PerlinNoise(Time.time * 0.7f, 0.3f));
            Game.Audio.Play(Cue.Crackle, transform.position, 0.4f);
        }
    }
}
