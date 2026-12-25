using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Partículas de ambiente por tema, numa caixa que segue a câmera. No máximo 120 vivas.</summary>
    public sealed class Ambient : MonoBehaviour
    {
        /// <summary>Teto de partículas vivas somando todas as camadas do tema.</summary>
        public const int MaxParticles = 120;
        private const float RainMinM = 0.09f;         // m: largura do quadro do risco de chuva de longe (o miolo é um terço disso)
        private const float RainMaxM = 0.12f;
        private const float RainNearMinM = 0.08f;     // m: a chuva de perto fica a 2 ou 3 m da lente, pode ser mais fina
        private const float RainNearMaxM = 0.1f;
        private const float StreakPerSpeedS = 0.05f;  // s: o que a velocidade soma ao comprimento (na prática quase nada: a queda vem do velocityOverLifetime)
        private const float StreakLengths = 7f;       // comprimento do risco, em larguras do quadro (9 cm dão 63 cm)
        private const float StreakAdditive = 0.2f;    // quanto o risco soma luz (0 cobre, 1 soma)
        private const float StreakBoost = 1.2f;       // força da cor do risco
        private const float Calmness = 0.55f;        // fração das partículas de ambiente: muitas confundiam a vista
        private const float GogglesShare = 0.5f;     // no óculos cada camada tem metade do teto (custa quadros)
        private const float BoxWidthM = 15f;       // largura e fundo da caixa, em metros
        private const float AheadM = 4.5f;           // a caixa fica à frente da câmera, onde a criança aparece
        private const float NearBoxM = 5f;           // largura e fundo da caixa de perto (neve e chuva), em volta da câmera
        private const float NearTallM = 4.5f;        // altura da caixa de perto
        private const float NearAheadM = 3.8f;       // m à frente da câmera: de 1,3 a 6,3 m, entre ela e a criança (não na cara)
        private static Material _material;

        private readonly List<ParticleSystem> _layers = new List<ParticleSystem>();
        private GameContext _game;
        private bool _goggles;
        private float _waterY = float.NaN;

        /// <summary>Tema atual ("forest", "cave", "lake", "mountain", "night", "desert", "volcano", "ice", "swamp", "clouds"); vazio se não há partículas.</summary>
        public string Theme { get; private set; } = "";
        /// <summary>Partículas vivas agora, em todas as camadas.</summary>
        public int Alive
        {
            get
            {
                var total = 0;
                foreach (var layer in _layers) if (layer != null) total += layer.particleCount;
                return total;
            }
        }
        /// <summary>Soma do teto de partículas das camadas (o que o tema pode chegar a ter vivo).</summary>
        public int Capacity
        {
            get
            {
                var total = 0;
                foreach (var layer in _layers) if (layer != null) total += layer.main.maxParticles;
                return total;
            }
        }

        /// <summary>Cria o ambiente sob parent. Sem tema, não solta nada até SetTheme.</summary>
        public static Ambient Create(GameContext game, Transform parent)
        {
            var go = new GameObject("Ambient");
            // Raiz da cena como o Fx: as partículas vivem em espaço do mundo e não podem morrer com o nível.
            if (parent != null) go.transform.SetParent(parent, false);
            var ambient = go.AddComponent<Ambient>();
            ambient._game = game;
            return ambient;
        }

        /// <summary>Material sem luz, de cor por vértice, para todos os efeitos de partícula (compartilhado).</summary>
        public static Material ParticleMaterial()
        {
            if (_material != null) return _material;
            // Sprites/Default faz parte dos shaders sempre incluídos no build e pinta pelo vértice, sem textura.
            var shader = Shader.Find("Sprites/Default");
            _material = shader != null ? new Material(shader) : new Material(Art.Paint(Color.white));
            _material.name = "BentoParticles";
            return _material;
        }

        /// <summary>Troca as partículas pelo tema da fase. Tema desconhecido limpa tudo.</summary>
        public void SetTheme(string theme)
        {
            theme = (theme ?? "").ToLowerInvariant();
            if (theme == Theme && _layers.Count > 0 && _goggles == GogglesDisplay.Running) return;
            _goggles = GogglesDisplay.Running;
            foreach (var layer in _layers) if (layer != null) Destroy(layer.gameObject);
            _layers.Clear();
            _heights.Clear();
            Theme = theme;
            // As camadas do tema vêm do ThemeRegistry; nome de camada que não existe é ignorado.
            foreach (var name in ThemeRegistry.Get(theme).Particles)
                if (Specs.TryGetValue(name, out var spec))
                {
                    Layer(spec);
                    // Neve e chuva têm uma camada de perto, grudada na câmera: da vista do jogo a caixa de longe some.
                    if (spec.Near != null) Layer(spec.Near);
                }
        }

        /// <summary>Nomes das camadas de partículas que um tema pode pedir (ThemeDef.Particles).</summary>
        public static IEnumerable<string> Layers => Specs.Keys;

        // As camadas que existem, pelo nome usado nos temas (tudo em metros e segundos).
        private static readonly Dictionary<string, Spec> Specs = new Dictionary<string, Spec>
        {
            ["leaves"] = new Spec("Leaves", 40, 5f, 8f, 0.10f, 0.17f, -0.7f, 0.9f, 0.35f, BoxHeight.Tall, Tint(0.95f, new Color(0.55f, 0.8f, 0.25f), new Color(0.9f, 0.55f, 0.15f))) { Spin = true },
            ["pollen"] = new Spec("Pollen", 50, 8f, 6f, 0.06f, 0.10f, 0.05f, 0.5f, 0.2f, BoxHeight.Mid, Tint(0.9f, new Color(1f, 0.95f, 0.55f), new Color(1f, 1f, 0.85f))),
            ["motes"] = new Spec("Motes", 70, 10f, 7f, 0.06f, 0.11f, 0.45f, 0.4f, 0.25f, BoxHeight.Mid, Tint(0.95f, new Color(0.55f, 0.9f, 1f), new Color(0.85f, 0.65f, 1f))),
            ["glints"] = new Spec("Glints", 60, 10f, 6f, 0.14f, 0.24f, 0f, 0.1f, 0.05f, BoxHeight.Water, Tint(1f, new Color(1f, 1f, 0.9f), new Color(0.7f, 0.95f, 1f))) { Blink = true },
            ["snow"] = new Spec("Snow", 50, 9.5f, 8f, 0.08f, 0.14f, -1.3f, 0.5f, 0.55f, BoxHeight.Tall, Tint(1f, new Color(0.72f, 0.8f, 0.95f), new Color(0.6f, 0.7f, 0.9f)))
            {
                Near = new Spec("SnowNear", 50, 28f, 3.4f, 0.13f, 0.22f, -1.2f, 0.6f, 0.5f, BoxHeight.Near, Tint(1f, new Color(0.74f, 0.82f, 0.96f), new Color(0.62f, 0.72f, 0.92f))),
            },
            ["fireflies"] = new Spec("Fireflies", 36, 5f, 7f, 0.12f, 0.2f, 0f, 0.45f, 0.45f, BoxHeight.Low, Tint(1f, new Color(0.9f, 1f, 0.35f), new Color(1f, 0.95f, 0.5f))) { Blink = true },
            ["sand"] = new Spec("Sand", 90, 16f, 4f, 0.05f, 0.10f, -0.1f, 0.3f, 0.4f, BoxHeight.Low, Tint(0.85f, new Color(1f, 0.82f, 0.55f), new Color(0.92f, 0.66f, 0.40f))) { Wind = 3.2f },
            ["sparks"] = new Spec("Sparks", 70, 11f, 5f, 0.06f, 0.12f, 1.1f, 0.5f, 0.6f, BoxHeight.Low, Tint(1f, new Color(1f, 0.55f, 0.12f), new Color(1f, 0.86f, 0.30f))) { Blink = true },
            ["ash"] = new Spec("Ash", 30, 4f, 7f, 0.08f, 0.14f, -0.25f, 0.4f, 0.5f, BoxHeight.Tall, Tint(0.8f, new Color(0.32f, 0.28f, 0.28f), new Color(0.50f, 0.44f, 0.42f))),
            ["flakes"] = new Spec("Flakes", 50, 9f, 7f, 0.07f, 0.12f, -0.9f, 0.4f, 0.5f, BoxHeight.Tall, Tint(1f, new Color(0.76f, 0.84f, 0.97f), new Color(0.64f, 0.76f, 0.94f)))
            {
                Wind = 0.8f,
                Near = new Spec("FlakesNear", 20, 11f, 4f, 0.1f, 0.17f, -0.8f, 0.5f, 0.5f, BoxHeight.Near, Tint(1f, new Color(0.76f, 0.84f, 0.97f), new Color(0.64f, 0.76f, 0.94f))) { Wind = 0.8f },
            },
            ["glitter"] = new Spec("Glitter", 40, 8f, 4f, 0.08f, 0.15f, 0f, 0.1f, 0.05f, BoxHeight.Low, Tint(1f, new Color(1f, 1f, 1f), new Color(0.7f, 0.95f, 1f))) { Blink = true },
            ["swamp-fireflies"] = new Spec("Fireflies", 30, 6f, 7f, 0.12f, 0.2f, 0f, 0.45f, 0.45f, BoxHeight.Low, Tint(1f, new Color(0.85f, 1f, 0.35f), new Color(1f, 0.95f, 0.45f))) { Blink = true },
            ["bubbles"] = new Spec("Bubbles", 20, 8f, 2.5f, 0.08f, 0.16f, 0.35f, 0.1f, 0.05f, BoxHeight.Water, Tint(0.8f, new Color(0.75f, 0.90f, 0.60f), new Color(0.90f, 1f, 0.80f))),
            // Cartão 60: chuva com respingos, vaga-lumes na caverna, ondinhas no lago, poeira no deserto,
            // pássaros cruzando o céu e sombra de nuvem passando no chão.
            // Cartão 102: o risco era um tracinho de 1 cm por 6 cm (sumia a 5 m). Mesma conta de partículas, risco
            // mais largo e bem mais comprido.
            ["rain"] = new Spec("Rain", 40, 50f, 1.2f, RainMinM, RainMaxM, -9f, 0.2f, 0f, BoxHeight.Tall, Tint(1f, new Color(0.62f, 0.7f, 0.86f), new Color(0.86f, 0.9f, 1f)))
            {
                Stretch = true, Wind = 0.6f,
                Near = new Spec("RainNear", 18, 60f, 0.5f, RainNearMinM, RainNearMaxM, -10f, 0.2f, 0f, BoxHeight.Near, Tint(1f, new Color(0.64f, 0.72f, 0.88f), new Color(0.88f, 0.92f, 1f))) { Stretch = true, Wind = 0.6f },
            },
            // Respingos na caixa de perto (entre a câmera e a criança), maiores e mais vivos: de longe não se viam.
            ["splashes"] = new Spec("Splashes", 12, 22f, 0.45f, 0.35f, 0.6f, 0f, 0f, 0f, BoxHeight.GroundNear, Tint(0.85f, new Color(0.88f, 0.94f, 1f), Color.white)) { Shape = Look.Ring },
            ["cave-fireflies"] = new Spec("Fireflies", 30, 4f, 7f, 0.1f, 0.18f, 0f, 0.45f, 0.45f, BoxHeight.Low, Tint(1f, new Color(0.55f, 1f, 0.85f), new Color(0.95f, 1f, 0.5f))) { Blink = true },
            ["ripples"] = new Spec("Ripples", 20, 6f, 1.8f, 0.6f, 1.1f, 0f, 0f, 0f, BoxHeight.Water, Tint(0.5f, new Color(0.9f, 0.97f, 1f), Color.white)) { Shape = Look.Ring },
            ["dust-motes"] = new Spec("DustMotes", 24, 5f, 6f, 0.05f, 0.09f, 0.1f, 0.3f, 0.35f, BoxHeight.Mid, Tint(0.7f, new Color(1f, 0.93f, 0.75f), new Color(1f, 1f, 0.9f))),
            ["birds"] = new Spec("Birds", 6, 0.5f, 14f, 0.5f, 0.8f, 0f, 0.2f, 0.4f, BoxHeight.Sky, Tint(0.9f, new Color(0.2f, 0.2f, 0.25f), new Color(0.32f, 0.3f, 0.3f))) { Shape = Look.Bird, Wind = 2.2f },
            ["cloudshadows"] = new Spec("CloudShadows", 4, 0.3f, 16f, 7f, 11f, 0f, 0f, 0f, BoxHeight.Ground, Tint(0.12f, new Color(0f, 0.02f, 0.06f), new Color(0.02f, 0.04f, 0.08f))) { Shape = Look.Disc, Wind = 1.2f },
            ["sparkles"] = new Spec("Sparkles", 70, 10f, 6f, 0.07f, 0.14f, 0.5f, 0.4f, 0.4f, BoxHeight.Mid, Tint(1f, new Color(1f, 0.95f, 0.6f), new Color(1f, 0.80f, 0.95f))) { Blink = true },
        };

        // Ajuste de uma camada de partículas (tudo em metros e segundos).
        private sealed class Spec
        {
            public string Name; public int Max; public float PerSecond, Life, MinSize, MaxSize, Fall, Spread, Sway;
            public BoxHeight Height; public ParticleSystem.MinMaxGradient Color; public bool Spin, Blink;
            /// <summary>Vento de lado, em m/s pelo eixo x do mundo (areia do deserto).</summary>
            public float Wind;
            /// <summary>Riscos esticados pela velocidade (chuva).</summary>
            public bool Stretch;
            /// <summary>Forma da partícula: quadradinho de frente, anel ou disco deitados, pássaro.</summary>
            public Look Shape = Look.Square;
            /// <summary>Camada de perto que nasce junto (flocos maiores numa caixa em volta da câmera).</summary>
            public Spec Near;
            public Spec(string name, int max, float perSecond, float life, float minSize, float maxSize, float fall, float spread, float sway,
                BoxHeight height, ParticleSystem.MinMaxGradient color)
            {
                Name = name; Max = max; PerSecond = perSecond; Life = life; MinSize = minSize; MaxSize = maxSize;
                Fall = fall; Spread = spread; Sway = sway; Height = height; Color = color;
            }
        }

        private enum BoxHeight { Low, Mid, Tall, Water, Ground, Sky, Near, GroundNear }
        private enum Look { Square, Ring, Disc, Bird }
        private const float SkyAboveM = 11f;         // m acima dos pés onde voam os pássaros
        private static readonly Dictionary<Look, Mesh> Meshes = new Dictionary<Look, Mesh>();

        // Sorteia a cor de cada partícula entre duas, com a transparência dada.
        private static ParticleSystem.MinMaxGradient Tint(float alpha, Color a, Color b)
        {
            a.a = alpha; b.a = alpha;
            return new ParticleSystem.MinMaxGradient(a, b);
        }

        private void Layer(Spec spec)
        {
            var go = new GameObject(spec.Name, typeof(ParticleSystem));
            go.transform.SetParent(transform, false);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var share = _goggles ? GogglesShare : 1f;
            main.maxParticles = Mathf.Max(1, Mathf.RoundToInt(spec.Max * share));
            main.startLifetime = new ParticleSystem.MinMaxCurve(spec.Life * 0.7f, spec.Life);
            main.startSize = new ParticleSystem.MinMaxCurve(spec.MinSize, spec.MaxSize);
            main.startColor = spec.Color;
            main.startSpeed = 0f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.rateOverTime = spec.PerSecond * Calmness * share;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(spec.Wind - spec.Spread * 0.3f, spec.Wind + spec.Spread * 0.3f);
            velocity.y = new ParticleSystem.MinMaxCurve(Mathf.Min(spec.Fall * 0.8f, spec.Fall * 1.2f), Mathf.Max(spec.Fall * 0.8f, spec.Fall * 1.2f));
            velocity.z = new ParticleSystem.MinMaxCurve(-spec.Spread * 0.3f, spec.Spread * 0.3f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = spec.Sway;
            noise.frequency = 0.3f;
            noise.scrollSpeed = 0.3f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            // Entra e sai encolhendo; vaga-lume e brilho de lago piscam várias vezes na vida.
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, spec.Blink
                ? new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.1f, 1f), new Keyframe(0.25f, 0.1f), new Keyframe(0.4f, 1f),
                    new Keyframe(0.55f, 0.1f), new Keyframe(0.7f, 1f), new Keyframe(0.85f, 0.1f), new Keyframe(1f, 0f))
                : new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));

            if (spec.Spin)
            {
                var rotation = ps.rotationOverLifetime;
                rotation.enabled = true;
                rotation.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ParticleMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            if (spec.Stretch)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = StreakPerSpeedS;
                renderer.lengthScale = StreakLengths;
            }
            if (spec.Shape != Look.Square) Shaped(ps, renderer, spec);
            else Soft(ps, spec);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            _heights[ps] = spec.Height;
            _layers.Add(ps);
            Place(ps, spec.Height);
            // Já começa cheio: o primeiro quadro não pode ser um ar vazio.
            ps.Simulate(spec.Life * 0.6f, true, true, true);
            ps.Play();
        }

        // Figura macia do kit (cartão 97): folha que gira, gota de chuva, estrela que pisca, ponto macio.
        // O que pisca ou é fogo brilha (escreve alfa); neve, areia, cinza e pólen pegam a luz do nível.
        private static void Soft(ParticleSystem ps, Spec spec)
        {
            var star = spec.Name == "Glitter" || spec.Name == "Glints" || spec.Name == "Sparkles";
            // Neve e chuva ganham contraste (borda escura no floco, miolo escuro no risco): branco no branco sumia.
            var flake = spec.Name.StartsWith("Snow") || spec.Name.StartsWith("Flakes");
            var look = spec.Spin ? Fx.Look.Leaf : spec.Stretch ? Fx.Look.Streak : star ? Fx.Look.Star : flake ? Fx.Look.Flake : Fx.Look.Dot;
            var glow = spec.Blink || spec.Name == "Sparks" || spec.Name == "Motes";
            // O risco de chuva soma um pouco de luz: no pântano escuro ele brilha, no céu claro o miolo escuro segura.
            var streak = look == Fx.Look.Streak;
            Fx.Style(ps, look, !glow, glow, Fx.NoGround, glow ? 0.4f : streak ? StreakAdditive : 0f, glow ? 1.3f : streak ? StreakBoost : 1f);
            if (look == Fx.Look.Flake)
            {
                var near = spec.Height == BoxHeight.Near;
                var grow = near ? NearGrow : FlakeGrow;
                var m = ps.main;
                m.startSize = new ParticleSystem.MinMaxCurve(spec.MinSize * grow, spec.MaxSize * grow);
                return;
            }
            if (look != Fx.Look.Dot && look != Fx.Look.Star) return;
            // O ponto macio some na borda: um pouco maior para ocupar o mesmo lugar do quadradinho antigo.
            var main = ps.main;
            main.startSize = new ParticleSystem.MinMaxCurve(spec.MinSize * SoftGrow, spec.MaxSize * SoftGrow);
        }

        private const float SoftGrow = 1.7f;
        private const float FlakeGrow = 1.5f;        // floco tem borda: um pouco maior que o ponto para o mesmo miolo
        private const float NearGrow = 1.8f;         // floco de perto da câmera, maior

        // Anel e disco deitados no chão (respingo, ondinha, sombra de nuvem) e pássaro que bate asa.
        private static void Shaped(ParticleSystem ps, ParticleSystemRenderer renderer, Spec spec)
        {
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = ShapeMesh(spec.Shape);
            renderer.alignment = spec.Shape == Look.Bird ? ParticleSystemRenderSpace.View : ParticleSystemRenderSpace.World;
            var main = ps.main;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f); // girar no z tombaria o anel e o disco
            var size = ps.sizeOverLifetime;
            if (spec.Shape == Look.Bird)
            {
                // Asas: a altura do "V" sobe e desce várias vezes na vida.
                size.separateAxes = true;
                var flap = new AnimationCurve();
                for (var k = 0; k <= 40; k++) flap.AddKey(k / 40f, k % 2 == 0 ? 1f : 0.35f);
                size.x = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
                size.y = new ParticleSystem.MinMaxCurve(1f, flap);
                size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
                return;
            }
            // Anel cresce e some; a sombra de nuvem entra e sai devagar.
            if (spec.Shape == Look.Ring) size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1f));
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                spec.Shape == Look.Ring
                    ? new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
                    : new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            if (spec.Shape == Look.Disc) size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
        }

        private static Mesh ShapeMesh(Look look)
        {
            if (Meshes.TryGetValue(look, out var mesh) && mesh != null) return mesh;
            var v = new List<Vector3>();
            var t = new List<int>();
            const int sides = 16;
            if (look == Look.Bird)
            {
                // "V" de lado: duas asas finas.
                v.AddRange(new[] { new Vector3(0f, 0f, 0f), new Vector3(-0.5f, 0.3f, 0f), new Vector3(-0.45f, 0.38f, 0f), new Vector3(0f, 0.1f, 0f), new Vector3(0.45f, 0.38f, 0f), new Vector3(0.5f, 0.3f, 0f) });
                t.AddRange(new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 5, 4 });
            }
            else if (look == Look.Disc)
            {
                // Disco de borda macia: centro e meio cheios, beirada transparente (cor por vértice).
                var colors = new List<Color> { Color.white };
                v.Add(Vector3.zero);
                for (var i = 0; i < sides; i++)
                {
                    var a = i * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * 0.3f, 0f, Mathf.Sin(a) * 0.3f)); colors.Add(Color.white);
                    v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f)); colors.Add(new Color(1f, 1f, 1f, 0f));
                }
                for (var i = 0; i < sides; i++)
                {
                    int m0 = 1 + i * 2, o0 = m0 + 1, m1 = 1 + (i + 1) % sides * 2, o1 = m1 + 1;
                    t.AddRange(new[] { 0, m1, m0, m0, m1, o1, m0, o1, o0 });
                }
                mesh = new Mesh { name = "Ambient" + look };
                mesh.SetVertices(v);
                mesh.SetColors(colors);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals();
                Meshes[look] = mesh;
                return mesh;
            }
            else
            {
                var inner = 0.42f;
                for (var i = 0; i < sides; i++)
                {
                    var a = i * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f));
                    v.Add(new Vector3(Mathf.Cos(a) * inner, 0f, Mathf.Sin(a) * inner));
                }
                for (var i = 0; i < sides; i++)
                {
                    int o0 = i * 2, i0 = i * 2 + 1, o1 = (i * 2 + 2) % (sides * 2), i1 = (i * 2 + 3) % (sides * 2);
                    t.AddRange(new[] { o0, i0, o1, o1, i0, i1 });
                }
            }
            mesh = new Mesh { name = "Ambient" + look };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            Meshes[look] = mesh;
            return mesh;
        }

        private readonly Dictionary<ParticleSystem, BoxHeight> _heights = new Dictionary<ParticleSystem, BoxHeight>();

        private void LateUpdate()
        {
            // Entrou ou saiu do óculos: refaz as camadas com o teto certo.
            if (_goggles != GogglesDisplay.Running && Theme.Length > 0) SetTheme(Theme);
            // Pausa (Fx.Paused): neve e folhas congelam no ar e seguem depois.
            var held = false;
            foreach (var layer in _layers)
                if (layer != null) held |= Fx.Hold(layer);
            if (held) return;
            foreach (var layer in _layers)
                if (layer != null) Place(layer, _heights[layer]);
        }

        // Põe a caixa à frente da câmera; a altura depende do tipo de camada.
        private void Place(ParticleSystem ps, BoxHeight height)
        {
            var rig = _game != null ? _game.Camera : null;
            var eye = rig != null && rig.Camera != null ? rig.Camera.transform : null;
            var center = eye != null ? eye.position + rig.PlanarForward * (height == BoxHeight.Near || height == BoxHeight.GroundNear ? NearAheadM : AheadM) : Vector3.zero;
            var feetY = _game != null && _game.Player != null ? _game.Player.Body.position.y : 0f;
            float y, tall;
            switch (height)
            {
                case BoxHeight.Water: y = TerrainMesher.WaterSurfaceY + 0.12f; tall = 0.25f; break;
                case BoxHeight.Low: y = feetY + 0.4f; tall = 2.2f; break;
                case BoxHeight.Mid: y = feetY + 0.6f; tall = 5f; break;
                case BoxHeight.Ground:
                case BoxHeight.GroundNear: y = feetY + 0.04f; tall = 0.02f; break;
                case BoxHeight.Sky: y = feetY + SkyAboveM; tall = 4f; break;
                case BoxHeight.Near: y = (eye != null ? eye.position.y : feetY) + 0.8f; tall = NearTallM; break;
                default: y = feetY + 3.5f; tall = 5f; break; // folhas e neve nascem no alto
            }
            ps.transform.position = new Vector3(center.x, y, center.z);
            var shape = ps.shape;
            var wide = height == BoxHeight.Near || height == BoxHeight.GroundNear ? NearBoxM : BoxWidthM;
            shape.scale = new Vector3(wide, tall, wide);
        }
    }
}
