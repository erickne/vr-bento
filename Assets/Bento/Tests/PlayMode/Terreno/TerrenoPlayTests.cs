using System.Collections;
using System.Collections.Generic;
using System.Text;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Terreno novo (cartão 96): desligado é a malha de hoje, os colisores não mudam, o custo em triângulos cabe no
    /// orçamento em todas as fases e a troca não aloca por quadro.
    /// </summary>
    public class TerrenoPlayTests
    {
        private const string Story = "nave-do-bipe";
        private const int Batch = 11;               // fases por teste na volta por todas
        private const float Budget = 1.15f;         // no máximo +15% de triângulos na fase
        private const float SameM = 0.0005f;        // m: o chão de andar tem de estar no mesmo lugar

        private readonly List<GameContext> _games = new List<GameContext>();
        private readonly List<GameObject> _extra = new List<GameObject>();
        private Grafico.Level _keepTier;
        private bool _keepLock, _keepOff, _keepObjetos;

        [SetUp]
        public void SetUp()
        {
            _keepTier = Grafico.Tier; _keepLock = Grafico.Locked; _keepOff = Terreno.Off;
            Grafico.Locked = true;
            Terreno.Off = false;
            // Os objetos com volume (cartão 98) têm o orçamento deles: aqui a conta é só a do terreno.
            _keepObjetos = Objetos.Off;
            Objetos.Off = true;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var g in _games)
            {
                if (g.LevelRoot != null) Object.Destroy(g.LevelRoot.gameObject);
                if (g.Player is FakePlayer f && f.Body != null) Object.Destroy(f.Body.gameObject);
            }
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            _games.Clear(); _extra.Clear();
            Grafico.Tier = _keepTier; Grafico.Locked = _keepLock; Terreno.Off = _keepOff; Objetos.Off = _keepObjetos;
        }

        private LevelInstance Build(string id)
        {
            var game = TestKit.Game(out _, out _);
            _games.Add(game);
            MechanicPacks.RegisterAll(game.Mechanics, typeof(BasicMechanics).Assembly);
            Object.Destroy(game.LevelRoot.gameObject);
            var parent = new GameObject("Fase");
            _extra.Add(parent);
            var level = LevelBuilder.Build(game, LevelLoader.Load(Story, id), parent.transform);
            Physics.SyncTransforms();
            return level;
        }

        private static void Unload(LevelInstance level)
        {
            if (level?.Root != null) Object.DestroyImmediate(level.Root.gameObject);
            Physics.SyncTransforms();
        }

        private static Mesh MeshOf(LevelInstance level, string name) => level.Root.Find(name).GetComponent<MeshFilter>().sharedMesh;

        [UnityTest]
        public IEnumerator Terreno_desligado_e_a_malha_de_hoje_e_a_troca_vai_e_volta()
        {
            Grafico.Tier = Grafico.Level.Off;
            var level = Build("floresta-1");
            yield return null;
            var terreno = level.Root.GetComponent<Terreno>();
            Assert.IsNotNull(terreno);
            Assert.IsFalse(terreno.On);
            var today = TerrainMesher.Build(level.Def);
            Mesh tops = MeshOf(level, "Tops"), sides = MeshOf(level, "Sides"), border = MeshOf(level, "Border");
            Assert.AreEqual("Tops", tops.name);
            Assert.AreEqual(today[0].vertexCount, tops.vertexCount);
            Assert.AreEqual(today[0].triangles.Length, tops.triangles.Length);
            Assert.AreEqual(today[1].vertexCount, sides.vertexCount);
            Assert.AreEqual(today[1].triangles.Length, sides.triangles.Length);
            Assert.AreEqual("Border", border.name);
            Assert.IsNull(level.Root.Find("TerrenoDetail"), "desligado: nenhuma peça nova na fase");
            Assert.AreEqual(0, terreno.NewTriangles, "desligado: a malha nova nem é montada");
            Assert.AreEqual(0f, Shader.GetGlobalFloat("_VrFxTerreno"));
            var sidesMaterial = level.Root.Find("Sides").GetComponent<Renderer>().sharedMaterial;

            Grafico.Tier = Grafico.Level.Completo;
            yield return null;
            Assert.IsTrue(terreno.On);
            Assert.IsTrue(terreno.DetailOn);
            Assert.AreEqual("TerrenoTops", MeshOf(level, "Tops").name);
            Assert.AreEqual("TerrenoSides", MeshOf(level, "Sides").name);
            Assert.AreEqual("TerrenoBorder", MeshOf(level, "Border").name);
            Assert.AreEqual("Bento/Cliff", level.Root.Find("Sides").GetComponent<Renderer>().sharedMaterial.shader.name);
            Assert.AreEqual(1f, Shader.GetGlobalFloat("_VrFxTerreno"));
            var detail = level.Root.Find("TerrenoDetail");
            Assert.IsNotNull(detail);
            Assert.IsTrue(detail.GetComponent<Renderer>().enabled);
            Assert.IsNull(detail.GetComponent<Collider>(), "miudeza não tem colisor");
            // Normais inteiras e nada fora da caixa do chão de antes (a beirada só desce e entra).
            var fresh = MeshOf(level, "Tops");
            foreach (var n in fresh.normals) Assert.AreEqual(1f, n.magnitude, 0.01f);
            Assert.AreEqual(tops.bounds.max.y, fresh.bounds.max.y, 0.001f);
            Assert.GreaterOrEqual(fresh.bounds.min.y, tops.bounds.min.y - TerrenoMesher.Drop - 0.001f);
            Assert.LessOrEqual(fresh.bounds.size.x, tops.bounds.size.x + 0.001f);
            Assert.LessOrEqual(fresh.bounds.size.z, tops.bounds.size.z + 0.001f);

            Grafico.Tier = Grafico.Level.Leve;
            yield return null;
            Assert.IsTrue(terreno.On, "nível leve: terreno novo fica");
            Assert.IsFalse(detail.GetComponent<Renderer>().enabled, "nível leve: as miudezas saem primeiro");

            Grafico.Tier = Grafico.Level.Off;
            yield return null;
            Assert.IsFalse(terreno.On);
            Assert.AreSame(tops, MeshOf(level, "Tops"));
            Assert.AreSame(sides, MeshOf(level, "Sides"));
            Assert.AreSame(border, MeshOf(level, "Border"));
            Assert.AreSame(sidesMaterial, level.Root.Find("Sides").GetComponent<Renderer>().sharedMaterial);
            Assert.IsFalse(detail.GetComponent<Renderer>().enabled);
            Assert.AreEqual(0f, Shader.GetGlobalFloat("_VrFxTerreno"));
            foreach (var m in today) Object.Destroy(m);
        }

        [UnityTest]
        public IEnumerator Terreno_colisores_de_andar_nao_mudam()
        {
            foreach (var id in new[] { "floresta-1", "gelo-1", "lago-4" })
            {
                Grafico.Tier = Grafico.Level.Off;
                var before = Build(id);
                yield return null;
                var def = before.Def;
                var collidersBefore = before.Root.GetComponentsInChildren<Collider>().Length;
                var heights = Sweep(def);
                Mesh topsBefore = before.Root.Find("Tops").GetComponent<MeshCollider>().sharedMesh;
                int topVertices = topsBefore.vertexCount, sideVertices = before.Root.Find("Sides").GetComponent<MeshCollider>().sharedMesh.vertexCount;
                int borderVertices = before.Root.Find("Border").GetComponent<MeshCollider>().sharedMesh.vertexCount;
                Unload(before);
                yield return null;

                Grafico.Tier = Grafico.Level.Completo;
                var after = Build(id);
                yield return null;
                Assert.IsTrue(after.Root.GetComponent<Terreno>().On, id);
                Assert.AreEqual(collidersBefore, after.Root.GetComponentsInChildren<Collider>().Length, id + ": mesmo número de colisores");
                var tops = after.Root.Find("Tops");
                Assert.AreEqual("Tops", tops.GetComponent<MeshCollider>().sharedMesh.name, id + ": o colisor do chão é a malha de antes");
                Assert.AreEqual(topVertices, tops.GetComponent<MeshCollider>().sharedMesh.vertexCount);
                Assert.AreEqual("Sides", after.Root.Find("Sides").GetComponent<MeshCollider>().sharedMesh.name);
                Assert.AreEqual(sideVertices, after.Root.Find("Sides").GetComponent<MeshCollider>().sharedMesh.vertexCount);
                Assert.AreEqual("Border", after.Root.Find("Border").GetComponent<MeshCollider>().sharedMesh.name);
                Assert.AreEqual(borderVertices, after.Root.Find("Border").GetComponent<MeshCollider>().sharedMesh.vertexCount);
                var again = Sweep(def);
                Assert.AreEqual(heights.Length, again.Length);
                var worst = 0f;
                for (var i = 0; i < heights.Length; i++) worst = Mathf.Max(worst, Mathf.Abs(heights[i] - again[i]));
                Assert.Less(worst, SameM, id + ": o chão de andar (raio de cima, 9 pontos por célula) ficou no mesmo lugar");
                Unload(after);
                yield return null;
            }
        }

        // Altura do primeiro sólido sob 9 pontos de cada célula (centro, beiradas e quinas, 4 cm para dentro).
        private static float[] Sweep(LevelDef def)
        {
            var list = new List<float>();
            var e = def.cell * 0.5f - 0.04f;
            for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.height[r].Length; c++)
                {
                    if (def.HeightAt(r, c) < 0) continue;
                    var center = def.CellCenter(r, c);
                    for (var dx = -1; dx <= 1; dx++)
                        for (var dz = -1; dz <= 1; dz++)
                        {
                            var from = new Vector3(center.x + dx * e, 60f, center.z + dz * e);
                            list.Add(Physics.Raycast(from, Vector3.down, out var hit, 100f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : -999f);
                        }
                }
            return list.ToArray();
        }

        [UnityTest] public IEnumerator Terreno_orcamento_de_triangulos_fases_1() { yield return BudgetBatch(0); }
        [UnityTest] public IEnumerator Terreno_orcamento_de_triangulos_fases_2() { yield return BudgetBatch(1); }
        [UnityTest] public IEnumerator Terreno_orcamento_de_triangulos_fases_3() { yield return BudgetBatch(2); }
        [UnityTest] public IEnumerator Terreno_orcamento_de_triangulos_fases_4() { yield return BudgetBatch(3); }
        [UnityTest] public IEnumerator Terreno_orcamento_de_triangulos_fases_5() { yield return BudgetBatch(4); }

        private IEnumerator BudgetBatch(int batch)
        {
            Grafico.Tier = Grafico.Level.Completo;
            var all = LevelLoader.Levels(Story);
            Assert.LessOrEqual(all.Length, Batch * 5, "há fases fora da volta: aumente os lotes");
            var report = new StringBuilder();
            var bad = new List<string>();
            for (var i = batch * Batch; i < Mathf.Min(all.Length, (batch + 1) * Batch); i++)
            {
                var level = Build(all[i]);
                var terreno = level.Root.GetComponent<Terreno>();
                Assert.IsTrue(terreno.On, all[i]);
                var now = 0L;
                foreach (var filter in level.Root.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (renderer == null || !renderer.enabled || filter.sharedMesh == null) continue;
                    for (var s = 0; s < filter.sharedMesh.subMeshCount; s++) now += filter.sharedMesh.GetIndexCount(s) / 3;
                }
                var before = now - terreno.NewTriangles + terreno.OldTriangles;
                var ratio = now / (float)before;
                report.Append($"{all[i]}: {before} -> {now} ({(ratio - 1f) * 100f:+0.0;-0.0}%), terreno {terreno.OldTriangles} -> {terreno.NewTriangles}\n");
                if (ratio > Budget) bad.Add($"{all[i]} {ratio:0.00}");
                Unload(level);
                yield return null;
            }
            Debug.Log("TERRENO triangulos\n" + report);
            Assert.IsEmpty(bad, "fases acima de +15% de triângulos: " + string.Join(", ", bad));
        }

        [UnityTest]
        public IEnumerator Terreno_nao_aloca_por_quadro()
        {
            Grafico.Tier = Grafico.Level.Completo;
            var level = Build("floresta-1");
            yield return null;
            var terreno = level.Root.GetComponent<Terreno>();
            terreno.Tick();
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 300; i++) terreno.Tick();
            Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
