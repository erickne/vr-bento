using UnityEngine;

namespace Bento.Core
{
    /// <summary>Músicas de fundo geradas por código.</summary>
    public static class Music
    {
        private const int Bpm = 90;
        private const int Bars = 16;
        private const int BeatsPerBar = 4;
        // Pentatônica de dó maior (Hz): C4 D4 E4 G4 A4 C5 D5 E5 G5 A5
        private static readonly float[] Scale =
            { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f, 523.25f, 587.33f, 659.25f, 783.99f, 880.00f };
        // Baixo (Hz) por compasso: C2 e G1 e A1 alternando, notas da própria escala.
        private static readonly float[] Bass = { 65.41f, 49.00f, 55.00f, 49.00f };

        private static AudioClip _calm;

        /// <summary>Temas (pastas de Resources/Music) que têm música própria, além do menu.</summary>
        public static readonly string[] Themes =
            { "forest", "cave", "night", "lake", "mountain", "desert", "volcano", "ice", "swamp", "clouds" };

        private const string Root = "Music/";
        private const string FallbackTheme = "forest"; // tema sem pasta toca a da floresta
        private const string MenuTheme = "menu";       // título e mapa

        /// <summary>As músicas do menu (título e mapa); se não houver, as da floresta.</summary>
        public static AudioClip[] Playlist()
        {
            var clips = Load(MenuTheme);
            return clips.Length > 0 ? clips : Load(FallbackTheme);
        }

        /// <summary>
        /// As músicas gravadas do tema, em ordem de nome. Tema registrado toca as pastas do ThemeDef em sequência;
        /// outro nome toca a pasta de mesmo nome (como "menu"); sem música (ou nulo) cai em forest.
        /// </summary>
        public static AudioClip[] PlaylistFor(string theme)
        {
            var key = string.IsNullOrWhiteSpace(theme) ? FallbackTheme : theme.Trim().ToLowerInvariant();
            AudioClip[] clips;
            if (ThemeRegistry.TryGet(key, out var def) && def.Music.Length > 0)
            {
                var all = new System.Collections.Generic.List<AudioClip>();
                foreach (var folder in def.Music) all.AddRange(Load(folder));
                clips = all.ToArray();
            }
            else clips = Load(key);
            return clips.Length > 0 ? clips : Load(FallbackTheme);
        }

        // Carrega só a pasta do tema, em ordem de nome para o rodízio ser sempre o mesmo.
        // Pasta que não existe mas tem música gerada por código (space, mars, candy, boss) toca a gerada.
        private static AudioClip[] Load(string folder)
        {
            var clips = Resources.LoadAll<AudioClip>(Root + folder);
            System.Array.Sort(clips, (a, b) => string.CompareOrdinal(a.name, b.name));
            if (clips.Length == 0 && Tunes.ContainsKey(folder)) return new[] { Generated(folder) };
            return clips;
        }

        // ---------- Músicas geradas (cartão 103): lugares sem faixa gravada e a luta do chefão ----------

        private const string GeneratedPrefix = "music_";
        /// <summary>Volume médio (RMS) das geradas: o mesmo das gravadas (−21 dB, medido com ffmpeg volumedetect).</summary>
        public const float TargetRms = 0.089f;
        /// <summary>Pico máximo das geradas.</summary>
        public const float PeakCeiling = 0.7f;

        // Baixo uma oitava acima do da música calma e mais fraco: alto-falante pequeno não toca 50 Hz, e o grave
        // comia o volume médio (medido: acima de 250 Hz as geradas ficavam 3 dB abaixo das gravadas).
        private const float BassVolume = 0.13f;
        /// <summary>
        /// Nota de baixo mais grave que isto (Hz) sobe de oitava: o alto-falante do tablet não toca 50 Hz e devolve só
        /// um "brrr" (medido: 7 dos 15 chefões tinham baixo entre 49 e 77 Hz).
        /// </summary>
        public const float BassFloorHz = 82f;

        /// <summary>A nota de baixo sobe de oitava até passar de BassFloorHz (a nota é a mesma, só mais audível).</summary>
        public static float AudibleBass(float hz)
        {
            while (hz > 0f && hz < BassFloorHz) hz *= 2f;
            return hz;
        }

