using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Sinal sem texto de "agora dá!": seta amarela piscando que aponta para o ponto fraco (casco aberto, costas).
    /// Mora na raiz do vilão, fora do visual: sobrevive à troca da aparência. Cada tipo só diz quando e onde.
    /// </summary>
    public sealed class WeakSign
    {
        private const float BobM = 0.18f;
        private const float BobHz = 2.5f;
        private const float PulseHz = 5f;
        private static readonly Color Gold = new Color(1f, 0.85f, 0.1f);
        private static readonly Color Glow = new Color(1f, 1f, 0.6f);

        private readonly Transform _root;
        private readonly Transform _pulse;
        private float _t;

        /// <summary>Aceso agora.</summary>
        public bool Shown => _root.gameObject.activeSelf;

        public WeakSign(Transform owner)
        {
            _root = new GameObject("WeakSign").transform;
            _root.SetParent(owner, false);
            // Seta para baixo: cone de ponta para baixo e um cabo.
            var cone = Art.Cone(_root, Vector3.zero, new Vector3(0.45f, 0.4f, 0.45f), Gold);
            cone.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            Art.Part(PrimitiveType.Cylinder, _root, new Vector3(0f, 0.45f, 0f), new Vector3(0.16f, 0.25f, 0.16f), Gold);
            _pulse = Art.Part(PrimitiveType.Sphere, _root, new Vector3(0f, -0.35f, 0f), Vector3.one * 0.25f, Glow).transform;
            _root.gameObject.SetActive(false);
        }

        /// <summary>Acende em local (espaço do vilão) e anima.</summary>
        public void Show(Vector3 local, float dt)
        {
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);
            _t += dt;
            _root.localPosition = local + Vector3.up * (Mathf.Abs(Mathf.Sin(_t * BobHz * Mathf.PI)) * BobM);
            _pulse.localScale = Vector3.one * (0.22f + 0.1f * Mathf.Abs(Mathf.Sin(_t * PulseHz * Mathf.PI)));
        }

        /// <summary>Apaga.</summary>
        public void Hide()
        {
            if (_root.gameObject.activeSelf) _root.gameObject.SetActive(false);
        }
    }
}
