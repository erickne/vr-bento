using System;
using System.Collections.Generic;
using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Voz do Bipe. O texto das falas fica em Resources/Story/lines.txt (id|título|texto) e o áudio em
    /// Resources/Voice (gerado de lá por tools/voices.sh). Uma fala nova interrompe a anterior.
    /// </summary>
    public sealed class Narrator : MonoBehaviour
    {
        private static AudioSource _source;
        private static Dictionary<string, (string title, string text)> _lines;

        /// <summary>Avisa o que está sendo dito (para legendas): título, texto e duração.</summary>
        public static event Action<string, string, float> Said;

        /// <returns>Duração da fala em segundos (0 se não existir).</returns>
        public static float Say(string line)
        {
            if (_source == null)
            {
                _source = new GameObject("Narrator").AddComponent<Narrator>().gameObject.AddComponent<AudioSource>();
                DontDestroyOnLoad(_source.gameObject);
            }
            var clip = Resources.Load<AudioClip>("Voice/" + line);
            if (clip == null) { Debug.LogWarning($"VrBento: fala '{line}' não encontrada."); return 0f; }
            _source.Stop();
            _source.clip = clip;
            _source.Play();
            var (title, text) = Lines().TryGetValue(line, out var found) ? found : ("", "");
            Said?.Invoke(title, text, clip.length);
            return clip.length;
        }

        /// <summary>Só legenda, sem voz (contadores como "Frutas: 2/3").</summary>
        public static void Show(string text, float seconds) => Said?.Invoke("", text, seconds);

        public static IReadOnlyDictionary<string, (string title, string text)> Lines()
        {
            if (_lines != null) return _lines;
            _lines = new Dictionary<string, (string, string)>();
            foreach (var row in Resources.Load<TextAsset>("Story/lines").text.Split('\n'))
            {
                var parts = row.TrimEnd('\r').Split('|');
                if (parts.Length == 3) _lines[parts[0]] = (parts[1], parts[2]);
            }
            return _lines;
        }
    }
}
