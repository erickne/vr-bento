using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Ajudantes dos elementos novos: vento visível, empurrão na criança, sinal e o brilho de "pode mexer".</summary>
    internal static class ElementArt
    {
        /// <summary>Teto de riscos de vento por emissor.</summary>
        public const int MaxStreaks = 30;

        public static readonly Color Wood = new Color(0.55f, 0.36f, 0.2f);
        public static readonly Color WoodDark = new Color(0.38f, 0.24f, 0.14f);
        public static readonly Color Iron = new Color(0.36f, 0.38f, 0.42f);
        public static readonly Color Stone = new Color(0.6f, 0.58f, 0.56f);
        public static readonly Color StoneDark = new Color(0.42f, 0.4f, 0.4f);
        public static readonly Color Go = new Color(0.35f, 0.8f, 0.35f);
        public static readonly Color Stop = new Color(0.92f, 0.3f, 0.25f);
        public static readonly Color Hint = new Color(1f, 0.85f, 0.25f);

        /// <summary>
        /// Riscos de vento: tracinhos brancos esticados que correm na direção local +z dentro de uma caixa
        /// (largura x, altura y, comprimento z). Mais folhas ou grãos, se leafColor tiver alfa.
        /// </summary>
        public static ParticleSystem Streaks(Transform parent, Vector3 center, Vector3 box, float speed, float rate, Color color)
        {
            var go = new GameObject("WindStreaks", typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center - new Vector3(0f, 0f, box.z * 0.5f);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = MaxStreaks;
            var life = box.z / Mathf.Max(0.5f, speed);
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            main.startColor = color;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(box.x, box.y, 0.1f);
            shape.position = new Vector3(0f, 0f, 0f);
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.5f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Ambient.ParticleMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = BiomeArt.BallMesh();
            renderer.alignment = ParticleSystemRenderSpace.Velocity;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>Folhinhas que voam com o vento (giram), na mesma caixa dos riscos.</summary>
        public static ParticleSystem Leaves(Transform parent, Vector3 center, Vector3 box, float speed, float rate, Color a, Color b)
        {
            var ps = Streaks(parent, center, box, speed * 0.8f, rate, a);
            ps.gameObject.name = "WindLeaves";
            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.12f, 0.2f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.02f, 0.03f);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(0.1f, 0.16f);
            main.startRotation3D = true;
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-4f, 4f);
            spin.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            var noise = ps.noise;
            noise.strength = 0.8f;
            ps.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.Local;
            main.maxParticles = MaxStreaks / 2;
            return ps;
        }

        /// <summary>Empurra a criança no plano (o motor lê a posição do transform), como o vento de areia.</summary>
        public static void Push(IPlayer player, Vector3 delta)
        {
            if (player == null || delta.sqrMagnitude < 1e-8f) return;
            player.Body.position += new Vector3(delta.x, 0f, delta.z);
            Physics.SyncTransforms();
        }

        /// <summary>Publica o sinal (porta, ponte, plataforma escutam pelo nome).</summary>
        public static void Signal(GameContext game, string name)
        {
            if (!string.IsNullOrEmpty(name)) game.Events.Publish(new Signal { Name = name });
        }

        /// <summary>Sinal com o nome? (sem diferenciar maiúsculas).</summary>
        public static bool Is(Signal e, string name) =>
            !string.IsNullOrEmpty(name) && string.Equals(e.Name, name, System.StringComparison.OrdinalIgnoreCase);

        /// <summary>Estrelinha amarela que flutua acima de quem dá para mexer (aparece com a criança perto).</summary>
        public static Transform Sparkle(Transform parent, float height)
        {
            var root = new GameObject("UseHint").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(0f, height, 0f);
            for (var i = 0; i < 4; i++)
            {
                var ray = Art.Part(PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.07f, 0.34f, 0.07f), Hint).transform;
                ray.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
            }
            Art.Part(PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * 0.16f, Color.white);
            BiomeArt.Glowing(root.gameObject);
            root.gameObject.SetActive(false);
            return root;
        }
    }
}
