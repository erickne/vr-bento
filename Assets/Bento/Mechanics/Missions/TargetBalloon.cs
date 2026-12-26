using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Um balão-alvo do desafio "targets": flutua balançando; uma bolha (ou a criança encostando) o estoura.
    /// Quem decide se vale é o desafio (CanPop); este só desenha e avisa.
    /// </summary>
    public sealed class TargetBalloon : MonoBehaviour, IBubbleTarget
    {
        private const float BobM = 0.18f;
        private const float BobHz = 0.6f;
        private const float SpinDegPerS = 50f;
        private const float PopS = 0.25f;
        private static readonly Color Red = new Color(0.95f, 0.25f, 0.25f);

        private Vector3 _home;
        private Transform _view;
        private float _phase, _popT = -1f;
        private Func<bool> _canPop;
        private Action<TargetBalloon> _onPop;

        /// <summary>Estourado nesta tentativa.</summary>
        public bool Popped { get; private set; }

        /// <summary>Monta um alvo em at (centro), filho de parent.</summary>
        public static TargetBalloon Create(Transform parent, Vector3 at, float radius, Func<bool> canPop, Action<TargetBalloon> onPop)
        {
            var go = new GameObject("TargetBalloon");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var t = go.AddComponent<TargetBalloon>();
            t._home = at;
            t._canPop = canPop;
            t._onPop = onPop;
            t._phase = at.x * 0.37f + at.z * 0.19f;
            t._view = new GameObject("View").transform;
            t._view.SetParent(go.transform, false);
            var d = radius * 2f;
            Art.Part(PrimitiveType.Cylinder, t._view, Vector3.zero, new Vector3(d, 0.04f, d), Red).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.Part(PrimitiveType.Cylinder, t._view, new Vector3(0f, 0f, -0.03f), new Vector3(d * 0.7f, 0.04f, d * 0.7f), Color.white).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.Part(PrimitiveType.Cylinder, t._view, new Vector3(0f, 0f, -0.06f), new Vector3(d * 0.42f, 0.04f, d * 0.42f), Red).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.Part(PrimitiveType.Cylinder, t._view, new Vector3(0f, 0f, 0.03f), new Vector3(d * 0.7f, 0.04f, d * 0.7f), Color.white).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.Part(PrimitiveType.Cylinder, t._view, new Vector3(0f, 0f, 0.06f), new Vector3(d * 0.42f, 0.04f, d * 0.42f), Red).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.Part(PrimitiveType.Cylinder, go.transform, new Vector3(0f, -radius - 0.6f, 0f), new Vector3(0.03f, 0.6f, 0.03f), Color.white);
            return t;
        }

        /// <summary>Volta inteiro (nova tentativa).</summary>
        public void Restore()
        {
            Popped = false;
            _popT = -1f;
            gameObject.SetActive(true);
            _view.localScale = Vector3.one;
        }

        /// <summary>Estoura agora (bolha, encostada ou a cena de apresentação).</summary>
        public void Pop()
        {
            if (Popped) return;
            Popped = true;
            _popT = PopS;
            _onPop?.Invoke(this);
        }

        /// <summary>Meio do alvo.</summary>
        public Vector3 BubbleCenter => transform.position;
        /// <summary>A bolha só vale com o desafio correndo e o alvo inteiro.</summary>
        public bool CanBeBubbled => !Popped && gameObject.activeInHierarchy && (_canPop == null || _canPop());
        /// <summary>A bolha acertou.</summary>
        public void OnBubbleHit() { if (CanBeBubbled) Pop(); }

        private void Update()
        {
            var t = Time.time;
            transform.position = _home + Vector3.up * (Mathf.Sin((t * BobHz + _phase) * Mathf.PI * 2f) * BobM);
            _view.Rotate(0f, SpinDegPerS * Time.deltaTime, 0f, Space.World);
            if (_popT < 0f) return;
            _popT -= Time.deltaTime;
            _view.localScale = Vector3.one * (1f + (PopS - Mathf.Max(0f, _popT)) / PopS);
            if (_popT <= 0f) { _popT = -1f; gameObject.SetActive(false); }
        }
    }
}
