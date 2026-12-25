using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Contorno orgânico de uma mancha de chão (cartão 92): retângulo de cantos bem redondos, com a borda ondulada
    /// por ruído só para dentro (nunca passa do retângulo do nível). Distância com sinal, em metros: negativa dentro.
    /// O mesmo número desenha a mancha e decide se a criança está em cima, então o que se vê é o que vale.
    /// </summary>
    public static class PatchShape
    {
        /// <summary>Raio do canto, em fração do meio-lado menor.</summary>
        public const float CornerShare = 0.8f;
        /// <summary>Raio máximo do canto, em metros.</summary>
        public const float MaxCornerM = 2.6f;
        /// <summary>Ondulação da borda, em fração do meio-lado menor.</summary>
        public const float WobbleShare = 0.14f;
        /// <summary>Ondulação mínima e máxima, em metros.</summary>
        public const float MinWobbleM = 0.14f, MaxWobbleM = 0.55f;
        /// <summary>Frequência das duas ondas da borda, por metro (onda larga e onda fina).</summary>
        public const float WideWave = 0.42f, FineWave = 1.1f;
        /// <summary>Largura da união macia entre manchas vizinhas do mesmo tipo, em metros.</summary>
        public const float BlendM = 0.9f;

        /// <summary>Distância com sinal do ponto local (x, z) ao contorno de uma mancha de meio-tamanho half.</summary>
        public static float Distance(Vector2 local, Vector2 half, float seed)
        {
            var minHalf = Mathf.Min(half.x, half.y);
            var r = Mathf.Min(minHalf * CornerShare, MaxCornerM);
            var qx = Mathf.Abs(local.x) - (half.x - r);
            var qz = Mathf.Abs(local.y) - (half.y - r);
            var ox = Mathf.Max(qx, 0f);
            var oz = Mathf.Max(qz, 0f);
            var d = Mathf.Sqrt(ox * ox + oz * oz) + Mathf.Min(Mathf.Max(qx, qz), 0f) - r;
            return d + Wobble(minHalf) * Noise(local, seed);
        }

        /// <summary>Altura da ondulação para uma mancha, em metros.</summary>
        public static float Wobble(float minHalf) => Mathf.Clamp(minHalf * WobbleShare, MinWobbleM, MaxWobbleM);

        // De 0 a 1: só empurra a borda para dentro. Perlin é estável: a mesma mancha desenha sempre igual.
        // O Perlin quase não sai de 0,3 a 0,7: esticado, a borda longa ondula de verdade em vez de parecer reta.
        private static float Noise(Vector2 p, float seed) =>
            Mathf.Clamp01((0.68f * Mathf.PerlinNoise(p.x * WideWave + seed, p.y * WideWave - seed * 0.7f)
                         + 0.32f * Mathf.PerlinNoise(p.x * FineWave - seed * 1.3f, p.y * FineWave + seed * 0.4f) - NoiseLow) / NoiseSpan);

        private const float NoiseLow = 0.32f, NoiseSpan = 0.36f;

        /// <summary>União macia de duas distâncias: manchas que se encostam viram uma só, sem a fresta entre os cantos.</summary>
        public static float Union(float a, float b)
        {
            var h = Mathf.Max(BlendM - Mathf.Abs(a - b), 0f) / BlendM;
            return Mathf.Min(a, b) - h * h * BlendM * 0.25f;
        }
    }
}
