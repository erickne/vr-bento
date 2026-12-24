using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Contas dos movimentos dos vilões (arcos, mira, quem olha para quem), sem física: dá para testar em EditMode.</summary>
    public static class MoveMath
    {
        /// <summary>Ponto do salto em t (0 a 1): reta de from a to mais uma parábola de altura peak acima da reta.</summary>
        public static Vector3 Arc(Vector3 from, Vector3 to, float peak, float t)
        {
            t = Mathf.Clamp01(t);
            var p = Vector3.Lerp(from, to, t);
            p.y += 4f * peak * t * (1f - t);
            return p;
        }

        /// <summary>Velocidade inicial para ir de from a to em seconds segundos, com gravidade g (positiva, para baixo).</summary>
        public static Vector3 ArcVelocity(Vector3 from, Vector3 to, float seconds, float g)
        {
            seconds = Mathf.Max(0.05f, seconds);
            var d = to - from;
            return new Vector3(d.x / seconds, d.y / seconds + 0.5f * g * seconds, d.z / seconds);
        }

        /// <summary>Tempo de voo de um tiro em arco: distância dividida pela velocidade, preso entre min e max.</summary>
        public static float FlightTime(Vector3 from, Vector3 to, float speedMps, float minS, float maxS) =>
            Mathf.Clamp(Planar(to - from).magnitude / Mathf.Max(0.1f, speedMps), minS, maxS);

        /// <summary>Encurta o alvo para no máximo reach metros (no plano) a partir de from.</summary>
        public static Vector3 ClampReach(Vector3 from, Vector3 to, float reach)
        {
            var d = Planar(to - from);
            if (d.magnitude <= reach) return to;
            var p = from + d.normalized * reach;
            p.y = to.y;
            return p;
        }

        /// <summary>Quem está em viewer, olhando para forward, enxerga target dentro do meio-ângulo halfDeg?</summary>
        public static bool Looking(Vector3 viewer, Vector3 forward, Vector3 target, float halfDeg)
        {
            var f = Planar(forward);
            var to = Planar(target - viewer);
            if (f.sqrMagnitude < 0.0001f || to.sqrMagnitude < 0.0001f) return true;
            return Vector3.Angle(f, to) <= halfDeg;
        }

        /// <summary>O ponto other está atrás de quem está em self olhando para forward?</summary>
        public static bool Behind(Vector3 self, Vector3 forward, Vector3 other) =>
            Vector3.Dot(Planar(forward), Planar(other - self)) < 0f;

        /// <summary>Direção que rebate numa parede de normal n (no plano).</summary>
        public static Vector3 Bounce(Vector3 dir, Vector3 n)
        {
            var r = Vector3.Reflect(Planar(dir), Planar(n).normalized);
            return r.sqrMagnitude > 0.0001f ? r.normalized : -Planar(dir).normalized;
        }

        /// <summary>Gira dir em direção a want no máximo maxDeg graus (no plano).</summary>
        public static Vector3 Steer(Vector3 dir, Vector3 want, float maxDeg)
        {
            dir = Planar(dir); want = Planar(want);
            if (want.sqrMagnitude < 0.0001f) return dir.normalized;
            if (dir.sqrMagnitude < 0.0001f) return want.normalized;
            return Vector3.RotateTowards(dir.normalized, want.normalized, maxDeg * Mathf.Deg2Rad, 0f).normalized;
        }

        /// <summary>Vetor sem a altura.</summary>
        public static Vector3 Planar(Vector3 v) { v.y = 0f; return v; }
    }
}
