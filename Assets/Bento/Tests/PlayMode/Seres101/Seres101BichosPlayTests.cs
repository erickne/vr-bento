using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 101, bloco A: bichos e cercadinho com vida, sem mudar o visual antigo, a colisão nem o custo.</summary>
    public class Seres101BichosPlayTests
    {
        private static readonly string[] Species =
            { "fox", "bunny", "bird", "frog", "squirrel", "hedgehog", "bat", "mole", "duck", "turtle", "goat", "penguin" };
        // Triângulos de cada bicho antes do cartão 101 (medidos no ramo base, com a vida desligada).
        private static readonly int[] OldTriangles = { 7056, 8592, 6936, 6732, 7152, 6000, 7104, 6384, 6336, 6120, 6528, 7080 };
        private const int OldPenRenderers = 13, OldPenTriangles = 1080;
        private const int PenTriangleCap = 3600;     // cercadinho novo: poste torneado, corda, portão, placa e bandeirolas
        private const int PenRendererCap = 13;       // nunca mais desenhos que o antigo

        private GameContext _game;
        private FakePlayer _player;
        private GameObject _floor;
        private readonly List<GameObject> _made = new List<GameObject>();
        private Grafico.Level _keepTier;
        private bool _keepLock, _keepOff;

        [SetUp]
        public void SetUp()
        {
            _keepTier = Grafico.Tier; _keepLock = Grafico.Locked; _keepOff = Objetos.Off;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            Objetos.Off = false;
            Random.InitState(101);
            _game = TestKit.Game(out _player, out _, new Vector3(0f, 0f, -30f));
            CaptureMechanics.Register(_game.Mechanics);
            _floor = TestKit.Floor(80f);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _made) if (go != null) Object.Destroy(go);
            _made.Clear();
            Object.Destroy(_floor);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
            Grafico.Tier = _keepTier; Grafico.Locked = _keepLock; Objetos.Off = _keepOff;
        }

        private CreatureLook Look(string species)
        {
            var root = new GameObject("Seres101-" + species);
            _made.Add(root);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            return CreatureLook.Build(visual, species, new Color(0.9f, 0.5f, 0.2f));
        }

        private GameObject Spawn(string name, Vector3 at, string args)
        {
            var go = _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));
            _made.Add(go);
            return go;
        }

        private static int Triangles(Component root) => Seres101FotoPlayTests.Triangles(root.transform);

        private static bool Marked(Component root)
        {
            var uv = new List<Vector4>();
            foreach (var f in root.GetComponentsInChildren<MeshFilter>())
            {
                uv.Clear();
                f.sharedMesh.GetUVs(3, uv);
                if (uv.Count > 0) return true;
            }
            return false;
        }

        // ---------- Antes: com a vida desligada é o visual antigo ----------

        [Test]
        public void Seres101_bicho_sem_vida_e_o_antigo()
        {
            Objetos.Off = true;
            for (var i = 0; i < Species.Length; i++)
            {
                var look = Look(Species[i]);
                Assert.AreEqual(OldTriangles[i], Triangles(look), Species[i]);
                Assert.IsNull(look.Rig.Layer, Species[i]);
                Assert.IsFalse(Marked(look), Species[i]);
            }
        }

        [Test]
        public void Seres101_bicho_sem_vida_tem_o_olho_do_tamanho_antigo()
        {
            foreach (var species in Species)
            {
                Objetos.Off = true;
                var old = Look(species).Eyes[0].localScale.x;
                Objetos.Off = false;
                var now = Look(species).Eyes[0].localScale.x;
                Assert.That(now, Is.EqualTo(old * 1.2f).Within(0.001f), species);
            }
        }

        [Test]
        public void Seres101_cercadinho_sem_vida_e_o_antigo()
        {
            Objetos.Off = true;
            var pen = Spawn("pen", Vector3.zero, "radius=2.5");
            Assert.AreEqual(OldPenRenderers, pen.GetComponentsInChildren<Renderer>().Length);
            Assert.AreEqual(OldPenTriangles, Triangles(pen.transform));
            Assert.IsNull(pen.GetComponentInChildren<Balanco>());
            Assert.IsFalse(Marked(pen.transform));
        }

        // ---------- Colisão e tamanho de jogo iguais ----------

        [Test]
        public void Seres101_bichos_e_cercadinho_continuam_sem_colisor()
        {
            foreach (var off in new[] { true, false })
            {
                Objetos.Off = off;
                for (var i = 0; i < Species.Length; i++)
                {
                    var c = Spawn("creature", new Vector3(i * 2f - 11f, 0f, 6f), $"species={Species[i]};behavior=sleepy");
                    Assert.AreEqual(0, c.GetComponentsInChildren<Collider>().Length, Species[i]);
                }
                var pen = Spawn("pen", new Vector3(0f, 0f, -6f), "radius=2.5");
                Assert.AreEqual(0, pen.GetComponentsInChildren<Collider>().Length, "pen");
            }
        }

        [Test]
        public void Seres101_bicho_com_vida_tem_a_mesma_altura_e_as_mesmas_pecas()
        {
            foreach (var species in Species)
            {
                Objetos.Off = true;
                var old = Look(species);
                var oldTop = Top(old);
                Objetos.Off = false;
                var now = Look(species);
                Assert.AreEqual(old.PartCount, now.PartCount, species);
                Assert.That(Top(now), Is.EqualTo(oldTop).Within(0.06f), species);
                Assert.AreEqual(old.GetComponentsInChildren<Renderer>().Length, now.GetComponentsInChildren<Renderer>().Length, species);
            }
        }

        private static float Top(Component root)
        {
            var top = float.MinValue;
            foreach (var r in root.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
            return top;
        }

        // ---------- Custo ----------

        [Test]
        public void Seres101_bicho_com_vida_nao_tem_mais_triangulos()
        {
            for (var i = 0; i < Species.Length; i++)
                Assert.That(Triangles(Look(Species[i])), Is.LessThanOrEqualTo(OldTriangles[i]), Species[i]);
        }

        [Test]
        public void Seres101_cercadinho_com_vida_cabe_no_teto()
        {
            var pen = Spawn("pen", Vector3.zero, "radius=2.5");
            Assert.That(pen.GetComponentsInChildren<Renderer>().Length, Is.LessThanOrEqualTo(PenRendererCap));
            Assert.That(Triangles(pen.transform), Is.LessThanOrEqualTo(PenTriangleCap));
            Assert.IsTrue(Marked(pen.transform), "bandeirolas com pano");
        }

        [Test]
        public void Seres101_bichos_dividem_os_materiais()
        {
            var a = Look("fox");
            var b = Look("fox");
            var ra = a.GetComponentsInChildren<Renderer>();
            var rb = b.GetComponentsInChildren<Renderer>();
            for (var i = 0; i < ra.Length; i++) Assert.AreSame(ra[i].sharedMaterial, rb[i].sharedMaterial);
        }

        [UnityTest]
        public IEnumerator Seres101_vida_do_bicho_nao_aloca_por_quadro()
        {
            var look = Look("fox");
            yield return null;
            for (var i = 0; i < 30; i++) look.Rig.Step(0.016f);
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 600; i++) look.Rig.Step(0.016f);
            Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before);
        }

        // ---------- Vida ----------

        [UnityTest]
        public IEnumerator Seres101_rabo_abana_e_orelha_mexe_parado()
        {
            var look = Look("fox");
            var tail = look.Rig.Joint(RigJoint.Tail);
            var ear = look.Rig.Joint(RigJoint.EarL);
            float tailMin = float.MaxValue, tailMax = float.MinValue, earMove = 0f;
            var earRest = ear.localRotation;
            for (var t = 0f; t < 4f; t += Time.deltaTime)
            {
                yield return null;
                var yaw = Mathf.DeltaAngle(0f, tail.localEulerAngles.y);
                tailMin = Mathf.Min(tailMin, yaw); tailMax = Mathf.Max(tailMax, yaw);
                earMove = Mathf.Max(earMove, Quaternion.Angle(earRest, ear.localRotation));
            }
            Assert.That(tailMax - tailMin, Is.GreaterThan(10f), "rabo");
            Assert.That(earMove, Is.GreaterThan(5f), "orelha");
        }

        [UnityTest]
        public IEnumerator Seres101_corpo_respira_parado_e_para_de_respirar_andando()
        {
            var look = Look("fox");
            var body = look.Body.GetChild(0);
            Assert.IsNotNull(body.GetComponent<MeshFilter>());
            float min = float.MaxValue, max = float.MinValue;
            for (var t = 0f; t < 3.5f; t += Time.deltaTime)
            {
                yield return null;
                min = Mathf.Min(min, body.localScale.x); max = Mathf.Max(max, body.localScale.x);
            }
            Assert.That(max / min, Is.GreaterThan(1.03f), "parado respira");
            // Andando no passo cheio o respiro some (era o que tremia com a fase do shader).
            look.Rig.DriveSpeed(look.Rig.WalkSpeed * 1.5f);
            yield return new WaitForSeconds(1f);
            min = float.MaxValue; max = float.MinValue;
            for (var t = 0f; t < 2f; t += Time.deltaTime)
            {
                yield return null;
                min = Mathf.Min(min, body.localScale.x); max = Mathf.Max(max, body.localScale.x);
            }
            Assert.That(max / min, Is.LessThan(1.004f), "andando não respira");
            // Nada marcado para o shader nos bichos: a vida deles é toda do Rig.
            Assert.IsFalse(Marked(look));
        }

        [UnityTest]
        public IEnumerator Seres101_estados_continuam_trocando()
        {
            foreach (var off in new[] { true, false })
            {
                Objetos.Off = off;
                var look = Look("bunny");
                yield return null;
                var calm = look.Eyes[0].localScale.x;
                look.SetScared(true);
                yield return new WaitForSeconds(0.4f);
                Assert.IsTrue(look.Scared);
                Assert.That(look.Eyes[0].localScale.x, Is.GreaterThan(calm * 1.2f), "olho arregalado, vida " + !off);
                look.SetScared(false);
                look.SetHappy(true);
                Assert.IsTrue(look.Happy);
                Assert.IsFalse(look.Scared);
                look.SetHappy(false);
                look.SetTrapped(true);
                Assert.IsTrue(look.Trapped);
                look.SetTrapped(false);
                Assert.IsFalse(look.Trapped);
            }
        }

        [UnityTest]
        public IEnumerator Seres101_pulo_amassa_e_estica_so_com_vida()
        {
            foreach (var off in new[] { true, false })
            {
                Objetos.Off = off;
                var go = Spawn("creature", new Vector3(off ? -4f : 4f, 0f, 0f), "species=frog;behavior=sleepy");
                var creature = go.GetComponent<Creature>();
                var visual = go.GetComponentInChildren<CreatureLook>().transform;
                creature.Bubble(_player.Body);
                creature.Deliver(go.transform.position, 2.5f);
                float min = 1f, max = 1f;
                for (var t = 0f; t < 2.5f; t += Time.deltaTime)
                {
                    yield return null;
                    min = Mathf.Min(min, visual.localScale.y); max = Mathf.Max(max, visual.localScale.y);
                    // Amassa e estica sem mudar o volume.
                    var s = visual.localScale;
                    Assert.That(s.x * s.y * s.z, Is.EqualTo(1f).Within(0.01f));
                }
                if (off) { Assert.AreEqual(1f, min, 0.0001f); Assert.AreEqual(1f, max, 0.0001f); }
                else { Assert.That(min, Is.LessThan(0.9f)); Assert.That(max, Is.GreaterThan(1.05f)); }
            }
        }

        [UnityTest]
        public IEnumerator Seres101_bicho_parado_fica_no_tamanho_certo()
        {
            var go = Spawn("creature", Vector3.zero, "species=frog;behavior=jumper;roam=0.1");
            var visual = go.GetComponentInChildren<CreatureLook>().transform;
            go.GetComponent<Creature>().Bubble(_player.Body);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(Vector3.one, visual.localScale);
        }

        [UnityTest]
        public IEnumerator Seres101_placa_do_cercadinho_balanca_na_entrega()
        {
            var pen = Spawn("pen", Vector3.zero, "radius=2.5");
            var sign = pen.GetComponentInChildren<Balanco>();
            Assert.IsNotNull(sign);
            var c = Spawn("creature", new Vector3(0.5f, 0f, 0f), "species=fox;behavior=sleepy").GetComponent<Creature>();
            c.Bubble(_player.Body);
            var moved = 0f;
            for (var t = 0f; t < 1f; t += Time.deltaTime)
            {
                yield return null;
                moved = Mathf.Max(moved, Mathf.Abs(sign.transform.localScale.y - 1f));
            }
            Assert.AreEqual(CreatureState.Delivered, c.State);
            Assert.That(moved, Is.GreaterThan(0.02f));
        }
    }
}
