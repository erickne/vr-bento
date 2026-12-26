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
        public static float[] Noise(float seconds, float volume, float lowpass) => Noise(seconds, volume, lowpass, 12345);

        /// <summary>Ruído suave com semente própria: sementes diferentes dão variações do mesmo som.</summary>
        public static float[] Noise(float seconds, float volume, float lowpass, int seed)
        {
            int n = Count(seconds);
            var data = new float[n];
            var rng = new System.Random(seed); // fixo por semente: o mesmo som toda vez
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

        /// <summary>
        /// Plim de marimba: seno puro que escorrega de fromHz a toHz e some como um sino (decay maior = some mais rápido).
        /// É o substituto tonal de todo baque, toque e respingo: nada de ruído (o ruído virava chiado no iPad).
        /// </summary>
        public static float[] Blip(float fromHz, float toHz, float seconds, float volume, float decay = 6f)
        {
            int n = Count(seconds);
            var data = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = n > 1 ? (float)i / (n - 1) : 0f;
                phase += 2.0 * Math.PI * (fromHz + (toHz - fromHz) * t) / SampleRate;
                data[i] = (float)Math.Sin(phase) * volume * Mathf.Exp(-decay * t);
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

        /// <summary>Soma os sons (do começo de cada um). Se a soma passa de 1, abaixa tudo junto (sem cortar a onda).</summary>
        public static float[] Mix(params float[][] parts)
        {
            int n = 0;
            foreach (var p in parts) n = Math.Max(n, p.Length);
            var data = new float[n];
            foreach (var p in parts)
                for (int i = 0; i < p.Length; i++) data[i] += p[i];
            return Limit(data, 1f);
        }

        /// <summary>Se o pico passa de ceiling, escala o som inteiro para caber (sem distorcer).</summary>
        public static float[] Limit(float[] data, float ceiling)
        {
            float peak = Peak(data);
            if (peak > ceiling && peak > 0f)
            {
                float k = ceiling / peak;
                for (int i = 0; i < data.Length; i++) data[i] *= k;
            }
            return data;
        }

        /// <summary>Maior valor absoluto.</summary>
        public static float Peak(float[] data)
        {
            float peak = 0f;
            for (int i = 0; i < data.Length; i++) { float a = Math.Abs(data[i]); if (a > peak) peak = a; }
            return peak;
        }

        /// <summary>Raiz da média dos quadrados (volume médio).</summary>
        public static float Rms(float[] data)
        {
            if (data.Length == 0) return 0f;
            double sum = 0;
            for (int i = 0; i < data.Length; i++) sum += data[i] * data[i];
            return (float)Math.Sqrt(sum / data.Length);
        }

        /// <summary>Multiplica o volume.</summary>
        public static float[] Gain(float[] data, float k)
        {
            for (int i = 0; i < data.Length; i++) data[i] *= k;
            return data;
        }

        /// <summary>Filtro passa-baixa de um polo (a: 0 a 1; menor = mais abafado).</summary>
        public static float[] Lowpass(float[] data, float a)
        {
            float y = 0f;
            for (int i = 0; i < data.Length; i++) { y += a * (data[i] - y); data[i] = y; }
            return data;
        }

        /// <summary>Eco de caverna: cópias atrasadas e abafadas, cada uma mais fraca. Devolve um som novo, mais longo.</summary>
        public static float[] Echo(float[] dry, float delaySeconds, float feedback, int taps)
        {
            int delay = Math.Max(1, (int)(delaySeconds * SampleRate));
            var wet = new float[dry.Length + delay * taps];
            Array.Copy(dry, wet, dry.Length);
            var tap = (float[])dry.Clone();
            float gain = 1f;
            for (int t = 1; t <= taps; t++)
            {
                gain *= feedback;
                Lowpass(tap, 0.45f); // cada volta perde o brilho
                AddAt(wet, Gain((float[])tap.Clone(), gain), delay * t);
            }
            // a cauda morre em zero
            int fade = Math.Min(wet.Length / 4, (int)(0.08f * SampleRate));
            for (int i = 0; i < fade; i++) wet[wet.Length - 1 - i] *= (float)i / fade;
            return Limit(wet, 1f);
        }

        /// <summary>Senoide com volume que cai como um sino (decay em segundos).</summary>
        public static float[] Bell(float freq, float seconds, float volume, float decay)
        {
            var d = Tone(freq, seconds, volume);
            for (int i = 0; i < d.Length; i++) d[i] *= Mathf.Exp(-i / (decay * SampleRate));
            return d;
        }

        /// <summary>Junta pedaços com espaço entre eles (silêncio de gap segundos).</summary>
        public static float[] Gap(float seconds) => new float[Count(seconds)];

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
