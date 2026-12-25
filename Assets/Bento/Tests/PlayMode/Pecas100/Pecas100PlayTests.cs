using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Peças com forma macia e vida (cartão 100, grupo 2): com a vida desligada a peça é a de antes, os colisores são
    /// os mesmos nos dois jeitos, os triângulos cabem no teto, um material e uma malha por tipo, e nada aloca por quadro.
    /// </summary>
    public class Pecas100PlayTests
    {
        private const float SameM = 0.0005f;   // m: colisor no mesmo lugar

        // Todas as peças mexidas pelo grupo 2 (mecânica, argumentos). Cada bloco acrescenta as suas.
        private static readonly (string type, string args)[] Pieces =
        {
            ("nut", ""), ("gear", ""), ("heart", ""), ("collectible", "kind=wood"), ("crystal", ""), ("firestone", ""), ("candy", ""),
            ("checkpoint", "id=a"), ("secret", "id=lua_botas"), ("powerup", "stat=speed"), ("powerup", "stat=jump"), ("powerup", "stat=magnet"),
            ("ability", "id=teste100"), ("itempickup", "id=icegun"),
        };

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
            _game = TestKit.Game(out _player, out _, new Vector3(50f, 0f, 50f));
            BasicMechanics.Register(_game.Mechanics);
            ItemMechanics.Register(_game.Mechanics);
            SpaceMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
            Grafico.Tier = _keepTier; Grafico.Locked = _keepLock; Objetos.Off = _keepOff; ToyLook.Off = _keepToy;
        }

        private GameObject Spawn(string name, Vector3 at, string args, bool soft)
        {
            Objetos.Off = !soft;
            Assert.AreEqual(soft, Vida.On, "Vida.On não acompanhou Objetos.Off");
            var go = _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));
            Assert.IsNotNull(go, name);
            return go;
        }

        private static int Triangles(GameObject go)
        {
            var total = 0;
            foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null) total += filter.sharedMesh.triangles.Length / 3;
            return total;
        }

        // Centésimos, sem zero negativo.
        private static float R(float v) => Mathf.Round(v * 100f) / 100f + 0f;

        private static List<string> Parts(GameObject go)
        {
            var list = new List<string>();
            foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var t = filter.transform;
                var p = go.transform.InverseTransformPoint(t.position);
                var k = t.lossyScale;
                list.Add($"{t.name} {R(p.x):0.00},{R(p.y):0.00},{R(p.z):0.00} {R(k.x):0.00},{R(k.y):0.00},{R(k.z):0.00}");
            }
            return list;
        }

        [UnityTest]
        public IEnumerator Pecas100_desligado_monta_a_peca_de_antes()
        {
            // O desenho de antes, peça por peça (nome, lugar e escala), como estava antes do cartão 100.
            var nut = Spawn("nut", Vector3.zero, "", false);
            CollectionAssert.AreEqual(new[] { "Cylinder 0.00,0.00,0.00 0.35,0.06,0.35" }, Parts(nut));
            var gear = Spawn("gear", Vector3.right * 3f, "", false);
            Assert.AreEqual(7, Parts(gear).Count);
            Assert.AreEqual("Cylinder 0.00,0.00,0.00 0.60,0.05,0.60", Parts(gear)[0]);
            var heart = Spawn("heart", Vector3.right * 6f, "", false);
            CollectionAssert.AreEqual(new[] { "Sphere -0.14,0.10,0.00 0.32,0.32,0.32", "Sphere 0.14,0.10,0.00 0.32,0.32,0.32", "Cube 0.00,-0.06,0.00 0.30,0.30,0.22" }, Parts(heart));
            var flag = Spawn("checkpoint", Vector3.right * 9f, "id=a", false);
            CollectionAssert.AreEqual(new[] { "Cylinder 0.90,1.00,0.00 0.10,1.00,0.10", "Cube 1.25,1.70,0.00 0.70,0.45,0.05" }, Parts(flag));
            Assert.IsNull(flag.GetComponentInChildren<Balanco>());
            var secret = Spawn("secret", Vector3.right * 12f, "id=nenhum100", false);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("secret com id desconhecido"));
            Assert.AreEqual(5, Parts(secret).Count);
            Assert.AreEqual("Cube 0.00,0.20,0.00 0.50,0.40,0.50", Parts(secret)[0]);
            Assert.AreEqual(2, Parts(Spawn("powerup", Vector3.right * 15f, "stat=speed", false)).Count);
            Assert.AreEqual(3, Parts(Spawn("powerup", Vector3.right * 18f, "stat=jump", false)).Count);
            Assert.AreEqual(3, Parts(Spawn("powerup", Vector3.right * 21f, "stat=magnet", false)).Count);
            var ability = Spawn("ability", Vector3.right * 24f, "id=teste100", false);
            Assert.AreEqual(7, Parts(ability).Count);
            Assert.AreEqual("Cylinder 0.00,0.25,0.00 0.70,0.25,0.70", Parts(ability)[0]);
            var crystal = Spawn("crystal", Vector3.right * 27f, "", false);
            yield return null;
            Assert.AreEqual(2, Parts(crystal).Count);
            // Nada do desenho novo: nenhuma malha marcada pelo Vida.
            foreach (var filter in _game.LevelRoot.GetComponentsInChildren<MeshFilter>())
                Assert.IsFalse(filter.sharedMesh.name.StartsWith("vida_") || filter.sharedMesh.name.StartsWith("peca"), filter.sharedMesh.name);
        }

        [UnityTest]
        public IEnumerator Pecas100_colisores_iguais_antes_e_depois()
        {
            for (var i = 0; i < Pieces.Length; i++)
            {
                var (type, args) = Pieces[i];
                var at = new Vector3(i * 6f, 0f, 0f);
                var old = Spawn(type, at, args, false);
                var before = Colliders(old);
                Object.DestroyImmediate(old);
                var soft = Spawn(type, at, args, true);
                var after = Colliders(soft);
                Assert.AreEqual(before.Count, after.Count, $"{type} {args}: número de colisores");
                for (var k = 0; k < before.Count; k++)
                {
                    Assert.AreEqual(before[k].kind, after[k].kind, $"{type} {args}: tipo do colisor {k}");
                    Assert.AreEqual(before[k].trigger, after[k].trigger, $"{type} {args}: gatilho do colisor {k}");
                    Assert.Less((before[k].box.center - after[k].box.center).magnitude, SameM, $"{type} {args}: centro do colisor {k}");
                    Assert.Less((before[k].box.size - after[k].box.size).magnitude, SameM, $"{type} {args}: tamanho do colisor {k}");
                }
            }
            yield return null;
        }

        private static List<(string kind, bool trigger, Bounds box)> Colliders(GameObject go)
        {
            Physics.SyncTransforms();
            var list = new List<(string, bool, Bounds)>();
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) list.Add((c.GetType().Name, c.isTrigger, c.bounds));
            return list;
        }

        [UnityTest]
        public IEnumerator Pecas100_coletavel_macio_e_uma_malha_e_um_material_por_tipo()
        {
            var caps = new Dictionary<string, int> { ["nut"] = 120, ["gear"] = 260, ["heart"] = 170, ["crystal"] = 130, ["firestone"] = 130, ["candy"] = 130, ["collectible"] = 130 };
            foreach (var pair in caps)
            {
                var a = Spawn(pair.Key, Vector3.zero, "", true);
                var b = Spawn(pair.Key, Vector3.right * 4f, "", true);
                var fa = a.GetComponentsInChildren<MeshFilter>();
                var fb = b.GetComponentsInChildren<MeshFilter>();
                Assert.AreEqual(1, fa.Length, pair.Key + ": uma peça só");
                Assert.LessOrEqual(Triangles(a), pair.Value, pair.Key + ": triângulos");
                Assert.AreSame(fa[0].sharedMesh, fb[0].sharedMesh, pair.Key + ": a mesma malha");
                Assert.AreSame(fa[0].GetComponent<MeshRenderer>().sharedMaterial, fb[0].GetComponent<MeshRenderer>().sharedMaterial, pair.Key + ": o mesmo material");
                Assert.IsTrue(fa[0].sharedMesh.name.StartsWith("vida_"), pair.Key + ": gira no shader");
                Assert.AreEqual(Vector3.one, fa[0].transform.lossyScale, pair.Key + ": escala 1");
                // Malha sã: normais de tamanho 1 e triângulos virados para o lado das normais.
                var mesh = fa[0].sharedMesh;
                var verts = mesh.vertices; var norms = mesh.normals; var tris = mesh.triangles;
                foreach (var n in norms) Assert.AreEqual(1f, n.magnitude, 0.01f, pair.Key + ": normal");
                for (var t = 0; t < tris.Length; t += 3)
                {
                    var face = Vector3.Cross(verts[tris[t + 1]] - verts[tris[t]], verts[tris[t + 2]] - verts[tris[t]]);
                    Assert.GreaterOrEqual(Vector3.Dot(face, norms[tris[t]] + norms[tris[t + 1]] + norms[tris[t + 2]]), 0f, pair.Key + ": triângulo do avesso");
                }
                // Não passa do tamanho de antes por mais que um palmo (o raio de pegar não mudou).
                Assert.LessOrEqual(mesh.bounds.extents.magnitude, 0.75f, pair.Key + ": tamanho");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pecas100_pecas_macias_cabem_no_teto_de_triangulos()
        {
            // Teto por peça montada com as formas macias. O presente vai sem o enfeite de dentro (id desconhecido).
            var caps = new[]
            {
                ("checkpoint", "id=a", 220), ("secret", "id=nenhum100", 900), ("powerup", "stat=speed", 80), ("powerup", "stat=jump", 480),
                ("powerup", "stat=magnet", 560), ("ability", "id=teste100", 300), ("itempickup", "id=icegun", 220),
            };
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("secret com id desconhecido"));
            for (var i = 0; i < caps.Length; i++)
            {
                var go = Spawn(caps[i].Item1, new Vector3(i * 6f, 0f, 0f), caps[i].Item2, true);
                Assert.LessOrEqual(Triangles(go), caps[i].Item3, $"{caps[i].Item1} {caps[i].Item2}");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pecas100_porca_macia_cresce_perto_e_ainda_e_pega()
        {
            Collected? seen = null;
            _game.Events.Subscribe<Collected>(c => seen = c);
            var nut = Spawn("nut", Vector3.zero, "", true);
            var visual = nut.transform.GetChild(0);
            yield return null; yield return null;
            Assert.AreEqual(Vector3.one, visual.localScale, "longe: tamanho normal");
            Assert.AreEqual(Vector3.zero, visual.localPosition, "o sobe e desce é do shader");
            Assert.AreEqual(Quaternion.identity, visual.localRotation, "o giro é do shader");
            _player.Teleport(new Vector3(2f, 0f, 0f), 0f);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(visual.localScale.x, 1.05f, "perto: cresce");
            Assert.IsFalse(seen.HasValue);
            _player.Teleport(new Vector3(0f, 0.7f, 0f), 0f);
            for (var i = 0; i < 3 && !seen.HasValue; i++) yield return null;
            Assert.IsTrue(seen.HasValue);
            Assert.AreEqual("nut", seen.Value.Kind);
        }

        [UnityTest]
        public IEnumerator Pecas100_bandeira_sobe_e_fica_verde()
        {
            var checkpoint = Spawn("checkpoint", Vector3.zero, "id=a", true);
            var cloth = default(Transform);
            foreach (var filter in checkpoint.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh.name.Contains("Cloth")) cloth = filter.transform;
            Assert.IsNotNull(cloth, "bandeira de pano");
            var low = cloth.localPosition.y;
            var gray = cloth.GetComponent<MeshRenderer>().sharedMaterial;
            yield return null;
            _player.Teleport(Vector3.zero, 0f);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(1.7f, cloth.localPosition.y, 0.001f, "bandeira no alto");
            Assert.Greater(cloth.localPosition.y, low);
            Assert.AreNotSame(gray, cloth.GetComponent<MeshRenderer>().sharedMaterial, "ficou verde");
            Assert.AreEqual(Vector3.zero, _player.RespawnPoint);
            // O pulinho acabou: o desenho voltou ao tamanho de descanso.
            Assert.AreEqual(Vector3.one, cloth.parent.localScale);
        }

        [UnityTest]
        public IEnumerator Pecas100_nao_aloca_por_quadro()
        {
            var ticks = new List<System.Action>();
            for (var i = 0; i < Pieces.Length; i++)
            {
                var go = Spawn(Pieces[i].type, new Vector3(i * 6f, 0f, 0f), Pieces[i].args, true);
                var piece = go.GetComponent<MechanicBehaviour>();
                var update = piece.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                    ?? piece.GetType().BaseType.GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (update != null) ticks.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), piece, update));
            }
            Assert.Greater(ticks.Count, 8);
            yield return null;
            // Com a criança longe e depois perto de cada fileira (cresce, pula), sem pegar nada.
            foreach (var x in new[] { 500f, 1.5f })
            {
                _player.Teleport(new Vector3(x, 1f, 1.5f), 0f);
                foreach (var tick in ticks) tick();
                var before = System.GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < 200; i++) foreach (var tick in ticks) tick();
                Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before, $"criança em x={x}");
            }
        }
    }
}
