using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Membro de dois ossos (coxa e canela, braço e antebraço) que alcança um ponto (cartão 80). Conta pura, sem
    /// Transform: tudo num mesmo espaço. Os ossos pendem em -Y do pivô; a junta do meio dobra em X.
    /// </summary>
    public static class LimbIK
    {
        private const float Reach = 0.998f;   // nunca estica de todo: perna reta dá estalo quando volta a dobrar

        /// <summary>
        /// Gira o pivô da raiz e dobra a junta do meio para a ponta chegar em target. pole é para onde a junta do
        /// meio aponta (joelho para a frente, cotovelo para trás). bendSign +1 dobra a canela para trás do eixo Z do
        /// pivô (perna); -1 dobra o antebraço para a frente (braço). Devolve a distância que ficou faltando.
        /// </summary>
        public static float Solve(Vector3 root, Vector3 target, Vector3 pole, float upper, float lower, float bendSign,
            out Quaternion rootRotation, out float bendDegrees)
        {
            var d = target - root;
            var dist = d.magnitude;
            var dir = dist > 1e-5f ? d / dist : Vector3.down;
            var reach = Mathf.Clamp(dist, Mathf.Abs(upper - lower) + 1e-4f, (upper + lower) * Reach);
            var cosRoot = (upper * upper + reach * reach - lower * lower) / (2f * upper * reach);
            var rootAngle = Mathf.Acos(Mathf.Clamp(cosRoot, -1f, 1f)) * Mathf.Rad2Deg;
            var cosMid = (upper * upper + lower * lower - reach * reach) / (2f * upper * lower);
            var inner = Mathf.Acos(Mathf.Clamp(cosMid, -1f, 1f)) * Mathf.Rad2Deg;

            var axis = Vector3.Cross(dir, pole);
            if (axis.sqrMagnitude < 1e-8f) axis = Vector3.Cross(dir, Mathf.Abs(dir.x) < 0.9f ? Vector3.right : Vector3.forward);
            axis.Normalize();
            var bone = Quaternion.AngleAxis(rootAngle, axis) * dir;
            var side = Vector3.Cross(axis, bone);   // perpendicular ao osso, no plano, do lado do pole
            var forward = bendSign > 0f ? side : -side;
            rootRotation = Quaternion.LookRotation(forward, -bone);
            bendDegrees = (180f - inner) * Mathf.Sign(bendSign);
            return Mathf.Max(0f, dist - reach);
        }

        /// <summary>Onde fica a ponta com a raiz girada e o meio dobrado (para conferir e para os testes).</summary>
        public static Vector3 Tip(Vector3 root, Quaternion rootRotation, float upper, float lower, float bendDegrees) =>
            root + rootRotation * (Vector3.down * upper + Quaternion.Euler(bendDegrees, 0f, 0f) * (Vector3.down * lower));
    }
}
