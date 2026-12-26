using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Sombra de verdade do sol (cartão 120): um lugar só dita a qualidade, para o título e as fases ficarem iguais.
    /// Sombra macia, ajuste justo no que a câmera vê e alcance curto: o mapa de sombra cobre só a área de jogo,
    /// então cada pixel dele é pequeno e a borda do robô sai lisa, sem serrilhado (o Medium do iOS usava sombra dura e baixa).
    /// </summary>
    public static class SombraSetup
    {
        /// <summary>Alcance da sombra nas fases, em metros a partir da câmera (câmera de jogo a uns 10 m da criança).</summary>
        public const float LevelDistanceM = 32f;
        /// <summary>Alcance da sombra no título: robôs a 9 m da câmera, árvores e morro logo atrás.</summary>
        public const float TitleDistanceM = 22f;
        /// <summary>Fatia do alcance que o primeiro mapa cobre (o mais nítido: onde a criança está).</summary>
        public const float NearSplit = 0.3f;
        /// <summary>Folga da sombra do sol: pequena, porque o mapa é fino; as malhas lisas ainda pedem normal maior.</summary>
        public const float Bias = 0.05f, NormalBias = 0.4f;

        /// <summary>Qualidade global das sombras (vale para a câmera que desenha agora).</summary>
        public static void Quality(float distanceM)
        {
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowProjection = ShadowProjection.CloseFit;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowCascade2Split = NearSplit;
            QualitySettings.shadowDistance = distanceM;
        }

        /// <summary>Sombra macia no sol, com a folga padrão.</summary>
        public static void Sun(Light sun, float strength)
        {
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = strength;
            sun.shadowBias = Bias;
            sun.shadowNormalBias = NormalBias;
        }
    }
}
