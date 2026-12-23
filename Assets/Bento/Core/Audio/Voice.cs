using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>As falas gravadas de Resources/Voice, pelo nome do arquivo.</summary>
    public static class Voice
    {
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        /// <summary>A fala com esse nome, ou null se não existir.</summary>
        public static AudioClip Line(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (!Cache.TryGetValue(name, out var clip) || clip == null)
                Cache[name] = clip = Resources.Load<AudioClip>("Voice/" + name);
            return clip;
        }
    }
}
