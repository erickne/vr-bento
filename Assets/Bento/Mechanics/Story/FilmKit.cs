using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Ajudas sem estado dos filmes de história: suavizar, achatar direções e fazer quem fala mexer a cabeça.</summary>
    public static class FilmKit
    {
        private const float NodHz = 3.2f;          // balanço da cabeça de quem fala (vezes por segundo)
        private const float NodDeg = 7f;
        private const float TiltDeg = 4f;

        /// <summary>Curva suave de 0 a 1.</summary>
        public static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

        /// <summary>A direção no chão (sem altura), ou a reserva quando ela some.</summary>
        public static Vector3 Flat(Vector3 v, Vector3 fallback)
        {
            v.y = 0f;
            if (v.sqrMagnitude < 1e-4f) { v = fallback; v.y = 0f; }
            return v.sqrMagnitude < 1e-4f ? Vector3.forward : v.normalized;
        }

        /// <summary>Filho vazio; at é do mundo quando world, senão local.</summary>
        public static Transform Child(string name, Transform parent, Vector3 at, bool world = false)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            if (world) t.position = at; else t.localPosition = at;
            return t;
        }

        /// <summary>O herói fala: a cabeça balança de leve por cima da pose do quadro (chame no LateUpdate).</summary>
        public static void Nod(PlayerAvatar avatar, float time)
        {
            var neck = avatar != null ? avatar.Neck : null;
            if (neck == null) return;
            neck.localRotation *= Talk(time);
        }

        /// <summary>Um boneco com esqueleto fala: a cabeça (ou o tronco) balança de leve.</summary>
        public static void Nod(Rig rig, float time)
        {
            if (rig == null) return;
            var head = rig.Joint(RigJoint.Head) ?? rig.Joint(RigJoint.Torso);
            if (head != null) head.localRotation *= Talk(time);
        }

        private static Quaternion Talk(float time)
        {
            var a = Mathf.Abs(Mathf.Sin(time * NodHz * Mathf.PI));
            return Quaternion.Euler(-a * NodDeg, 0f, Mathf.Sin(time * NodHz * 0.5f * Mathf.PI) * TiltDeg);
        }

        /// <summary>Folga de quem não é o herói (bichos, peças) acima do chão, para a sola não ficar no plano do chão (m).</summary>
        public const float PropLiftM = 0.012f;

        /// <summary>Quanto o corpo do herói fica acima do chão no jogo: a pele do CharacterController (m).</summary>
        public static float FootLift(Transform body)
        {
            var controller = body != null ? body.GetComponent<CharacterController>() : null;
            return controller != null ? controller.skinWidth : 0f;
        }
    }
}
