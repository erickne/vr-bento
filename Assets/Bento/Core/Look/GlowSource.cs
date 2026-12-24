using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Um ponto de luz (tocha, fogueira, lampião, cristal, lava): acende o chão, as paredes e os personagens em volta,
    /// até Radius metros. Entra sozinho no GlowField do nível (a raiz acima dele) ao ligar e sai ao desligar.
    /// </summary>
    public sealed class GlowSource : MonoBehaviour
    {
        /// <summary>Fogo de tocha, fogueira e braseiro: laranja quente.</summary>
        public static readonly Color FireTint = new Color(1.3f, 0.8f, 0.38f);
        /// <summary>Lampião e lâmpada: amarelo mais calmo.</summary>
        public static readonly Color LampTint = new Color(1.2f, 0.98f, 0.62f);
        /// <summary>Cristal e pedra mágica: azul claro.</summary>
        public static readonly Color CrystalTint = new Color(0.45f, 0.75f, 1f);
        /// <summary>Lava: vermelho-laranja.</summary>
        public static readonly Color LavaTint = new Color(1.3f, 0.55f, 0.2f);
        /// <summary>Luz do dia entrando por um buraco: branca morna.</summary>
        public static readonly Color DayTint = new Color(0.95f, 0.92f, 0.82f);

        /// <summary>Alcance da luz, em metros. Zero apaga.</summary>
        public float Radius = 6f;
        /// <summary>Cor da luz.</summary>
        public Color Tint = FireTint;
        /// <summary>Força no centro (1 = poça cheia).</summary>
        public float Strength = 1f;
        /// <summary>Quanto a luz tremula: 0 parada (cristal), 1 fogo.</summary>
        public float Flicker = 1f;

        private GlowField _field;

        /// <summary>Troca cor e tremor de uma vez (encadeável): glow.As(GlowSource.CrystalTint, 0f).</summary>
        public GlowSource As(Color tint, float flicker, float strength = 1f)
        {
            Tint = tint;
            Flicker = flicker;
            Strength = strength;
            return this;
        }

        /// <summary>Cria uma luz filha de parent em local, com raio e jeito dados.</summary>
        public static GlowSource Add(Transform parent, Vector3 local, float radius, Color tint, float flicker)
        {
            var glow = new GameObject("Glow").AddComponent<GlowSource>();
            glow.transform.SetParent(parent, false);
            glow.transform.localPosition = local;
            glow.Radius = radius;
            glow.As(tint, flicker);
            glow.Join();
            return glow;
        }

        // Quem é criado solto e só depois vai para dentro do nível entra no Start (OnEnable foi cedo demais).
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
