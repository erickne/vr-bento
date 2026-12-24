using UnityEngine;

namespace Bento.Core
{
    /// <summary>Curvas de animação feitas de conta: antecipação, sobra e mola. Entrada e saída de 0 a 1.</summary>
    public static class Ease
    {
        /// <summary>Começa e termina devagar.</summary>
        public static float InOut(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Sai rápido e freia.</summary>
        public static float Out(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        /// <summary>Passa um pouco do alvo e volta (sobra de desenho animado).</summary>
        public static float BackOut(float t, float overshoot = 1.7f)
        {
            t = Mathf.Clamp01(t) - 1f;
            return t * t * ((overshoot + 1f) * t + overshoot) + 1f;
        }

        /// <summary>Recua antes de ir (antecipação): fica negativo no começo e termina em 1.</summary>
        public static float Anticipate(float t, float back = 0.25f)
        {
            t = Mathf.Clamp01(t);
            return t < back ? -Mathf.Sin(t / back * Mathf.PI) * 0.35f : BackOut((t - back) / (1f - back));
        }

        /// <summary>Mola que bate e vai parando: 1 em t = 0 e oscila até 0 (para amassar e esticar).</summary>
        public static float Spring(float seconds, float hz = 3f, float damping = 6f) =>
            Mathf.Exp(-damping * seconds) * Mathf.Cos(seconds * hz * Mathf.PI * 2f);

        /// <summary>Envelope de um movimento de uma vez: sobe em fadeIn, fica, e desce em fadeOut (segundos).</summary>
        public static float Envelope(float t, float duration, float fadeIn, float fadeOut)
        {
            if (t < 0f || t > duration) return 0f;
            var a = fadeIn > 0f ? Mathf.Clamp01(t / fadeIn) : 1f;
            var b = fadeOut > 0f ? Mathf.Clamp01((duration - t) / fadeOut) : 1f;
            return InOut(Mathf.Min(a, b));
        }

        /// <summary>Ruído suave entre -1 e 1 (para olhar em volta e tremidas que não parecem repetidas).</summary>
        public static float Wobble(float time, float seed) =>
            Mathf.PerlinNoise(time, seed * 7.31f) * 2f - 1f;
    }
}
