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
    /// <summary>
    /// Cartão 101, bloco C: chefões, turma da história (cervo dourado, encapuzado, Zuca), disco e fogueira mais macios
    /// e com vida, sem mudar o visual antigo, a cabeça dos chefões, a janela de fraqueza, as fases nem a colisão.
    /// </summary>
    public class Seres101ChefesPlayTests
    {
        private static readonly string[] Pivots =
        {
            "ArmL", "ArmR", "Tracks", "Antenna", "Crust", "Left", "Right", "Shell0", "Shell1", "Glow", "Petals", "Head",
            "Walk", "Ball", "WingL", "WingR", "Prop", "FistL", "FistR", "Bolt",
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
            NightMechanics.Register(_game.Mechanics);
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

        // Chefão como Boss.BuildLook monta: visual do bicho na cor do chefe, coroa e tamanho de chefe.
        private BaddieLook Boss((string name, string look, float scale, Color tint) b, out Transform root)
        {
            root = Holder(b.name);
            root.localScale = Vector3.one * b.scale;
            var look = BaddieLook.Build(root, b.look, b.tint);
            if (b.look != "boss") look.AddCrown(0.55f);
            look.Heavy();
            return look;
        }

        private GameObject Spawn(string kind, string args, Vector3 at)
        {
            var go = _game.Mechanics.Spawn(kind, TestKit.At(_game, at, args));
            _made.Add(go);
            return go;
        }

        private static int Triangles(Transform root) => Seres101FotoPlayTests.Triangles(root);

        private static int Drawn(Transform root) => root.GetComponentsInChildren<MeshRenderer>().Length;

        private static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        private static Bounds Box(Transform root)
        {
            var box = new Bounds(root.position, Vector3.zero);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) box.Encapsulate(r.bounds);
            return box;
        }

        // ---------- Chefões ----------

        [Test]
        public void Seres101_chefao_sem_vida_tem_a_coroa_antiga_e_com_vida_nao_custa_mais()
        {
            foreach (var b in Seres101FotoPlayTests.Bosses)
            {
                Objetos.Off = true;
                var old = Boss(b, out var oldRoot);
                var oldTriangles = Triangles(oldRoot);
                var oldCrown = Find(oldRoot, "Crown");
                if (b.look != "boss")
                {
                    Assert.AreEqual(7, oldCrown.childCount, b.name + ": coroa antiga (aro, 5 pontas, pedra)");
                    Assert.IsNull(Find(oldCrown, "Merged"), b.name);
                }
                Objetos.Off = false;
                var soft = Boss(b, out var root);
                Assert.That(Triangles(root), Is.LessThanOrEqualTo(oldTriangles), b.name + ": triângulos");
                Assert.That(soft.PartCount, Is.LessThanOrEqualTo(BaddieLook.PartLimit), b.name);
                Assert.AreEqual(old.HeightM, soft.HeightM, 0.0001f, b.name + ": altura de jogo");
                if (b.look != "boss") Assert.That(Drawn(Find(root, "Crown")), Is.LessThanOrEqualTo(3), b.name + ": coroa numa malha por cor");
                Assert.AreEqual(0, root.GetComponentsInChildren<Collider>(true).Length, b.name + ": visual sem colisor");
            }
        }

        [Test]
        public void Seres101_cabeca_e_pivos_do_chefao_ficam_no_mesmo_lugar()
        {
            foreach (var b in Seres101FotoPlayTests.Bosses)
            {
                Objetos.Off = true;
                var old = Boss(b, out var oldRoot);
                Objetos.Off = false;
                var soft = Boss(b, out var root);
                Assert.AreEqual(old.Head == null, soft.Head == null, b.name + ": tem cabeça");
                if (old.Head != null)
                    Assert.That(Vector3.Distance(old.Head.localPosition, soft.Head.localPosition), Is.LessThan(0.005f), b.name + ": pivô da cabeça");
                foreach (var name in Pivots)
                {
                    var before = old.Get(name);
                    var after = soft.Get(name);
                    Assert.AreEqual(before == null, after == null, b.name + ": pivô " + name);
                    if (before == null) continue;
                    Assert.That(Vector3.Distance(before.localPosition, after.localPosition), Is.LessThan(0.001f), b.name + ": lugar de " + name);
                    Assert.AreEqual(before.gameObject.activeSelf, after.gameObject.activeSelf, b.name + ": " + name + " ligado");
                }
            }
        }

        [UnityTest]
        public IEnumerator Seres101_janela_de_fraqueza_continua_clara_e_sem_respiro()
        {
            foreach (var index in new[] { 0, 13, 14 })
            {
                var b = Seres101FotoPlayTests.Bosses[index];
                var look = Boss(b, out var root);
                yield return null;
                Assert.AreEqual(1f, look.Rig.EyeScale, 0.001f, b.name);
                look.SetWeak(true);
                Assert.That(look.Rig.EyeScale, Is.GreaterThan(1.3f), b.name + ": olhos arregalados");
                Assert.AreEqual(RigMode.Dizzy, look.Rig.Mode, b.name + ": tonto");
                // Na janela a vida parada sai de cena: quem manda é a pose de tonto.
                yield return new WaitForSeconds(0.6f);
                Transform body = null;
                foreach (var f in root.GetComponentsInChildren<MeshFilter>())
                    if (body == null || f.sharedMesh.bounds.size.y * f.transform.lossyScale.y > body.GetComponent<MeshFilter>().sharedMesh.bounds.size.y * body.lossyScale.y) body = f.transform;
                float min = float.MaxValue, max = float.MinValue;
                for (var t = 0f; t < 1.2f; t += Time.deltaTime)
                {
                    yield return null;
                    min = Mathf.Min(min, body.localScale.x); max = Mathf.Max(max, body.localScale.x);
                }
                Assert.That(max / min, Is.LessThan(1.004f), b.name + ": não respira na janela");
                look.SetWeak(false);
                Assert.AreEqual(1f, look.Rig.EyeScale, 0.001f, b.name);
                Assert.AreNotEqual(RigMode.Dizzy, look.Rig.Mode, b.name);
            }
        }

        [UnityTest]
        public IEnumerator Seres101_fases_que_mudam_a_forma_continuam_valendo()
        {
            // Robô: braços e esteiras são pivôs com desenho, e soltar um deles não mexe no resto.
            var robot = Boss(Seres101FotoPlayTests.Bosses[13], out var robotRoot);
            yield return null;
            foreach (var name in new[] { "ArmL", "ArmR", "Tracks" })
                Assert.That(Drawn(robot.Get(name)), Is.GreaterThan(0), name);
            var withArm = Box(robotRoot).size.x;
            var arm = robot.Get("ArmL");
            arm.SetParent(null, true);
            _made.Add(arm.gameObject);
            arm.position += Vector3.right * 50f;
            for (var i = 0; i < 30; i++) robot.Rig.Step(0.016f);
            Assert.That(Box(robotRoot).size.x, Is.LessThan(withArm - 0.2f), "sem o braço fica mais estreito");
            Assert.That(Drawn(robot.Get("ArmR")), Is.GreaterThan(0));

            // Lama: crescer é só a escala da raiz (nada de tamanho assado na malha).
            Boss(Seres101FotoPlayTests.Bosses[14], out var slimeRoot);
            var small = Box(slimeRoot).size.y;
            slimeRoot.localScale = Vector3.one * SlimeKing.Phase3Scale;
            Assert.AreEqual(small * SlimeKing.Phase3Scale / SlimeKing.StartScale, Box(slimeRoot).size.y, small * 0.05f);

            // Magma: a casca de pedra continua cobrindo o corpo de lava.
            var magma = Boss(Seres101FotoPlayTests.Bosses[7], out var magmaRoot);
            var lava = Box(magmaRoot);
            var crust = magma.Get("Crust");
            Assert.IsFalse(crust.gameObject.activeSelf);
            crust.gameObject.SetActive(true);
            var stone = Box(crust);
            Assert.That(stone.size.x, Is.GreaterThan(lava.size.x * 0.75f), "casca larga como o corpo");
            Assert.That(stone.max.y, Is.GreaterThan(lava.center.y), "casca cobre até em cima");

            // Dupla: cada um tem a sua casca, desligada até descansar.
            var duo = Boss(Seres101FotoPlayTests.Bosses[12], out _);
            foreach (var name in new[] { "Shell0", "Shell1" })
            {
                Assert.IsFalse(duo.Get(name).gameObject.activeSelf, name);
                Assert.That(duo.Get(name).GetComponentsInChildren<MeshRenderer>(true).Length, Is.GreaterThan(0), name);
            }
        }

        // ---------- Turma da história ----------

        [UnityTest]
        public IEnumerator Seres101_cervo_dourado_antigo_sem_vida_e_macio_com_vida()
        {
            Objetos.Off = true;
            var old = Spawn("hider", "spots=40:40", new Vector3(-5f, 0f, 0f));
            Objetos.Off = false;
            var soft = Spawn("hider", "spots=40:40", new Vector3(5f, 0f, 0f));
            var twin = Spawn("hider", "spots=40:40", new Vector3(8f, 0f, 0f));
            yield return null;
            Assert.AreEqual(21, Drawn(old.transform), "cervo antigo: as 21 peças");
            Assert.IsNull(Find(old.transform, "Head"));
            Assert.IsNotNull(Find(soft.transform, "Head"));
            Assert.That(Drawn(soft.transform), Is.LessThanOrEqualTo(21), "não desenha mais peças");
            Assert.That(Triangles(soft.transform), Is.LessThan(Triangles(old.transform) * 0.6f));
            Assert.AreEqual(0, soft.GetComponentsInChildren<Collider>(true).Length);
            Assert.AreEqual(Box(old.transform).size.y, Box(soft.transform).size.y, 0.15f, "mesma altura");
            // Dois cervos dividem malhas e materiais (nada novo por instância).
            var a = soft.GetComponentsInChildren<MeshRenderer>();
            var b = twin.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(a.Length, b.Length);
            for (var i = 0; i < a.Length; i++)
            {
                Assert.AreSame(a[i].sharedMaterial, b[i].sharedMaterial);
                Assert.AreSame(a[i].GetComponent<MeshFilter>().sharedMesh, b[i].GetComponent<MeshFilter>().sharedMesh);
            }
        }

        [UnityTest]
        public IEnumerator Seres101_cervo_espia_escondido_e_troca_as_patas_correndo()
        {
            var go = Spawn("hider", "spots=0:30;speed=4", Vector3.zero);
            var hider = go.GetComponent<Hider>();
            var head = Find(go.transform, "Head");
            var leg = Find(go.transform, "Leg");
            yield return null;
            var swing = 0f;
            var peek = 0f;
            for (var t = 0f; t < 2f; t += Time.deltaTime)
            {
                yield return null;
                peek = Mathf.Max(peek, Quaternion.Angle(Quaternion.identity, head.localRotation));
                swing = Mathf.Max(swing, Quaternion.Angle(Quaternion.identity, leg.localRotation));
            }
            Assert.That(peek, Is.GreaterThan(5f), "escondido, espia para os lados");
            Assert.That(swing, Is.LessThan(1f), "parado, patas quietas");
            _player.Body.position = new Vector3(0f, 0f, -1f);
            yield return null;
            yield return null;
            Assert.AreEqual(1, hider.Found);
            Assert.IsTrue(hider.Running, "foge como antes");
            _player.Body.position = new Vector3(0f, 0f, -60f);
            for (var t = 0f; t < 1f; t += Time.deltaTime)
            {
                yield return null;
                swing = Mathf.Max(swing, Quaternion.Angle(Quaternion.identity, leg.localRotation));
            }
            Assert.That(swing, Is.GreaterThan(15f), "correndo, troca as patas");
        }

        [UnityTest]
        public IEnumerator Seres101_encapuzado_esconde_o_coelho_ate_a_crianca_chegar()
        {
            foreach (var off in new[] { true, false })
            {
                Objetos.Off = off;
                var masks = 0;
                using (_game.Events.Subscribe<Collected>(c => { if (c.Kind == "mask") masks++; }))
                {
                    var go = Spawn("hooded", "roam=0", new Vector3(off ? -6f : 6f, 0f, 0f));
                    var hooded = go.GetComponent<Hooded>();
                    yield return null;
                    var bunny = Find(go.transform, "Bunny");
                    Assert.IsFalse(bunny.gameObject.activeSelf, "coelho escondido (vida " + !off + ")");
                    Assert.IsNotNull(Find(go.transform, "Cloak"));
                    Assert.AreEqual(0, go.GetComponentsInChildren<Collider>(true).Length);
                    _player.Body.position = go.transform.position + new Vector3(0.5f, 0f, -0.5f);
                    yield return new WaitForSeconds(0.8f);
                    Assert.IsTrue(hooded.Unmasked);
                    Assert.AreEqual(1, masks);
                    Assert.IsTrue(bunny.gameObject.activeSelf);
                    Assert.IsNull(Find(go.transform, "Cloak"), "a capa voou e sumiu");
                    if (!off)
                    {
                        var ear = Find(bunny, "Ear");
                        var flop = 0f;
                        for (var t = 0f; t < 1f; t += Time.deltaTime)
                        {
                            yield return null;
                            flop = Mathf.Max(flop, Quaternion.Angle(Quaternion.identity, ear.localRotation));
                        }
                        Assert.That(flop, Is.GreaterThan(15f), "orelha mole no pulo");
                    }
                    _player.Body.position = new Vector3(0f, 0f, -60f);
                }
            }
        }

        [UnityTest]
        public IEnumerator Seres101_disco_gira_o_desenho_mas_nao_o_chao_de_pisar()
        {
            Objetos.Off = true;
            var old = Spawn("saucer", "", new Vector3(-8f, 0f, 0f));
            Objetos.Off = false;
            var soft = Spawn("saucer", "", new Vector3(8f, 0f, 0f));
            yield return null;
            var before = old.GetComponentInChildren<BoxCollider>();
            var after = soft.GetComponentInChildren<BoxCollider>();
            Assert.AreEqual(before.center, after.center);
            Assert.AreEqual(before.size, after.size);
            Assert.AreEqual(1, soft.GetComponentsInChildren<Collider>(true).Length, "só o chão de pisar");
            Assert.IsTrue(after.GetComponent<Rigidbody>().isKinematic);
            Assert.AreEqual(old.GetComponent<Saucer>().TopY, soft.GetComponent<Saucer>().TopY, 0.001f);
            Assert.That(Triangles(soft.transform), Is.LessThan(Triangles(old.transform)));
            Assert.That(Drawn(soft.transform), Is.LessThanOrEqualTo(Drawn(old.transform) + 6), "casco e piloto em poucas malhas");
            var spin = Find(soft.transform, "Spin");
            var start = spin.localRotation;
            yield return new WaitForSeconds(0.5f);
            Assert.That(Quaternion.Angle(start, spin.localRotation), Is.GreaterThan(5f), "o prato gira");
            Assert.AreEqual(Quaternion.identity, after.transform.localRotation, "o colisor não gira nem bamboleia");
            // A luz da vez continua maior que as outras.
            var big = 0;
            foreach (var r in spin.GetComponentsInChildren<MeshRenderer>())
                if (r.transform.parent == spin && r.transform.localScale.x > 0.25f) big++;
            Assert.AreEqual(1, big);
        }

        [UnityTest]
        public IEnumerator Seres101_fogueira_macia_custa_menos_e_a_brasa_pulsa()
        {
            Objetos.Off = true;
            var old = Spawn("campfire", "", new Vector3(-8f, 0f, 0f));
            Objetos.Off = false;
            var soft = Spawn("campfire", "", new Vector3(8f, 0f, 0f));
            yield return null;
            Assert.AreEqual(old.GetComponent<Campfire>().LightRadius, soft.GetComponent<Campfire>().LightRadius);
            Assert.That(Triangles(soft.transform), Is.LessThan(Triangles(old.transform)));
            Assert.That(Drawn(soft.transform), Is.LessThan(Drawn(old.transform)), "pedras e lenha numa malha por cor");
            Assert.AreEqual(0, soft.GetComponentsInChildren<Collider>(true).Length);
            Transform embers = null;
            foreach (var r in soft.GetComponentsInChildren<MeshRenderer>())
                if (r.transform.parent == soft.transform && r.name == "Ball") embers = r.transform;
            Assert.IsNotNull(embers, "brasa");
            float min = float.MaxValue, max = float.MinValue;
            for (var t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                yield return null;
                min = Mathf.Min(min, embers.localScale.x); max = Mathf.Max(max, embers.localScale.x);
            }
            Assert.That(max / min, Is.GreaterThan(1.1f));
        }

        [Test]
        public void Seres101_zuca_macio_tem_as_mesmas_pecas_e_gestos_e_nao_aloca()
        {
            Objetos.Off = true;
            var oldRoot = Holder("zuca-antigo");
            var old = ZucaLook.Build(oldRoot);
            Objetos.Off = false;
            var root = Holder("zuca");
            var soft = ZucaLook.Build(root);
            Assert.AreEqual(old.PartCount, soft.PartCount);
            Assert.AreEqual(old.HeightM, soft.HeightM);
            Assert.AreEqual(33, Drawn(oldRoot), "Zuca antigo: uma peça por desenho");
            Assert.That(Drawn(root), Is.LessThanOrEqualTo(22));
            Assert.That(Triangles(root), Is.LessThan(Triangles(oldRoot) / 2));
            Assert.AreEqual(0, root.GetComponentsInChildren<Collider>(true).Length);
            foreach (var look in new[] { old, soft })
            {
                var who = look == old ? oldRoot : root;
                var arm = Find(who, "ArmRight");
                look.Wave(0.3f);
                Assert.That(Quaternion.Angle(Quaternion.identity, arm.localRotation), Is.GreaterThan(100f), "acena com o braço para cima");
                look.Idle(0.3f);
                Assert.That(Quaternion.Angle(Quaternion.identity, arm.localRotation), Is.LessThan(0.01f), "parado, braço para baixo");
            }
            // Com vida respira parado; o antigo fica imóvel.
            var head = Find(root, "Head");
            var oldHead = Find(oldRoot, "Head");
            float tilt = 0f, oldTilt = 0f;
            for (var t = 0f; t < 5f; t += 0.05f)
            {
                soft.Idle(t); old.Idle(t);
                tilt = Mathf.Max(tilt, Quaternion.Angle(Quaternion.identity, head.localRotation));
                oldTilt = Mathf.Max(oldTilt, Quaternion.Angle(Quaternion.identity, oldHead.localRotation));
            }
            Assert.That(tilt, Is.GreaterThan(2f));
            Assert.AreEqual(0f, oldTilt, 0.001f);
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 600; i++) { soft.Idle(i * 0.016f); soft.Wave(i * 0.016f); soft.Run(i * 0.016f); soft.Cheer(i * 0.016f); }
            Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
