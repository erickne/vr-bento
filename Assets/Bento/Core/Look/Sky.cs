using UnityEngine;

namespace Bento.Core
{
    /// <summary>Céu procedural do tema: degradê, sol ou lua, nuvens que andam e estrelas, num material para o domo.</summary>
    public static class Sky
    {
        /// <summary>Nome do shader do céu.</summary>
        public const string ShaderName = "VrBento/Sky";
        /// <summary>Raio do sol, medido como 1 - cosseno do ângulo (uns 3,5 graus).</summary>
        public const float SunSize = 0.0018f;
        /// <summary>Raio da lua, menor que o sol.</summary>
        public const float MoonSize = 0.0014f;
        /// <summary>Força do halo em volta do sol, de 0 a 1.</summary>
        public const float SunHalo = 0.32f;
        /// <summary>Halo da lua, mais fraco.</summary>
        public const float MoonHalo = 0.18f;
        /// <summary>Velocidade das nuvens, em unidades de ruído por segundo (devagar de propósito).</summary>
        public const float CloudSpeed = 0.012f;

        // Cache do shader (não é estado de jogo).
        private static Shader _shader;

        /// <summary>Cria o material do céu do tema. Quem recebe é dono dele (o domo destrói o seu material).</summary>
        public static Material Apply(LevelTheme theme)
        {
            // Mesmo caminho do SkyDome: o shader mora em Resources para entrar no build.
            if (_shader == null) _shader = Resources.Load<Shader>("Shaders/Sky");
            var m = new Material(_shader) { name = "Sky" };
            m.SetColor("_Horizon", theme.Fog);
            m.SetColor("_Zenith", theme.Zenith);
            m.SetColor("_SunColor", theme.SunColor);
            m.SetVector("_SunDir", theme.SunDirection.normalized);
            m.SetFloat("_SunSize", (theme.Moon ? MoonSize : SunSize) * Mathf.Max(0.1f, theme.SunScale));
            m.SetFloat("_SunAmount", theme.HasSky ? 1f : 0f);
            m.SetFloat("_Halo", theme.Moon ? MoonHalo : SunHalo);
            m.SetFloat("_Moon", theme.Moon ? 1f : 0f);
            m.SetFloat("_Clouds", theme.HasSky ? Mathf.Clamp01(theme.Clouds) : 0f);
            m.SetColor("_CloudColor", theme.CloudColor);
            m.SetColor("_CloudShade", theme.CloudShade);
            m.SetFloat("_CloudSpeed", CloudSpeed);
            m.SetFloat("_Stars", theme.HasSky ? Mathf.Clamp01(theme.Stars) : 0f);
            return m;
        }
    }
}
