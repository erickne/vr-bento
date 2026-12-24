using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Caixa chanfrada (cartão 77): ocupa o cubo do Unity, sem vértice inválido, barata e virada para fora.</summary>
    public class EstiloRoundBoxTests
    {
        private static readonly Vector3[] Scales =
        {
            new Vector3(1f, 1f, 1f), new Vector3(4f, 0.4f, 1.2f), new Vector3(30f, 0.5f, 0.5f), new Vector3(0.36f, 6f, 0.36f),
            new Vector3(12f, 3f, 0.4f), new Vector3(200f, 1f, 2f),
        };

        [Test]
        public void Estilo_caixa_tem_o_tamanho_do_cubo_e_e_barata()
        {
            foreach (var scale in Scales)
            {
                var mesh = RoundMesh.For(RoundMesh.Shape.Box, scale);
                Assert.IsNotNull(mesh, scale.ToString());
                var b = mesh.bounds;
                Assert.That(Vector3.Distance(b.center, Vector3.zero), Is.LessThan(1e-4f), scale.ToString());
                Assert.That(Vector3.Distance(b.size, Vector3.one), Is.LessThan(1e-4f), scale.ToString());
                foreach (var v in mesh.vertices) Assert.IsFalse(float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z), scale.ToString());
                foreach (var n in mesh.normals) Assert.That(n.magnitude, Is.EqualTo(1f).Within(1e-3f));
                Assert.That(mesh.triangles.Length / 3, Is.LessThanOrEqualTo(44), scale.ToString());
            }
        }

        [Test]
        public void Estilo_caixa_tem_as_faces_viradas_para_fora()
        {
            var mesh = RoundMesh.For(RoundMesh.Shape.Box, new Vector3(3f, 1f, 2f));
            var v = mesh.vertices;
            var t = mesh.triangles;
            var area = 0f;
            for (var i = 0; i < t.Length; i += 3)
            {
                var c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                var f = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                Assert.That(Vector3.Dot(f, c), Is.GreaterThan(0f), "triângulo " + i / 3);
                area += f.magnitude * 0.5f;
            }
            // Fechada: a área fica perto da do cubo (6), um pouco menor pelo chanfro.
            Assert.That(area, Is.InRange(5.4f, 6f));
        }
    }
}