        /// <summary>A música da luta do chefão (nome em Generated).</summary>
        public const string Boss = "boss";

        // Receita de uma música: andamento, escala da melodia, baixo por compasso e jeito de tocar.
        // Timbre da melodia: nota macia, com a oitava de baixo junto (grossa), com a quinta junto (aberta) ou sino.
        private enum Lead { Soft, Octave, Fifth }

        private sealed class Tune
        {
            public int Bpm, Bars = 16, Seed;
            public float[] Scale, Bass;
            public bool Bells;          // melodia em sino (cai devagar) em vez de nota macia
            public float BellDecayS;    // s que o sino leva para cair
            public int RestOneIn;       // uma pausa a cada tantas notas (menor = mais ar)
            public bool HalfNotes;      // melodia em colcheias (corre mais)
            public int BassHitsPerBar;  // 1 = nota longa; 4 ou 8 = baixo marcado
            public float Drum;          // volume do tambor macio (0 = sem)
            public float Pad;           // volume do acorde longo de fundo (0 = sem)
            public Lead Voice;          // timbre da melodia
        }

        private static readonly System.Collections.Generic.Dictionary<string, Tune> Tunes = new System.Collections.Generic.Dictionary<string, Tune>
        {
            // Lua: devagar, sinos com ar entre eles e um acorde longo por baixo. Ré maior pentatônica.
            { "space", new Tune { Bpm = 66, Seed = 11, Bells = true, BellDecayS = 0.9f, RestOneIn = 3, BassHitsPerBar = 1, Pad = 0.07f,
                Scale = new[] { 293.66f, 329.63f, 369.99f, 440f, 493.88f, 587.33f, 659.25f, 739.99f, 880f },
                Bass = new[] { 146.83f, 110f, 123.47f, 98f } } },
            // Marte: aventura em mi menor pentatônica, baixo marcado e tambor macio.
            { "mars", new Tune { Bpm = 92, Seed = 23, RestOneIn = 5, BassHitsPerBar = 4, Drum = 0.16f,
                Scale = new[] { 329.63f, 392f, 440f, 493.88f, 587.33f, 659.25f, 783.99f, 880f },
                Bass = new[] { 164.81f, 164.81f, 146.83f, 110f } } },
            // Doce: saltitante, sininhos agudos em colcheias, baixo pulando. Dó maior pentatônica, uma oitava acima.
            { "candy", new Tune { Bpm = 108, Seed = 37, Bells = true, BellDecayS = 0.25f, RestOneIn = 6, HalfNotes = true, BassHitsPerBar = 4,
                Scale = new[] { 523.25f, 587.33f, 659.25f, 783.99f, 880f, 1046.5f, 1174.66f, 1318.5f },
                Bass = new[] { 130.81f, 174.61f, 196f, 130.81f } } },
            // Chefão: rápida, lá menor pentatônica, baixo em colcheias e tambor. Anima sem assustar (nada de dissonância).
            { Boss, new Tune { Bpm = 126, Seed = 53, RestOneIn = 7, HalfNotes = true, BassHitsPerBar = 8, Drum = 0.22f,
                Scale = new[] { 220f, 261.63f, 293.66f, 329.63f, 392f, 440f, 523.25f, 587.33f, 659.25f },
                Bass = new[] { 110f, 110f, 130.81f, 98f } } },
            // Sapo: pulinhos saltitantes, nota curta de sino; dó maior pentatônica
            { "boss_frog", new Tune { Bpm = 120, Bars = 16, Seed = 101, Bells = true, BellDecayS = 0.22f, RestOneIn = 6, HalfNotes = true, BassHitsPerBar = 4, Drum = 0.12f,
                Scale = new[] { 261.63f, 293.66f, 329.63f, 392f, 440f, 523.25f, 587.33f, 659.25f },
                Bass = new[] { 130.81f, 98f, 110f, 98f } } },
            // Touro: galope a 144, baixo em colcheias, melodia grossa; mi menor
            { "boss_bull", new Tune { Bpm = 144, Bars = 22, Seed = 103, RestOneIn = 9, HalfNotes = true, BassHitsPerBar = 8, Drum = 0.28f, Voice = Lead.Octave,
                Scale = new[] { 329.63f, 392f, 440f, 493.88f, 587.33f, 659.25f, 783.99f },
                Bass = new[] { 82.41f, 82.41f, 98f, 73.42f } } },
            // Flor: sinos suaves e acorde longo; fá lídio pentatônico
            { "boss_flower", new Tune { Bpm = 96, Bars = 16, Seed = 107, Bells = true, BellDecayS = 0.3f, RestOneIn = 4, BassHitsPerBar = 2, Pad = 0.06f,
                Scale = new[] { 349.23f, 392f, 440f, 523.25f, 587.33f, 698.46f, 783.99f },
                Bass = new[] { 174.61f, 130.81f, 146.83f, 130.81f } } },
            // Tatu: rola rápido, melodia aberta em quintas; ré menor
            { "boss_armadillo", new Tune { Bpm = 132, Bars = 16, Seed = 109, RestOneIn = 7, HalfNotes = true, BassHitsPerBar = 8, Drum = 0.2f, Voice = Lead.Fifth,
                Scale = new[] { 293.66f, 349.23f, 392f, 440f, 523.25f, 587.33f, 698.46f },
                Bass = new[] { 146.83f, 146.83f, 174.61f, 130.81f } } },
            // Pássaro: sinos agudos e leves voando; sol maior pentatônico
            { "boss_bird", new Tune { Bpm = 116, Bars = 20, Seed = 113, Bells = true, BellDecayS = 0.2f, RestOneIn = 5, HalfNotes = true, BassHitsPerBar = 2, Drum = 0.1f,
                Scale = new[] { 392f, 440f, 493.88f, 587.33f, 659.25f, 783.99f, 880f, 987.77f },
                Bass = new[] { 98f, 73.42f, 82.41f, 73.42f } } },
            // Águia: veloz e alta, notas macias em colcheias; lá menor
            { "boss_eagle", new Tune { Bpm = 150, Bars = 24, Seed = 127, RestOneIn = 8, HalfNotes = true, BassHitsPerBar = 4, Drum = 0.18f,
                Scale = new[] { 440f, 523.25f, 587.33f, 659.25f, 783.99f, 880f, 1046.5f },
                Bass = new[] { 110f, 110f, 130.81f, 98f } } },
            // Magma: pesada, baixo marcado e tambor forte, melodia grossa; dó menor
            { "boss_magma", new Tune { Bpm = 108, Bars = 16, Seed = 131, RestOneIn = 5, BassHitsPerBar = 4, Drum = 0.3f, Pad = 0.06f, Voice = Lead.Octave,
                Scale = new[] { 196f, 233.08f, 261.63f, 293.66f, 349.23f, 392f, 466.16f, 523.25f },
                Bass = new[] { 65.41f, 65.41f, 77.78f, 58.27f } } },
            // Yeti: lento e grande, sinos longos e acorde; ré menor
            { "boss_yeti", new Tune { Bpm = 92, Bars = 16, Seed = 137, Bells = true, BellDecayS = 0.5f, RestOneIn = 4, BassHitsPerBar = 1, Drum = 0.22f, Pad = 0.08f,
                Scale = new[] { 293.66f, 349.23f, 392f, 440f, 523.25f, 587.33f },
                Bass = new[] { 73.42f, 73.42f, 87.31f, 65.41f } } },
            // Minhocão: arrastada e sinuosa, quintas abertas; mi frígio
            { "boss_worm", new Tune { Bpm = 84, Bars = 16, Seed = 139, RestOneIn = 4, BassHitsPerBar = 2, Drum = 0.18f, Voice = Lead.Fifth,
                Scale = new[] { 329.63f, 349.23f, 415.3f, 493.88f, 523.25f, 659.25f },
                Bass = new[] { 82.41f, 82.41f, 87.31f, 82.41f } } },
            // Vagalume: sinos pingando no escuro, sem tambor; mi bemol pentatônico
            { "boss_glow", new Tune { Bpm = 76, Bars = 16, Seed = 149, Bells = true, BellDecayS = 0.7f, RestOneIn = 3, BassHitsPerBar = 1, Pad = 0.1f,
                Scale = new[] { 311.13f, 349.23f, 392f, 466.16f, 523.25f, 622.25f, 698.46f },
                Bass = new[] { 77.78f, 77.78f, 87.31f, 58.27f } } },
            // Rei Sombra: grave e lenta, tambor marcado, acorde sombrio; dó menor baixo
            { "boss_shadow", new Tune { Bpm = 70, Bars = 16, Seed = 151, RestOneIn = 5, BassHitsPerBar = 2, Drum = 0.24f, Pad = 0.1f, Voice = Lead.Octave,
                Scale = new[] { 130.81f, 155.56f, 174.61f, 196f, 233.08f, 261.63f, 311.13f },
                Bass = new[] { 65.41f, 65.41f, 58.27f, 49f } } },
            // Tempestade: trovão e correria, quintas abertas; si bemol pentatônico
            { "boss_storm", new Tune { Bpm = 128, Bars = 20, Seed = 157, RestOneIn = 6, HalfNotes = true, BassHitsPerBar = 8, Drum = 0.22f, Pad = 0.05f, Voice = Lead.Fifth,
                Scale = new[] { 466.16f, 523.25f, 587.33f, 698.46f, 783.99f, 932.33f },
                Bass = new[] { 116.54f, 116.54f, 87.31f, 103.83f } } },
            // Dupla: dois sininhos conversando; lá maior pentatônico
            { "boss_duo", new Tune { Bpm = 112, Bars = 16, Seed = 163, Bells = true, BellDecayS = 0.22f, RestOneIn = 6, HalfNotes = true, BassHitsPerBar = 4, Drum = 0.14f,
                Scale = new[] { 440f, 493.88f, 554.37f, 659.25f, 739.99f, 880f, 987.77f },
                Bass = new[] { 110f, 82.41f, 92.5f, 82.41f } } },
            // Robô: batida mecânica seca e baixo em colcheias; dó menor
            { "boss_robot", new Tune { Bpm = 124, Bars = 16, Seed = 167, RestOneIn = 10, BassHitsPerBar = 8, Drum = 0.3f, Voice = Lead.Octave,
                Scale = new[] { 261.63f, 311.13f, 349.23f, 392f, 466.16f, 523.25f, 622.25f },
                Bass = new[] { 65.41f, 65.41f, 77.78f, 69.3f } } },
            // Geleca: molenga e balançada; sol menor pentatônico
            { "boss_slime", new Tune { Bpm = 98, Bars = 16, Seed = 173, RestOneIn = 5, BassHitsPerBar = 4, Drum = 0.12f,
                Scale = new[] { 196f, 233.08f, 261.63f, 293.66f, 349.23f, 392f, 466.16f, 523.25f },
                Bass = new[] { 98f, 98f, 116.54f, 87.31f } } }
        };

