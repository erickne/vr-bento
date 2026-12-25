using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 101: a bola leve dos olhos e miudezas tem o tamanho pedido e poucos triângulos.</summary>
    public class Seres101SoftBitsTests
    {
        [Test]
        public void Seres101_bola_leve_tem_o_tamanho_pedido_e_poucos_triangulos()
        {
            var root = new GameObject("Seres101");
            try
            {
                var size = new Vector3(0.2f, 0.1f, 0.3f);
                var small = SoftBits.Ball(root.transform, new Vector3(1f, 2f, 3f), size, Color.white);
                var tiny = SoftBits.Ball(root.transform, Vector3.zero, Vector3.one, Color.white, SoftBits.TinySides);
                var mesh = small.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.triangles.Length / 3, Is.LessThanOrEqualTo(144));
                Assert.That(tiny.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3, Is.LessThanOrEqualTo(96));
                // Bola de diâmetro 1 com o centro na origem, como a Shapes.Ball: a escala dá o tamanho.
                Assert.That(mesh.bounds.center.magnitude, Is.LessThan(0.01f));
                Assert.That(mesh.bounds.size.y, Is.EqualTo(1f).Within(0.02f));
                Assert.That(mesh.bounds.size.x, Is.EqualTo(1f).Within(0.08f));
                Assert.AreEqual(size, small.transform.localScale);
                Assert.AreEqual(new Vector3(1f, 2f, 3f), small.transform.localPosition);
                Assert.IsNull(small.GetComponent<Collider>());
                // Mesma malha e mesmo material para toda bola igual (nada novo por instância).
                var again = SoftBits.Ball(root.transform, Vector3.zero, size, Color.white);
                Assert.AreSame(mesh, again.GetComponent<MeshFilter>().sharedMesh);
                Assert.AreSame(small.GetComponent<Renderer>().sharedMaterial, again.GetComponent<Renderer>().sharedMaterial);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
