using UnityEngine;

namespace Bento.Core
{
    /// <summary>O boneco de criança astronauta (feito só de formas) e seus esticões de pulo e pouso.</summary>
    public sealed class PlayerAvatar : MonoBehaviour
    {
        private const float JumpStretchY = 1.15f;
        private const float JumpStretchXz = 0.93f;
        /// <summary>Quanto o esticão do pulo dura se o pouso não chegar antes, em segundos.</summary>
        private const float JumpStretchSeconds = 0.45f;
        private const float LandSquashY = 0.8f;
        private const float LandSquashXz = 1.1f;
        private const float LandSquashSeconds = 0.12f;
        /// <summary>Rapidez com que a forma volta ao normal, por segundo.</summary>
        private const float ReturnRate = 12f;

        private float _stretchLeft;
        private float _squashLeft;
        private bool _visible = true;

        /// <summary>Cria o boneco como filho de body: 1,2 m de altura, pés em y = 0, olhando para +Z.</summary>
        public static PlayerAvatar Create(Transform body)
        {
            var root = new GameObject("Avatar");
            root.transform.SetParent(body, false);
            var avatar = root.AddComponent<PlayerAvatar>();
            var t = root.transform;
            Art.Part(PrimitiveType.Capsule, t, new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, 0.3f, 0.5f), new Color(0.25f, 0.5f, 0.95f));
            Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.95f, 0f), new Vector3(0.5f, 0.5f, 0.5f), new Color(0.93f, 0.93f, 0.97f));
            Art.Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.97f, 0.17f), new Vector3(0.34f, 0.24f, 0.16f), new Color(0.1f, 0.12f, 0.2f));
            Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.5f, -0.22f), new Vector3(0.3f, 0.4f, 0.16f), new Color(1f, 0.6f, 0.15f));
            Art.Part(PrimitiveType.Sphere, t, new Vector3(-0.1f, 0.07f, 0.04f), new Vector3(0.16f, 0.14f, 0.24f), new Color(0.85f, 0.85f, 0.9f));
            Art.Part(PrimitiveType.Sphere, t, new Vector3(0.1f, 0.07f, 0.04f), new Vector3(0.16f, 0.14f, 0.24f), new Color(0.85f, 0.85f, 0.9f));
            return avatar;
        }

        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            gameObject.SetActive(visible);
        }

        /// <summary>Estica na subida do pulo.</summary>
        public void OnJump()
        {
            _stretchLeft = JumpStretchSeconds;
            _squashLeft = 0f;
        }

        /// <summary>Achata um instante ao pousar.</summary>
        public void OnLand()
        {
            _stretchLeft = 0f;
            _squashLeft = LandSquashSeconds;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            _stretchLeft = Mathf.Max(0f, _stretchLeft - dt);
            _squashLeft = Mathf.Max(0f, _squashLeft - dt);

            var target = Vector3.one;
            if (_squashLeft > 0f) target = new Vector3(LandSquashXz, LandSquashY, LandSquashXz);
            else if (_stretchLeft > 0f) target = new Vector3(JumpStretchXz, JumpStretchY, JumpStretchXz);
            transform.localScale = Vector3.Lerp(transform.localScale, target, Mathf.Clamp01(ReturnRate * dt));
        }
    }
}