        private static readonly System.Collections.Generic.Dictionary<string, AudioClip> GeneratedClips = new System.Collections.Generic.Dictionary<string, AudioClip>();

        /// <summary>Os nomes das músicas geradas por código.</summary>
        public static System.Collections.Generic.IEnumerable<string> GeneratedNames => Tunes.Keys;

        /// <summary>O clip é uma música gerada aqui (emenda sozinha quando repete)?</summary>
        public static bool IsGenerated(AudioClip clip) => clip != null && clip.name.StartsWith(GeneratedPrefix);

        /// <summary>A música gerada de nome "space", "mars", "candy" ou "boss" (null se não existe). Fica em cache.</summary>
        public static AudioClip Generated(string name)
        {
            if (name == null || !Tunes.ContainsKey(name)) return null;
            if (GeneratedClips.TryGetValue(name, out var clip) && clip != null) return clip;
            var data = BuildTune(name);
            clip = AudioClip.Create(GeneratedPrefix + name, data.Length, 1, Synth.SampleRate, false);
            clip.SetData(data, 0);
            GeneratedClips[name] = clip;
            return clip;
        }

        /// <summary>A música de luta do chefão registrado com esse nome (cada um tem a sua); sem uma própria, a de sempre.</summary>
        public static string BossTrack(string bossName) =>
            !string.IsNullOrEmpty(bossName) && Tunes.ContainsKey(bossName) ? bossName : Boss;

