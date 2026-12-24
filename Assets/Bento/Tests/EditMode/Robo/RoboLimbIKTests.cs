using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Conta do membro de dois ossos (cartão 80): a ponta chega no alvo, a junta dobra para o lado certo.</summary>
    public class RoboLimbIKTests
    {
        private const float Upper = 0.15f, Lower = 0.1f;

        [Test]
        public void Robo_ik_ponta_chega_no_alvo_alcancavel()
        {
            var root = new Vector3(0.1f, 0.34f, 0f);
            foreach (var target in new[] { new Vector3(0.1f, 0.12f, 0.08f), new Vector3(0.12f, 0.2f, -0.1f), new Vector3(0.05f, 0.15f, 0f) })
            {
                LimbIK.Solve(root, target, Vector3.forward, Upper, Lower, 1f, out var rot, out var bend);
                var tip = LimbIK.Tip(root, rot, Upper, Lower, bend);
                Assert.Less(Vector3.Distance(tip, target), 0.003f, target.ToString());
                Assert.Greater(bend, 0f, "joelho dobra para trás da canela (positivo)");
                var knee = root + rot * (Vector3.down * Upper);
                var mid = (root + target) * 0.5f;
                Assert.Greater(Vector3.Dot(knee - mid, Vector3.forward), -0.001f, "o joelho vai para a frente");
            }
        }

        [Test]
        public void Robo_ik_alvo_longe_estica_sem_passar_e_sem_nan()
        {
            var root = Vector3.zero;
            var missing = LimbIK.Solve(root, new Vector3(0f, -1f, 0f), Vector3.forward, Upper, Lower, 1f, out var rot, out var bend);
            var tip = LimbIK.Tip(root, rot, Upper, Lower, bend);
            Assert.Greater(missing, 0.7f);
            Assert.LessOrEqual(tip.magnitude, Upper + Lower + 1e-4f);
            LimbIK.Solve(root, root, Vector3.forward, Upper, Lower, -1f, out rot, out bend);
            Assert.IsFalse(float.IsNaN(rot.x + rot.y + rot.z + rot.w + bend));
            LimbIK.Solve(root, Vector3.forward * 0.2f, Vector3.forward, Upper, Lower, -1f, out rot, out bend);
            Assert.IsFalse(float.IsNaN(rot.x + rot.y + rot.z + rot.w + bend), "pole na mesma linha do alvo");
            Assert.Less(bend, 0f, "braço dobra para o outro lado");
        }
    }
}
