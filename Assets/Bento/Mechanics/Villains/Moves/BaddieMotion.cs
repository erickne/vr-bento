using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Raios dos vilões novos: parede à frente e chão para pousar. Ignora gatilhos, a criança, bichos e bolhas.</summary>
    internal static class BaddieMotion
    {
        public const float KneeM = 0.75f;          // acima disto é parede (degrau é até 0,6)
        public const float ChestM = 1.3f;
        private static readonly RaycastHit[] Buffer = new RaycastHit[16];   // área de trabalho do raio

        /// <summary>Há parede entre feet e feet + dir * distance (testa na altura do joelho e do peito)?</summary>
        public static bool Blocked(Vector3 feet, Vector3 dir, float distance, Transform ignore, out Vector3 normal)
        {
            normal = -dir;
            dir = MoveMath.Planar(dir);
            if (dir.sqrMagnitude < 0.0001f) return false;
            dir.Normalize();
            foreach (var h in new[] { KneeM, ChestM })
            {
                if (Cast(feet + Vector3.up * h, dir, distance, ignore, out var hit)) { normal = hit.normal; return true; }
            }
            return false;
        }

        /// <summary>Raio que ignora o que não é cenário. Verdadeiro e o ponto mais perto, se bateu.</summary>
        public static bool Cast(Vector3 from, Vector3 dir, float distance, Transform ignore, out RaycastHit best)
        {
            best = default;
            var count = Physics.RaycastNonAlloc(from, dir, Buffer, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var found = false;
            for (var i = 0; i < count; i++)
            {
                var hit = Buffer[i];
                if (found && hit.distance >= best.distance) continue;
                var c = hit.collider;
                if (ignore != null && c.transform.IsChildOf(ignore)) continue;
                if (c.GetComponentInParent<Creature>() != null || c.GetComponentInParent<BubbleProjectile>() != null) continue;
                best = hit;
                found = true;
            }
            return found;
        }

        private static readonly Collider[] Overlaps = new Collider[8];       // área de trabalho da esfera

        /// <summary>O ponto está fora de qualquer sólido do cenário? (Um raio que nasce dentro de uma parede não a vê.)</summary>
        public static bool Clear(Vector3 point, float radius, Transform ignore)
        {
            var count = Physics.OverlapSphereNonAlloc(point, radius, Overlaps, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var c = Overlaps[i];
                if (ignore != null && c.transform.IsChildOf(ignore)) continue;
                if (c.GetComponentInParent<Creature>() != null || c.GetComponentInParent<BubbleProjectile>() != null) continue;
                return false;
            }
            return true;
        }

        /// <summary>Chão de verdade em at: o começo do raio precisa estar fora de sólidos.</summary>
        public static bool SafeGround(Vector3 at, float refY, float upM, float downM, Transform ignore, out float y)
        {
            y = refY;
            var start = new Vector3(at.x, refY + upM, at.z);
            return Clear(start, 0.2f, ignore) && Ground(at, refY, upM, downM, ignore, out y);
        }

        /// <summary>Chão no ponto at, procurando de upM acima até downM abaixo de refY.</summary>
        public static bool Ground(Vector3 at, float refY, float upM, float downM, Transform ignore, out float y) =>
            VillainMotion.TryGround(at, refY, upM, downM, ignore, out y);
    }
}