        /// <summary>
        /// Solta da memória as músicas de luta geradas, menos a de keep (a que vai tocar). Elas nascem quando a arena começa
        /// e ocupam alguns MB cada; a de um chefão que já saiu de cena não precisa ficar.
        /// </summary>
        public static void ReleaseBattleTracks(string keep)
        {
            var drop = new System.Collections.Generic.List<string>();
            foreach (var pair in GeneratedClips)
                if (pair.Key.StartsWith("boss") && pair.Key != keep) drop.Add(pair.Key);
            foreach (var key in drop)
            {
                if (GeneratedClips[key] != null) Object.Destroy(GeneratedClips[key]);
                GeneratedClips.Remove(key);
            }
        }

        /// <summary>As amostras da música gerada (lógica pura, para teste). O fim emenda no começo sem estalo.</summary>
        public static float[] BuildTune(string name)
        {
            if (name == null || !Tunes.TryGetValue(name, out var t)) return null;
            float beat = 60f / t.Bpm;
            int beatSamples = Mathf.RoundToInt(beat * Synth.SampleRate);
            int barSamples = beatSamples * BeatsPerBar;
            int total = barSamples * t.Bars;
            var buf = new float[total];
            var rng = new System.Random(t.Seed);
            int idx = t.Scale.Length / 2;
            int stepsPerBar = t.HalfNotes ? BeatsPerBar * 2 : BeatsPerBar;
            int stepSamples = barSamples / stepsPerBar;
            float stepS = beat * BeatsPerBar / stepsPerBar;
            // A frase de 4 compassos se repete com outra resposta: fica fácil de cantar, não é só sorteio.
            var phrase = new int[4 * stepsPerBar];
            for (int bar = 0; bar < t.Bars; bar++)
            {
                int barStart = bar * barSamples;
                float root = AudibleBass(t.Bass[bar % t.Bass.Length]);
                // Baixo.
                int hits = Mathf.Max(1, t.BassHitsPerBar);
                for (int h = 0; h < hits; h++)
                {
                    float hz = hits >= 4 && h % 2 == 1 ? root * 1.5f : root;   // marcado: fundamental e quinta
                    float len = BeatsPerBar * beat / hits;
                    WrapAdd(buf, Synth.Tone(hz, len * (hits == 1 ? 0.95f : 0.7f), BassVolume), barStart + h * (barSamples / hits));
                }
                // Acorde longo (fundamental e quinta, uma oitava acima do baixo), bem baixinho.
                if (t.Pad > 0f)
                    WrapAdd(buf, PadSwell(Synth.Chord(new[] { root * 2f, root * 3f }, BeatsPerBar * beat, t.Pad)), barStart);
                // Tambor macio: grave nos tempos 1 e 3, estalinho nos tempos 2 e 4.
                if (t.Drum > 0f)
                    for (int b = 0; b < BeatsPerBar; b++)
                    {
                        var hit = b % 2 == 0
                            ? Synth.Mix(Synth.Sweep(110f, 55f, 0.12f, t.Drum), Synth.Blip(180f, 90f, 0.06f, t.Drum * 0.5f))
                            : Synth.Blip(900f, 600f, 0.04f, t.Drum * 0.6f);   // estalinho de tom (cartão 124: antes era ruído)
                        WrapAdd(buf, hit, barStart + b * beatSamples);
                    }
                // Melodia: compassos 1 a 4 inventam a frase; os outros repetem, mudando o último compasso de cada volta.
                bool invent = bar < 4 || bar % 4 == 3;
                for (int st = 0; st < stepsPerBar; st++)
                {
                    int slot = (bar % 4) * stepsPerBar + st;
                    if (invent)
                    {
                        bool rest = rng.Next(Mathf.Max(2, t.RestOneIn)) == 0 && st != 0;
                        idx = Mathf.Clamp(idx + rng.Next(-2, 3), 0, t.Scale.Length - 1);   // passos curtos: canta fácil
                        if (bar % 4 == 3 && st == stepsPerBar - 1) idx = bar == t.Bars - 1 ? t.Scale.Length / 2 : idx;
                        phrase[slot] = rest ? -1 : idx;
                    }
                    int n = phrase[slot];
                    if (n < 0) continue;
                    idx = n;
                    var note = t.Bells
                        ? Synth.Bell(t.Scale[n], Mathf.Max(stepS, t.BellDecayS * 3f), 0.2f, t.BellDecayS)
                        : t.Voice == Lead.Octave ? Synth.Mix(Synth.Tone(t.Scale[n], stepS * 0.9f, 0.14f), Synth.Tone(AudibleBass(t.Scale[n] * 0.5f), stepS * 0.9f, 0.1f))
                        : t.Voice == Lead.Fifth ? Synth.Mix(Synth.Tone(t.Scale[n], stepS * 0.9f, 0.14f), Synth.Tone(t.Scale[n] * 1.5f, stepS * 0.9f, 0.07f))
                        : Synth.Tone(t.Scale[n], stepS * 0.9f, 0.18f);
                    WrapAdd(buf, note, barStart + st * stepSamples);
                }
            }
            return Level(buf);
        }

