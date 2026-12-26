using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Todos os sons curtos do jogo, gerados por código na primeira vez e guardados em cache.</summary>
    public static class CueLibrary
    {
        // Frequências (Hz) das notas usadas.
        private const float C5 = 523.25f, E5 = 659.25f, G5 = 783.99f, C6 = 1046.5f, E6 = 1318.5f, G6 = 1567.98f, C7 = 2093f, D5 = 587.33f;

        /// <summary>Pico máximo de qualquer som (deixa folga para somar com outros sem estourar).</summary>
        public const float Ceiling = 0.9f;
        /// <summary>Eco de caverna: atraso, quanto volta e quantas voltas.</summary>
        public const float EchoDelaySeconds = 0.13f;
        public const float EchoFeedback = 0.38f;
        public const int EchoTaps = 3;

        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();
        private static readonly HashSet<string> Warned = new HashSet<string>();

        /// <summary>Todos os nomes de som (as constantes de Cue).</summary>
        public static IEnumerable<string> Names
        {
            get
            {
                foreach (var f in typeof(Cue).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
                    if (f.IsLiteral && f.FieldType == typeof(string)) yield return (string)f.GetRawConstantValue();
            }
        }

        /// <summary>Quantas versões o som tem (passos e quedas têm várias, para não soar como metralhadora).</summary>
        public static int VariantCount(string cue)
        {
            if (cue == null) return 1;
            if (cue.StartsWith("step_")) return 4;
            switch (cue)
            {
                case Cue.Land: case Cue.LandHard: case Cue.Collect: case Cue.BubblePop: case Cue.Climb: case Cue.Crackle: return 3;
                case Cue.Jump: case Cue.UiTap: case Cue.Splash: case Cue.Bloop: case Cue.Tweet: case Cue.Creak: case Cue.ScenePop: return 2;
            }
            return 1;
        }

        /// <summary>O som com esse nome. Nome desconhecido avisa uma vez e devolve o clique.</summary>
        public static AudioClip Get(string cue) => Get(cue, 0, false);

        /// <summary>Uma versão do som (variant 0 a VariantCount-1), com ou sem eco de caverna. Tudo em cache.</summary>
        public static AudioClip Get(string cue, int variant, bool echo)
        {
            if (cue == null) return Get(Cue.UiTap, 0, echo);
            int count = VariantCount(cue);
            variant = ((variant % count) + count) % count;
            var key = variant == 0 && !echo ? cue : cue + "#" + variant + (echo ? "e" : "");
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var recorded = Recorded(cue, variant, echo);
            if (recorded != null) { Cache[key] = recorded; return recorded; }
            var data = Samples(cue, variant, echo);
            if (data == null)
            {
                if (Warned.Add(cue)) Debug.LogWarning($"CueLibrary: som desconhecido '{cue}'.");
                return Get(Cue.UiTap, 0, echo);
            }
            var clip = AudioClip.Create("cue_" + key.Replace('#', '_'), data.Length, 1, Synth.SampleRate, false);
            clip.SetData(data, 0);
            Cache[key] = clip;
            return clip;
        }

        // ---------- Sons gravados (Kenney, CC0; ver docs/licenses/sons-kenney.md) ----------

        private const string RecordedRoot = "Sfx/";

        /// <summary>Sons que têm gravação em Resources/Sfx (nome_0.wav, nome_1.wav...) e quantas versões. O resto é gerado por código.</summary>
        public static readonly IReadOnlyDictionary<string, int> RecordedCues = new Dictionary<string, int>
        {
            { Cue.StepGrass, 4 }, { Cue.StepStone, 4 }, { Cue.StepWood, 4 }, { Cue.StepSnow, 4 },
            // ui_open e ui_close gravados eram agudo puro (97% da energia acima de 4 kHz): saíram, tocam os gerados (cartão 124)
            { Cue.UiTap, 1 }, { Cue.Door, 1 }, { Cue.Creak, 2 }
        };

        /// <summary>Caminho de Resources da gravação de um som (sem extensão).</summary>
        public static string RecordedPath(string cue, int index) => RecordedRoot + cue + "_" + index;

        /// <summary>O som tem gravação?</summary>
        public static bool IsRecorded(string cue) => cue != null && RecordedCues.ContainsKey(cue);

        // A gravação do som (com eco: cópia com o eco de caverna por cima). null = não há: usa o gerado.
        private static AudioClip Recorded(string cue, int variant, bool echo)
        {
            if (!RecordedCues.TryGetValue(cue, out var files)) return null;
            var clip = Resources.Load<AudioClip>(RecordedPath(cue, variant % files));
            if (clip == null || !echo) return clip;
            if (clip.channels != 1 || clip.frequency != Synth.SampleRate) return null;
            var dry = new float[clip.samples];
            if (!clip.GetData(dry, 0)) return null;
            var wet = Synth.Limit(Synth.Echo(dry, EchoDelaySeconds, EchoFeedback, EchoTaps), Ceiling);
            var made = AudioClip.Create("cue_" + cue + "_" + variant + "e", wet.Length, 1, Synth.SampleRate, false);
            made.SetData(wet, 0);
            return made;
        }

        /// <summary>As amostras do som (lógica pura, para testes e para gravar WAV). null se o nome não existe.</summary>
        public static float[] Samples(string cue, int variant = 0, bool echo = false)
        {
            if (cue == null) return null;
            var data = Build(cue, variant);
            if (data == null) return null;
            if (echo) data = Synth.Echo(data, EchoDelaySeconds, EchoFeedback, EchoTaps);
            // filtro passa-baixa atrasa a descida: os últimos 10 ms sempre vão a zero (sem estalo no fim)
            int tail = Mathf.Min(data.Length / 4, Synth.SampleRate / 100);
            for (int i = 0; i < tail; i++) data[data.Length - 1 - i] *= (float)i / tail;
            return Synth.Limit(data, Ceiling);
        }

        /// <summary>O passo de cada chão.</summary>
        public static string StepFor(Surface surface)
        {
            switch (surface)
            {
                case Surface.Stone: return Cue.StepStone;
                case Surface.Wood: return Cue.StepWood;
                case Surface.Sand: return Cue.StepSand;
                case Surface.Snow: return Cue.StepSnow;
                case Surface.Metal: return Cue.StepMetal;
                case Surface.Water: return Cue.StepWater;
                default: return Cue.StepGrass;
            }
        }

        private static float[] Note(float hz, float s, float v = 0.5f) => Synth.Tone(hz, s, v);

        private static float[] Build(string cue, int v)
        {
            float pv = 1f + 0.05f * (v - 1f);   // cada versão um tiquinho mais aguda ou mais grave
            int seed = 12345 + 977 * v;
            switch (cue)
            {
                case Cue.Jump: return Synth.Sweep(300 * pv, 600 * pv, 0.12f, 0.5f);
                case Cue.DoubleJump: return Synth.Sweep(500, 900, 0.12f, 0.5f);
                case Cue.Land: return Synth.Mix(Synth.Blip(170 * pv, 80 * pv, 0.1f, 0.5f), Synth.Blip(340 * pv, 170 * pv, 0.05f, 0.15f));   // baque macio: seno que cai
                case Cue.Step: return Synth.Blip(240, 150, 0.05f, 0.2f);
                case Cue.Collect: return Synth.Sequence(Note(E6 * pv, 0.07f), Note(G6 * pv, 0.1f));
                case Cue.CollectBig: return Synth.Sequence(Note(C6, 0.08f), Note(E6, 0.08f), Note(G6, 0.08f), Note(C7, 0.2f));
                case Cue.Spring: return Synth.Sweep(200, 1200, 0.25f, 0.5f);
                case Cue.BubbleShot: return Synth.Sweep(800, 300, 0.1f, 0.55f);
                case Cue.BubbleCatch: return Synth.Sequence(Note(C6, 0.07f), Note(E6, 0.07f), Note(G6, 0.12f));
                case Cue.BubblePop: return Synth.Mix(Synth.Sweep(900 * pv, 1500 * pv, 0.05f, 0.3f), Synth.Blip(1800 * pv, 1200 * pv, 0.05f, 0.2f));
                case Cue.Deliver: return Synth.Chord(new[] { C5, E5, G5, C6 }, 0.5f, 0.7f);
                case Cue.PowerUp:
                    return Synth.Sequence(Note(C5, 0.08f), Note(E5, 0.08f), Note(G5, 0.08f), Note(C6, 0.08f), Note(E6, 0.22f));
                case Cue.Checkpoint: return Synth.Sequence(Note(C6, 0.12f), Note(G6, 0.2f)); // quinta justa
                case Cue.Respawn: return Synth.Sweep(600, 300, 0.3f, 0.45f);
                case Cue.MissionStep: return Synth.Sequence(Note(E5, 0.08f), Note(G5, 0.08f), Note(C6, 0.16f));
                case Cue.MissionDone: return Fanfare(1f, false);
                case Cue.LevelDone: return Fanfare(2f, true);
                case Cue.UiTap: return Synth.Mix(Synth.Blip(1300 * pv, 1000 * pv, 0.05f, 0.3f), Synth.Tone(1200 * pv, 0.03f, 0.12f));
                case Cue.Rumble: return Swell(Synth.Mix(Synth.Sweep(140, 100, 0.7f, 0.4f), Synth.Sweep(210, 150, 0.7f, 0.15f)));   // "mmm" grave, de tom (sem ruído)
                case Cue.Hiss: return Synth.Sequence(Synth.Blip(760, 620, 0.08f, 0.3f), Synth.Blip(620, 500, 0.1f, 0.25f), Synth.Blip(500, 400, 0.14f, 0.2f));   // vapor: três plins descendo, não chiado
                case Cue.Splash: return Synth.Mix(Synth.Sequence(Synth.Blip(700 * pv, 420 * pv, 0.08f, 0.3f), Synth.Blip(900 * pv, 520 * pv, 0.08f, 0.25f), Synth.Blip(560 * pv, 330 * pv, 0.12f, 0.22f)), Synth.Sweep(500 * pv, 200 * pv, 0.12f, 0.2f));
                case Cue.Crack: return Synth.Sequence(Synth.Blip(1500, 900, 0.03f, 0.5f), Synth.Blip(1100, 700, 0.05f, 0.4f), Synth.Blip(800, 500, 0.08f, 0.3f));
                case Cue.Crackle: return Synth.Sequence(Synth.Blip(1400 * pv, 1000 * pv, 0.02f, 0.3f), Synth.Gap(0.03f), Synth.Blip(1900 * pv, 1300 * pv, 0.015f, 0.25f), Synth.Gap(0.05f), Synth.Blip(1100 * pv, 800 * pv, 0.02f, 0.28f), Synth.Gap(0.04f), Synth.Blip(1600 * pv, 1100 * pv, 0.015f, 0.22f));   // fogo: tiquinhos suaves
                case Cue.Whoosh: return Swell(Synth.Mix(Synth.Sweep(260, 620, 0.22f, 0.28f), Synth.Sweep(390, 930, 0.22f, 0.1f)));   // mergulho de tom (seno), não rajada de ar
                case Cue.Clank: return Synth.Mix(Synth.Blip(1100, 900, 0.06f, 0.4f), Synth.Chord(new[] { 330f, 495f }, 0.25f, 0.3f));
                case Cue.Gong: return Synth.Chord(new[] { 196f, 247f, 294f, 392f }, 1.4f, 0.55f);
                case Cue.Boom: return Synth.Mix(Synth.Blip(160, 90, 0.5f, 0.6f, 4f), Synth.Blip(320, 160, 0.25f, 0.2f));
                case Cue.Bloop: return Synth.Sweep(240 * pv, 520 * pv, 0.09f, 0.4f);
                case Cue.Creak: return Synth.Sequence(Synth.Sweep(190, 150, 0.14f, 0.3f), Synth.Sweep(150, 220, 0.18f, 0.25f));
                case Cue.Tick: return Synth.Mix(Synth.Tone(1800, 0.035f, 0.35f), Synth.Blip(2600, 2000, 0.02f, 0.15f));
                case Cue.Tweet: return Synth.Sequence(Synth.Sweep(2300 * pv, 3100 * pv, 0.07f, 0.3f), Synth.Sweep(2700 * pv, 3500 * pv, 0.09f, 0.3f));
                case Cue.Sizzle: return Synth.Sequence(Synth.Blip(1200, 900, 0.03f, 0.2f), Synth.Gap(0.05f), Synth.Blip(1500, 1100, 0.03f, 0.18f), Synth.Gap(0.07f), Synth.Blip(1000, 800, 0.03f, 0.2f), Synth.Gap(0.05f), Synth.Blip(1350, 1000, 0.03f, 0.16f), Synth.Gap(0.06f), Synth.Blip(1100, 850, 0.03f, 0.14f));   // frita: ticks suaves
                case Cue.Chime: return Synth.Sequence(Note(G6, 0.06f, 0.35f), Note(C7, 0.14f, 0.35f));
                // Vilões: o aviso sobe (vem coisa), o pouso é um baque grave, o tonto desce piando.
                case Cue.VillainCharge: return Synth.Sweep(180, 720, 0.9f, 0.4f);
                case Cue.VillainLand: return Synth.Mix(Synth.Blip(130, 70, 0.25f, 0.6f, 5f), Synth.Blip(260, 130, 0.12f, 0.25f));
                case Cue.VillainDash: return Swell(Synth.Sweep(220, 520, 0.3f, 0.3f));
                case Cue.VillainShoot: return Synth.Sweep(500, 200, 0.15f, 0.45f);
                case Cue.ShotSplat: return Synth.Blip(500, 260, 0.12f, 0.45f);
                case Cue.VillainDizzy: return Synth.Sequence(Note(G6, 0.08f), Note(E6, 0.08f), Note(C6, 0.12f));
                case Cue.ShellBlock: return Synth.Sequence(Synth.Tone(1400, 0.05f, 0.4f), Synth.Tone(1100, 0.08f, 0.3f));
                case Cue.MoleDig: return Synth.Sequence(Synth.Blip(200, 150, 0.06f, 0.3f), Synth.Gap(0.06f), Synth.Blip(220, 160, 0.06f, 0.3f), Synth.Gap(0.06f), Synth.Blip(190, 140, 0.08f, 0.3f));
                // Leva 2: todos curtos e de desenho, nenhum grito.
                case Cue.VillainScreech: return Synth.Sweep(1400, 700, 0.35f, 0.35f);
                case Cue.VillainBuzz: return Synth.Mix(Synth.Tone(220, 0.4f, 0.25f), Synth.Tone(233, 0.4f, 0.25f));
                case Cue.VillainHoot: return Synth.Sequence(Synth.Tone(392, 0.18f, 0.4f), Synth.Tone(330, 0.3f, 0.4f));
                case Cue.Whistle: return Synth.Sequence(Synth.Tone(2000, 0.12f, 0.35f), Synth.Tone(2400, 0.25f, 0.35f));
                case Cue.ConfettiPop: return Synth.Mix(Synth.Blip(1200, 700, 0.1f, 0.4f), Synth.Sequence(Note(C6, 0.06f), Note(E6, 0.06f), Note(G6, 0.1f)));
                case Cue.HealChime: return Synth.Sequence(Note(G5, 0.08f), Note(C6, 0.08f), Note(E6, 0.16f));
                case Cue.VillainBlow: return Swell(Synth.Mix(Synth.Sweep(220, 300, 0.8f, 0.3f), Synth.Sweep(330, 450, 0.8f, 0.15f)));
                case Cue.Zap: return Synth.Sequence(Synth.Blip(2000, 1500, 0.04f, 0.4f), Synth.Sweep(1600, 400, 0.12f, 0.3f));
                case Cue.VillainHonk: return Synth.Sequence(Synth.Tone(330, 0.1f, 0.4f), Synth.Tone(311, 0.15f, 0.4f));
                case Cue.PartFall: return Synth.Mix(Synth.Blip(500, 300, 0.15f, 0.4f), Synth.Chord(new[] { 220f, 330f }, 0.3f, 0.3f));
                case Cue.ItemSwitch: return Synth.Sequence(Note(G5, 0.05f), Note(C6, 0.08f, 0.4f));
                case Cue.JetpackPuff: return Synth.Mix(Synth.Blip(260, 190, 0.18f, 0.35f, 5f), Synth.Sweep(180, 240, 0.18f, 0.15f));   // puf: plim grave com vibrato leve
                case Cue.IceShot: return Synth.Mix(Synth.Sweep(1800, 2600, 0.18f, 0.35f), Synth.Sequence(Note(C7, 0.05f, 0.3f), Note(G6, 0.08f, 0.3f)));
                case Cue.MagnetPull: return Synth.Mix(Synth.Sweep(180, 420, 0.35f, 0.4f), Synth.Sweep(190, 430, 0.35f, 0.25f));
                case Cue.BoomerangThrow: return Synth.Sequence(Synth.Sweep(400, 700, 0.12f, 0.35f), Synth.Sweep(700, 400, 0.12f, 0.35f), Synth.Sweep(400, 700, 0.12f, 0.3f));
                case Cue.PaintShot: return Synth.Sweep(500, 220, 0.14f, 0.5f);
                case Cue.PaintSplat: return Synth.Mix(Synth.Blip(500, 260, 0.12f, 0.4f), Synth.Sweep(300, 120, 0.12f, 0.3f));
                case Cue.BlowerGust: return Swell(Synth.Mix(Synth.Sweep(200, 320, 0.45f, 0.3f), Synth.Sweep(300, 480, 0.45f, 0.12f)));
                case Cue.Dive: return Synth.Sweep(900, 250, 0.3f, 0.45f);
                case Cue.Spin: return Synth.Sequence(Synth.Sweep(400, 900, 0.07f, 0.45f), Synth.Sweep(600, 1300, 0.07f, 0.45f), Synth.Sweep(800, 1700, 0.09f, 0.45f));
                case Cue.Slide: return Swell(Synth.Mix(Synth.Sweep(500, 350, 0.45f, 0.25f), Synth.Sweep(750, 520, 0.45f, 0.1f)));
                case Cue.WallJump: return Synth.Sequence(Synth.Sweep(250, 700, 0.06f, 0.5f), Synth.Sweep(700, 1100, 0.1f, 0.45f));
                case Cue.Slam: return Synth.Mix(Synth.Sweep(180, 90, 0.35f, 0.6f), Synth.Blip(300, 120, 0.2f, 0.4f));
                // Dancinhas: um compasso de 4 batidas (1,6 s) que repete a cada laço da dança.
                case Cue.Dance1: return Synth.Sequence(Note(C5, 0.2f), Note(C5, 0.2f), Note(G5, 0.2f), Note(G5, 0.2f), Note(E5, 0.2f), Note(D5, 0.2f), Note(C5, 0.4f));
                case Cue.Dance2: return Synth.Sequence(Note(G5, 0.2f), Note(C6, 0.2f), Note(E6, 0.2f), Note(C6, 0.2f), Note(G5, 0.2f), Note(E5, 0.2f), Note(G5, 0.4f));
                case Cue.Dance3: return Synth.Sequence(Note(C5, 0.4f), Note(E5, 0.2f), Note(C5, 0.2f), Note(C5, 0.4f), Note(G5, 0.4f));
                case Cue.Dance4: return Synth.Sequence(Note(E5, 0.2f), Note(G5, 0.2f), Note(E5, 0.2f), Note(D5, 0.2f), Note(C5, 0.2f), Note(D5, 0.2f), Note(E5, 0.4f));
                // ---------- Cartão 85 ----------
                case Cue.StepGrass: return Step(Surface.Grass, v);
                case Cue.StepStone: return Step(Surface.Stone, v);
                case Cue.StepWood: return Step(Surface.Wood, v);
                case Cue.StepSand: return Step(Surface.Sand, v);
                case Cue.StepSnow: return Step(Surface.Snow, v);
                case Cue.StepMetal: return Step(Surface.Metal, v);
                case Cue.StepWater: return Step(Surface.Water, v);
                case Cue.LandHard:   // baque grave com um tlim de lata: robô pesado, nada dói
                    return Synth.Mix(Synth.Sweep(150 * pv, 70, 0.24f, 0.6f), Synth.Blip(300 * pv, 140, 0.15f, 0.3f), Synth.Bell(880 * pv, 0.12f, 0.12f, 0.04f));
                case Cue.Dash: return Swell(Synth.Mix(Synth.Sweep(300, 950, 0.18f, 0.35f), Synth.Sweep(450, 1400, 0.18f, 0.1f)));
                case Cue.Roll:      // cambalhota: três baquinhos rolando
                    return Synth.Sequence(Thump(170, 0.07f, 0.4f, seed), Thump(150, 0.07f, 0.35f, seed + 1), Thump(130, 0.1f, 0.3f, seed + 2));
                case Cue.Grab: return Synth.Mix(Synth.Blip(500, 420, 0.06f, 0.3f), Synth.Sweep(400, 650, 0.06f, 0.2f));
                case Cue.Climb: return Synth.Mix(Synth.Bell(520 * pv, 0.08f, 0.22f, 0.03f), Synth.Blip(900 * pv, 700 * pv, 0.04f, 0.15f));
                case Cue.Zipline:   // roldana zunindo, subindo de altura
                    return Synth.Mix(Swell(Synth.Sweep(650, 1150, 1.3f, 0.15f)), Swell(Synth.Sweep(660, 1165, 1.3f, 0.12f)), Swell(Synth.Sweep(325, 575, 1.3f, 0.1f)));
                case Cue.Swing: return Synth.Mix(Swell(Synth.Sweep(180, 320, 0.5f, 0.2f)), Swell(Synth.Sweep(270, 480, 0.5f, 0.08f)));
                case Cue.Hurt:      // "ops!": toc e duas notinhas descendo, de desenho
                    return Synth.Sequence(Synth.Mix(Synth.Blip(500, 300, 0.04f, 0.45f), Synth.Tone(330, 0.05f, 0.3f)),
                        Wobble(Synth.Sweep(G5, E5, 0.14f, 0.4f)), Wobble(Synth.Sweep(E5, C5 * 0.9f, 0.22f, 0.4f)));
                case Cue.BubbleReady: return Synth.Sequence(Synth.Sweep(600, 1250, 0.06f, 0.3f), Synth.Bell(C7, 0.12f, 0.25f, 0.05f));
                case Cue.StaminaEmpty: return Swell(Synth.Mix(Synth.Sweep(420, 210, 0.4f, 0.3f), Synth.Sweep(630, 315, 0.4f, 0.1f)));
                case Cue.SecretFound:  // brilho subindo com sininhos
                    return Synth.Mix(Synth.Sequence(Synth.Bell(C6, 0.09f, 0.35f, 0.08f), Synth.Bell(E6, 0.09f, 0.35f, 0.08f), Synth.Bell(G6, 0.09f, 0.35f, 0.08f),
                        Synth.Bell(C7, 0.09f, 0.35f, 0.08f), Synth.Bell(E6 * 2f, 0.4f, 0.35f, 0.15f)), Swell(Synth.Chord(new[] { C6, G6, E6 * 2f }, 0.75f, 0.1f)));
                case Cue.Wardrobe: return Synth.Mix(Synth.Blip(900, 600, 0.25f, 0.2f), Synth.Sequence(Note(G5, 0.08f), Note(C6, 0.08f), Note(E6, 0.18f)));
                case Cue.BipeChirp: return Synth.Sequence(Synth.Tone(1320, 0.06f, 0.3f), Synth.Gap(0.035f), Synth.Tone(1760, 0.08f, 0.3f));
                case Cue.BipeHappy: return Synth.Sequence(Synth.Sweep(1200, 2000, 0.1f, 0.3f), Synth.Tone(2000, 0.06f, 0.28f), Synth.Sweep(1600, 2400, 0.12f, 0.3f));
                case Cue.VillainNotice: return Synth.Sequence(Synth.Sweep(500, 950, 0.08f, 0.4f), Synth.Tone(950, 0.07f, 0.35f));
                case Cue.WeakOpen: return Synth.Sequence(Synth.Bell(E6, 0.08f, 0.35f, 0.06f), Synth.Bell(E6 * 1.5f, 0.25f, 0.35f, 0.1f));
                case Cue.WeakClose: return Synth.Sequence(Synth.Bell(E6 * 0.75f, 0.08f, 0.25f, 0.06f), Synth.Bell(E5, 0.2f, 0.25f, 0.08f));
                case Cue.VillainTrapped:  // "mmf-mmf" de dentro da bolha
                    return Synth.Lowpass(Synth.Sequence(Synth.Sweep(300, 420, 0.12f, 0.45f), Synth.Sweep(420, 280, 0.16f, 0.45f)), 0.18f);
                case Cue.VillainCaptured: // zum para a mochila, plop e um tlim
                    return Synth.Sequence(Synth.Sweep(400, 1600, 0.22f, 0.3f), Synth.Mix(Synth.Blip(1500, 1000, 0.04f, 0.3f), Note(G6, 0.06f)), Synth.Bell(C7, 0.22f, 0.4f, 0.09f));
                case Cue.BossSting:  // quinta grave e tambor: suspense de desenho, sem susto
                    return Synth.Mix(Synth.Chord(new[] { 73.4f, 110f, 146.8f, 220f }, 1.1f, 0.6f), Synth.Sweep(110, 60, 0.5f, 0.45f), Synth.Blip(160, 90, 0.35f, 0.3f));
                case Cue.Saw: return Synth.Mix(Synth.Sweep(900, 1100, 0.45f, 0.2f), Synth.Sweep(907, 1109, 0.45f, 0.2f));
                case Cue.Hammer: return Synth.Mix(Synth.Sweep(160, 80, 0.3f, 0.6f), Synth.Blip(300, 150, 0.15f, 0.4f), Synth.Bell(260, 0.12f, 0.18f, 0.04f));
                case Cue.Lift: return Synth.Mix(Swell(Synth.Sweep(120, 160, 0.8f, 0.3f)), Swell(Synth.Tone(220, 0.8f, 0.08f)));
                case Cue.Door:
                    return Synth.Sequence(Synth.Sequence(Synth.Sweep(190, 150, 0.16f, 0.25f), Synth.Sweep(150, 210, 0.18f, 0.22f)),
                        Synth.Blip(140, 80, 0.16f, 0.5f));
                case Cue.Plate: return Synth.Sequence(Synth.Mix(Synth.Blip(900, 500, 0.03f, 0.4f), Synth.Tone(300, 0.04f, 0.2f)), Synth.Gap(0.03f), Synth.Tone(600, 0.06f, 0.2f));
                case Cue.Conveyor:
                    return Synth.Sequence(Thump(400, 0.05f, 0.18f, seed), Synth.Gap(0.07f), Thump(380, 0.05f, 0.16f, seed + 1), Synth.Gap(0.07f), Thump(410, 0.05f, 0.18f, seed + 2), Synth.Gap(0.07f), Thump(390, 0.05f, 0.16f, seed + 3));
                case Cue.CreatureEscape: return Synth.Sequence(Synth.Blip(1800, 1200, 0.04f, 0.35f), Synth.Sweep(700, 1400, 0.1f, 0.35f), Synth.Sweep(1400, 900, 0.12f, 0.3f));
                case Cue.UiOpen: return Synth.Sequence(Synth.Sweep(500, 900, 0.06f, 0.3f), Note(C6, 0.07f, 0.3f));
                case Cue.UiClose: return Synth.Sequence(Synth.Sweep(900, 500, 0.06f, 0.3f), Note(G5, 0.07f, 0.3f));
                // Troca de tela (cartão 124): duas notas suaves de sininho, sem nenhum ruído. Descem ao fechar, sobem ao abrir.
                case Cue.TransitionClose: return Synth.Sequence(Synth.Bell(G6, 0.08f, 0.3f, 0.05f), Synth.Bell(C6, 0.16f, 0.3f, 0.07f));
                case Cue.TransitionOpen: return Synth.Sequence(Synth.Bell(C6, 0.08f, 0.3f, 0.05f), Synth.Bell(G6, 0.16f, 0.3f, 0.07f));
                // Revisão de som (cartão 103).
                case Cue.RocketLaunch:   // zum de tom que cresce e sobe (sem ruído)
                    return Synth.Mix(Swell(Synth.Sweep(110, 300, 1.6f, 0.3f)), Swell(Synth.Sweep(220, 600, 1.6f, 0.15f)), Swell(Synth.Sweep(400, 1500, 1.6f, 0.1f)));
                case Cue.Float: return Swell(Synth.Mix(Synth.Sweep(520, 1040, 0.5f, 0.25f), Synth.Sweep(780, 1560, 0.5f, 0.12f)));
                case Cue.HeartLost: return Synth.Sequence(Note(E5, 0.09f, 0.35f), Note(C5, 0.16f, 0.35f));
                case Cue.OutOfHearts:   // três notas descendo e uma subindo: "ah... de novo!"
                    return Synth.Sequence(Note(G5, 0.14f, 0.38f), Note(E5, 0.14f, 0.38f), Note(C5, 0.22f, 0.38f), Synth.Gap(0.08f), Synth.Sweep(C5, G5, 0.22f, 0.35f));
                case Cue.SceneOpen: return Synth.Sequence(Synth.Bell(C6, 0.22f, 0.3f, 6f), Synth.Bell(E6, 0.22f, 0.3f, 6f), Synth.Bell(G6, 0.5f, 0.3f, 4f));
                case Cue.SceneClose: return Synth.Sequence(Synth.Bell(G6, 0.2f, 0.28f, 6f), Synth.Bell(C6, 0.55f, 0.28f, 4f));
                case Cue.ScenePop: return Synth.Sweep(380 * pv, 950 * pv, 0.09f, 0.4f);
                case Cue.ScenePuff: return Swell(Synth.Mix(Synth.Sweep(500, 300, 0.22f, 0.25f), Synth.Sweep(750, 450, 0.22f, 0.08f)));
                case Cue.SceneMove: return Swell(Synth.Mix(Synth.Sweep(240, 330, 0.35f, 0.25f), Synth.Sweep(360, 495, 0.35f, 0.1f)));
                case Cue.SceneScurry:   // patinhas correndo e sumindo
                    return Synth.Sequence(Thump(520, 0.045f, 0.3f, seed), Synth.Gap(0.03f), Thump(560, 0.045f, 0.27f, seed + 1), Synth.Gap(0.03f),
                        Thump(600, 0.045f, 0.22f, seed + 2), Synth.Gap(0.03f), Thump(640, 0.045f, 0.16f, seed + 3), Synth.Gap(0.03f), Thump(680, 0.045f, 0.1f, seed + 4));
                case Cue.SceneWave: return Synth.Sequence(Synth.Sweep(700, 1000, 0.09f, 0.3f), Synth.Gap(0.03f), Synth.Sweep(850, 1250, 0.12f, 0.3f));
                case Cue.ArenaStart:    // dois toques de tambor e uma chamada curta: "valendo!"
                    return Synth.Sequence(Thump(110, 0.14f, 0.5f, seed), Synth.Gap(0.06f), Thump(110, 0.14f, 0.5f, seed + 1), Synth.Gap(0.06f),
                        Synth.Chord(new[] { C5, G5 }, 0.3f, 0.5f));
            }
            if (cue.StartsWith(VoicePrefix)) return Voice(cue);
            return cue.StartsWith(CreaturePrefix) ? Creature(cue) : null;
        }

        // ---------- Voz dos bichos ----------

        private const string CreaturePrefix = "creature_";

        private enum Call { Squeak, Croak, Chirp, Quack, Bleat }

        // Tom (Hz) e jeito de cada bicho. Bicho que não está aqui usa o guincho do meio (nunca fica mudo).
        private static readonly Dictionary<string, (float hz, Call call)> Creatures = new Dictionary<string, (float, Call)>
        {
            { "bunny", (1250f, Call.Squeak) }, { "fox", (760f, Call.Squeak) }, { "squirrel", (1700f, Call.Chirp) },
            { "hedgehog", (980f, Call.Squeak) }, { "frog", (300f, Call.Croak) }, { "bat", (2300f, Call.Chirp) },
            { "mole", (520f, Call.Croak) }, { "bird", (2600f, Call.Chirp) }, { "duck", (640f, Call.Quack) },
            { "turtle", (360f, Call.Croak) }, { "goat", (480f, Call.Bleat) }, { "penguin", (720f, Call.Quack) }
        };

        /// <summary>Bichos que têm voz própria.</summary>
        public static IEnumerable<string> CreatureSpecies => Creatures.Keys;

        /// <summary>Voz de bicho: creature_bicho_fala. Tudo curto, agudo e baixinho; nunca um grito.</summary>
        private static float[] Creature(string cue)
        {
            var rest = cue.Substring(CreaturePrefix.Length);
            var cut = rest.LastIndexOf('_');
            if (cut <= 0) return null;
            if (!Creatures.TryGetValue(rest.Substring(0, cut), out var c)) c = (900f, Call.Squeak);
            float[] one;
            switch (rest.Substring(cut + 1))
            {
                case "call": one = CreatureCall(c.hz, c.call, 1f); break;
                case "caught":  // "ui?": a mesma voz, mais aguda e subindo
                    return Synth.Sequence(CreatureCall(c.hz * 1.25f, c.call, 0.7f), Synth.Sweep(c.hz * 1.2f, c.hz * 1.9f, 0.12f, 0.3f));
                case "happy":   // dois chamados alegres, o segundo mais alto
                    return Synth.Sequence(CreatureCall(c.hz, c.call, 0.8f), Synth.Gap(0.05f), CreatureCall(c.hz * 1.33f, c.call, 0.8f));
                default: return null;
            }
            return one;
        }

        private static float[] CreatureCall(float hz, Call call, float len)
        {
            switch (call)
            {
                case Call.Croak: return Synth.Sequence(Synth.Tone(hz, 0.08f * len, 0.3f), Synth.Gap(0.02f), Synth.Tone(hz * 0.85f, 0.12f * len, 0.3f));
                case Call.Chirp: return Synth.Sequence(Synth.Sweep(hz, hz * 1.3f, 0.06f * len, 0.26f), Synth.Gap(0.03f), Synth.Sweep(hz * 1.1f, hz * 1.45f, 0.07f * len, 0.26f));
                case Call.Quack: return Synth.Mix(Synth.Sweep(hz * 1.15f, hz * 0.8f, 0.16f * len, 0.3f), Synth.Sweep(hz * 2.3f, hz * 1.6f, 0.16f * len, 0.1f));
                case Call.Bleat: return Wobble(Wobble(Synth.Sweep(hz * 1.1f, hz * 0.9f, 0.3f * len, 0.34f)));
                default: return Synth.Sequence(Synth.Sweep(hz, hz * 1.5f, 0.08f * len, 0.28f), Synth.Sweep(hz * 1.5f, hz * 1.1f, 0.1f * len, 0.28f));
            }
        }

        // ---------- Vozes dos vilões ----------

        private const string VoicePrefix = "voice_";

        // Tom de cada voz, em Hz (grave = grande), e se ela "coaxa" (dois tons) ou "pia" (desliza).
        private static readonly Dictionary<string, (float hz, bool croak)> Voices = new Dictionary<string, (float, bool)>
        {
            { "chaser", (420f, false) }, { "hopper", (260f, true) }, { "charger", (180f, true) },
            { "cannon", (520f, false) }, { "monkey", (700f, false) }, { "bomber", (900f, false) },
            { "crab", (620f, true) }, { "mole", (340f, true) }, { "ghost", (480f, false) },
            { "twins", (300f, true) }, { "roller", (380f, true) }, { "snowman", (330f, false) },
            { "giant", (95f, true) }, { "boulder", (120f, true) }, { "tower", (150f, false) },
            { "boss", (110f, true) }, { "frogking", (130f, true) }, { "bullking", (90f, true) },
            { "flowerqueen", (260f, false) }, { "armadilloking", (140f, true) }, { "birdqueen", (480f, false) },
            // Leva 2 (cartão 66).
            { "diver", (820f, false) }, { "geese", (560f, true) }, { "flock", (560f, true) }, { "pickpocket", (720f, false) }, { "owl", (300f, false) }, { "bat", (1100f, false) }, { "bee", (640f, true) },
            { "dragonfly", (980f, false) }, { "gull", (760f, true) }, { "vulture", (240f, true) }, { "balloonist", (600f, false) }, { "flyfish", (700f, true) },
            { "magma", (200f, true) }, { "penguin", (520f, true) }, { "sandshark", (210f, false) }, { "stormcloud", (160f, false) }, { "spider", (880f, true) },
            { "puffer", (450f, true) }, { "knight", (360f, true) }, { "mimic", (680f, true) }, { "whistler", (500f, false) }, { "medic", (740f, false) },
            { "beaver", (420f, true) }, { "sumo", (170f, true) }, { "popper", (660f, false) }, { "tossers", (280f, true) }, { "stack", (400f, true) },
            { "blower", (310f, false) }, { "centipede", (230f, true) }, { "octopus", (140f, false) }, { "golem", (85f, true) }, { "cloudwhale", (100f, false) },
            { "eagleking", (380f, false) }, { "magmaking", (95f, true) }, { "yetiking", (115f, true) }, { "wormqueen", (150f, false) }, { "glowqueen", (330f, false) },
            { "stormking", (105f, false) }, { "duo", (250f, true) }, { "robotking", (125f, true) }, { "slimeking", (175f, true) }
        };

        /// <summary>Voz de desenho animado: voice_tipo_fala. Grandes são graves; nada de grito assustador.</summary>
        private static float[] Voice(string cue)
        {
            var rest = cue.Substring(VoicePrefix.Length);
            var cut = rest.LastIndexOf('_');
            if (cut <= 0) return null;
            if (!Voices.TryGetValue(rest.Substring(0, cut), out var v)) return null;
            var hz = v.hz;
            switch (rest.Substring(cut + 1))
            {
                case "idle":   // "hum-hum" ou "uiii" curto e baixinho
                    return v.croak
                        ? Synth.Sequence(Synth.Tone(hz, 0.09f, 0.3f), Synth.Tone(hz * 0.8f, 0.12f, 0.3f))
                        : Synth.Sweep(hz, hz * 1.4f, 0.22f, 0.25f);
                case "warn":   // sobe: lá vem ataque (dobra como aviso)
                    return v.croak
                        ? Synth.Sequence(Synth.Tone(hz, 0.08f, 0.45f), Synth.Tone(hz * 1.25f, 0.08f, 0.45f), Synth.Sweep(hz * 1.25f, hz * 2f, 0.25f, 0.45f))
                        : Synth.Sweep(hz * 0.8f, hz * 2.2f, 0.35f, 0.45f);
                case "hit":    // "boing!" descendo
                    return Synth.Mix(Synth.Sweep(hz * 2.5f, hz, 0.18f, 0.5f), Synth.Blip(hz * 3f, hz * 1.5f, 0.05f, 0.2f));
                case "defeat": // três notas caindo e um "plop"
                    return Synth.Sequence(Synth.Tone(hz * 2f, 0.1f, 0.4f), Synth.Tone(hz * 1.5f, 0.1f, 0.4f),
                        Synth.Sweep(hz * 1.2f, hz * 0.5f, 0.3f, 0.4f), Synth.Blip(hz * 1.2f, hz * 0.8f, 0.06f, 0.3f));
                case "step":   // passo grave que se ouve de longe
                    return Synth.Mix(Synth.Blip(hz * 0.9f, hz * 0.5f, 0.18f, 0.5f, 5f), Synth.Blip(hz * 1.8f, hz, 0.1f, 0.15f));
                case "notice": // "hã?": viu a criança (curto, curioso, não grita)
                    return Synth.Sequence(Synth.Tone(hz, 0.06f, 0.35f), Synth.Sweep(hz * 1.1f, hz * 1.7f, 0.12f, 0.4f));
                case "trapped": // dentro da bolha: a própria voz, abafada e tremida
                    return Synth.Lowpass(Wobble(Synth.Sequence(Synth.Sweep(hz, hz * 1.3f, 0.14f, 0.5f), Synth.Sweep(hz * 1.3f, hz * 0.9f, 0.18f, 0.5f))), 0.15f);
            }
            return null;
        }

        // ---------- Peças dos sons novos ----------

        /// <summary>Passo de um chão: curto, macio e com variação por versão (semente e altura).</summary>
        private static float[] Step(Surface surface, int v)
        {
            float pv = 1f + 0.06f * (v - 1.5f);
            int seed = 4242 + 131 * v + 17 * (int)surface;
            switch (surface)
            {
                case Surface.Stone:   // toque seco, de tom
                    return Synth.Mix(Synth.Blip(300 * pv, 190 * pv, 0.05f, 0.3f), Synth.Sweep(260 * pv, 170 * pv, 0.045f, 0.12f));
                case Surface.Wood:    // toc oco
                    return Synth.Mix(Synth.Sweep(330 * pv, 240 * pv, 0.07f, 0.32f), Synth.Bell(660 * pv, 0.05f, 0.08f, 0.015f));
                case Surface.Sand:    // baque fofo (antes era chiado de grãos)
                    return Synth.Mix(Synth.Blip(200 * pv, 140 * pv, 0.09f, 0.25f), Synth.Blip(400 * pv, 280 * pv, 0.05f, 0.08f));
                case Surface.Snow:    // pof abafado
                    return Synth.Blip(170 * pv, 110 * pv, 0.11f, 0.28f, 5f);
                case Surface.Metal:   // tlim
                    return Synth.Mix(Synth.Bell(1180 * pv, 0.08f, 0.13f, 0.02f), Synth.Bell(1770 * pv, 0.06f, 0.07f, 0.015f));
                case Surface.Water:   // chape
                    return Synth.Mix(Synth.Blip(700 * pv, 420 * pv, 0.08f, 0.25f), Synth.Blip(1000 * pv, 600 * pv, 0.05f, 0.1f));
                default:              // grama: tum macio
                    return Synth.Blip(210 * pv, 150 * pv, 0.06f, 0.25f);
            }
        }

        /// <summary>Baque curto de tom grave (rolar, esteira).</summary>
        private static float[] Thump(float hz, float seconds, float volume, int seed) =>
            Synth.Blip(hz, hz * 0.6f, seconds, volume, 8f);

        /// <summary>Entra e sai devagar (seno), para sons de zunido.</summary>
        private static float[] Swell(float[] d)
        {
            for (int i = 0; i < d.Length; i++) d[i] *= Mathf.Sin(Mathf.PI * i / d.Length);
            return d;
        }

        /// <summary>Tremidinho de volume (voz de desenho).</summary>
        private static float[] Wobble(float[] d)
        {
            for (int i = 0; i < d.Length; i++) d[i] *= 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 11f * i / Synth.SampleRate);
            return d;
        }

        /// <summary>Fanfarra: notas subindo e um acorde para fechar. totalSeconds é a duração final.</summary>
        private static float[] Fanfare(float totalSeconds, bool bigFinish)
        {
            float q = totalSeconds * (bigFinish ? 0.1f : 0.12f); // duração de cada nota do arranque
            var lead = new List<float[]> { Note(C5, q), Note(E5, q), Note(G5, q), Note(C6, q * 1.5f) };
            if (bigFinish) { lead.Add(Note(G5, q)); lead.Add(Note(C6, q)); }
            float used = 0f;
            foreach (var p in lead) used += p.Length / (float)Synth.SampleRate;
            float rest = Mathf.Max(0.2f, totalSeconds - used);
            lead.Add(Synth.Chord(bigFinish ? new[] { C5, E5, G5, C6, E6 } : new[] { C5, E5, G5, C6 }, rest, 0.8f));
            return Synth.Sequence(lead.ToArray());
        }
    }
}
