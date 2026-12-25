using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Chão onde um vilão começa (cartão 88). Primeiro perto de onde a fase o pôs (até NearUpM acima e NearDownM abaixo);
    /// sem chão ali, desce até o chão de baixo (posto no ar) e, sem nada embaixo, sobe até o chão de cima (posto enterrado
    /// num morro: o raio que começa dentro do chão não acha nada embaixo).
    /// </summary>
    internal static class StartGround
    {
        public const float NearUpM = 3f;       // o mesmo de sempre: degrau, deque e ponte perto de onde a fase pôs
        public const float NearDownM = 1f;
        public const float BuriedUpM = 15f;    // enterrado até tanto: vai para o chão logo acima
        public const float AirDownM = 15f;     // no ar até tanto: desce até o chão

        // Área de trabalho do raio (não é estado de jogo).
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>Altura do chão de começo em at; falso se não há chão nem perto, nem abaixo, nem acima.</summary>
        public static bool Find(Vector3 at, Transform ignore, out float y)
        {
            if (VillainMotion.TryGround(at, at.y, NearUpM, NearDownM, ignore, out y)) return true;
            if (VillainMotion.TryGround(at, at.y, 0f, AirDownM, ignore, out y)) return true;
            return LowestAbove(at, ignore, out y);
        }

        // Enterrado: o chão mais baixo acima de at (o topo do morro em que caiu), não o telhado de cima.
        private static bool LowestAbove(Vector3 at, Transform ignore, out float y)
        {
            y = at.y;
            var from = new Vector3(at.x, at.y + BuriedUpM, at.z);
            var count = Physics.RaycastNonAlloc(from, Vector3.down, Hits, BuriedUpM, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = Hits[i];
                var c = hit.collider;
                if (c.GetComponentInParent<Creature>() != null || c.GetComponentInParent<BubbleProjectile>() != null) continue;
                if (ignore != null && c.transform.IsChildOf(ignore)) continue;
                if (hit.point.y <= at.y || hit.point.y >= best) continue;
                best = hit.point.y;
            }
            if (best == float.MaxValue) return false;
            y = best;
            return true;
        }
    }
}
