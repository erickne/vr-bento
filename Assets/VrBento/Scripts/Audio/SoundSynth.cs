using System;
using System.Collections.Generic;
using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Sons gerados por código (sem arquivos nem licenças). Para usar gravações
    /// reais depois, basta trocar estas funções por AudioClips importados.
    /// </summary>
    public static class SoundSynth
    {
        private const int Rate = 22050;

        // Cada som é gerado uma vez só, para a memória não crescer a cada rodada.
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        public static AudioClip Bird() => Make("bird", 2.4f, t =>
        {
            var chirp = t % 0.3f;
            return t < 0.9f ? Tone(2400f + 5000f * chirp, t) * Pulse(chirp, 0.18f) * 0.6f : 0f;
        });

        public static AudioClip Frog() => Make("frog", 2.0f, t =>
            t < 0.7f ? Mathf.Sign(Tone(140f, t)) * Mathf.Abs(Tone(14f, t)) * Pulse(t % 0.35f, 0.3f) * 0.35f : 0f);

        public static AudioClip Owl() => Make("owl", 3.5f, t =>
        {
            var hoot = t % 0.8f;
            return t < 1.6f ? Tone(390f - 40f * hoot, t) * Pulse(hoot, 0.55f) * 0.7f : 0f;
        });

        public static AudioClip Cricket() => Make("cricket", 1.6f, t =>
            t < 0.6f ? Tone(4200f, t) * Pulse(t % 0.06f, 0.03f) * 0.35f : 0f);

        public static AudioClip Cat() => Make("cat", 3.0f, t =>
            t < 0.9f ? Tone(650f - 220f * Mathf.Abs(t - 0.35f), t) * Pulse(t, 0.9f) * 0.5f : 0f);

        /// <summary>Sininho: três parciais que somem devagar.</summary>
        public static AudioClip Bell() => Make("bell", 1.4f, t =>
            (Tone(1318f, t) * 0.5f + Tone(2637f, t) * 0.25f + Tone(3951f, t) * 0.12f) * Mathf.Exp(-3.5f * t));

        /// <summary>Nota curta de uma bolinha do jogo de melodia.</summary>
        public static AudioClip Note(float hz) => Make("note" + (int)hz, 0.7f, t => Tone(hz, t) * Mathf.Exp(-4f * t) * 0.8f);

        /// <summary>Resposta errada: zumbido grave e curto.</summary>
        public static AudioClip Buzz() => Make("buzz", 0.4f, t => Mathf.Sign(Tone(110f, t)) * 0.3f * Mathf.Exp(-5f * t));

        /// <summary>Fogueira: estalos aleatórios sobre um chiado fraco, em loop.</summary>
        public static AudioClip Crackle()
        {
            var noise = new System.Random(11);
            return Make("crackle", 4f, t =>
            {
                var white = (float)noise.NextDouble() * 2f - 1f;
                var pop = noise.NextDouble() < 0.0015 ? 1.5f : 0f;
                return white * 0.04f + pop * white;
            });
        }

        public static AudioClip Found() => Make("found", 0.6f, t =>
            Tone(t < 0.2f ? 660f : t < 0.4f ? 880f : 1100f, t) * Pulse(t % 0.2f, 0.2f) * 0.5f);

        public static AudioClip Fanfare()
        {
            float[] notes = { 523f, 659f, 784f, 1047f, 784f, 1047f };
            return Make("fanfare", 1.5f, t =>
                Tone(notes[Mathf.Min((int)(t / 0.25f), notes.Length - 1)], t) * Pulse(t % 0.25f, 0.25f) * 0.5f);
        }

        /// <summary>Passos na grama: baque do calcanhar e depois o farfalhar.</summary>
        public static AudioClip[] GrassSteps()
        {
            var steps = new AudioClip[4];
            for (var i = 0; i < steps.Length; i++)
            {
                var noise = new System.Random(10 + i);
                var low = 0f;
                var high = 0f;
                var rustle = 0.04f + i * 0.008f;
                steps[i] = Make("step" + i, 0.22f, t =>
                {
                    var white = (float)noise.NextDouble() * 2f - 1f;
                    low += 0.08f * (white - low);
                    high += 0.6f * (white - high);
                    var thud = low * Mathf.Exp(-35f * t) * 2.5f;
                    var leaves = t > rustle ? (white - high) * Mathf.Exp(-28f * (t - rustle)) * 0.9f : 0f;
                    return thud + leaves;
                });
            }
            return steps;
        }

        /// <summary>Trilha de fundo em loop: melodia pentatônica calma sobre um baixo.</summary>
        public static AudioClip Music()
        {
            const float beat = 0.5f;
            float[] melody =
            {
                523f, 659f, 784f, 659f, 880f, 784f, 659f, 0f, 587f, 659f, 784f, 880f, 784f, 659f, 587f, 0f,
                523f, 659f, 784f, 1047f, 880f, 784f, 659f, 0f, 587f, 784f, 659f, 587f, 523f, 0f, 523f, 0f,
            };
            float[] bass = { 131f, 110f, 87f, 98f, 131f, 110f, 98f, 131f };
            return Make("music", melody.Length * beat, t =>
            {
                var step = (int)(t / beat) % melody.Length;
                var inBeat = t % beat;
                var lead = melody[step] > 0f ? Tone(melody[step], t) * Mathf.Exp(-5f * inBeat) * Pulse(inBeat, beat) : 0f;
                var bar = t % (beat * 4f);
                var low = Tone(bass[step / 4], t) * Pulse(bar, beat * 4f);
                return lead * 0.4f + low * 0.3f;
            });
        }

        /// <summary>
        /// Chamado de bicho: pulsos de tom que sobem ou descem (sweep, em Hz) a cada "period" segundos.
        /// Cada bicho usa números diferentes para soar diferente.
        /// </summary>
        public static AudioClip Call(string name, float hz, float sweep, float period, float pulse, float seconds, bool harsh = false) =>
            Make(name, seconds, t =>
            {
                var local = t % period;
                var tone = Tone(hz + sweep * Mathf.Min(local / pulse, 1f), t);
                if (harsh) tone = 0.5f * tone + 0.5f * Mathf.Sign(tone);
                return t < seconds * 0.6f ? tone * Pulse(local, pulse) * 0.5f : 0f;
            });

        /// <summary>Som de ambiente em loop: ruído filtrado (smooth), um zumbido grave (hum) e gotas.</summary>
        public static AudioClip Ambience(string name, float smooth, float hum = 0f, bool drips = false)
        {
            const float seconds = 8f;
            var noise = new System.Random(name.Length * 7);
            var low = 0f;
            return Make(name, seconds, t =>
            {
                low += smooth * ((float)noise.NextDouble() * 2f - 1f - low);
                var edge = Mathf.Min(1f, Mathf.Min(t, seconds - t) / 0.5f);
                var sound = low * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / seconds)) * edge;
                if (hum > 0f) sound += Tone(hum, t) * 0.12f * edge;
                if (drips) sound += Tone(1400f - 500f * (t % 1.7f), t) * Mathf.Exp(-40f * (t % 1.7f)) * 0.3f * edge;
                return sound;
            });
        }

        /// <summary>Vento de fundo em loop: ruído filtrado com volume ondulando.</summary>
        public static AudioClip Wind()
        {
            const float seconds = 8f;
            var noise = new System.Random(2);
            var smooth = 0f;
            return Make("wind", seconds, t =>
            {
                smooth += 0.03f * ((float)noise.NextDouble() * 2f - 1f - smooth);
                // Zera nas pontas para o loop não estalar.
                var edge = Mathf.Min(1f, Mathf.Min(t, seconds - t) / 0.5f);
                return smooth * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / seconds)) * edge;
            });
        }

        private static float Tone(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);

        /// <summary>Envelope de meio seno: começa e termina em silêncio.</summary>
        private static float Pulse(float t, float length) => t < length ? Mathf.Sin(Mathf.PI * t / length) : 0f;

        private static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;

            var samples = new float[(int)(seconds * Rate)];
            for (var i = 0; i < samples.Length; i++)
                samples[i] = Mathf.Clamp(wave((float)i / Rate), -1f, 1f);
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            Cache[name] = clip;
            return clip;
        }
    }
}
