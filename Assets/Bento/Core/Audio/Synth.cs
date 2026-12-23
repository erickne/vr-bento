using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Geradores de onda em float[] (44100 Hz, mono), já com envelope. Lógica pura, sem Unity de áudio.</summary>
    public static class Synth
    {
        public const int SampleRate = 44100;
        /// <summary>Ataque em segundos: curto, mas suficiente para não estalar.</summary>
        private const float AttackSeconds = 0.005f;
        /// <summary>Soltura em segundos (limitada a 40% do som, para sons curtos).</summary>
        private const float ReleaseSeconds = 0.06f;
        /// <summary>Quanto do segundo harmônico entra no timbre (deixa macio).</summary>
        private const float SecondHarmonic = 0.3f;

        /// <summary>Senoide macia de uma frequência.</summary>
        public static float[] Tone(float freq, float seconds, float volume) => Sweep(freq, freq, seconds, volume);

        /// <summary>Varredura de frequência (linear) de fromHz até toHz.</summary>
        public static float[] Sweep(float fromHz, float toHz, float seconds, float volume)
        {
            int n = Count(seconds);
            var data = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = n > 1 ? (float)i / (n - 1) : 0f;
                double f = fromHz + (toHz - fromHz) * t;
                phase += 2.0 * Math.PI * f / SampleRate;
                float s = (float)(Math.Sin(phase) + SecondHarmonic * Math.Sin(2.0 * phase)) / (1f + SecondHarmonic);
                data[i] = s * volume;
            }
            return Envelope(data);
        }

        /// <summary>Ruído suave. lowpass de 0 a 1: perto de 0 fica grave, 1 deixa o ruído cru.</summary>
        public static float[] Noise(float seconds, float volume, float lowpass)
        {
            int n = Count(seconds);
            var data = new float[n];
            var rng = new System.Random(12345); // fixo: o mesmo som toda vez
            float a = Mathf.Clamp(lowpass, 0.001f, 1f);
            float y = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0);
                y += a * (x - y);
                // O filtro tira energia; compensa um pouco para o volume pedido valer.
                data[i] = Mathf.Clamp(y * (1f + 2f * (1f - a)), -1f, 1f) * volume;
            }
            return Envelope(data);
        }

        /// <summary>Várias notas ao mesmo tempo.</summary>
        public static float[] Chord(float[] freqs, float seconds, float volume)
        {
            var parts = new float[freqs.Length][];
            for (int i = 0; i < freqs.Length; i++) parts[i] = Tone(freqs[i], seconds, volume / freqs.Length);
            return Mix(parts);
        }

        /// <summary>Um som depois do outro.</summary>
        public static float[] Sequence(params float[][] parts)
        {
            int total = 0;
            foreach (var p in parts) total += p.Length;
            var data = new float[total];
            int at = 0;
            foreach (var p in parts) { Array.Copy(p, 0, data, at, p.Length); at += p.Length; }
            return data;
        }

        /// <summary>Soma os sons (do começo de cada um) limitando o resultado a -1..1.</summary>
        public static float[] Mix(params float[][] parts)
        {
            int n = 0;
            foreach (var p in parts) n = Math.Max(n, p.Length);
            var data = new float[n];
            foreach (var p in parts)
                for (int i = 0; i < p.Length; i++) data[i] += p[i];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            return data;
        }

        /// <summary>Soma "part" dentro de "into" a partir de uma amostra, cortando o que passar do fim.</summary>
        public static void AddAt(float[] into, float[] part, int start)
        {
            for (int i = 0; i < part.Length && start + i < into.Length; i++)
                if (start + i >= 0) into[start + i] += part[i];
        }

        private static int Count(float seconds) => Math.Max(2, (int)(seconds * SampleRate));

        /// <summary>Ataque linear de 5 ms e soltura em cosseno: começa e termina em zero.</summary>
        private static float[] Envelope(float[] data)
        {
            int n = data.Length;
            int attack = Math.Min((int)(AttackSeconds * SampleRate), n / 2);
            int release = Math.Min((int)(ReleaseSeconds * SampleRate), (int)(n * 0.4f));
            for (int i = 0; i < attack; i++) data[i] *= (float)i / attack;
            for (int i = 0; i < release; i++)
            {
                float k = (float)i / release; // 0 no início da soltura, 1 no fim
                data[n - 1 - i] *= 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (1f - k));
            }
            data[n - 1] = 0f;
            return data;
        }
    }
}
