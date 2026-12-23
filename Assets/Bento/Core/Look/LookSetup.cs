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
        }

        /// <summary>Define os tons de hemisfério do tema e cria o domo do céu sob root.</summary>
        public static void Apply(GameContext game, LevelTheme theme, Transform root)
        {
            var sky = Color.Lerp(theme.Sky, Color.white, 0.7f);
            // Chão: cor do topo escurecida e puxada um pouco para o azul (sombra fria).
            var ground = Color.Lerp(theme.Top, Color.white, 0.35f) * 0.7f;
            ground.b = Mathf.Min(1f, ground.b * 1.1f + 0.04f);
            ground.a = 1f;
            Shader.SetGlobalColor(SkyTintId, sky);
            Shader.SetGlobalColor(GroundTintId, ground);

            AddSun(root);
            GlowField.Apply(game, root, theme.Dark);

            var dome = SkyDome.Create(root, theme.Fog, Zenith(theme.Sky));
            var cam = game.Camera?.Camera;
            if (cam != null) dome.Follow(cam.transform);
        }

        /// <summary>Direção de onde vem o sol. A mesma que os shaders usam (BentoLight.cginc).</summary>
        public static readonly Vector3 SunDirection = new Vector3(0.4f, 0.8f, 0.3f).normalized;

        // A luz só existe para o Unity desenhar a sombra: a cor e a força vêm dos shaders.
        private static void AddSun(Transform root)
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(root, false);
            go.transform.rotation = Quaternion.LookRotation(-SunDirection);
            var sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.4f;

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