        // Soma dando a volta: o que passa do fim cai no começo (o rabo do sino emenda o laço).
        private static void WrapAdd(float[] into, float[] part, int start)
        {
            for (int i = 0; i < part.Length; i++) into[(start + i) % into.Length] += part[i];
        }

        // Acorde que entra e sai devagar (meio seno), para não marcar o começo do compasso.
        private static float[] PadSwell(float[] d)
        {
            for (int i = 0; i < d.Length; i++) d[i] *= Mathf.Sin(Mathf.PI * i / d.Length);
            return d;
        }

        // Põe a música no volume médio das gravadas e segura o pico.
        private static float[] Level(float[] d)
        {
            float rms = Synth.Rms(d);
            if (rms > 1e-6f) Synth.Gain(d, TargetRms / rms);
            float peak = Synth.Peak(d);
            if (peak > PeakCeiling) Synth.Gain(d, PeakCeiling / peak);
            return d;
        }

        /// <summary>Música calma de 16 compassos que emenda sem estalo quando repete.</summary>
        public static AudioClip Calm()
        {
            if (_calm != null) return _calm;
            var data = BuildCalm();
            _calm = AudioClip.Create("music_calm", data.Length, 1, Synth.SampleRate, false);
            _calm.SetData(data, 0);
            return _calm;
        }

