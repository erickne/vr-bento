using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Faz a mão de fumaça de cena reagir ao movimento que a cena dá: aberta e virada para a frente enquanto avança, fecha quando para.</summary>
    public sealed class SmokeHandProp : MonoBehaviour
    {
        private const float MovingMps = 1f;     // m/s acima disto a mão está avançando
        private const float StoppedMps = 0.25f; // m/s abaixo disto, depois de avançar, ela agarra

        /// <summary>A mão desenhada.</summary>
        public SmokeHand Hand;

        private Vector3 _last;
        private bool _moved;

        private void Start() => _last = transform.position;

        private void Update()
        {
            if (Hand == null || Time.deltaTime <= 0f) return;
            var v = (transform.position - _last) / Time.deltaTime;
            _last = transform.position;
            var speed = v.magnitude;
            if (speed > MovingMps)
            {
                if (!_moved) Hand.Open();
                _moved = true;
                Hand.Face(v);
            }
            else if (_moved && speed < StoppedMps)
            {
                _moved = false;
                Hand.Grab();
            }
        }
    }
}
