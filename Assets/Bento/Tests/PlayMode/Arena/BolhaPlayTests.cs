using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Bolha de sabão (cartão 82): transparente, do tamanho do bicho, e o bicho continua à vista lá dentro.</summary>
    public class BolhaPlayTests
    {
        private const float HitBlinkS = 0.6f;   // o pisca-pisca do golpe dura 0,45 s (HealthView)

        private VillainsKit _k;

        [SetUp]
        public void SetUp() => _k = new VillainsKit();

        [TearDown]
        public void TearDown() => _k.Dispose();

        private static Renderer Bubble(Component owner)
        {
            foreach (var r in owner.GetComponentsInChildren<Renderer>(true))
                if (r.name == SoapBubble.Name) return r;
            return null;
        }

        [UnityTest]
        public IEnumerator Bolha_e_transparente_e_o_bicho_aparece_dentro()
        {
            yield return null;
            var b = _k.Spawn<Baddie>("hopper", new Vector3(0f, 0f, 6f), "hp=3");
            yield return null;
            var bubble = Bubble(b);
            Assert.IsNotNull(bubble, "o bicho tem a bolha montada");
            Assert.IsFalse(bubble.gameObject.activeInHierarchy, "escondida enquanto ele anda");
            ((IBubbleTarget)b).OnBubbleHit();
            yield return null;
            yield return null;
            Assert.AreEqual(BaddieState.Stunned, b.State);
            Assert.IsTrue(bubble.gameObject.activeInHierarchy, "preso, a bolha aparece");
            var m = bubble.sharedMaterial;
            Assert.AreEqual("Bento/Bubble", m.shader.name);
            Assert.GreaterOrEqual(m.renderQueue, 3000, "fila transparente: desenha depois do bicho opaco");
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, bubble.shadowCastingMode);
            Assert.IsNull(bubble.GetComponent<Collider>(), "a bolha não empurra nada");
            // O bicho pisca por um instante ao levar o golpe (some e volta); conta as peças com o pisca-pisca acabado.
            for (var t = 0f; t < HitBlinkS; t += Time.deltaTime) yield return null;
            Assert.AreEqual(BaddieState.Stunned, b.State, "continua preso depois do pisca-pisca");
            // Pelo lugar das peças (sem placa de vídeo, -nographics, as caixas de desenho vêm vazias).
            var center = bubble.transform.position;
            var radius = bubble.transform.lossyScale.x * 0.5f;
            var inside = 0;
            foreach (var r in b.GetComponentsInChildren<Renderer>())
            {
                if (r == bubble || r is ParticleSystemRenderer) continue;
                if (!r.enabled) continue;
                if (Vector3.Distance(r.transform.position, center) <= radius) inside++;
            }
            Assert.Greater(inside, 3, "as partes do bicho seguem ligadas, dentro da bolha");
        }

        [UnityTest]
        public IEnumerator Bolha_cobre_o_bicho_inteiro()
        {
            yield return null;
            var b = _k.Spawn<Baddie>("charger", new Vector3(0f, 0f, 6f), "hp=3");
            yield return null;
            var bubble = Bubble(b);
            Assert.IsNotNull(bubble);
            var body = new Bounds(b.transform.position + Vector3.up * b.HeightM * 0.5f, Vector3.zero);
            foreach (var r in b.GetComponentsInChildren<Renderer>())
                if (r != bubble && !(r is ParticleSystemRenderer)) body.Encapsulate(r.bounds);
            var side = Mathf.Max(body.size.x, Mathf.Max(body.size.y, body.size.z));
            Assert.GreaterOrEqual(bubble.transform.lossyScale.x + 0.001f, Mathf.Min(side, b.HeightM * 0.95f * SoapBubble.MaxGrow),
                "diâmetro no tamanho do bicho");
        }
    }
}
