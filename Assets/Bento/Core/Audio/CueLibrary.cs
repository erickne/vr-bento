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

        /// <summary>O som com esse nome. Nome desconhecido avisa uma vez e devolve o clique.</summary>
        public static AudioClip Get(string cue)
        {
            if (cue != null && Cache.TryGetValue(cue, out var cached) && cached != null) return cached;
            var data = cue == null ? null : Build(cue);
            if (data == null)
            {
                if (Warned.Add(cue ?? "<null>")) Debug.LogWarning($"CueLibrary: som desconhecido '{cue}'.");
                return Get(Cue.UiTap);
            }
            var clip = AudioClip.Create("cue_" + cue, data.Length, 1, Synth.SampleRate, false);
            clip.SetData(data, 0);
            Cache[cue] = clip;
            return clip;
        }

        private static float[] Note(float hz, float s, float v = 0.5f) => Synth.Tone(hz, s, v);

        private static float[] Build(string cue)
        {
            switch (cue)
            {
                case Cue.Jump: return Synth.Sweep(300, 600, 0.12f, 0.5f);
                case Cue.DoubleJump: return Synth.Sweep(500, 900, 0.12f, 0.5f);
                case Cue.Land: return Synth.Noise(0.08f, 0.5f, 0.06f);
                case Cue.Step: return Synth.Noise(0.04f, 0.2f, 0.1f);
                case Cue.Collect: return Synth.Sequence(Note(E6, 0.07f), Note(G6, 0.1f));
                case Cue.CollectBig: return Synth.Sequence(Note(C6, 0.08f), Note(E6, 0.08f), Note(G6, 0.08f), Note(C7, 0.2f));
                case Cue.Spring: return Synth.Sweep(200, 1200, 0.25f, 0.5f);
                case Cue.BubbleShot: return Synth.Sweep(800, 300, 0.1f, 0.55f);
                case Cue.BubbleCatch:
                    return Synth.Sequence(Note(C6, 0.07f), Note(E6, 0.07f),
                        Synth.Mix(Note(G6, 0.12f), Synth.Noise(0.05f, 0.25f, 0.5f)));
                case Cue.BubblePop: return Synth.Noise(0.05f, 0.4f, 0.8f);
                case Cue.Deliver: return Synth.Chord(new[] { C5, E5, G5, C6 }, 0.5f, 0.7f);
                case Cue.PowerUp:
                    return Synth.Sequence(Note(C5, 0.08f), Note(E5, 0.08f), Note(G5, 0.08f), Note(C6, 0.08f), Note(E6, 0.22f));
                case Cue.Checkpoint: return Synth.Sequence(Note(C6, 0.12f), Note(G6, 0.2f)); // quinta justa
                case Cue.Respawn: return Synth.Sweep(600, 300, 0.3f, 0.45f);
                case Cue.MissionStep: return Synth.Sequence(Note(E5, 0.08f), Note(G5, 0.08f), Note(C6, 0.16f));
                case Cue.MissionDone: return Fanfare(1f, false);
                case Cue.LevelDone: return Fanfare(2f, true);
                case Cue.UiTap: return Synth.Noise(0.03f, 0.3f, 0.35f);
                case Cue.Rumble: return Synth.Mix(Synth.Noise(0.7f, 0.55f, 0.03f), Synth.Sweep(70, 55, 0.7f, 0.35f));
                case Cue.Hiss: return Synth.Noise(0.5f, 0.3f, 0.7f);
                case Cue.Splash: return Synth.Mix(Synth.Noise(0.3f, 0.45f, 0.4f), Synth.Sweep(500, 200, 0.12f, 0.25f));
                case Cue.Crack: return Synth.Sequence(Synth.Noise(0.03f, 0.6f, 0.9f), Synth.Noise(0.05f, 0.45f, 0.5f), Synth.Noise(0.08f, 0.35f, 0.25f));
                case Cue.Crackle: return Synth.Sequence(Synth.Noise(0.02f, 0.35f, 0.8f), Synth.Noise(0.06f, 0.08f, 0.2f), Synth.Noise(0.015f, 0.3f, 0.9f), Synth.Noise(0.09f, 0.06f, 0.2f), Synth.Noise(0.025f, 0.32f, 0.7f));
                case Cue.Whoosh: return Synth.Mix(Synth.Noise(0.45f, 0.4f, 0.25f), Synth.Sweep(180, 420, 0.45f, 0.12f));
                case Cue.Clank: return Synth.Mix(Synth.Noise(0.05f, 0.5f, 0.6f), Synth.Chord(new[] { 330f, 495f }, 0.25f, 0.3f));
                case Cue.Gong: return Synth.Chord(new[] { 196f, 247f, 294f, 392f }, 1.4f, 0.55f);
                case Cue.Boom: return Synth.Mix(Synth.Noise(0.6f, 0.7f, 0.06f), Synth.Sweep(120, 40, 0.5f, 0.5f));
                case Cue.Bloop: return Synth.Sweep(240, 520, 0.09f, 0.4f);
                case Cue.Creak: return Synth.Sequence(Synth.Sweep(190, 150, 0.14f, 0.3f), Synth.Sweep(150, 220, 0.18f, 0.25f));
                case Cue.Tick: return Synth.Mix(Synth.Tone(1800, 0.035f, 0.35f), Synth.Noise(0.025f, 0.2f, 0.9f));
                case Cue.Tweet: return Synth.Sequence(Synth.Sweep(2300, 3100, 0.07f, 0.3f), Synth.Sweep(2700, 3500, 0.09f, 0.3f));
                case Cue.Sizzle: return Synth.Noise(0.45f, 0.28f, 0.95f);
                case Cue.Chime: return Synth.Sequence(Note(G6, 0.06f, 0.35f), Note(C7, 0.14f, 0.35f));
                // Vilões: o aviso sobe (vem coisa), o pouso é um baque grave, o tonto desce piando.
                case Cue.VillainCharge: return Synth.Sweep(180, 720, 0.9f, 0.4f);
                case Cue.VillainLand: return Synth.Mix(Synth.Noise(0.25f, 0.6f, 0.04f), Synth.Sweep(120, 50, 0.25f, 0.5f));
                case Cue.VillainDash: return Synth.Noise(0.35f, 0.4f, 0.15f);
                case Cue.VillainShoot: return Synth.Sweep(500, 200, 0.15f, 0.45f);
                case Cue.ShotSplat: return Synth.Noise(0.12f, 0.45f, 0.1f);
                case Cue.VillainDizzy: return Synth.Sequence(Note(G6, 0.08f), Note(E6, 0.08f), Note(C6, 0.12f));
                case Cue.ShellBlock: return Synth.Sequence(Synth.Tone(1400, 0.05f, 0.4f), Synth.Tone(1100, 0.08f, 0.3f));
                case Cue.MoleDig: return Synth.Noise(0.3f, 0.3f, 0.05f);
                // Leva 2: todos curtos e de desenho, nenhum grito.
                case Cue.VillainScreech: return Synth.Sweep(1400, 700, 0.35f, 0.35f);
                case Cue.VillainBuzz: return Synth.Mix(Synth.Tone(220, 0.4f, 0.25f), Synth.Tone(233, 0.4f, 0.25f));
                case Cue.VillainHoot: return Synth.Sequence(Synth.Tone(392, 0.18f, 0.4f), Synth.Tone(330, 0.3f, 0.4f));
                case Cue.Whistle: return Synth.Sequence(Synth.Tone(2000, 0.12f, 0.35f), Synth.Tone(2400, 0.25f, 0.35f));
                case Cue.ConfettiPop: return Synth.Mix(Synth.Noise(0.2f, 0.6f, 0.5f), Synth.Sequence(Note(C6, 0.06f), Note(E6, 0.06f), Note(G6, 0.1f)));
                case Cue.HealChime: return Synth.Sequence(Note(G5, 0.08f), Note(C6, 0.08f), Note(E6, 0.16f));
                case Cue.VillainBlow: return Synth.Mix(Synth.Noise(0.8f, 0.4f, 0.2f), Synth.Sweep(90, 140, 0.8f, 0.15f));
                case Cue.Zap: return Synth.Sequence(Synth.Noise(0.04f, 0.6f, 0.95f), Synth.Sweep(1600, 400, 0.12f, 0.3f));
                case Cue.VillainHonk: return Synth.Sequence(Synth.Tone(330, 0.1f, 0.4f), Synth.Tone(311, 0.15f, 0.4f));
                case Cue.PartFall: return Synth.Mix(Synth.Noise(0.15f, 0.5f, 0.4f), Synth.Chord(new[] { 220f, 330f }, 0.3f, 0.3f));
            }
            return cue.StartsWith(VoicePrefix) ? Voice(cue) : null;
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
            { "diver", (820f, false) }, { "geese", (560f, true) }, { "owl", (300f, false) }, { "bat", (1100f, false) }, { "bee", (640f, true) },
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
                    return Synth.Mix(Synth.Sweep(hz * 2.5f, hz, 0.18f, 0.5f), Synth.Noise(0.05f, 0.25f, 0.5f));
                case "defeat": // três notas caindo e um "plop"
                    return Synth.Sequence(Synth.Tone(hz * 2f, 0.1f, 0.4f), Synth.Tone(hz * 1.5f, 0.1f, 0.4f),
                        Synth.Sweep(hz * 1.2f, hz * 0.5f, 0.3f, 0.4f), Synth.Noise(0.06f, 0.3f, 0.6f));
                case "step":   // passo grave que se ouve de longe
                    return Synth.Mix(Synth.Noise(0.18f, 0.55f, 0.03f), Synth.Sweep(hz * 0.9f, hz * 0.5f, 0.18f, 0.45f));
                case Cue.ItemSwitch: return Synth.Sequence(Note(G5, 0.05f), Note(C6, 0.08f, 0.4f));
                case Cue.JetpackPuff: return Synth.Mix(Synth.Noise(0.18f, 0.35f, 0.12f), Synth.Sweep(120, 160, 0.18f, 0.2f));
                case Cue.IceShot: return Synth.Mix(Synth.Sweep(1800, 2600, 0.18f, 0.35f), Synth.Sequence(Note(C7, 0.05f, 0.3f), Note(G6, 0.08f, 0.3f)));
                case Cue.MagnetPull: return Synth.Mix(Synth.Sweep(180, 420, 0.35f, 0.4f), Synth.Sweep(190, 430, 0.35f, 0.25f));
                case Cue.BoomerangThrow: return Synth.Sequence(Synth.Sweep(400, 700, 0.12f, 0.35f), Synth.Sweep(700, 400, 0.12f, 0.35f), Synth.Sweep(400, 700, 0.12f, 0.3f));
                case Cue.PaintShot: return Synth.Sweep(500, 220, 0.14f, 0.5f);
                case Cue.PaintSplat: return Synth.Mix(Synth.Noise(0.12f, 0.5f, 0.3f), Synth.Sweep(300, 120, 0.12f, 0.35f));
                case Cue.BlowerGust: return Synth.Noise(0.45f, 0.45f, 0.08f);
                case Cue.Dive: return Synth.Mix(Synth.Sweep(900, 250, 0.3f, 0.45f), Synth.Noise(0.3f, 0.25f, 0.5f));
                case Cue.Spin: return Synth.Sequence(Synth.Sweep(400, 900, 0.07f, 0.45f), Synth.Sweep(600, 1300, 0.07f, 0.45f), Synth.Sweep(800, 1700, 0.09f, 0.45f));
                case Cue.Slide: return Synth.Noise(0.45f, 0.35f, 0.2f);
                case Cue.WallJump: return Synth.Sequence(Synth.Sweep(250, 700, 0.06f, 0.5f), Synth.Sweep(700, 1100, 0.1f, 0.45f));
                case Cue.Slam: return Synth.Mix(Synth.Sweep(180, 50, 0.35f, 0.7f), Synth.Noise(0.2f, 0.6f, 0.15f));
                // Dancinhas: um compasso de 4 batidas (1,6 s) que repete a cada laço da dança.
                case Cue.Dance1: return Synth.Sequence(Note(C5, 0.2f), Note(C5, 0.2f), Note(G5, 0.2f), Note(G5, 0.2f), Note(E5, 0.2f), Note(D5, 0.2f), Note(C5, 0.4f));
                case Cue.Dance2: return Synth.Sequence(Note(G5, 0.2f), Note(C6, 0.2f), Note(E6, 0.2f), Note(C6, 0.2f), Note(G5, 0.2f), Note(E5, 0.2f), Note(G5, 0.4f));
                case Cue.Dance3: return Synth.Sequence(Note(C5, 0.4f), Note(E5, 0.2f), Note(C5, 0.2f), Note(C5, 0.4f), Note(G5, 0.4f));
                case Cue.Dance4: return Synth.Sequence(Note(E5, 0.2f), Note(G5, 0.2f), Note(E5, 0.2f), Note(D5, 0.2f), Note(C5, 0.2f), Note(D5, 0.2f), Note(E5, 0.4f));
            }
            return null;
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
