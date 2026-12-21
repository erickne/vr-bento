using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Voz do Bipe. As falas são arquivos em Resources/Voice (geradas por tools/voices.sh);
    /// uma fala nova interrompe a anterior.
    /// </summary>
    public sealed class Narrator : MonoBehaviour
    {
        private static AudioSource _source;

        public static void Say(string line)
        {
            if (_source == null)
            {
                _source = new GameObject("Narrator").AddComponent<Narrator>().gameObject.AddComponent<AudioSource>();
                DontDestroyOnLoad(_source.gameObject);
            }
            var clip = Resources.Load<AudioClip>("Voice/" + line);
            if (clip == null) { Debug.LogWarning($"VrBento: fala '{line}' não encontrada."); return; }
            _source.Stop();
            _source.clip = clip;
            _source.Play();
        }
    }
}
