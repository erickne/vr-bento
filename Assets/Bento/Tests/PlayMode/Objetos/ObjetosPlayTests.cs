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
    /// Objetos com volume (cartão 98): desligado é o cenário e o chão de hoje (mesmas malhas e materiais), os
    /// colisores não mudam, o custo em triângulos cabe no orçamento em todas as fases e a troca não aloca por quadro.
    /// </summary>
    public class ObjetosPlayTests
    {
        private const string Story = "nave-do-bipe";
        private const int Batch = 11;               // fases por teste na volta por todas
        private const float Budget = 1.15f;         // no máximo +15% de triângulos na fase
        private const float SameM = 0.0005f;        // m: colisor e chão de andar no mesmo lugar

        private readonly List<GameContext> _games = new List<GameContext>();
        private readonly List<GameObject> _extra = new List<GameObject>();
        private Grafico.Level _keepTier;
        private bool _keepLock, _keepOff;

        [SetUp]
        public void SetUp()
        {
            _keepTier = Grafico.Tier; _keepLock = Grafico.Locked; _keepOff = Objetos.Off;
            Grafico.Locked = true;
            Objetos.Off = false;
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
            Grafico.Tier = _keepTier; Grafico.Locked = _keepLock; Objetos.Off = _keepOff;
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

        private static int Triangles(Mesh mesh)
        {
            var n = 0L;
            if (mesh != null) for (var s = 0; s < mesh.subMeshCount; s++) n += mesh.GetIndexCount(s) / 3;
            return (int)n;
        }

        // Triângulos desenhados agora na fase.
        private static long Drawn(Transform root)
        {
            var now = 0L;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer != null && renderer.enabled) now += Triangles(filter.sharedMesh);
            }
            return now;
        }

        // Uma linha por peça desenhada: nome, malha (nome, vértices, triângulos) e materiais.
        private static List<string> Describe(Transform root)
        {
            var lines = new List<string>();
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Empena e chaminé da casa (cartão 98) são firmes e nascem em qualquer nível do gráfico: não são do
                // desenho que o componente liga e desliga, e o cenário de antes do cartão não tinha.
                if ((renderer.name == "Gable" || renderer.name == "Chimney") && renderer.GetComponentInParent<House>() != null) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh : null;
                var line = new StringBuilder(renderer.name).Append(renderer.enabled ? " on " : " off ");
                line.Append(mesh != null ? $"{mesh.name}/{mesh.vertexCount}/{Triangles(mesh)}" : "-");
                foreach (var material in renderer.sharedMaterials)
                    line.Append(' ').Append(material != null ? material.shader.name + ":" + material.name + ":" + (material.HasProperty("_Color") ? material.color.ToString() : "") : "-");
                lines.Add(line.ToString());
            }
            return lines;
        }

        private struct Kept { public MeshRenderer Renderer; public Mesh Mesh; public Material[] Materials; public bool Enabled; }

        private static List<Kept> Keep(Transform root)
        {
            var list = new List<Kept>();
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                list.Add(new Kept { Renderer = renderer, Mesh = filter != null ? filter.sharedMesh : null, Materials = renderer.sharedMaterials, Enabled = renderer.enabled });
            }
            return list;
        }

        private static void AssertSame(List<Kept> kept, string when)
        {
            foreach (var k in kept)
            {
                var filter = k.Renderer.GetComponent<MeshFilter>();
                Assert.AreSame(k.Mesh, filter != null ? filter.sharedMesh : null, $"{when}: malha de {k.Renderer.name}");
                var now = k.Renderer.sharedMaterials;
                Assert.AreEqual(k.Materials.Length, now.Length, $"{when}: materiais de {k.Renderer.name}");
                for (var i = 0; i < now.Length; i++) Assert.AreSame(k.Materials[i], now[i], $"{when}: material {i} de {k.Renderer.name}");
                Assert.AreEqual(k.Enabled, k.Renderer.enabled, $"{when}: {k.Renderer.name} ligado");
            }
        }

        [UnityTest]
        public IEnumerator Objetos_desligado_e_o_cenario_de_hoje()
        {
            // Hoje: o componente nem age (como antes do cartão). Compara com o nível Off com o cartão ligado.
            foreach (var id in new[] { "floresta-1", "gelo-1" })
            {
                Grafico.Tier = Grafico.Level.Off;
                Objetos.Off = true;
                var today = Build(id);
                yield return null;
                var want = Describe(today.Root);
                Unload(today);
                yield return null;

                Objetos.Off = false;
                var level = Build(id);
                yield return null;
                var objetos = level.Root.GetComponent<Objetos>();
                Assert.IsNotNull(objetos);
                Assert.AreEqual(0, objetos.State);
                Assert.AreEqual(0, objetos.Pieces, "desligado: nada é montado");
                Assert.AreEqual(0, objetos.MeshTriangles + objetos.DetailTriangles);
                Assert.IsNull(level.Root.Find("ObjetosDetail"), "desligado: nenhuma peça nova na fase");
                Assert.AreEqual(0f, Shader.GetGlobalFloat("_VrFxObjetos"));
                var got = Describe(level.Root);
                Assert.AreEqual(want.Count, got.Count, id + ": mesmo número de peças");
                for (var i = 0; i < want.Count; i++) Assert.AreEqual(want[i], got[i], id);
                foreach (var renderer in level.Root.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var material in renderer.sharedMaterials)
                        if (material != null && material.HasProperty("_Scenery")) Assert.AreEqual(0f, material.GetFloat("_Scenery"), renderer.name);
                Unload(level);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Objetos_a_troca_vai_e_volta_pelos_niveis()
        {
            Grafico.Tier = Grafico.Level.Off;
            var level = Build("floresta-1");
            yield return null;
            var objetos = level.Root.GetComponent<Objetos>();
            var kept = Keep(level.Root);
            var collidersBefore = level.Root.GetComponentsInChildren<Collider>().Length;

            // O terreno (cartão 96) também troca peças: guarda o estado com ele ligado e os objetos de antes.
            Objetos.Off = true;
            Grafico.Tier = Grafico.Level.Completo;
            yield return null;
            yield return null;
            Assert.AreEqual(0, objetos.State);
            var stage2 = Keep(level.Root);
            var before = Drawn(level.Root);

            Objetos.Off = false;
            yield return null;
            Assert.AreEqual(2, objetos.State);
            Assert.AreEqual(2f, Shader.GetGlobalFloat("_VrFxObjetos"));
            Assert.Greater(objetos.Pieces, 0);
            Assert.Greater(objetos.Volumes, 0, "floresta: há árvores para arredondar");
            var scenery = level.Root.Find("Scenery");
            int volumes = 0, sceneries = 0;
            var materialsBefore = new HashSet<Material>();
            foreach (var renderer in level.Root.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var material in renderer.sharedMaterials) materialsBefore.Add(material);
            foreach (var renderer in scenery.GetComponentsInChildren<MeshRenderer>())
            {
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                if (mesh != null && (mesh.name.StartsWith("volume_") || mesh.name.StartsWith("copa_")))
                {
                    volumes++;
                    foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 0.01f, mesh.name + " em " + renderer.transform.parent.name + "/" + renderer.name);
                    Assert.AreEqual(mesh.vertexCount, mesh.colors32.Length);
                }
                // Cenário é marcado na malha (quarto UV), não no material: nenhum material novo por causa da cor.
                if (mesh != null && mesh.isReadable)
                {
                    var marks = new List<Vector2>();
                    mesh.GetUVs(ObjetosEstilo.MarkChannel, marks);
                    if (marks.Count == mesh.vertexCount && marks.Exists(m => m.x > 0.5f)) sceneries++;
                }
                if (renderer.name != "ObjetosProp")
                    foreach (var material in renderer.sharedMaterials)
                        Assert.IsTrue(material == null || materialsBefore.Contains(material), renderer.name + ": o material é o de antes");
            }
            // Terceira volta: enfeite refeito pelo DecorSoft também conta como volume (um filho sem malha própria).
            foreach (var t in scenery.GetComponentsInChildren<Transform>())
                if (t.name == Objetos.PropName && t.GetComponent<MeshFilter>() == null) volumes++;
            Assert.AreEqual(objetos.Volumes, volumes);
            Assert.Greater(sceneries, 0);
            var detail = level.Root.Find("ObjetosDetail");
            Assert.IsNotNull(detail);
            Assert.IsTrue(detail.GetComponent<Renderer>().enabled);
            Assert.IsNull(detail.GetComponent<Collider>(), "miudeza não tem colisor");
            Assert.AreEqual(before + objetos.MeshTriangles + objetos.DetailTriangles, Drawn(level.Root), "a conta do componente bate com o que é desenhado");
            Assert.AreEqual(collidersBefore, level.Root.GetComponentsInChildren<Collider>().Length);
            // Fora do cenário, só entra a peça das miudezas: peça de jogo e personagem ficam com o material de sempre.
            foreach (var renderer in level.Root.GetComponentsInChildren<MeshRenderer>(true))
                if (!renderer.transform.IsChildOf(scenery))
                    foreach (var material in renderer.sharedMaterials)
                        if (material != null && material.HasProperty("_Scenery")) Assert.AreEqual(0f, material.GetFloat("_Scenery"), renderer.name);

            Grafico.Tier = Grafico.Level.Leve;
            yield return null;
            Assert.AreEqual(1, objetos.State, "nível leve: só a cor");
            Assert.IsFalse(detail.GetComponent<Renderer>().enabled, "nível leve: sem miudezas");
            foreach (var renderer in scenery.GetComponentsInChildren<MeshRenderer>())
                Assert.IsFalse(renderer.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("volume_"), "nível leve: malha de antes");
            Assert.AreEqual(1f, Shader.GetGlobalFloat("_VrFxObjetos"));

            Grafico.Tier = Grafico.Level.Completo;
            Objetos.Off = true;
            yield return null;
            Assert.AreEqual(0, objetos.State);
            Assert.IsFalse(detail.GetComponent<Renderer>().enabled);
            AssertSame(stage2, "objetos desligados no completo");
            Assert.AreEqual(before, Drawn(level.Root));

            Objetos.Off = false;
            Grafico.Tier = Grafico.Level.Off;
            yield return null;
            yield return null;
            Assert.AreEqual(0, objetos.State);
            Assert.AreEqual(0f, Shader.GetGlobalFloat("_VrFxObjetos"));
            AssertSame(kept, "de volta ao Off");
        }

        [UnityTest]
        public IEnumerator Objetos_colisores_nao_mudam()
        {
            foreach (var id in new[] { "floresta-1", "pantano-1", "gelo-1" })
            {
                Grafico.Tier = Grafico.Level.Off;
                var before = Build(id);
                yield return null;
                var def = before.Def;
                var shapes = Colliders(before.Root);
                var heights = Sweep(def);
                Unload(before);
                yield return null;

                Grafico.Tier = Grafico.Level.Completo;
                var after = Build(id);
                yield return null;
                Assert.AreEqual(2, after.Root.GetComponent<Objetos>().State, id);
                var again = Colliders(after.Root);
                Assert.AreEqual(shapes.Count, again.Count, id + ": mesmo número de colisores");
                for (var i = 0; i < shapes.Count; i++) Assert.AreEqual(shapes[i], again[i], id + ": colisor " + i);
                var swept = Sweep(def);
                Assert.AreEqual(heights.Length, swept.Length);
                var worst = 0f;
                for (var i = 0; i < heights.Length; i++) worst = Mathf.Max(worst, Mathf.Abs(heights[i] - swept[i]));
                Assert.Less(worst, SameM, id + ": o primeiro sólido de cima (9 pontos por célula) ficou no mesmo lugar");
                Unload(after);
                yield return null;
            }
        }

        // Uma linha por colisor: tipo, nome, malha e caixa no mundo (em milímetros).
        private static List<string> Colliders(Transform root)
        {
            var lines = new List<string>();
            foreach (var collider in root.GetComponentsInChildren<Collider>())
            {
                var b = collider.bounds;
                var mesh = collider is MeshCollider m && m.sharedMesh != null ? m.sharedMesh.name + "/" + m.sharedMesh.vertexCount : "";
                lines.Add($"{collider.GetType().Name} {collider.name} {mesh} {collider.isTrigger} {Mm(b.center)} {Mm(b.size)}");
            }
            return lines;
        }

        private static string Mm(Vector3 v) => $"{Mathf.RoundToInt(v.x * 1000f)},{Mathf.RoundToInt(v.y * 1000f)},{Mathf.RoundToInt(v.z * 1000f)}";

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

        [UnityTest] public IEnumerator Objetos_orcamento_de_triangulos_fases_1() { yield return BudgetBatch(0); }
        [UnityTest] public IEnumerator Objetos_orcamento_de_triangulos_fases_2() { yield return BudgetBatch(1); }
        [UnityTest] public IEnumerator Objetos_orcamento_de_triangulos_fases_3() { yield return BudgetBatch(2); }
        [UnityTest] public IEnumerator Objetos_orcamento_de_triangulos_fases_4() { yield return BudgetBatch(3); }
        [UnityTest] public IEnumerator Objetos_orcamento_de_triangulos_fases_5() { yield return BudgetBatch(4); }

        // Em cada fase, no nível completo: desenha com os objetos novos, conta, desliga só eles e conta de novo.
        private IEnumerator BudgetBatch(int batch)
        {
            Grafico.Tier = Grafico.Level.Completo;
            var all = LevelLoader.Levels(Story);
            Assert.LessOrEqual(all.Length, Batch * 5, "há fases fora da volta: aumente os lotes");
            var report = new StringBuilder();
            var bad = new List<string>();
            for (var i = batch * Batch; i < Mathf.Min(all.Length, (batch + 1) * Batch); i++)
            {
                Objetos.Off = false;
                var level = Build(all[i]);
                var objetos = level.Root.GetComponent<Objetos>();
                Assert.AreEqual(2, objetos.State, all[i]);
                var now = Drawn(level.Root);
                Objetos.Off = true;
                objetos.Tick();
                var before = Drawn(level.Root);
                Objetos.Off = false;
                var ratio = now / (float)before;
                report.Append($"{all[i]}: {before} -> {now} ({(ratio - 1f) * 100f:+0.0;-0.0}%), pecas {objetos.Pieces}, redondas {objetos.Volumes} (+{objetos.MeshTriangles}), miudezas {objetos.DetailTriangles}\n");
                if (ratio > Budget) bad.Add($"{all[i]} {ratio:0.00}");
                Assert.AreEqual(now - before, objetos.MeshTriangles + objetos.DetailTriangles, all[i]);
                Assert.LessOrEqual(objetos.MeshTriangles, Objetos.MeshMaxTriangles, all[i]);
                Assert.LessOrEqual(objetos.DetailTriangles, Objetos.DetailMaxTriangles, all[i]);
                Unload(level);
                yield return null;
            }
            Debug.Log("OBJETOS triangulos\n" + report);
            Assert.IsEmpty(bad, "fases acima de +15% de triângulos: " + string.Join(", ", bad));
        }

        [UnityTest]
        public IEnumerator Objetos_nao_aloca_por_quadro()
        {
            Grafico.Tier = Grafico.Level.Completo;
            var level = Build("floresta-1");
            yield return null;
            var objetos = level.Root.GetComponent<Objetos>();
            objetos.Tick();
            Assert.AreEqual(2, objetos.State);
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 300; i++) objetos.Tick();
            Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before);
        }

        [UnityTest]
        public IEnumerator Objetos_miudezas_do_chao_tem_baixo_contraste()
        {
            foreach (var id in new[] { "floresta-1", "deserto-1", "caverna-4", "gelo-1" })
            {
                var def = LevelLoader.Load(Story, id);
                var mesh = ObjetosDetail.Build(def, 6000);
                Assert.IsNotNull(mesh, id);
                Assert.LessOrEqual(Triangles(mesh), 6000, id);
                var top = LevelTheme.For(def.theme).Top;
                float luma = top.r * 0.3f + top.g * 0.59f + top.b * 0.11f, peak = Mathf.Max(top.r, top.g, top.b);
                foreach (var c in mesh.colors32)
                {
                    var l = (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / 255f;
                    Assert.GreaterOrEqual(l, luma * ObjetosDetail.MinLuma, id + ": miudeza escura demais");
                    Assert.LessOrEqual(l, luma * ObjetosDetail.MaxLuma, id + ": miudeza clara demais");
                    Assert.LessOrEqual(Mathf.Max(c.r, c.g, c.b) / 255f, peak * ObjetosDetail.MaxLuma + 0.01f, id + ": nenhuma cor mais viva que o chão");
                }
                // Rente ao chão: nenhum triângulo sobe mais que um tufo (a malha inteira acompanha os degraus da fase).
                var vertices = mesh.vertices;
                var triangles = mesh.triangles;
                for (var i = 0; i < triangles.Length; i += 3)
                {
                    float a = vertices[triangles[i]].y, b = vertices[triangles[i + 1]].y, c = vertices[triangles[i + 2]].y;
                    Assert.LessOrEqual(Mathf.Max(a, b, c) - Mathf.Min(a, b, c), ObjetosDetail.WallTuftMaxM + 0.06f, id + ": tudo rente ao chão");
                }
                Object.Destroy(mesh);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Objetos_trilha_liga_o_nascimento_aos_alvos_e_o_mapa_e_macio()
        {
            // Fase de teste: nasce à esquerda, o marco fica à direita, com uma parede no meio que a trilha contorna.
            var level = new LevelDef
            {
                id = "teste", theme = "forest", cell = 2f,
                height = new[] { "00000", "00900", "00900", "00000" },
                things = new[] { ".....", "S...c", ".....", "....." },
                legend = new[] { new LegendDef { key = "c", type = "checkpoint" } },
            };
            var route = ObjetosChao.Route(level);
            Assert.Contains(new Vector2Int(1, 0), route, "a trilha sai de onde a criança nasce");
            Assert.Contains(new Vector2Int(1, 4), route, "e chega ao marco");
            foreach (var cell in route) Assert.AreNotEqual(9, level.HeightAt(cell.x, cell.y), "nunca por cima de parede");
            Assert.AreEqual(7, route.Count, "o caminho mais curto que contorna a parede");
            Assert.AreEqual(0, ObjetosChao.Route(new LevelDef { height = new[] { "00" }, things = new[] { ".." } }).Count, "sem nascimento não há trilha");

            var map = ObjetosChao.Build(level, new[] { new Vector3(-4f, 1.5f, -3f) });
            Assert.IsNotNull(map);
            Assert.AreEqual(5 * ObjetosChao.PixelsPerCell, map.width);
            Assert.AreEqual(4 * ObjetosChao.PixelsPerCell, map.height);
            var st = ObjetosChao.Mapping(level, Vector3.zero);
            Color At(Vector3 world) => map.GetPixelBilinear(world.x * st.x + st.z, world.z * st.y + st.w);
            Assert.Greater(At(level.CellCenter(1, 0)).r, 0.5f, "trilha onde nasce");
            Assert.Less(At(level.CellCenter(1, 2)).r, 0.05f, "nada em cima da parede");
            Assert.Less(At(level.CellCenter(3, 2)).r, 0.05f, "nem fora do caminho");
            Assert.Greater(At(new Vector3(-4f, 0f, -3f)).g, 0.9f, "sombra embaixo da árvore");
            Assert.Less(At(new Vector3(4f, 0f, 3f)).g, 0.05f, "e só ali");
            // Macio: nenhum salto grande entre pontos vizinhos da textura.
            var pixels = map.GetPixels32();
            for (var y = 0; y < map.height; y++)
                for (var x = 1; x < map.width; x++)
                    Assert.Less(Mathf.Abs(pixels[y * map.width + x].g - pixels[y * map.width + x - 1].g), 200, "borda da sombra é macia");
            Object.Destroy(map);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Objetos_copa_de_bolas_cabe_na_arvore_de_antes()
        {
            // Árvore de teste: um cubo de tronco (sub-malha 0) e um cubo de copa em cima (sub-malha 1).
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _extra.Add(cube);
            var box = cube.GetComponent<MeshFilter>().sharedMesh;
            var vertices = new List<Vector3>();
            foreach (var v in box.vertices) vertices.Add(new Vector3(v.x * 0.3f, v.y + 0.5f, v.z * 0.3f));
            foreach (var v in box.vertices) vertices.Add(new Vector3(v.x * 2f, v.y * 2f + 2f, v.z * 2f));
            var crown = new List<int>();
            foreach (var i in box.triangles) crown.Add(i + box.vertexCount);
            var source = new Mesh { name = "tree_teste" };
            source.SetVertices(vertices);
            source.subMeshCount = 2;
            source.SetTriangles(box.triangles, 0);
            source.SetTriangles(crown, 1);
            source.RecalculateBounds();

            foreach (var pine in new[] { false, true })
                foreach (var fine in new[] { false, true })
                {
                    var tree = ObjetosCopa.Tree(source, 1 << 1, pine, fine, 0);
                    Assert.AreNotSame(source, tree);
                    Assert.AreSame(tree, ObjetosCopa.Tree(source, 1 << 1, pine, fine, 0), "em cache");
                    Assert.AreEqual(2, tree.subMeshCount, "os mesmos materiais de antes");
                    Assert.Greater(tree.GetIndexCount(0), 0u);
                    Assert.Greater(tree.GetIndexCount(1), 0u);
                    var grown = source.bounds;
                    grown.Expand(0.25f);   // o pé do tronco abre um pouco (raiz)
                    Assert.IsTrue(grown.Contains(tree.bounds.min) && grown.Contains(tree.bounds.max), "a árvore nova cabe na de antes");
                    Assert.AreEqual(source.bounds.min.y, tree.bounds.min.y, 0.01f, "o pé continua no chão");
                    Assert.Greater(tree.bounds.max.y, source.bounds.max.y - 0.5f, "a copa continua da mesma altura");
                    foreach (var n in tree.normals) Assert.AreEqual(1f, n.magnitude, 0.01f);
                    Assert.AreEqual(tree.vertexCount, tree.colors32.Length);
                    Assert.Less(Triangles(tree), fine ? 520 : 260, "poucos triângulos por árvore");
                }
            Assert.AreSame(source, ObjetosCopa.Tree(source, 0, false, false, 0), "sem folha não é árvore de bolas");
            foreach (var name in ObjetosCopa.PropNames)
            {
                var prop = ObjetosCopa.Prop(name, 0);
                Assert.IsNotNull(prop, name);
                Assert.AreEqual(ObjetosCopa.PropParts(name), prop.subMeshCount, name);
                Assert.Less(prop.bounds.size.y, 1.2f, name + ": do tamanho do enfeite de antes");
                Assert.AreEqual(0f, prop.bounds.min.y, 0.02f, name + ": pé no chão");
                foreach (var n in prop.normals) Assert.AreEqual(1f, n.magnitude, 0.01f);
            }
            Assert.IsNull(ObjetosCopa.Prop("igloo", 0));
            Object.Destroy(source);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Objetos_malha_redonda_guarda_a_caixa_e_o_cache()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _extra.Add(cube);
            var source = Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh);
            var round = ObjetosMesh.Volume(source, 1);
            Assert.AreNotSame(source, round);
            Assert.AreSame(round, ObjetosMesh.Volume(source, 1), "em cache por malha de origem");
            Assert.AreEqual(Triangles(source) * 4, Triangles(round));
            Assert.Less((round.bounds.min - source.bounds.min).magnitude, 0.12f, "a caixa quase não muda (os gomos mexem um pouco)");
            Assert.Less((round.bounds.max - source.bounds.max).magnitude, 0.12f);
            foreach (var n in round.normals) Assert.AreEqual(1f, n.magnitude, 0.01f);
            Assert.AreEqual(round.vertexCount, round.colors32.Length);
            var dark = false;
            foreach (var c in round.colors32) dark |= c.r < 200;
            Assert.IsTrue(dark, "o lado de baixo da copa fica mais escuro");

            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _extra.Add(sphere);
            var big = sphere.GetComponent<MeshFilter>().sharedMesh;
            Assert.Greater(Triangles(big), ObjetosMesh.MaxSourceTriangles);
            Assert.AreSame(big, ObjetosMesh.Volume(big, 0), "malha que já é redonda fica como está");
            // Pedra (sem folha): arredonda para dentro, nunca passa da malha de antes (o colisor é o de antes).
            var rock = ObjetosMesh.Volume(source, 0);
            Assert.AreNotSame(source, rock);
            var grown = source.bounds;
            grown.Expand(0.002f);
            Assert.IsTrue(grown.Contains(rock.bounds.min) && grown.Contains(rock.bounds.max), "a pedra redonda cabe na de antes");
            Assert.AreEqual(source.bounds.min.y, rock.bounds.min.y, 0.001f, "o pé continua no chão");
            Object.Destroy(rock);
            Object.Destroy(source);
            Object.Destroy(round);
            yield return null;
        }
    }
}
