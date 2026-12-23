using System.Collections;
using NUnit.Framework;
using Bento.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Visual de desenho: o shader compila, as peças têm a passada de contorno e o chão não.</summary>
    public class ToonPlayTests
    {
        [Test]
        public void Toon_shader_compila_e_tem_contorno_ligado_por_padrao()
        {
            var shader = Resources.Load<Shader>("Shaders/LowPoly");
            Assert.IsNotNull(shader);
            Assert.IsTrue(shader.isSupported, "LowPoly não compilou");
            var paint = Art.Paint(new Color(0.9f, 0.3f, 0.2f));
            Assert.IsTrue(paint.HasProperty("_Outline"));
            Assert.AreEqual(1f, paint.GetFloat("_Outline"));
            Assert.Greater(paint.GetFloat("_OutlineWidth"), 0f);
            Assert.GreaterOrEqual(paint.FindPass("OUTLINE"), 0, "falta a passada de contorno");
        }

        [UnityTest]
        public IEnumerator Toon_pecas_tem_contorno_e_chao_nao()
        {
            // Os testes rodam sem placa de vídeo (-nographics): aqui só dá para conferir as passadas.
            var root = new GameObject("ToonTest");
            var part = Art.Part(PrimitiveType.Cube, root.transform, Vector3.zero, Vector3.one, new Color(0.2f, 0.6f, 0.9f));
            yield return null;
            var paint = part.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.GreaterOrEqual(paint.FindPass("OUTLINE"), 0);
            Assert.IsTrue(paint.GetShaderPassEnabled("OUTLINE"));
            Assert.AreEqual(1f, paint.GetFloat("_Outline"));
            Assert.Less(Art.Ground().FindPass("OUTLINE"), 0, "o chão não deve ter contorno");
            Object.Destroy(root);
        }
    }
}
