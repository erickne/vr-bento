using UnityEngine;

namespace Bento.Core
{
    /// <summary>Nuvenzinha de poeira de ação (pouso, barrigada, arrancada), feita com ParticleSystem e que some sozinha.</summary>
    public sealed class Dust : MonoBehaviour
    {
        private const float SizeM = 0.42f;          // m de cada nuvenzinha (macia: parece menor que o quadrado antigo)
        private const float LifeS = 0.55f;          // vida de cada partícula
        private static readonly Color Tan = new Color(0.92f, 0.84f, 0.68f, 0.85f);

        private ParticleSystem _system;
        private float _age;
        private float _lifetime;

        /// <summary>Verdadeiro quando todas as partículas já morreram (o objeto some no fim do quadro).</summary>
        public bool Finished { get; private set; }
        /// <summary>Partículas vivas agora.</summary>
        public int Alive => _system != null ? _system.particleCount : 0;

        /// <summary>Poeira de pouso: poucas partículas rasteiras que saem para os lados.</summary>
        public static Dust Land(Transform parent, Vector3 feet, int count = 8) =>
            Spawn(parent, feet, count, Radial(count, 0.15f, 1.6f, 0.15f), Tan, SizeM, LifeS);

        /// <summary>Anel de poeira da barrigada: sai em círculo, cobrindo todo o redor.</summary>
        public static Dust Ring(Transform parent, Vector3 feet, float power = 1f, int count = 16) =>
            Spawn(parent, feet, count, Radial(count, 0.3f, Mathf.Lerp(3f, 5f, Mathf.Clamp01(power)), 0.05f, evenly: true), Tan, SizeM * 1.3f, LifeS * 1.2f);

        /// <summary>Rastro curto atrás de quem arrancou: back é a direção oposta ao movimento.</summary>
        public static Dust Trail(Transform parent, Vector3 feet, Vector3 back, int count = 8)
        {
            back.y = 0f;
            back = back.sqrMagnitude > 0.001f ? back.normalized : Vector3.back;
            var points = new Vector3[count * 2];
            for (var i = 0; i < count; i++)
            {
                var along = (i + 0.5f) / count;                       // 0 = colado ao pé, 1 = no fim do rastro
                var side = Vector3.Cross(Vector3.up, back) * Random.Range(-0.18f, 0.18f);
                points[i * 2] = back * (along * 1.2f) + side + Vector3.up * Random.Range(0.1f, 0.5f);
                points[i * 2 + 1] = back * 0.4f + Vector3.up * 0.15f;  // devagar: o rastro fica para trás
            }
            return Spawn(parent, feet, count, points, new Color(0.95f, 0.95f, 1f, 0.75f), SizeM * 0.8f, LifeS * 0.8f);
        }

        // Posição e velocidade (pares) de partículas saindo em leque horizontal, rente ao chão.
        private static Vector3[] Radial(int count, float startM, float speed, float lift, bool evenly = false)
        {
            var points = new Vector3[count * 2];
            var offset = Random.value * Mathf.PI * 2f;
            for (var i = 0; i < count; i++)
            {
                var angle = evenly ? offset + i * Mathf.PI * 2f / count : Random.value * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                points[i * 2] = dir * startM + Vector3.up * 0.05f;
                points[i * 2 + 1] = dir * (speed * Random.Range(0.7f, 1f)) + Vector3.up * lift;
            }
            return points;
        }

        // pairs: posição local e velocidade de cada partícula, em sequência.
        private static Dust Spawn(Transform parent, Vector3 at, int count, Vector3[] pairs, Color color, float size, float life)
        {
            var go = new GameObject("Dust", typeof(ParticleSystem));
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = at;
            var dust = go.AddComponent<Dust>();
            dust._system = go.GetComponent<ParticleSystem>();
            dust.Setup(count, pairs, color, size, life);
            return dust;
        }

        private void Setup(int count, Vector3[] pairs, Color color, float size, float life)
        {
            _lifetime = life;
            _system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count;
            main.gravityModifier = 0f;
            var emission = _system.emission;
            emission.enabled = false;
            var shape = _system.shape;
            shape.enabled = false;
            var fade = _system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var grow = _system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
            // Nuvem macia do kit, com a luz do nível (poeira na caverna fica escura, não brilha).
            Fx.Style(_system, Fx.Look.Puff, true, false);
            var spin = _system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            for (var i = 0; i < count; i++)
            {
                var p = new ParticleSystem.EmitParams
                {
                    position = transform.position + pairs[i * 2],
                    velocity = pairs[i * 2 + 1],
                    startColor = color,
                    startSize = size * Random.Range(0.7f, 1.2f),
                    startLifetime = life * Random.Range(0.75f, 1f),
                    rotation = Random.Range(0f, 360f),
                };
                _system.Emit(p, 1);
            }
            _system.Play();
        }

        private void Update()
        {
            if (Finished || Fx.Hold(_system)) return;
            _age += Time.deltaTime;
            if (_age <= _lifetime + 0.1f) return;
            Finished = true;
            Destroy(gameObject);
        }
    }
}
