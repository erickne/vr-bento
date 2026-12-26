using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    // Altura do topo do boneco (antena e itens de cabeça incluídos), medida nos desenhos de verdade (cartão 125).
    public sealed partial class PlayerAvatar
    {
        private const float TopRefreshS = 0.5f;   // a lista de desenhos é refeita de tempos em tempos (itens novos entram)
        private readonly List<Renderer> _topRenderers = new List<Renderer>();
        private float _topRefreshAt = -1f;

        /// <summary>Verdadeiro se o boneco está à vista (no óculos ele some e não há cabeça para a seta evitar).</summary>
        public bool ShownInWorld => isActiveAndEnabled;

        /// <summary>Altura (mundo) do ponto mais alto do que está desenhado no boneco. Sem desenho, a do pé.</summary>
        public float TopY()
        {
            if (Time.unscaledTime >= _topRefreshAt)
            {
                _topRefreshAt = Time.unscaledTime + TopRefreshS;
                _topRenderers.Clear();
                foreach (var r in GetComponentsInChildren<Renderer>(false))
                    if (!(r is TrailRenderer) && !(r is ParticleSystemRenderer) && !(r is SpriteRenderer)) _topRenderers.Add(r);
            }
            var top = transform.position.y;
            foreach (var r in _topRenderers)
                if (r != null && r.gameObject.activeInHierarchy && r.bounds.max.y > top) top = r.bounds.max.y;
            return top;
        }
    }
}
