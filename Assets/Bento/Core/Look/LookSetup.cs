using UnityEngine;

namespace Bento.Core
{
    /// <summary>Liga o visual do tema: luz de hemisfério do shader e o domo do céu.</summary>
    public static class LookSetup
    {
        private static readonly int SkyTintId = Shader.PropertyToID("_VrSkyTint");
        private static readonly int GroundTintId = Shader.PropertyToID("_VrGroundTint");

        // Globais não definidos valem preto no shader: antes de qualquer nível, põe o padrão.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Defaults()
        {
            Shader.SetGlobalColor(SkyTintId, Color.white);
            Shader.SetGlobalColor(GroundTintId, new Color(0.75f, 0.75f, 0.75f, 1f));
            // Sem isto a névoa começa e termina em zero: tudo que é desenhado antes da primeira fase
            // (o guarda-roupa aberto pelo mapa, por exemplo) sai coberto de névoa preta.
            Shader.SetGlobalColor("_VrFogColor", Color.white);
            Shader.SetGlobalVector("_VrFogRange", new Vector4(NoFogStartM, NoFogEndM, 0f, 0f));
        }

        private const float NightReach = 1.35f;
        private static readonly Color MoonSky = new Color(0.78f, 0.86f, 1.12f);    // luz de cima à noite (lua)
        private static readonly Color MoonGround = new Color(0.50f, 0.58f, 0.86f); // luz de baixo à noite (chão ao luar)
        private const float MoonFill = 0.6f;      // quanto do luar entra nos tons de hemisfério   // × alcance das luzes de fogo na noite (só noite; caverna e dia ficam)
        private const float NoFogStartM = 100000f;
        private const float NoFogEndM = 200000f;

        /// <summary>Define os tons de hemisfério do tema e cria o domo do céu sob root.</summary>
        public static void Apply(GameContext game, LevelTheme theme, Transform root)
        {
            Tints(theme, out var sky, out var ground);
            Shader.SetGlobalColor(SkyTintId, sky);
            // Os shaders do jogo não leem a luz ambiente do Unity, mas o que vier de fora (partículas, UI 3D) lê.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(sky, ground, 0.5f) * (1f - 0.6f * theme.Dark);
            Shader.SetGlobalColor(GroundTintId, ground);

            AddSun(root, theme);
            var glow = GlowField.Apply(game, root, theme.Dark);
            // Noite de lua: o fogo e a lanterna alcançam mais longe, para o caminho e os bichos aparecerem.
            glow.Reach = theme.Hour == SkyHour.Night ? NightReach : 1f;
            FxField.Apply(game, root);

            var dome = SkyDome.Create(root, theme.Fog, Zenith(theme.Sky));
            // Troca o material liso do domo pelo céu da hora; o domo continua dono do material (e o destrói).
            var renderer = dome.GetComponent<MeshRenderer>();
            var flat = renderer.sharedMaterial;
            renderer.sharedMaterial = Sky.Apply(theme);
            if (flat != null)
            {
                if (Application.isPlaying) Object.Destroy(flat);
                else Object.DestroyImmediate(flat);
            }
            var cam = game.Camera?.Camera;
            if (cam != null) dome.Follow(cam.transform);
        }

        /// <summary>Tons de hemisfério (céu e chão) que o tema dá aos shaders. As zonas de clima usam para misturar dois temas.</summary>
        public static void Tints(LevelTheme theme, out Color sky, out Color ground)
        {
            sky = Color.Lerp(theme.Sky, Color.white, 0.7f) * theme.LightTint;
            // Chão: cor do topo escurecida e puxada um pouco para o azul (sombra fria).
            ground = Color.Lerp(theme.Top, Color.white, 0.35f) * 0.7f;
            ground.b = Mathf.Min(1f, ground.b * 1.1f + 0.04f);
            ground *= theme.LightTint;
            if (theme.Hour == SkyHour.Night)
            {
                // Luar: o céu e o chão puxam para um azul claro, e paredão, árvores e campo longe viram forma, não massa escura.
                sky = Color.Lerp(sky, MoonSky, MoonFill);
                ground = Color.Lerp(ground, MoonGround, MoonFill);
            }
            ground.a = 1f;
            sky.a = 1f;
        }

        /// <summary>Direção de onde vem o sol. A mesma que os shaders usam (BentoLight.cginc).</summary>
        public static readonly Vector3 SunDirection = LevelTheme.DefaultSun;

        /// <summary>Força da sombra à noite e na caverna, onde a luz principal é fraca.</summary>
        private const float DimShadowStrength = 0.5f;

        // A luz existe para o Unity desenhar a sombra; segue a hora do tema (baixa no entardecer, lua à noite).
        // O sombreado dos objetos vem dos shaders, com o sol no mesmo rumo.
        private static void AddSun(Transform root, LevelTheme theme)
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(root, false);
            go.transform.rotation = Quaternion.LookRotation(-theme.SunDirection.normalized);
            var sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = theme.SunColor * theme.LightTint;
            sun.intensity = 1f - 0.6f * theme.Dark;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = theme.Dark > 0f ? DimShadowStrength : 1f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.4f;
            if (!ToyLook.Off) ToyLook.ApplyLight(Palette.For(theme), sun, theme.Dark);
            else ToyLook.SetCave(0f);

            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowDistance = 45f;
        }

        // Céu do alto: 25% mais escuro e mais saturado que o do horizonte.
        private static Color Zenith(Color sky)
        {
            Color.RGBToHSV(sky, out var h, out var s, out var v);
            var c = Color.HSVToRGB(h, Mathf.Min(1f, s * 1.25f), v * 0.75f);
            c.a = 1f;
            return c;
        }
    }
}
