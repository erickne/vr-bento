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
