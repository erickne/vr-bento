using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Sons de fundo de cada mundo: laços de 8 s gerados por código, sem estalo na emenda.</summary>
    public static class Ambience
    {
        /// <summary>Duração do laço, em segundos.</summary>
        public const float LoopSeconds = 8f;
        /// <summary>Volume de pico do laço (0 a 1): fica baixo para não brigar com a música.</summary>
        public const float PeakVolume = 0.25f;
        private const float EdgeFadeSeconds = 0.02f; // garante amostra zero na primeira e na última

        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        /// <summary>Os sons de fundo que existem; um tema escolhe um deles (ThemeDef.Ambience).</summary>
        public static readonly string[] Sounds =
            { "forest", "cave", "lake", "mountain", "night", "desert", "volcano", "ice", "swamp", "clouds" };

        /// <summary>O som que de fato toca no tema (vem do ThemeRegistry; desconhecido vira "forest").</summary>
        public static string Normalize(string theme)
        {
            var sound = ThemeRegistry.Get(theme).Ambience;
            return System.Array.IndexOf(Sounds, sound) >= 0 ? sound : "forest";
        }

        /// <summary>O laço do tema, criado uma vez só por tema.</summary>
        public static AudioClip Clip(string theme)
        {
            theme = Normalize(theme);
            if (Cache.TryGetValue(theme, out var clip) && clip != null) return clip;
            var data = Build(theme);
            clip = AudioClip.Create("ambience_" + theme, data.Length, 1, Synth.SampleRate, false);
            clip.SetData(data, 0);
            Cache[theme] = clip;
            return clip;
        }

        /// <summary>As amostras do laço (separado do clipe para teste).</summary>
        public static float[] Build(string theme)
        {
            theme = Normalize(theme);
            int n = (int)(LoopSeconds * Synth.SampleRate);
            var data = new float[n];
            switch (theme)
            {
                case "cave": Cave(data); break;
                case "lake": Lake(data); break;
                case "mountain": Mountain(data); break;
                case "night": Night(data); break;
                case "desert": Desert(data); break;
                case "volcano": Volcano(data); break;
                case "ice": Ice(data); break;
                case "swamp": Swamp(data); break;
                case "clouds": CloudIslands(data); break;
                default: Forest(data); break;
            }
            Finish(data);
            return data;
        }

        private static void Forest(float[] d)
        {
            Wind(d, 1, 0.03f, 2, 0.35f);
            var rng = new System.Random(101);
            // pios curtos em alturas variadas, espalhados pelo laço
            for (int i = 0; i < 14; i++)
            {
                float at = (float)(rng.NextDouble() * (LoopSeconds - 0.5f));
                float f = 1800f + (float)rng.NextDouble() * 2200f;
                bool rising = rng.Next(2) == 0;
                var chirp = Synth.Sweep(f, rising ? f * 1.25f : f * 0.8f, 0.07f + (float)rng.NextDouble() * 0.06f, 0.5f);
                AddWrap(d, chirp, (int)(at * Synth.SampleRate));
                if (rng.Next(3) == 0) AddWrap(d, chirp, (int)((at + 0.13f) * Synth.SampleRate)); // pio duplo
            }
        }

        private static void Cave(float[] d)
        {
            // grave contínuo: 55 Hz * 8 s = ciclos inteiros, a emenda fecha sozinha
            Hum(d, 55f, 0.5f, 1);
            Hum(d, 82.5f, 0.15f, 2);
            var rng = new System.Random(202);
            for (int i = 0; i < 6; i++)
            {
                float at = i * (LoopSeconds / 6f) + (float)rng.NextDouble() * 0.8f;
                float f = 700f + (float)rng.NextDouble() * 500f;
                var drop = Synth.Sweep(f * 1.4f, f * 0.7f, 0.07f, 0.6f);
                // eco: três cópias cada vez mais fracas
                for (int e = 0; e < 3; e++)
                {
                    float gain = Mathf.Pow(0.45f, e);
                    var echo = (float[])drop.Clone();
                    for (int k = 0; k < echo.Length; k++) echo[k] *= gain;
                    AddWrap(d, echo, (int)((at + e * 0.27f) * Synth.SampleRate));
                }
            }
        }

        private static void Lake(float[] d)
        {
            // ondas: ruído grave que sobe e desce 4 vezes no laço
            Wind(d, 3, 0.04f, 4, 0.9f);
            Wind(d, 4, 0.12f, 4, 0.25f, 0.4f);
        }

        private static void Mountain(float[] d)
        {
            Wind(d, 5, 0.1f, 3, 0.8f);
            // assobio: 960 Hz * 8 s = ciclos inteiros, com volume que oscila
            int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Synth.SampleRate;
                float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2f * t / LoopSeconds - 1f);
                float vib = 1f + 0.01f * Mathf.Sin(2f * Mathf.PI * 5f * t);
                d[i] += 0.12f * swell * swell * Mathf.Sin(2f * Mathf.PI * 960f * vib * t);
            }
        }

        private static void Night(float[] d)
        {
            Wind(d, 6, 0.02f, 1, 0.12f);
            var rng = new System.Random(303);
            // grilos: rajadas de 3 a 5 pulsinhos agudos
            for (int i = 0; i < 9; i++)
            {
                float at = i * (LoopSeconds / 9f) + (float)rng.NextDouble() * 0.3f;
                int pulses = 3 + rng.Next(3);
                var pulse = Synth.Tone(4300f, 0.025f, 0.25f);
                for (int p = 0; p < pulses; p++) AddWrap(d, pulse, (int)((at + p * 0.045f) * Synth.SampleRate));
            }
            // coruja: dois "hu" graves, só de vez em quando
            AddWrap(d, Synth.Sweep(420f, 380f, 0.35f, 0.45f), (int)(1.5f * Synth.SampleRate));
            AddWrap(d, Synth.Sweep(400f, 330f, 0.5f, 0.45f), (int)(2.1f * Synth.SampleRate));
            AddWrap(d, Synth.Sweep(420f, 380f, 0.35f, 0.45f), (int)(5.6f * Synth.SampleRate));
            AddWrap(d, Synth.Sweep(400f, 330f, 0.5f, 0.45f), (int)(6.2f * Synth.SampleRate));
        }

        private static void Desert(float[] d)
        {
            // vento seco: chiado mais agudo que o da montanha, em rajadas, e grãos de areia batendo
            Wind(d, 7, 0.35f, 2, 0.35f);
            Wind(d, 8, 0.06f, 1, 0.5f, 0.3f);
            var rng = new System.Random(404);
            for (int i = 0; i < 40; i++)
            {
                float at = (float)(rng.NextDouble() * LoopSeconds);
                AddWrap(d, Synth.Noise(0.012f, 0.18f, 0.7f), (int)(at * Synth.SampleRate));
            }
        }

        private static void Volcano(float[] d)
        {
            // ronco grave: 40 Hz * 8 s = ciclos inteiros
            Hum(d, 40f, 0.45f, 1);
            Hum(d, 60f, 0.15f, 2);
            Wind(d, 9, 0.015f, 2, 0.35f);
            var rng = new System.Random(505);
            // borbulhas: "blob" que sobe de altura, às vezes duas seguidas
            for (int i = 0; i < 12; i++)
            {
                float at = i * (LoopSeconds / 12f) + (float)rng.NextDouble() * 0.4f;
                float f = 90f + (float)rng.NextDouble() * 80f;
                AddWrap(d, Synth.Sweep(f, f * 2.2f, 0.09f, 0.55f), (int)(at * Synth.SampleRate));
                if (rng.Next(2) == 0) AddWrap(d, Synth.Sweep(f * 1.3f, f * 2.8f, 0.07f, 0.4f), (int)((at + 0.12f) * Synth.SampleRate));
            }
        }

        private static void Ice(float[] d)
        {
            Wind(d, 10, 0.18f, 3, 0.5f);
            // vento agudo: 1440 e 1920 Hz * 8 s = ciclos inteiros, cada um sobe e desce num ritmo
            int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Synth.SampleRate;
                float a = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2f * t / LoopSeconds);
                float b = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 3f * t / LoopSeconds + 2f);
                d[i] += 0.07f * a * a * Mathf.Sin(2f * Mathf.PI * 1440f * t) + 0.05f * b * b * Mathf.Sin(2f * Mathf.PI * 1920f * t);
            }
            // estalinhos de gelo
            var rng = new System.Random(606);
            for (int i = 0; i < 5; i++)
                AddWrap(d, Synth.Sweep(5200f, 3800f, 0.03f, 0.3f), (int)((float)rng.NextDouble() * LoopSeconds * Synth.SampleRate));
        }

        private static void Swamp(float[] d)
        {
            Wind(d, 11, 0.02f, 1, 0.1f);
            var rng = new System.Random(707);
            // sapos: "croac" grave que desce, em pares
            for (int i = 0; i < 7; i++)
            {
                float at = i * (LoopSeconds / 7f) + (float)rng.NextDouble() * 0.5f;
                float f = 150f + (float)rng.NextDouble() * 90f;
                var croak = Synth.Sweep(f * 1.3f, f, 0.16f, 0.6f);
                AddWrap(d, croak, (int)(at * Synth.SampleRate));
                AddWrap(d, croak, (int)((at + 0.22f) * Synth.SampleRate));
            }
            // grilos, mais baixos que na noite
            for (int i = 0; i < 8; i++)
            {
                float at = i * (LoopSeconds / 8f) + 0.3f + (float)rng.NextDouble() * 0.3f;
                var pulse = Synth.Tone(3900f, 0.025f, 0.18f);
                for (int p = 0; p < 4; p++) AddWrap(d, pulse, (int)((at + p * 0.05f) * Synth.SampleRate));
            }
        }

        private static void CloudIslands(float[] d)
        {
            Wind(d, 12, 0.05f, 2, 0.3f);
            // sininhos: notas da escala pentatônica, curtinhas e com eco suave
            float[] notes = { 1568f, 1760f, 2093f, 2349f, 2637f };
            var rng = new System.Random(808);
            for (int i = 0; i < 10; i++)
            {
                float at = i * (LoopSeconds / 10f) + (float)rng.NextDouble() * 0.3f;
                var bell = Synth.Tone(notes[rng.Next(notes.Length)], 0.35f, 0.35f);
                for (int k = 0; k < bell.Length; k++) bell[k] *= Mathf.Exp(-k / (0.08f * Synth.SampleRate));
                AddWrap(d, bell, (int)(at * Synth.SampleRate));
            }
        }

        /// <summary>Ruído filtrado cujo volume oscila "cycles" vezes no laço (emenda perfeita no ritmo).</summary>
        private static void Wind(float[] d, int seed, float lowpass, int cycles, float gain, float phase = 0f)
        {
            var rng = new System.Random(seed);
            float y = 0f;
            int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0);
                y += lowpass * (x - y);
                float t = (float)i / n;
                float swell = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * (cycles * t + phase));
                d[i] += y * (1f + 2f * (1f - lowpass)) * swell * gain;
            }
        }

        /// <summary>Senoide contínua; freq * 8 s deve ser inteiro para fechar o laço.</summary>
        private static void Hum(float[] d, float freq, float gain, int swellCycles)
        {
            int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Synth.SampleRate;
                float swell = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * swellCycles * t / LoopSeconds);
                d[i] += gain * swell * Mathf.Sin(2f * Mathf.PI * freq * t);
            }
        }

        /// <summary>Soma o som no laço; o que passa do fim volta para o começo.</summary>
        private static void AddWrap(float[] into, float[] part, int start)
        {
            for (int i = 0; i < part.Length; i++) into[(start + i) % into.Length] += part[i];
        }

        /// <summary>Normaliza o pico em PeakVolume e zera as pontas com uma descida curta.</summary>
        private static void Finish(float[] d)
        {
            float peak = 0f;
            for (int i = 0; i < d.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            float k = peak > 1e-6f ? PeakVolume / peak : 0f;
            int fade = (int)(EdgeFadeSeconds * Synth.SampleRate);
            for (int i = 0; i < d.Length; i++)
            {
                float edge = 1f;
                if (i < fade) edge = (float)i / fade;
                else if (d.Length - 1 - i < fade) edge = (float)(d.Length - 1 - i) / fade;
                d[i] *= k * edge;
            }
        }
    }
}