        /// <summary>As amostras da música calma (separado para teste e para não depender do clip).</summary>
        public static float[] BuildCalm()
        {
            float beat = 60f / Bpm;
            int beatSamples = Mathf.RoundToInt(beat * Synth.SampleRate);
            int total = beatSamples * BeatsPerBar * Bars;
            var buf = new float[total];
            var rng = new System.Random(7);
            int idx = 4; // começa no meio da escala
            for (int bar = 0; bar < Bars; bar++)
            {
                int barStart = bar * BeatsPerBar * beatSamples;
                // Baixo: uma nota por compasso, solta antes do fim para não encostar no próximo.
                var bass = Synth.Tone(AudibleBass(Bass[bar % Bass.Length]), BeatsPerBar * beat * 0.95f, 0.22f);
                Synth.AddAt(buf, bass, barStart);
                // Melodia: 4 batidas; às vezes uma nota de 2 batidas, às vezes pausa.
                int b = 0;
                while (b < BeatsPerBar)
                {
                    int len = (b <= 2 && rng.Next(3) == 0) ? 2 : 1;
                    if (rng.Next(6) != 0)
                    {
                        idx = Mathf.Clamp(idx + rng.Next(-2, 3), 0, Scale.Length - 1); // passos curtos: canta fácil
                        var note = Synth.Tone(Scale[idx], len * beat * 0.9f, 0.18f);
                        Synth.AddAt(buf, note, barStart + b * beatSamples);
                    }
                    b += len;
                }
            }
            for (int i = 0; i < total; i++) buf[i] = Mathf.Clamp(buf[i], -1f, 1f);
            return buf;
        }
    }
}
