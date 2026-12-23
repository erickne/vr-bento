using System.Collections;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cara, patas e vida dos bichos (CreatureLook).</summary>
    public class CritterPlayTests
    {
        private static readonly string[] Known = { "fox", "bunny", "bird", "frog" };
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
        }

        private CreatureLook Make(string species)
        {
            if (_root != null) Object.Destroy(_root);
            _root = new GameObject("CritterTest");
            var visual = new GameObject("Visual").transform;
            visual.SetParent(_root.transform, false);
            return CreatureLook.Build(visual, species, new Color(0.9f, 0.5f, 0.2f));
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        [Test]
        public void Cada_especie_tem_entre_8_e_22_pecas_sem_colisor()
        {
            foreach (var species in new[] { "fox", "bunny", "bird", "frog", "x" })
            {
                var look = Make(species);
                Assert.That(look.PartCount, Is.InRange(8, 22), species);
                Assert.AreEqual(0, _root.GetComponentsInChildren<Collider>().Length, species);
            }
        }

        [Test]
        public void Silhuetas_das_especies_sao_diferentes()
        {
            var sizes = new Vector3[Known.Length];
            for (var i = 0; i < Known.Length; i++)
            {
                Make(Known[i]);
                sizes[i] = BoundsOf(_root).size;
            }
            for (var a = 0; a < sizes.Length; a++)
                for (var b = a + 1; b < sizes.Length; b++)
                {
                    var d = sizes[a] - sizes[b];
                    Assert.That(Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y), Mathf.Abs(d.z)), Is.GreaterThan(0.05f), Known[a] + " x " + Known[b]);
                }
        }

        [UnityTest]
        public IEnumerator Patas_andam_em_movimento_e_param_parado()
        {
            var look = Make("fox");
            var t = 0f;
            while (t < 0.5f)
            {
                _root.transform.position += Vector3.forward * (2f * Time.deltaTime);
                t += Time.deltaTime;
                yield return null;
            }
            Assert.That(look.StepDegrees, Is.GreaterThan(10f));
            yield return new WaitForSeconds(0.5f);
            Assert.That(look.StepDegrees, Is.LessThan(3f));
        }

        [UnityTest]
        public IEnumerator Susto_cresce_olhos_e_alegria_faz_pulinhos()
        {
            var look = Make("bunny");
            yield return null;
            var before = look.Eyes[0].localScale.x;
            look.SetScared(true);
            yield return null;
            Assert.IsTrue(look.Scared);
            Assert.That(look.Eyes[0].localScale.x, Is.GreaterThan(before * 1.2f));

            look.SetHappy(true);
            var min = float.MaxValue;
            var max = float.MinValue;
            var t = 0f;
            while (t < 0.5f)
            {
                var y = look.Body.position.y;
                min = Mathf.Min(min, y);
                max = Mathf.Max(max, y);
                t += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(look.Happy);
            Assert.That(max - min, Is.GreaterThan(0.05f));
        }

        [UnityTest]
        public IEnumerator Pisca_em_seis_segundos()
        {
            var look = Make("frog");
            yield return new WaitForSeconds(6f);
            Assert.That(look.Blinks, Is.GreaterThanOrEqualTo(1));
        }
    }
}
