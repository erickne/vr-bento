using System.Collections;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>As oito espécies novas de bicho (CreatureLook) e a convivência com as quatro antigas.</summary>
    public class ZooPlayTests
    {
        private static readonly string[] NewSpecies = { "squirrel", "hedgehog", "bat", "mole", "duck", "turtle", "goat", "penguin" };
        private static readonly string[] AllSpecies =
            { "fox", "bunny", "bird", "frog", "squirrel", "hedgehog", "bat", "mole", "duck", "turtle", "goat", "penguin" };
        private const int MaxParts = 22;
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
        }

        private CreatureLook Make(string species)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("ZooTest");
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

        // Cor do material da maior peça (volume da caixa envolvente)
        private static Color MainColor(GameObject go)
        {
            Renderer best = null;
            var bestVolume = -1f;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var size = r.bounds.size;
                var volume = size.x * size.y * size.z;
                if (volume > bestVolume) { bestVolume = volume; best = r; }
            }
            return best.sharedMaterial.color;
        }

        [Test]
        public void Cada_nova_especie_tem_pecas_dentro_do_limite_sem_colisor_e_tamanho_certo()
        {
            foreach (var species in NewSpecies)
            {
                var look = Make(species);
                Assert.That(look.PartCount, Is.InRange(8, MaxParts), species);
                Assert.AreEqual(0, _root.GetComponentsInChildren<Collider>().Length, species);
                var size = BoundsOf(_root).size;
                var biggest = Mathf.Max(size.x, size.y, size.z);
                Assert.That(biggest, Is.InRange(0.4f, 1.4f), species + " " + size);
            }
        }

        [Test]
        public void As_doze_especies_se_distinguem_por_silhueta_ou_cor()
        {
            var sizes = new Vector3[AllSpecies.Length];
            var colors = new Color[AllSpecies.Length];
            for (var i = 0; i < AllSpecies.Length; i++)
            {
                Make(AllSpecies[i]);
                sizes[i] = BoundsOf(_root).size;
                colors[i] = MainColor(_root);
            }
            for (var a = 0; a < sizes.Length; a++)
                for (var b = a + 1; b < sizes.Length; b++)
                {
                    var d = sizes[a] - sizes[b];
                    var bySize = Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y), Mathf.Abs(d.z)) > 0.04f;
                    var byColor = colors[a] != colors[b];
                    Assert.IsTrue(bySize || byColor, AllSpecies[a] + " x " + AllSpecies[b]);
                }
        }

        [Test]
        public void Morcego_voa_com_a_peca_mais_baixa_longe_do_chao()
        {
            Make("bat");
            Assert.That(BoundsOf(_root).min.y, Is.GreaterThanOrEqualTo(0.3f));
        }

        [UnityTest]
        public IEnumerator Todas_as_novas_andam_quando_a_raiz_se_move()
        {
            foreach (var species in NewSpecies)
            {
                var look = Make(species);
                var t = 0f;
                while (t < 0.5f)
                {
                    _root.transform.position += Vector3.forward * (2f * Time.deltaTime);
                    t += Time.deltaTime;
                    yield return null;
                }
                Assert.That(look.StepDegrees, Is.GreaterThan(5f), species);
            }
        }

        [UnityTest]
        public IEnumerator Susto_e_alegria_funcionam_nas_novas()
        {
            foreach (var species in NewSpecies)
            {
                var look = Make(species);
                yield return null;
                var before = look.Eyes[0].localScale.x;
                look.SetScared(true);
                yield return null;
                Assert.That(look.Eyes[0].localScale.x, Is.GreaterThan(before * 1.2f), species);
                look.SetHappy(true);
                Assert.IsTrue(look.Happy, species);
            }
        }
    }
}
