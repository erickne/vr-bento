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
    /// <summary>Cartão 101, bloco B: inimigos comuns mais macios e com vida parada, sem mudar o antigo, a colisão, as poses nem o custo.</summary>
    public class Seres101InimigosPlayTests
    {
        private static readonly string[] Villains = { "deer", "hooded", "alien", "rival" };
        private static readonly int[] OldVillainTriangles = { 5232, 4512, 5076, 5220 };
        private static readonly string[] Baddies =
        {
            "hopper", "charger", "cannon", "bomber", "crab", "ghost", "snowman", "giant", "tower", "monkey", "mole", "twins",
            "roller", "diver", "owl", "bat", "bee", "dragonfly", "gull", "vulture", "balloonist", "flyfish", "magma", "penguin",
            "sandshark", "stormcloud", "spider", "puffer", "knight", "mimic", "whistler", "medic", "beaver", "sumo", "popper",
            "tossers", "stack", "blower", "centipede", "octopus", "golem", "cloudwhale", "flock", "firefly",
        };
        // Triângulos de cada um antes do cartão 101 (medidos neste ramo com a vida desligada, que monta o visual antigo),
        // logo depois de montar: sem nenhum passo do boneco, as peças que ele só liga andando ainda não contam.
        private static readonly int[] OldBaddieTriangles =
        {
            6396, 6096, 6816, 4512, 7188, 6648, 7284, 5532, 6096, 9852, 4512, 6084,
            5088, 5088, 5256, 4560, 4872, 5808, 4788, 5112, 3600, 4752, 3456, 3720,
            360, 4056, 4560, 3456, 5064, 384, 4032, 4608, 3816, 3984, 4920, 6672,
            9072, 5040, 3744, 8640, 3828, 5052, 18720, 4704,
        };
        // Mecânicas (nome registrado) cujas formas de acerto são comparadas com a vida desligada e ligada.
        private static readonly string[] Spawned =
        {
            "chaser", "patrol", "hopper", "charger", "spitter", "bomber", "crab", "ghost", "snowman", "giant", "monkey", "mole", "roller", "tower",
        };
        private static readonly string[] Pivots =
        {
            "Arm", "Held", "Shell", "ClawL", "ClawR", "WingL", "WingR", "Prop", "HandL", "HandR", "Ball", "Walk", "FootL", "FootR", "LegL", "LegR", "FistL", "FistR",
        };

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
            _game = TestKit.Game(out _player, out _, new Vector3(0f, 0f, -60f));
            VillainMechanics.Register(_game.Mechanics);
            _floor = TestKit.Floor(200f);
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

        private Transform Holder(string name)
        {
            var root = new GameObject("Seres101-" + name);
            _made.Add(root);
            return root.transform;
        }

        private BaddieLook Baddie(string type, out Transform root)
        {
            root = Holder(type);
            return BaddieLook.Build(root, type);
        }

        private static int Triangles(Transform root) => Seres101FotoPlayTests.Triangles(root);

        private static bool Has(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return true;
            return false;
        }

        // ---------- Antes: com a vida desligada é o visual antigo ----------

        [Test]
        public void Seres101_inimigo_sem_vida_e_o_antigo()
        {
            Objetos.Off = true;
            var wrong = new System.Text.StringBuilder();
            for (var i = 0; i < Baddies.Length; i++)
            {
                Baddie(Baddies[i], out var root);
                var got = Triangles(root);
                if (got != OldBaddieTriangles[i]) wrong.Append(Baddies[i]).Append(' ').Append(OldBaddieTriangles[i]).Append("->").Append(got).Append("; ");
                Assert.IsFalse(Has(root, "Shine"), Baddies[i]);
            }
            Assert.AreEqual("", wrong.ToString(), "triângulos do visual antigo");
            for (var i = 0; i < Villains.Length; i++)
            {
                var root = Holder(Villains[i]);
                var look = VillainLook.Build(root, Villains[i]);
                Assert.AreEqual(OldVillainTriangles[i], Triangles(root), Villains[i]);
                Assert.IsNull(look.Rig.Layer, Villains[i]);
            }
        }

        // ---------- Colisão, altura, juntas e pivôs iguais ----------

        [Test]
        public void Seres101_visual_do_inimigo_continua_sem_colisor()
        {
            foreach (var off in new[] { true, false })
            {
                Objetos.Off = off;
                foreach (var type in Baddies)
                {
                    Baddie(type, out var root);
                    Assert.AreEqual(0, root.GetComponentsInChildren<Collider>(true).Length, type);
                }
                foreach (var name in Villains)
                {
                    var root = Holder(name);
                    VillainLook.Build(root, name);
                    Assert.AreEqual(0, root.GetComponentsInChildren<Collider>(true).Length, name);
                }
            }
        }

        [Test]
        public void Seres101_altura_cabeca_pernas_e_pivos_sao_os_mesmos()
        {
            foreach (var type in Baddies)
            {
                Objetos.Off = true;
                var old = Baddie(type, out _);
                Objetos.Off = false;
                var now = Baddie(type, out _);
                Assert.AreEqual(old.HeightM, now.HeightM, type);
                Assert.AreEqual(old.Head != null, now.Head != null, type + " cabeça");
                Assert.AreEqual(old.Neckless, now.Neckless, type + " pescoço");
                Assert.AreEqual(old.Rig.LegLength, now.Rig.LegLength, 0.0001f, type + " perna");
                for (var j = 0; j < (int)RigJoint.Count; j++)
                    Assert.AreEqual(old.Rig.Joint((RigJoint)j) != null, now.Rig.Joint((RigJoint)j) != null, type + " junta " + (RigJoint)j);
                if (old.Head != null) Assert.That(Vector3.Distance(old.Head.localPosition, now.Head.localPosition), Is.LessThan(0.12f), type + " pivô da cabeça");
                foreach (var pivot in Pivots)
                {
                    Assert.AreEqual(old.Get(pivot) != null, now.Get(pivot) != null, type + " " + pivot);
                    if (old.Get(pivot) != null && old.Get(pivot).parent.name == now.Get(pivot).parent.name)
                        Assert.AreEqual(old.Get(pivot).localPosition, now.Get(pivot).localPosition, type + " " + pivot);
                }
            }
            foreach (var name in Villains)
            {
                Objetos.Off = true;
                var old = VillainLook.Build(Holder(name), name);
                Objetos.Off = false;
                var now = VillainLook.Build(Holder(name), name);
                Assert.AreEqual(old.HeightM, now.HeightM, name);
                Assert.AreEqual(old.PartCount, now.PartCount, name);
                for (var j = 0; j < (int)RigJoint.Count; j++)
                    Assert.AreEqual(old.Rig.Joint((RigJoint)j) != null, now.Rig.Joint((RigJoint)j) != null, name + " junta " + (RigJoint)j);
            }
        }

        [UnityTest]
        public IEnumerator Seres101_formas_de_acerto_iguais_com_e_sem_vida()
        {
            var shapes = new Dictionary<string, string>();
            foreach (var off in new[] { true, false })
            {
                Objetos.Off = off;
                for (var i = 0; i < Spawned.Length; i++)
                {
                    Random.InitState(7 + i);
                    var go = _game.Mechanics.Spawn(Spawned[i], TestKit.At(_game, new Vector3(i * 6f - 40f, 0f, off ? 20f : 40f), ""));
                    _made.Add(go);
                    yield return null;
                    var text = new System.Text.StringBuilder();
                    foreach (var c in go.GetComponentsInChildren<Collider>(true))
                    {
                        text.Append(c.GetType().Name).Append(c.isTrigger ? " gatilho " : " solido ");
                        if (c is CharacterController cc) text.Append(cc.radius.ToString("F3")).Append(' ').Append(cc.height.ToString("F3")).Append(' ').Append(cc.center.ToString("F3"));
                        else if (c is SphereCollider s) text.Append(s.radius.ToString("F3")).Append(' ').Append(s.center.ToString("F3"));
                        else if (c is CapsuleCollider k) text.Append(k.radius.ToString("F3")).Append(' ').Append(k.height.ToString("F3")).Append(' ').Append(k.center.ToString("F3"));
                        else if (c is BoxCollider b) text.Append(b.size.ToString("F3")).Append(' ').Append(b.center.ToString("F3"));
                        text.Append(c.transform.lossyScale.ToString("F3")).Append(';');
                    }
                    var baddie = go.GetComponent<Baddie>();
                    if (baddie != null) text.Append(" altura ").Append(baddie.HeightM.ToString("F3")).Append(" escala ").Append(baddie.Scale.ToString("F3"));
                    if (off) shapes[Spawned[i]] = text.ToString();
                    else Assert.AreEqual(shapes[Spawned[i]], text.ToString(), Spawned[i]);
                }
            }
        }

        // ---------- Custo ----------

        [Test]
        public void Seres101_inimigo_com_vida_nao_tem_mais_triangulos_e_cabe_no_teto_de_pecas()
        {
            for (var i = 0; i < Baddies.Length; i++)
            {
                var look = Baddie(Baddies[i], out var root);
                Assert.That(Triangles(root), Is.LessThanOrEqualTo(OldBaddieTriangles[i]), Baddies[i]);
                Assert.That(look.PartCount, Is.InRange(4, BaddieLook.PartLimit), Baddies[i]);
            }
            for (var i = 0; i < Villains.Length; i++)
            {
                var root = Holder(Villains[i]);
                var look = VillainLook.Build(root, Villains[i]);
                Assert.That(Triangles(root), Is.LessThanOrEqualTo(OldVillainTriangles[i]), Villains[i]);
                Assert.That(look.PartCount, Is.InRange(10, 18), Villains[i]);
            }
        }

        [Test]
        public void Seres101_inimigos_iguais_dividem_malhas_e_materiais()
        {
            Baddie("hopper", out var a);
            Baddie("hopper", out var b);
            var ra = a.GetComponentsInChildren<MeshRenderer>(true);
            var rb = b.GetComponentsInChildren<MeshRenderer>(true);
            Assert.AreEqual(ra.Length, rb.Length);
            for (var i = 0; i < ra.Length; i++)
            {
                Assert.AreSame(ra[i].sharedMaterial, rb[i].sharedMaterial);
                Assert.AreSame(ra[i].GetComponent<MeshFilter>().sharedMesh, rb[i].GetComponent<MeshFilter>().sharedMesh);
            }
        }

        [UnityTest]
        public IEnumerator Seres101_vida_do_inimigo_nao_aloca_por_quadro()
        {
            var looks = new List<Rig> { Baddie("hopper", out _).Rig, Baddie("charger", out _).Rig, Baddie("ghost", out _).Rig, VillainLook.Build(Holder("deer"), "deer").Rig };
            yield return null;
            foreach (var rig in looks) for (var i = 0; i < 30; i++) rig.Step(0.016f);
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            foreach (var rig in looks) for (var i = 0; i < 600; i++) rig.Step(0.016f);
            Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before);
        }

        // ---------- Vida e estados ----------

        [UnityTest]
        public IEnumerator Seres101_parado_respira_e_as_pontas_tremem()
        {
            var look = Baddie("charger", out var root);
            Transform body = null, crest = null;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>())
            {
                if (f.name == "Ball" && (body == null || f.transform.localScale.y > body.localScale.y)) body = f.transform;
                if (f.name == "Spike" && crest == null) crest = f.transform;
            }
            Assert.IsNotNull(body);
            Assert.IsNotNull(crest);
            var rest = crest.localRotation;
            float min = float.MaxValue, max = float.MinValue, tilt = 0f;
            for (var t = 0f; t < 3.5f; t += Time.deltaTime)
            {
                yield return null;
                min = Mathf.Min(min, body.localScale.x); max = Mathf.Max(max, body.localScale.x);
                tilt = Mathf.Max(tilt, Quaternion.Angle(rest, crest.localRotation));
            }
            Assert.That(max / min, Is.GreaterThan(1.03f), "respira");
            Assert.That(tilt, Is.GreaterThan(3f), "ponta treme");
            // No preparo do bote o respiro some: a pose do aviso manda sozinha.
            look.SetWindup(true);
            yield return new WaitForSeconds(0.6f);
            min = float.MaxValue; max = float.MinValue;
            for (var t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                yield return null;
                min = Mathf.Min(min, body.localScale.x); max = Mathf.Max(max, body.localScale.x);
            }
            Assert.That(max / min, Is.LessThan(1.004f), "no aviso não respira");
        }

        [UnityTest]
        public IEnumerator Seres101_estados_e_avisos_continuam_trocando()
        {
            foreach (var off in new[] { true, false })
            {
                Objetos.Off = off;
                var look = Baddie("hopper", out _);
                var why = "vida " + !off;
                yield return null;
                // Aviso do ataque.
                look.Warn();
                Assert.IsTrue(look.Rig.Playing(RigShot.Attack), why);
                // Preparo do bote: amassa (o aviso tem de ser pelo menos tão claro quanto antes).
                look.SetWindup(true);
                yield return new WaitForSeconds(0.8f);
                Assert.That(look.Rig.Root.localScale.y, Is.LessThan(0.95f), why + " preparo amassa");
                look.SetWindup(false);
                yield return new WaitForSeconds(0.5f);
                // Janela de fraqueza: olho arregalado e modo tonto.
                look.SetWeak(true);
                Assert.AreEqual(1.35f, look.Rig.EyeScale, 0.001f, why);
                Assert.AreEqual(RigMode.Dizzy, look.Rig.Mode, why);
                look.SetWeak(false);
                Assert.AreEqual(1f, look.Rig.EyeScale, 0.001f, why);
                // Tonto no chão, preso na bolha, solto.
                look.SetEyesClosed(true);
                Assert.IsTrue(look.Rig.EyesClosed, why);
                Assert.AreEqual(RigMode.Dizzy, look.Rig.Mode, why);
                look.SetBubble(true);
                Assert.AreEqual(RigMode.Trapped, look.Rig.Mode, why);
                look.SetEyesClosed(false);
                Assert.IsFalse(look.Rig.EyesClosed, why);
                Assert.AreEqual(RigMode.Normal, look.Rig.Mode, why);
                // Fugindo e dormindo.
                look.SetFleeing(true);
                Assert.AreEqual(RigMode.Flee, look.Rig.Mode, why);
                look.SetFleeing(false);
                look.SetAsleep(true);
                Assert.IsTrue(look.Rig.EyesClosed, why);
                look.SetAsleep(false);
                // Pisca sozinho.
                var blinks = look.Rig.Blinks;
                yield return new WaitForSeconds(6f);
                Assert.That(look.Rig.Blinks, Is.GreaterThan(blinks), why + " pisca");
            }
        }

        [UnityTest]
        public IEnumerator Seres101_perseguidor_respira_parado_e_fecha_o_olho_na_bolha()
        {
            var root = Holder("deer");
            var look = VillainLook.Build(root, "deer");
            Assert.IsNotNull(look.Rig.Layer);
            Transform body = null;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>()) if (f.name == "Egg") { body = f.transform; break; }
            Assert.IsNotNull(body);
            float min = float.MaxValue, max = float.MinValue;
            for (var t = 0f; t < 3.5f; t += Time.deltaTime)
            {
                yield return null;
                min = Mathf.Min(min, body.localScale.x); max = Mathf.Max(max, body.localScale.x);
            }
            Assert.That(max / min, Is.GreaterThan(1.03f));
            look.SetEyesClosed(true);
            Assert.IsTrue(look.Rig.EyesClosed);
            Assert.AreEqual(RigMode.Dizzy, look.Rig.Mode);
            look.SetEyesClosed(false);
            look.SetFleeing(true);
            Assert.AreEqual(RigMode.Flee, look.Rig.Mode);
            look.Warn();
            Assert.IsTrue(look.Rig.Playing(RigShot.Attack));
        }
    }
}
