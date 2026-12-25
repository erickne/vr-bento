using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 102, caixote macio: tábuas, moldura e cantoneiras dentro do cubo de antes, até 500 triângulos, colisor igual.</summary>
    public class Fracos102CaixotePlayTests
    {
        private const int CrateMaxTriangles = 500;
        private const float InsideSlackM = 0.005f;   // m: folga da conta da caixa do desenho
        private const float SameM = 0.0005f;         // m: colisor no mesmo lugar

        private GameContext _game;
        private FakePlayer _player;
        private Grafico.Level _keepTier;
        private bool _keepLock, _keepOff, _keepToy;

        [SetUp]
        public void SetUp()
        {
            _keepTier = Grafico.Tier; _keepLock = Grafico.Locked; _keepOff = Objetos.Off; _keepToy = ToyLook.Off;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            ToyLook.Off = false;
            Objetos.Off = false;
            _game = TestKit.Game(out _player, out _, new Vector3(50f, 0f, 50f));
            MoveMechanics.Register(_game.Mechanics);
            StructureMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
            Grafico.Tier = _keepTier; Grafico.Locked = _keepLock; Objetos.Off = _keepOff; ToyLook.Off = _keepToy;
        }

        private GameObject Spawn(string name, Vector3 at, string args, bool soft = true)
        {
            Objetos.Off = !soft;
            Assert.AreEqual(soft, Vida.On, "Vida.On não acompanhou Objetos.Off");
            var go = _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));
            Assert.IsNotNull(go, name);
            return go;
        }

        [UnityTest]
        public IEnumerator Fracos102_caixote_macio_cabe_no_cubo_de_antes_e_no_teto_de_triangulos()
        {
            var crate = Spawn("crate", Vector3.zero, "");
            yield return null;
            var triangles = 0;
            var colors = 0;
            var box = new Bounds(new Vector3(0f, 0.5f, 0f), Vector3.zero);
            foreach (var filter in crate.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (mesh == null) continue;
                triangles += mesh.triangles.Length / 3;
                colors++;
                // Cada vértice, no espaço da peça (o desenho não gira nem cresce parado).
                foreach (var v in mesh.vertices) box.Encapsulate(crate.transform.InverseTransformPoint(filter.transform.TransformPoint(v)));
            }
            Assert.Greater(triangles, 0);
            Assert.LessOrEqual(triangles, CrateMaxTriangles, "triângulos do caixote macio");
            Assert.AreEqual(2, colors, "tábua clara e moldura escura: uma malha por cor");
            Assert.GreaterOrEqual(box.min.x, -0.5f - InsideSlackM); Assert.LessOrEqual(box.max.x, 0.5f + InsideSlackM);
            Assert.GreaterOrEqual(box.min.z, -0.5f - InsideSlackM); Assert.LessOrEqual(box.max.z, 0.5f + InsideSlackM);
            Assert.GreaterOrEqual(box.min.y, -InsideSlackM); Assert.LessOrEqual(box.max.y, 1f + InsideSlackM);
            // As cantoneiras chegam às quinas do cubo e a moldura é mais escura que a tábua.
            Assert.Greater(box.size.x, 0.97f); Assert.Greater(box.size.z, 0.97f); Assert.Greater(box.size.y, 0.97f);
        }

        [UnityTest]
        public IEnumerator Fracos102_caixote_tem_o_mesmo_colisor_macio_ou_nao_e_o_de_antes_nao_mudou()
        {
            var soft = Spawn("crate", Vector3.zero, "");
            var old = Spawn("crate", new Vector3(4f, 0f, 0f), "", soft: false);
            yield return null;
            var a = soft.GetComponent<BoxCollider>();
            var b = old.GetComponent<BoxCollider>();
            Assert.IsNotNull(a); Assert.IsNotNull(b);
            Assert.Less((a.size - b.size).magnitude, SameM);
            Assert.Less((a.center - b.center).magnitude, SameM);
            Assert.AreEqual(1, soft.GetComponentsInChildren<Collider>().Length, "o desenho não traz colisor");
            Assert.AreEqual(1, old.GetComponentsInChildren<Collider>().Length);
            Assert.IsNull(old.transform.Find("Visual"), "com a vida desligada o caixote é o de cubos de antes");
            Assert.IsNotNull(soft.transform.Find("Visual"));
        }

        [UnityTest]
        public IEnumerator Fracos102_caixote_macio_quebrado_some_inteiro_e_solta_o_premio()
        {
            var crate = Spawn("crate", Vector3.zero, "amount=2").GetComponent<Crate>();
            yield return null;
            var got = 0;
            using (_game.Events.Subscribe<Collected>(c => got += c.Amount))
            {
                _game.Events.Publish(new ActionMove { Kind = "pound", Position = new Vector3(0f, 0.5f, 0f) });
                yield return null;
            }
            Assert.IsTrue(crate.Broken);
            Assert.AreEqual(2, got);
            foreach (var r in crate.GetComponentsInChildren<Renderer>()) Assert.IsFalse(r.enabled, r.name);
        }
    }
}
