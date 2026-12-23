using UnityEngine;

namespace Bento.Core
{
    /// <summary>Uma luz quente no escuro (fogueira, lampião): ilumina o chão e as peças em volta, até Radius metros.</summary>
    public sealed class GlowSource : MonoBehaviour
    {
        /// <summary>Alcance da luz, em metros. Zero apaga.</summary>
        public float Radius = 6f;
    }
}
