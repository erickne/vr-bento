using UnityEngine;

namespace Bento.Core
{
    /// <summary>Uma pose: quanto cada junta gira (graus) e anda (metros) a partir do repouso, e o amassar do corpo.</summary>
    public sealed class RigPose
    {
        private const int N = (int)RigJoint.Count;

        /// <summary>Giro de cada junta em graus (Euler local), somado ao repouso.</summary>
        public readonly Vector3[] Rot = new Vector3[N];
        /// <summary>Deslocamento de cada junta em metros (no espaço do pai).</summary>
        public readonly Vector3[] Pos = new Vector3[N];
        /// <summary>Esticão do corpo inteiro: +0,2 = 20% mais alto (e mais fino, mantendo o volume).</summary>
        public float Stretch;

        /// <summary>Zera tudo.</summary>
        public void Clear()
        {
            for (var i = 0; i < N; i++) { Rot[i] = Vector3.zero; Pos[i] = Vector3.zero; }
            Stretch = 0f;
        }

        /// <summary>Soma outra pose com peso w.</summary>
        public void Add(RigPose other, float w)
        {
            if (w == 0f) return;
            for (var i = 0; i < N; i++)
            {
                Rot[i] += other.Rot[i] * w;
                Pos[i] += other.Pos[i] * w;
            }
            Stretch += other.Stretch * w;
        }

        /// <summary>Multiplica tudo por k (para normalizar uma mistura).</summary>
        public void Scale(float k)
        {
            for (var i = 0; i < N; i++) { Rot[i] *= k; Pos[i] *= k; }
            Stretch *= k;
        }

        internal void R(RigJoint j, float x, float y, float z) => Rot[(int)j] += new Vector3(x, y, z);
        internal void P(RigJoint j, float x, float y, float z) => Pos[(int)j] += new Vector3(x, y, z);
    }
}
