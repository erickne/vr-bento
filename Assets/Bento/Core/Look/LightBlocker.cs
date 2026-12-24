using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Personagem que faz sombra nas luzes de ponto (cartão 79): uma bola em volta do corpo. O GlowField manda as mais
    /// perto da criança para o shader, que escurece o chão e as paredes atrás dela, do lado oposto à luz.
    /// </summary>
    public sealed class LightBlocker : MonoBehaviour
    {
        /// <summary>Raio da bola, em metros.</summary>
        public float Radius = 0.5f;
        /// <summary>Altura do meio da bola acima do pé (no mundo), em metros.</summary>
        public float Height = 0.5f;

        private GlowField _field;

        /// <summary>Meio da bola no mundo.</summary>
        public Vector3 Center => transform.position + Vector3.up * Height;

        /// <summary>Põe a bola de sombra num personagem.</summary>
        public static LightBlocker Attach(Transform body, float radius, float height)
        {
            var b = body.gameObject.AddComponent<LightBlocker>();
            b.Radius = radius;
            b.Height = height;
            b.Join();
            return b;
        }

        private void OnEnable() => Join();
        private void Start() => Join();

        private void OnDisable()
        {
            if (_field != null) _field.Remove(this);
            _field = null;
        }

        /// <summary>Entra no campo de luz do nível, se ainda não entrou.</summary>
        public void Join()
        {
            if (_field != null || !isActiveAndEnabled) return;
            _field = GetComponentInParent<GlowField>();
            if (_field != null) _field.Add(this);
        }
    }
}
