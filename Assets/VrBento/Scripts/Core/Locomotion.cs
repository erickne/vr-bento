using UnityEngine;

namespace VrBento
{
    /// <summary>Contas de movimento, sem dependência de cena (testáveis em EditMode).</summary>
    public static class Locomotion
    {
        /// <summary>Velocidade no plano do chão, relativa à direção do olhar.</summary>
        public static Vector3 PlanarVelocity(Vector2 stick, float headYawDegrees, float maxSpeed, float deadZone)
        {
            if (stick.magnitude < deadZone) return Vector3.zero;
            var clamped = Vector2.ClampMagnitude(stick, 1f);
            return Quaternion.Euler(0f, headYawDegrees, 0f) * new Vector3(clamped.x, 0f, clamped.y) * maxSpeed;
        }

        /// <summary>Mantém a criança dentro do raio da fase.</summary>
        public static Vector3 ClampToRadius(Vector3 position, float radius)
        {
            var planar = Vector2.ClampMagnitude(new Vector2(position.x, position.z), radius);
            return new Vector3(planar.x, position.y, planar.y);
        }
    }

    /// <summary>Um giro por toque no direcional: só rearma quando o direcional volta ao centro.</summary>
    public struct SnapTurn
    {
        private const float Press = 0.7f;
        private const float Release = 0.3f;
        private bool _held;

        public float Step(float axis, float degrees)
        {
            if (Mathf.Abs(axis) < Release) { _held = false; return 0f; }
            if (_held || Mathf.Abs(axis) < Press) return 0f;
            _held = true;
            return Mathf.Sign(axis) * degrees;
        }
    }
}
