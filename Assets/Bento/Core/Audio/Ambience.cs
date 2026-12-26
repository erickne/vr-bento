using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Sons de fundo de cada lugar, em camadas (vento, passarinhos, água, gotas...). Cada camada é um laço gerado
    /// por código, com duração própria (as camadas não repetem juntas) e emenda cruzada (sem estalo nem buraco).
    /// </summary>
    public static class Ambience
    {
        /// <summary>Duração do laço antigo de um lugar inteiro (Clip/Build), em segundos.</summary>
        public const float LoopSeconds = 8f;
        /// <summary>Volume de pico de cada laço (0 a 1): fica baixo para não brigar com a música.</summary>
        public const float PeakVolume = 0.25f;
        /// <summary>Taxa das camadas em tempo de jogo: metade da dos efeitos (fundo não precisa de agudo fino; metade da memória).</summary>
        public const int LayerRate = Synth.SampleRate / 2;
        private const float EdgeFadeSeconds = 0.02f;   // laço antigo: amostra zero nas pontas
        private const float SeamSeconds = 0.5f;         // camadas: meio segundo de emenda cruzada
        /// <summary>Corte (Hz) do passa-alta de toda camada: o alto-falante do iPad não toca grave, devolve só "brrr".</summary>
        public const float LayerHighPassHz = 80f;
        /// <summary>Volume médio (RMS, 0 a 1) máximo de uma camada: o pico fixo deixava as de grave contínuo bem mais altas que o resto.</summary>
        public const float LayerMaxRms = 0.05f;      // -26 dBFS
        /// <summary>Volume médio máximo das camadas de zumbido contínuo (caverna, vulcão, espaço): ficam bem baixinho.</summary>
        public const float DroneMaxRms = 0.03f;      // -30,5 dBFS

        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, AudioClip> LayerCache = new Dictionary<string, AudioClip>();

        /// <summary>Os sons de fundo que existem; um tema escolhe um deles (ThemeDef.Ambience).</summary>
        public static readonly string[] Sounds =
            { "forest", "cave", "lake", "mountain", "night", "desert", "volcano", "ice", "swamp", "clouds", "space", "mars", "candy", "hum" };

        /// <summary>Uma camada de um lugar: o nome do laço e o volume dela (0 a 1).</summary>
        public readonly struct Layer
        {
            public readonly string Name;
            public readonly float Gain;
            public Layer(string name, float gain) { Name = name; Gain = gain; }
        }

        private static Layer L(string n, float g) => new Layer(n, g);

        // Camadas de cada lugar: claro e brincalhão na floresta/lago/nuvens/doce; ventoso e vazio no alto, deserto e gelo;
        // eco, grave e um tiquinho misterioso (nunca de dar medo) em caverna, vulcão, pântano e noite.
        private static readonly Dictionary<string, Layer[]> Places = new Dictionary<string, Layer[]>
        {
            { "forest", new[] { L("wind", 0.45f), L("birds", 0.8f), L("insects", 0.3f) } },
            { "lake", new[] { L("wind", 0.35f), L("water", 0.9f), L("birds", 0.4f) } },
            { "clouds", new[] { L("wind", 0.7f), L("bells", 0.55f), L("birds", 0.2f) } },
            { "candy", new[] { L("bells", 0.7f), L("birds", 0.5f), L("wind", 0.25f) } },
            { "mountain", new[] { L("gust", 0.85f), L("wind", 0.5f), L("birds", 0.15f) } },
            { "desert", new[] { L("wind", 0.6f), L("sand", 0.7f), L("gust", 0.25f) } },
            { "mars", new[] { L("sand", 0.6f), L("gust", 0.4f), L("blips", 0.3f) } },
            { "ice", new[] { L("icewind", 0.7f), L("wind", 0.6f), L("icecrack", 0.5f) } },
            { "night", new[] { L("crickets", 0.8f), L("owls", 0.55f), L("wind", 0.25f) } },
            { "swamp", new[] { L("frogs", 0.8f), L("mud", 0.5f), L("crickets", 0.35f), L("wind", 0.15f) } },
            { "cave", new[] { L("rumble", 0.6f), L("drips", 0.8f) } },
            { "volcano", new[] { L("lava", 0.9f), L("rumble", 0.4f), L("wind", 0.15f) } },
            { "space", new[] { L("spacehum", 0.8f), L("blips", 0.6f) } },
            // salas amarelas (cartão 104): só o zumbido baixo das lâmpadas e um ronco longe
            { "hum", new[] { L("spacehum", 0.7f), L("rumble", 0.2f) } },
        };

        /// <summary>Duração de cada laço, em segundos (todas diferentes: juntas, só repetem depois de muito tempo).</summary>
        private static readonly Dictionary<string, float> Lengths = new Dictionary<string, float>
        {
            { "wind", 9f }, { "gust", 10f }, { "birds", 11f }, { "insects", 7f }, { "crickets", 6f }, { "owls", 13f },
            { "water", 9f }, { "drips", 13f }, { "rumble", 10f }, { "lava", 10f }, { "icewind", 8f }, { "icecrack", 12f },
            { "frogs", 9f }, { "mud", 7f }, { "sand", 8f }, { "bells", 10f }, { "spacehum", 10f }, { "blips", 11f },
            // Fontes de lugar (tocham num ponto do mundo): fogueira, tocha, lava parada, cachoeira.
            { "fire", 4f }, { "waterfall", 5f }, { "lavapool", 6f },
        };

        /// <summary>Todas as camadas que existem (inclusive as de ponto do mundo).</summary>
        public static IEnumerable<string> LayerNames => Lengths.Keys;

        /// <summary>O som que de fato toca no tema (vem do ThemeRegistry; desconhecido vira "forest").</summary>
        public static string Normalize(string theme)
        {
            if (!string.IsNullOrEmpty(theme) && System.Array.IndexOf(Sounds, theme) >= 0) return theme;
            var sound = ThemeRegistry.Get(theme).Ambience;
            return System.Array.IndexOf(Sounds, sound) >= 0 ? sound : "forest";
        }

        /// <summary>As camadas do lugar (já normalizado).</summary>
        public static Layer[] LayersOf(string sound) => Places.TryGetValue(sound ?? "", out var l) ? l : Places["forest"];

        /// <summary>Lugar fechado (eco nos efeitos, sem vento de altura).</summary>
        public static bool Echoes(string sound) => sound == "cave" || sound == "volcano" || sound == "hum";
        /// <summary>Lugar escuro: efeitos um tiquinho mais graves.</summary>
        public static bool Dark(string sound) => sound == "cave" || sound == "volcano" || sound == "night" || sound == "swamp";
        /// <summary>Lugar claro: efeitos um tiquinho mais agudos e alegres.</summary>
        public static bool Bright(string sound) => sound == "forest" || sound == "lake" || sound == "clouds" || sound == "candy";
        /// <summary>Lugar aberto, onde subir alto aumenta o vento.</summary>
        public static bool Outdoor(string sound) => !Echoes(sound) && sound != "space";

        /// <summary>O laço antigo do tema (todas as camadas juntas em 8 s), criado uma vez só por tema.</summary>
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

        /// <summary>As amostras do lugar inteiro em 8 s (para teste, para gravar WAV e para Clip).</summary>
        public static float[] Build(string theme)
        {
            theme = Normalize(theme);
            int n = (int)(LoopSeconds * Synth.SampleRate);
            var data = new float[n];
            foreach (var layer in LayersOf(theme))
            {
                var part = Render(layer.Name, LoopSeconds);
                for (int i = 0; i < n; i++) data[i] += part[i] * layer.Gain;
            }
            Finish(data);
            return data;
        }

        /// <summary>O laço de uma camada, em LayerRate, criado uma vez só.</summary>
        public static AudioClip LayerClip(string layer)
        {
            if (LayerCache.TryGetValue(layer, out var clip) && clip != null) return clip;
            var data = BuildLayer(layer);
            clip = AudioClip.Create("ambience_layer_" + layer, data.Length, 1, LayerRate, false);
            clip.SetData(data, 0);
            LayerCache[layer] = clip;
            return clip;
        }

        /// <summary>As amostras de uma camada em LayerRate, com pico PeakVolume e emenda cruzada.</summary>
        public static float[] BuildLayer(string layer)
        {
            float seconds = Lengths.TryGetValue(layer, out var s) ? s : LoopSeconds;
            var full = Render(layer, seconds);
            // sem grave: o que sobra abaixo de 80 Hz só faz o alto-falante zumbir
            HighPass(full, LayerHighPassHz, Synth.SampleRate);
            // metade da taxa: média de duas em duas (já tira o agudo que não cabe); o pico é acertado depois
            var half = new float[full.Length / 2];
            for (int i = 0; i < half.Length; i++) half[i] = 0.5f * (full[2 * i] + full[2 * i + 1]);
            Normalize(half, PeakVolume);
            CapRms(half, IsDrone(layer) ? DroneMaxRms : LayerMaxRms);
            return half;
        }

        /// <summary>Camadas feitas de tom contínuo (zumbido): as que mais cansam o ouvido.</summary>
        public static bool IsDrone(string layer) => layer == "rumble" || layer == "spacehum" || layer == "lava" || layer == "lavapool";

        /// <summary>Se o volume médio passa de max, abaixa o laço inteiro até max (nunca sobe).</summary>
        private static void CapRms(float[] d, float max)
        {
            float rms = Synth.Rms(d);
            if (rms <= max || rms <= 1e-6f) return;
            Synth.Gain(d, max / rms);
        }

        /// <summary>
        /// Passa-alta de dois polos, circular: o laço é filtrado três vezes seguidas e fica a do meio, então o fim
        /// ainda emenda no começo sem degrau.
        /// </summary>
        public static void HighPass(float[] d, float hz, int rate)
        {
            int n = d.Length;
            if (n == 0) return;
            float rc = 1f / (2f * Mathf.PI * hz), dt = 1f / rate, a = rc / (rc + dt);
            var y = new float[n * 3];
            for (int i = 0; i < y.Length; i++) y[i] = d[i % n];
            for (int pass = 0; pass < 2; pass++)
            {
                float prevX = y[0], prevY = 0f;
                for (int i = 0; i < y.Length; i++)
                {
                    float x = y[i];
                    prevY = a * (prevY + x - prevX);
                    prevX = x;
                    y[i] = prevY;
                }
            }
            System.Array.Copy(y, n, d, 0, n);
        }

        /// <summary>Gera a camada em Synth.SampleRate com "seconds" de laço já emendado.</summary>
        private static float[] Render(string layer, float seconds)
        {
            int n = (int)(seconds * Synth.SampleRate);
            int seam = Mathf.Min(n / 4, (int)(SeamSeconds * Synth.SampleRate));
            var d = new float[n];
            int seed = StableSeed(layer);
            switch (layer)
            {
                case "wind": Bed(d, seam, seed, 0.035f, 2, 0.4f); break;
                case "gust":
                    Bed(d, seam, seed, 0.1f, 3, 0.75f);
                    Whistle(d, Mathf.Round(960f * seconds) / seconds, 0.1f, 2);
                    break;
                case "birds": Birds(d, seed, 14f * seconds / 8f); break;
                case "insects": Insects(d, seam, seed); break;
                case "crickets": Crickets(d, seed, 4300f, 0.25f, seconds); break;
                case "owls": Owls(d, seconds); break;
                case "water":
                    Bed(d, seam, seed, 0.04f, 4, 0.9f);
                    Bed(d, seam, seed + 1, 0.12f, 4, 0.22f, 0.4f);
                    Scatter(d, seed, (int)seconds, (r) => Synth.Sweep(500f + 300f * (float)r.NextDouble(), 260f, 0.06f, 0.18f));
                    break;
                case "drips": Drips(d, seed, seconds); break;
                case "rumble":
                    // ronco longe: ruído grave com um tom de 110 Hz por baixo (o de 55 Hz virava "brrr" no alto-falante pequeno)
                    Hum(d, 110f, 0.06f, 1, seconds); Hum(d, 165f, 0.02f, 2, seconds);
                    Bed(d, seam, seed, 0.03f, 1, 0.9f);
                    break;
                case "lava": Lava(d, seam, seed, seconds); break;
                case "icewind": IceWind(d, seam, seed, seconds); break;
                case "icecrack":
                    Scatter(d, seed, 4, (r) => Synth.Sequence(Synth.Sweep(5200f, 3800f, 0.03f, 0.3f), Synth.Noise(0.05f, 0.15f, 0.5f, r.Next())));
                    break;
                case "frogs": Frogs(d, seed, seconds); break;
                case "mud":
                    Scatter(d, seed, (int)(seconds * 1.2f), (r) => { float f = 120f + 80f * (float)r.NextDouble(); return Synth.Sweep(f, f * 2.4f, 0.08f, 0.45f); });
                    break;
                case "sand":
                    Bed(d, seam, seed, 0.35f, 2, 0.25f);
                    Scatter(d, seed + 1, (int)(seconds * 5), (r) => Synth.Noise(0.012f, 0.18f, 0.7f, r.Next()));
                    break;
                case "bells": Bells(d, seed, seconds); break;
                case "spacehum":
                    Hum(d, 100f, 0.08f, 1, seconds); Hum(d, 150f, 0.05f, 2, seconds); Hum(d, 200f, 0.02f, 3, seconds);
                    Bed(d, seam, seed, 0.04f, 1, 0.8f);
                    break;
                case "blips": Blips(d, seed, seconds); break;
                case "fire":
                    Bed(d, seam, seed, 0.05f, 2, 0.35f);
                    Scatter(d, seed + 1, (int)(seconds * 7), (r) => Synth.Noise(0.01f + 0.02f * (float)r.NextDouble(), 0.3f + 0.3f * (float)r.NextDouble(), 0.85f, r.Next()));
                    break;
                case "waterfall": Bed(d, seam, seed, 0.3f, 1, 0.6f); Bed(d, seam, seed + 1, 0.05f, 2, 0.5f); break;
                case "lavapool": Lava(d, seam, seed, seconds); break;
                default: Bed(d, seam, seed, 0.035f, 2, 0.4f); break;
            }
            return d;
        }

        // ---------- Camadas ----------

        private static void Birds(float[] d, int seed, float count)
        {
            float seconds = (float)d.Length / Synth.SampleRate;
            var rng = new System.Random(seed);
            for (int i = 0; i < (int)count; i++)
            {
                float at = (float)(rng.NextDouble() * seconds);
                float f = 1800f + (float)rng.NextDouble() * 2200f;
                bool rising = rng.Next(2) == 0;
                var chirp = Synth.Sweep(f, rising ? f * 1.25f : f * 0.8f, 0.07f + (float)rng.NextDouble() * 0.06f, 0.5f);
                AddWrap(d, chirp, (int)(at * Synth.SampleRate));
                if (rng.Next(3) == 0) AddWrap(d, chirp, (int)((at + 0.13f) * Synth.SampleRate)); // pio duplo
            }
        }

        private static void Insects(float[] d, int seam, int seed)
        {
            // bichinhos ao longe: chiado agudo bem fino que vai e vem devagar (duas ondas lentas, nada de pulsar rápido).
            // Antes o chiado pulsava 30 vezes por segundo: era o "brrrrr" que a criança ouvia na floresta.
            var bed = new float[d.Length];
            Bed(bed, seam, seed, 0.9f, 3, 0.12f);
            HighPass(bed, 3000f, Synth.SampleRate);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / d.Length;
                float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2f * t) * Mathf.Sin(2f * Mathf.PI * 3f * t + 1f);
                d[i] += bed[i] * swell * swell * 2f;
            }
        }

        private static void Crickets(float[] d, int seed, float hz, float gain, float seconds)
        {
            var rng = new System.Random(seed);
            int bursts = (int)(seconds * 1.2f);
            for (int i = 0; i < bursts; i++)
            {
                float at = i * (seconds / bursts) + (float)rng.NextDouble() * 0.3f;
                int pulses = 3 + rng.Next(3);
                var pulse = Synth.Tone(hz + 200f * (float)rng.NextDouble(), 0.025f, gain);
                for (int p = 0; p < pulses; p++) AddWrap(d, pulse, (int)((at + p * 0.045f) * Synth.SampleRate));
            }
        }

        private static void Owls(float[] d, float seconds)
        {
            // coruja: dois "hu" graves, só de vez em quando (longe e calma)
            AddWrap(d, Synth.Sweep(420f, 380f, 0.35f, 0.45f), (int)(1.5f * Synth.SampleRate));
            AddWrap(d, Synth.Sweep(400f, 330f, 0.5f, 0.45f), (int)(2.1f * Synth.SampleRate));
            AddWrap(d, Synth.Sweep(410f, 370f, 0.35f, 0.4f), (int)(seconds * 0.65f * Synth.SampleRate));
            AddWrap(d, Synth.Sweep(390f, 320f, 0.5f, 0.4f), (int)((seconds * 0.65f + 0.6f) * Synth.SampleRate));
        }

        private static void Drips(float[] d, int seed, float seconds)
        {
            var rng = new System.Random(seed);
            int count = (int)(seconds * 0.8f);
            for (int i = 0; i < count; i++)
            {
                float at = i * (seconds / count) + (float)rng.NextDouble() * 0.8f;
                float f = 700f + (float)rng.NextDouble() * 600f;
                var drop = Synth.Echo(Synth.Sweep(f * 1.4f, f * 0.7f, 0.06f, 0.6f), 0.27f, 0.45f, 3);
                AddWrap(d, drop, (int)(at * Synth.SampleRate));
            }
        }

        private static void Lava(float[] d, int seam, int seed, float seconds)
        {
            Hum(d, 100f, 0.06f, 1, seconds);
            Hum(d, 120f, 0.03f, 2, seconds);
            Bed(d, seam, seed, 0.03f, 2, 0.9f);
            var rng = new System.Random(seed + 5);
            int count = (int)(seconds * 1.5f);
            for (int i = 0; i < count; i++)
            {
                float at = i * (seconds / count) + (float)rng.NextDouble() * 0.4f;
                float f = 90f + (float)rng.NextDouble() * 80f;
                AddWrap(d, Synth.Sweep(f, f * 2.2f, 0.09f, 0.55f), (int)(at * Synth.SampleRate));
                if (rng.Next(2) == 0) AddWrap(d, Synth.Sweep(f * 1.3f, f * 2.8f, 0.07f, 0.4f), (int)((at + 0.12f) * Synth.SampleRate));
            }
        }

        private static void IceWind(float[] d, int seam, int seed, float seconds)
        {
            Bed(d, seam, seed, 0.18f, 3, 0.45f);
            // assobio agudo: frequências com ciclos inteiros no laço, cada uma sobe e desce no seu ritmo
            float a1 = Mathf.Round(1440f * seconds) / seconds, a2 = Mathf.Round(1920f * seconds) / seconds;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Synth.SampleRate;
                float a = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2f * t / seconds);
                float b = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 3f * t / seconds + 2f);
                d[i] += 0.07f * a * a * Mathf.Sin(2f * Mathf.PI * a1 * t) + 0.05f * b * b * Mathf.Sin(2f * Mathf.PI * a2 * t);
            }
        }

        private static void Frogs(float[] d, int seed, float seconds)
        {
            var rng = new System.Random(seed);
            int count = (int)(seconds * 0.9f);
            for (int i = 0; i < count; i++)
            {
                float at = i * (seconds / count) + (float)rng.NextDouble() * 0.5f;
                float f = 150f + (float)rng.NextDouble() * 90f;
                var croak = Synth.Sweep(f * 1.3f, f, 0.16f, 0.6f);
                AddWrap(d, croak, (int)(at * Synth.SampleRate));
                AddWrap(d, croak, (int)((at + 0.22f) * Synth.SampleRate));
            }
        }

        private static void Bells(float[] d, int seed, float seconds)
        {
            float[] notes = { 1568f, 1760f, 2093f, 2349f, 2637f };   // pentatônica: nunca desafina com a música
            var rng = new System.Random(seed);
            int count = (int)(seconds * 1.1f);
            for (int i = 0; i < count; i++)
            {
                float at = i * (seconds / count) + (float)rng.NextDouble() * 0.3f;
                AddWrap(d, Synth.Bell(notes[rng.Next(notes.Length)], 0.35f, 0.35f, 0.08f), (int)(at * Synth.SampleRate));
            }
        }

        private static void Blips(float[] d, int seed, float seconds)
        {
            // bipes de nave: notinhas curtas com eco, como um painel conversando sozinho
            float[] notes = { 880f, 1175f, 1319f, 1760f, 1568f };
            var rng = new System.Random(seed);
            int count = (int)(seconds * 0.7f);
            for (int i = 0; i < count; i++)
            {
                float at = i * (seconds / count) + (float)rng.NextDouble() * 0.5f;
                var blip = Synth.Tone(notes[rng.Next(notes.Length)], 0.05f, 0.3f);
                if (rng.Next(2) == 0) blip = Synth.Sequence(blip, Synth.Tone(notes[rng.Next(notes.Length)], 0.05f, 0.25f));
                AddWrap(d, Synth.Echo(blip, 0.18f, 0.35f, 2), (int)(at * Synth.SampleRate));
            }
        }

        // ---------- Peças ----------

        /// <summary>Ruído filtrado com emenda cruzada, cujo volume oscila "cycles" vezes no laço.</summary>
        private static void Bed(float[] d, int seam, int seed, float lowpass, int cycles, float gain, float phase = 0f)
        {
            int n = d.Length;
            var raw = new float[n + seam];
            var rng = new System.Random(seed);
            float y = 0f, k = 1f + 2f * (1f - lowpass);
            for (int i = 0; i < raw.Length; i++)
            {
                y += lowpass * ((float)(rng.NextDouble() * 2.0 - 1.0) - y);
                raw[i] = y * k;
            }
            // as primeiras "seam" amostras viram a mistura do fim que passou com o começo: o laço fecha sem degrau
            for (int i = 0; i < seam; i++)
            {
                float t = (float)i / seam;
                raw[i] = raw[i] * Mathf.Sqrt(t) + raw[n + i] * Mathf.Sqrt(1f - t);
            }
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float swell = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * (cycles * t + phase));
                d[i] += raw[i] * swell * gain;
            }
        }

        /// <summary>Assobio de vento (frequência com ciclos inteiros no laço) que sobe e desce.</summary>
        private static void Whistle(float[] d, float hz, float gain, int cycles)
        {
            int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Synth.SampleRate;
                float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * cycles * i / n - 1f);
                d[i] += gain * swell * swell * Mathf.Sin(2f * Mathf.PI * hz * t);
            }
        }

        /// <summary>Senoide contínua; freq * segundos deve ser inteiro para fechar o laço.</summary>
        private static void Hum(float[] d, float freq, float gain, int swellCycles, float seconds)
        {
            int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Synth.SampleRate;
                float swell = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * swellCycles * t / seconds);
                d[i] += gain * swell * Mathf.Sin(2f * Mathf.PI * freq * t);
            }
        }

        /// <summary>Espalha "count" sons gerados por make em lugares sorteados do laço.</summary>
        private static void Scatter(float[] d, int seed, int count, System.Func<System.Random, float[]> make)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++) AddWrap(d, make(rng), rng.Next(d.Length));
        }

        /// <summary>Semente fixa pelo nome (o hash de string do .NET muda a cada execução).</summary>
        private static int StableSeed(string name)
        {
            int h = 17;
            foreach (char c in name) h = h * 31 + c;
            return h & 0xffff;
        }

        /// <summary>Soma o som no laço; o que passa do fim volta para o começo.</summary>
        private static void AddWrap(float[] into, float[] part, int start)
        {
            for (int i = 0; i < part.Length; i++) into[(start + i) % into.Length] += part[i];
        }

        private static void Normalize(float[] d, float peakTarget)
        {
            float peak = Synth.Peak(d);
            float k = peak > 1e-6f ? peakTarget / peak : 0f;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

        /// <summary>Normaliza o pico em PeakVolume e zera as pontas com uma descida curta (laço antigo).</summary>
        private static void Finish(float[] d)
        {
            Normalize(d, PeakVolume);
            int fade = (int)(EdgeFadeSeconds * Synth.SampleRate);
            for (int i = 0; i < d.Length; i++)
            {
                float edge = 1f;
                if (i < fade) edge = (float)i / fade;
                else if (d.Length - 1 - i < fade) edge = (float)(d.Length - 1 - i) / fade;
                d[i] *= edge;
            }
        }
    }
}
