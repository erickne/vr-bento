using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Terceira volta do cartão 98: o desenho novo dos enfeites cabe no de antes, não cria colisor nem material,
    /// a marca de vida desliga com o gráfico e o Balanco só mexe no filho de desenho.
    /// </summary>
    public class ObjetosVidaPlayTests
    {
        private const float GrowM = 0.2f;   // m que o desenho novo pode passar da caixa do de antes (o toque do colisor)

        private Grafico.Level _keepTier;
        private bool _keepLock, _keepOff;
        private readonly List<GameObject> _made = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _keepTier = Grafico.Tier; _keepLock = Grafico.Locked; _keepOff = Objetos.Off;
            Grafico.Locked = true; Grafico.Tier = Grafico.Level.Completo; Objetos.Off = false;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _made) if (go != null) Object.Destroy(go);
            _made.Clear();
            Grafico.Tier = _keepTier; Grafico.Locked = _keepLock; Objetos.Off = _keepOff;
        }

        private static Bounds Box(Transform root)
        {
            var any = false; var box = new Bounds(root.position, Vector3.zero);
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                // Pela malha, não pelo Renderer: sem placa de vídeo a caixa do Renderer vem vazia.
                var b = filter.sharedMesh.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1));
                    var p = filter.transform.TransformPoint(corner);
                    if (!any) { box = new Bounds(p, Vector3.zero); any = true; } else box.Encapsulate(p);
                }
            }
            return box;
        }

        [UnityTest]
        public IEnumerator Objetos_enfeite_novo_cabe_no_de_antes_sem_colisor_nem_material_novo()
        {
            var seed = 3;
            foreach (var name in DecorSoft.Names)
            {
                var root = SceneryBuilder.Make("@" + name, null, new Vector3(seed * 5f, 0f, 0f), DecorProps.MidSize, 0f, seed++);
                Assert.IsNotNull(root, name);
                _made.Add(root);
                var old = new List<MeshRenderer>();
                var materials = new HashSet<Material>();
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                    if (r.GetComponent<MeshFilter>() != null && ObjetosEstilo.Paints(r.sharedMaterial)) { old.Add(r); materials.Add(r.sharedMaterial); }
                var before = Box(root.transform);
                var colliders = root.GetComponentsInChildren<Collider>().Length;
                var into = new GameObject(Objetos.PropName).transform;
                into.SetParent(root.transform, false);
                Assert.IsTrue(DecorSoft.Build(name, into, old, seed), $"{name}: não montou com {old.Count} partes");
                Assert.AreEqual(colliders, root.GetComponentsInChildren<Collider>().Length, $"{name}: colisor a mais ou a menos");
                Assert.Greater(into.GetComponentsInChildren<MeshRenderer>().Length, 0, name);
                foreach (var r in into.GetComponentsInChildren<MeshRenderer>())
                    Assert.IsTrue(materials.Contains(r.sharedMaterial), $"{name}: material novo em {r.name}");
                var after = Box(into);
                before.Expand(GrowM * 2f);
                Assert.IsTrue(before.Contains(after.min) && before.Contains(after.max), $"{name}: desenho novo {after} sai do de antes {before}");
            }
            yield return null;
        }

        // Varredura de colisão de um enfeite (as mesmas regras da fase: ColisaoCenario), em texto para a mensagem.
        private static string Holes(string kind, Transform root)
        {
            Physics.SyncTransforms();
            return ColisaoProbe.Report(ColisaoCenario.Holes(kind, root));
        }

        [UnityTest]
        public IEnumerator Objetos_enfeite_refeito_segura_o_que_desenha_no_desenho_de_antes_e_no_novo()
        {
            // Os enfeites que a varredura das fases acusou, nos tamanhos em que aparecem.
            var x = 0f;
            foreach (var name in new[] { "hut", "stall", "lamp", "fence", "signpost", "bigshroom", "twisted", "burnt" })
                foreach (var size in new[] { DecorProps.SmallSize, DecorProps.MidSize, 2.4f, 2.7f, 3f, 4f })
                {
                    var root = SceneryBuilder.Make("@" + name, null, new Vector3(x += 12f, 0f, 60f), size, 30f, 7);
                    Assert.IsNotNull(root, name);
                    _made.Add(root);
                    Assert.IsEmpty(Holes("@" + name, root.transform), $"{name}@{size}: desenho de antes sem colisor");
                    var old = new List<MeshRenderer>();
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                        if (r.GetComponent<MeshFilter>() != null && ObjetosEstilo.Paints(r.sharedMaterial)) old.Add(r);
                    var into = new GameObject(Objetos.PropName).transform;
                    into.SetParent(root.transform, false);
                    var copa = ObjetosCopa.Prop(name, 0);
                    if (copa != null)
                    {
                        // Como o Objetos faz: a malha nova num filho e as partes que ela cobre escondidas.
                        into.gameObject.AddComponent<MeshFilter>().sharedMesh = copa;
                        var materials = new Material[copa.subMeshCount];
                        for (var i = 0; i < materials.Length; i++) materials[i] = old[0].sharedMaterial;
                        into.gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials;
                        var covered = name == "twisted" ? 4 : name == "bigshroom" ? 2 : 1;
                        for (var i = 0; i < old.Count && i < covered; i++) old[i].enabled = false;
                    }
                    else
                    {
                        Assert.IsTrue(DecorSoft.Build(name, into, old, 7), name);
                        foreach (var r in old) r.enabled = false;
                    }
                    Assert.IsEmpty(Holes("@" + name, root.transform), $"{name}@{size}: desenho novo sem colisor");
                }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Objetos_vida_marca_a_malha_e_desliga_com_o_grafico()
        {
            var source = RoundMesh.Capsule(0.1f, 1f);
            var marked = Vida.Mark(source, Vida.Kind.Sway, 0.1f);
            Assert.AreNotSame(source, marked);
            Assert.AreSame(marked, Vida.Mark(source, Vida.Kind.Sway, 0.1f), "a cópia marcada fica em cache");
            var marks = new List<Vector4>();
            marked.GetUVs(Vida.MarkChannel, marks);
            Assert.AreEqual(marked.vertexCount, marks.Count);
            Assert.AreEqual((float)Vida.Kind.Sway, marks[0].y, 1e-4f);
            Assert.AreEqual(0.1f, marks[0].z, 1e-4f);
            // A marca de cenário por cima guarda a de vida.
            var scenery = ObjetosEstilo.Scenery(marked, 1);
            scenery.GetUVs(Vida.MarkChannel, marks);
            // Um vértice que algum triângulo usa: a marca de cenário vai pelos triângulos da sub-malha (o vértice 0
            // da cápsula não é de nenhum).
            var used = scenery.GetTriangles(0)[0];
            Assert.AreEqual(1f, marks[used].x, 1e-4f);
            Assert.AreEqual((float)Vida.Kind.Sway, marks[used].y, 1e-4f);
            Objetos.Off = true;
            Assert.AreSame(source, Vida.Mark(source, Vida.Kind.Cloth, 0.1f), "com os objetos de antes não há marca");
            Objetos.Off = false;
            Grafico.Tier = Grafico.Level.Off;
            Assert.IsFalse(Vida.On);
            Assert.AreSame(source, Vida.Mark(source, Vida.Kind.Cloth, 0.1f), "no nível Off não há marca");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Objetos_balanco_amassa_so_o_desenho_e_volta()
        {
            var root = new GameObject("Peca");
            _made.Add(root);
            var box = root.AddComponent<BoxCollider>();
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var balanco = Balanco.On(visual);
            yield return null;
            Assert.IsFalse(balanco.enabled, "parado não roda");
            var bounds = box.bounds;
            balanco.Squash();
            yield return new WaitForSeconds(0.1f);
            Assert.AreNotEqual(1f, visual.localScale.y, "o desenho amassa");
            Assert.AreEqual(Vector3.one, root.transform.localScale, "o pai (colisor) não mexe");
            Assert.AreEqual(bounds, box.bounds);
            yield return new WaitForSeconds(Balanco.SettleS + 0.1f);
            Assert.AreEqual(Vector3.one, visual.localScale);
            Assert.IsFalse(balanco.enabled, "volta a ficar parado");
            Grafico.Tier = Grafico.Level.Off;
            balanco.Bump(Vector3.right);
            Assert.IsFalse(balanco.enabled, "no nível Off não mexe");
        }

        [UnityTest]
        public IEnumerator Objetos_formas_macias_tem_o_tamanho_pedido_e_ficam_em_cache()
        {
            var box = RoundMesh.SoftBox(new Vector3(0.8f, 0.5f, 0.6f), 0.05f);
            Assert.AreSame(box, RoundMesh.SoftBox(new Vector3(0.8f, 0.5f, 0.6f), 0.05f));
            Assert.Less((box.bounds.size - new Vector3(0.8f, 0.5f, 0.6f)).magnitude, 1e-3f);
            var capsule = RoundMesh.Capsule(0.1f, 1.2f);
            Assert.AreEqual(0f, capsule.bounds.min.y, 1e-3f);
            Assert.AreEqual(1.2f, capsule.bounds.max.y, 1e-3f);
            var roof = RoundMesh.Roof(1.2f, 0.5f, 1f);
            Assert.Less((roof.bounds.size - new Vector3(1.2f, 0.5f, 1f)).magnitude, 0.05f);
            foreach (var mesh in new[] { box, capsule, roof, RoundMesh.Dome(0.4f, 0.3f), RoundMesh.Torus(0.3f, 0.1f), RoundMesh.Cloth(0.8f, 0.5f) })
                foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 0.01f, mesh.name);
            yield return null;
        }
    }
}
