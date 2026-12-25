using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Amassa e estica só o desenho de uma peça quando a criança pisa ou esbarra nela (cartão 98, terceira volta).
    /// Vai num filho que só tem desenho: o colisor fica no pai e nunca mexe. Parado, o componente fica desligado
    /// (nenhuma conta por quadro) e não aloca nada. Não faz nada no nível Off nem com BENTO_OBJETOS=0.
    /// </summary>
    public sealed class Balanco : MonoBehaviour
    {
        /// <summary>Quanto a peça amassa no golpe de força 1, como fração da altura.</summary>
        public const float SquashFraction = 0.18f;
        /// <summary>Balanços por segundo depois do golpe.</summary>
        public const float BounceHz = 3.2f;
        /// <summary>Segundos até o balanço sumir.</summary>
        public const float SettleS = 0.7f;
        /// <summary>Graus que a peça tomba no esbarrão de força 1.</summary>
        public const float LeanDeg = 7f;

        private Vector3 _restScale;
        private Quaternion _restRotation;
        private Vector3 _leanAxis;
        private float _strength, _age;
        private bool _ready;

        /// <summary>O Balanco do filho de desenho (cria se não tem). Passe o filho, nunca o objeto com o colisor.</summary>
        public static Balanco On(Transform visual)
        {
            var found = visual.GetComponent<Balanco>();
            return found != null ? found : visual.gameObject.AddComponent<Balanco>();
        }

        private void Awake()
        {
            Rest();
            enabled = false;
        }

        private void Rest()
        {
            if (_ready) return;
            _restScale = transform.localScale;
            _restRotation = transform.localRotation;
            _ready = true;
        }

        /// <summary>Pisão de cima: amassa e volta balançando. strength 1 é o pulo normal; 0.5 um toque leve.</summary>
        public void Squash(float strength = 1f)
        {
            Kick(strength, Vector3.zero);
        }

        /// <summary>Esbarrão de lado: tomba para longe de from (posição no mundo de quem bateu) e volta balançando.</summary>
        public void Bump(Vector3 from, float strength = 1f)
        {
            var away = Vector3.ProjectOnPlane(transform.position - from, Vector3.up);
            if (away.sqrMagnitude < 1e-6f) away = Vector3.forward;
            var parent = transform.parent;
            var axis = Vector3.Cross(Vector3.up, away.normalized);
            Kick(strength, parent != null ? parent.InverseTransformDirection(axis) : axis);
        }

        private void Kick(float strength, Vector3 leanAxis)
        {
            if (!Vida.On) return;
            Rest();
            // Golpe em cima de golpe: fica o mais forte, recomeçando do início.
            _strength = Mathf.Clamp(Mathf.Max(strength, enabled ? _strength * (1f - _age / SettleS) : 0f), 0f, 2f);
            _leanAxis = leanAxis;
            _age = 0f;
            enabled = true;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= SettleS)
            {
                transform.localScale = _restScale;
                transform.localRotation = _restRotation;
                enabled = false;
                return;
            }
            var fade = 1f - _age / SettleS;
            var swing = Mathf.Cos(_age * BounceHz * Mathf.PI * 2f) * fade * fade * _strength;
            if (_leanAxis == Vector3.zero)
            {
                // Mais baixo e mais gordo, guardando mais ou menos o volume.
                var squash = swing * SquashFraction;
                transform.localScale = new Vector3(_restScale.x * (1f + squash * 0.5f), _restScale.y * (1f - squash), _restScale.z * (1f + squash * 0.5f));
            }
            else transform.localRotation = Quaternion.AngleAxis(swing * LeanDeg, _leanAxis) * _restRotation;
        }
    }
}
