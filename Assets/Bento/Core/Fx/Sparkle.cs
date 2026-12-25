using UnityEngine;

namespace Bento.Core
{
    /// <summary>Estrelinhas (losangos) que sobem e piscam, para achados e capturas. ParticleSystem que some sozinho.</summary>
    public sealed class Sparkle : MonoBehaviour
    {
        private const float LifeS = 0.9f;           // vida de cada estrelinha
        private const float SizeM = 0.34f;          // m da estrela (as pontas finas comem a borda)
        private const float RiseMps = 2.2f;         // subida inicial
        private static readonly Color[] Palette =
        {
            new Color(1f, 0.9f, 0.3f), new Color(1f, 1f, 1f), new Color(1f, 0.6f, 0.85f), new Color(0.5f, 0.95f, 1f),
        };

        private ParticleSystem _system;
        private float _age;

        /// <summary>Verdadeiro quando o efeito acabou (o objeto some no fim do quadro).</summary>
        public bool Finished { get; private set; }
        /// <summary>Partículas vivas agora.</summary>
        public int Alive => _system != null ? _system.particleCount : 0;

        /// <summary>Solta count estrelinhas em volta de position (mundo).</summary>
        public static Sparkle Play(Transform parent, Vector3 position, int count = 10)
        {
            var go = new GameObject("Sparkle", typeof(ParticleSystem));
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            var sparkle = go.AddComponent<Sparkle>();
            sparkle._system = go.GetComponent<ParticleSystem>();
            sparkle.Setup(Mathf.Clamp(count, 1, 24));
            return sparkle;
        }

        private void Setup(int count)
        {
            _system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count;
            main.gravityModifier = 1.2f;
            var emission = _system.emission;
            emission.enabled = false;
            var shape = _system.shape;
            shape.enabled = false;
            var size = _system.sizeOverLifetime;
            size.enabled = true;
            // Brilha e some: cresce rápido, pisca no meio e encolhe.
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.5f, 0.55f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
            // Estrela de quatro pontas que brilha (escreve alfa: o brilho de tela acende ela).
            Fx.Style(_system, Fx.Look.Star, false, true, Fx.NoGround, 0.4f, 1.4f);
            var spin = _system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            for (var i = 0; i < count; i++)
            {
                var angle = Random.value * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var p = new ParticleSystem.EmitParams
                {
                    position = transform.position + dir * Random.Range(0.1f, 0.4f),
                    velocity = dir * Random.Range(0.6f, 1.6f) + Vector3.up * RiseMps * Random.Range(0.6f, 1.2f),
                    startColor = Palette[i % Palette.Length],
                    startSize = SizeM * Random.Range(0.8f, 1.3f),
                    startLifetime = LifeS * Random.Range(0.7f, 1f),
                    rotation = Random.Range(0f, 90f),
                };
                _system.Emit(p, 1);
            }
            _system.Play();
        }

        private void Update()
        {
            if (Finished || Fx.Hold(_system)) return;
            _age += Time.deltaTime;
            if (_age <= LifeS + 0.1f) return;
            Finished = true;
            Destroy(gameObject);
        }
    }
}
