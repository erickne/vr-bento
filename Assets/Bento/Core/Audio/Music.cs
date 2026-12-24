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
        private static AudioClip[] Load(string folder)
        {
            var clips = Resources.LoadAll<AudioClip>(Root + folder);
            System.Array.Sort(clips, (a, b) => string.CompareOrdinal(a.name, b.name));
            return clips;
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
                var bass = Synth.Tone(Bass[bar % Bass.Length], BeatsPerBar * beat * 0.95f, 0.22f);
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
