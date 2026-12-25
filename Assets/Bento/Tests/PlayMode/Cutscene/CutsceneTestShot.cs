using Bento.Core;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Projétil de teste (não é mecânica): anda para +Z; a pausa da cena o para por ser IPausable.</summary>
    public sealed class CutsceneTestShot : MonoBehaviour, IPausable
    {
        /// <summary>Velocidade, em m/s.</summary>
        public const float SpeedMps = 3f;

        private void Update() => transform.position += Vector3.forward * (SpeedMps * Time.deltaTime);
    }
}
