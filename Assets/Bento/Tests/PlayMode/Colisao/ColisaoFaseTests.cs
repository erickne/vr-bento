using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// Fase inteira montada pelo carregador de verdade (cartão 83): tudo que é cenário ou "prop" passa pela varredura
    /// (nada escapa por ser enfeite), e nenhum colisor de cenário encosta numa peça, no ponto de partida ou fecha
    /// passagem entre células andáveis.
    /// </summary>
    public class ColisaoFaseTests
    {
        private const int Batch = 12;                // fases por teste na volta por todas
        private const float PieceM = 0.95f;          // m: colisor de cenário tão perto de uma peça é defeito
        private const float SpawnM = 2.4f;           // m do ponto de partida
        private const float BodyM = 0.3f;            // m: raio do corpo
        private const int WallHeight = 9;

        private readonly List<GameContext> _games = new List<GameContext>();
        private readonly List<GameObject> _extra = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            ScenerySolid.Off = false;
            foreach (var g in _games)
            {
                if (g.LevelRoot != null) Object.Destroy(g.LevelRoot.gameObject);
                if (g.Player is FakePlayer f && f.Body != null) Object.Destroy(f.Body.gameObject);
            }
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            _games.Clear(); _extra.Clear();
        }

        private LevelInstance Build(string story, string id)
        {
            var game = TestKit.Game(out _, out _);
            _games.Add(game);
            MechanicPacks.RegisterAll(game.Mechanics, typeof(BasicMechanics).Assembly);
            Object.Destroy(game.LevelRoot.gameObject);
            var parent = new GameObject("Fase");
            _extra.Add(parent);
            var level = LevelBuilder.Build(game, LevelLoader.Load(story, id), parent.transform);
            Physics.SyncTransforms();
            return level;
        }

        private void Unload(LevelInstance level)
        {
            if (level?.Root != null) Object.DestroyImmediate(level.Root.gameObject);
            Physics.SyncTransforms();
        }

        /// <summary>Defeitos de uma fase: varredura de cada objeto, afastamento e passagem.</summary>
        private static List<string> Problems(LevelInstance level, out int objects, out int colliders, out int broken)
        {
            var list = new List<string>();
            objects = 0; colliders = 0; broken = 0;
            var kinds = new HashSet<string>();
            foreach (var (kind, root) in ColisaoCenario.Objects(level))
            {
                objects++;
                colliders += ColisaoCenario.Colliders(root);
                var holes = ColisaoCenario.Holes(kind, root);
                if (holes.Count == 0) continue;
                broken++;
                if (list.Count < 20) list.Add($"{kind} em {root.position:F1}: {holes[0]}");
            }
            list.AddRange(KeepOut(level));
            return list;
        }

        private static List<string> KeepOut(LevelInstance level)
        {
            var def = level.Def;
            var list = new List<string>();
            var scenery = level.Root.Find("Scenery");
            var pieces = new List<(Vector2 at, bool spawn)>();
            for (var r = 0; r < def.things.Length; r++)
                for (var c = 0; c < def.things[r].Length; c++)
                    if (def.things[r][c] != '.')
                    {
                        var p = level.Root.TransformPoint(def.CellCenter(r, c));
                        pieces.Add((new Vector2(p.x, p.z), def.things[r][c] == 'S'));
                    }
            foreach (var e in def.entities)
            {
                var p = level.Root.TransformPoint(new Vector3(e.x, 0f, e.z));
                pieces.Add((new Vector2(p.x, p.z), false));
            }
            var blocked = new bool[def.Rows, def.Columns];
            var by = new Dictionary<Vector2Int, string>();
            foreach (var col in scenery.GetComponentsInChildren<Collider>())
            {
                if (col.isTrigger) continue;
                var b = col.bounds;
                var rect = Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);
                foreach (var (at, spawn) in pieces)
                {
                    var dx = Mathf.Max(rect.xMin - at.x, 0f, at.x - rect.xMax);
                    var dz = Mathf.Max(rect.yMin - at.y, 0f, at.y - rect.yMax);
                    var d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < (spawn ? SpawnM : PieceM) && list.Count < 30)
                        list.Add($"colisor de cenário {ColisaoProbe.PathOf(col.transform, scenery)} a {d:F2} m de {(spawn ? "partida" : "peça")} em {at}");
                }
                var grown = Rect.MinMaxRect(rect.xMin - BodyM, rect.yMin - BodyM, rect.xMax + BodyM, rect.yMax + BodyM);
                for (var r = 0; r < def.Rows; r++)
                    for (var c = 0; c < def.height[r].Length; c++)
                    {
                        var p = level.Root.TransformPoint(def.CellCenter(r, c));
                        if (!grown.Contains(new Vector2(p.x, p.z))) continue;
                        var lo = level.Root.InverseTransformPoint(b.min).y;
                        var hi = level.Root.InverseTransformPoint(b.max).y;
                        if (!SceneryKeepOut.Blocks(def, r, c, lo, hi)) continue;
                        blocked[r, c] = true;
                        by[new Vector2Int(r, c)] = $"{ColisaoProbe.PathOf(col.transform, scenery)} {b.min:F1}..{b.max:F1}";
                    }
            }
            // Cada pedaço de chão ligado (sem cenário) tem que continuar um pedaço só sem as células tapadas.
            var open = Components(def, null);
            var after = Ids(def, blocked);
            foreach (var group in open)
            {
                var left = group.Where(cell => !blocked[cell.x, cell.y]).ToList();
                if (left.Count == 0) continue;
                var ids = new HashSet<int>(left.Select(cell => after[cell]));
                if (ids.Count <= 1 || list.Count >= 30) continue;
                // Quem tapa: colisores das células tapadas vizinhas do pedaço menor.
                var small = left.GroupBy(cell => after[cell]).OrderBy(g => g.Count()).First().ToList();
                var who = new HashSet<string>();
                foreach (var cell in small)
                    foreach (var st in Steps)
                        if (by.TryGetValue(cell + st, out var w)) who.Add(w);
                list.Add($"cenário corta um pedaço de chão de {group.Count} células em {ids.Count} (pedaço menor {small.Count} células, perto de {small[0]}): {string.Join(" / ", who.Take(4))}");
            }
            return list;
        }

        private static bool Walkable(LevelDef def, int r, int c) =>
            r >= 0 && c >= 0 && r < def.Rows && c < def.height[r].Length && def.HeightAt(r, c) >= 0 && def.HeightAt(r, c) != WallHeight && !def.IsWater(r, c);

        private static readonly Vector2Int[] Steps = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        // Pedaços de chão ligados (subida de até 1 degrau); com blocked, componente de cada célula livre.
        private static List<List<Vector2Int>> Components(LevelDef def, bool[,] blocked, Dictionary<Vector2Int, int> ids = null)
        {
            var groups = new List<List<Vector2Int>>();
            var seen = new HashSet<Vector2Int>();
            for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.height[r].Length; c++)
                {
                    var s = new Vector2Int(r, c);
                    if (seen.Contains(s) || !Walkable(def, r, c) || (blocked != null && blocked[r, c])) continue;
                    var group = new List<Vector2Int>();
                    var q = new Queue<Vector2Int>();
                    q.Enqueue(s); seen.Add(s);
                    while (q.Count > 0)
                    {
                        var cell = q.Dequeue();
                        group.Add(cell);
                        ids?.Add(cell, groups.Count);
                        foreach (var st in Steps)
                        {
                            var n = cell + st;
                            if (seen.Contains(n) || !Walkable(def, n.x, n.y) || (blocked != null && blocked[n.x, n.y])) continue;
                            if (Mathf.Abs(def.HeightAt(n.x, n.y) - def.HeightAt(cell.x, cell.y)) > 1) continue;
                            seen.Add(n); q.Enqueue(n);
                        }
                    }
                    groups.Add(group);
                }
            return groups;
        }

        private static Dictionary<Vector2Int, int> Ids(LevelDef def, bool[,] blocked)
        {
            var ids = new Dictionary<Vector2Int, int>();
            Components(def, blocked, ids);
            return ids;
        }

        [UnityTest]
        public IEnumerator Colisao_Fase_Lago4_TudoQueSeVeSegura()
        {
            var level = Build("nave-do-bipe", "lago-4");
            yield return null;
            var problems = Problems(level, out var objects, out var colliders, out var broken);
            var stalls = ColisaoCenario.Objects(level).Count(o => o.kind == "@stall");
            Debug.Log($"[cartao83] lago-4: {objects} objetos, {colliders} colisores, {stalls} barraquinhas, {broken} com defeito");
            Assert.Greater(stalls, 0, "lago-4 sem barraquinha: o teste não confere o que o dono viu");
            foreach (var (kind, root) in ColisaoCenario.Objects(level).Where(o => o.kind == "@stall"))
                Assert.Greater(ColisaoCenario.Colliders(root), 0, "barraquinha sem colisor em " + root.position);
            Assert.IsEmpty(problems, "lago-4:" + ColisaoProbe.Report(problems, 30));
        }

        private static IEnumerable<TestCaseData> Batches()
        {
            var all = ColisaoCenario.Stories.SelectMany(s => LevelLoader.Levels(s).Select(id => s + "/" + id)).ToList();
            for (var i = 0; i < all.Count; i += Batch)
                yield return new TestCaseData(i, all.Skip(i).Take(Batch).ToArray()).SetName($"Colisao_Fases_{i:000}").Returns(null);
        }

        [UnityTest, TestCaseSource(nameof(Batches))]
        public IEnumerator Todas(int first, string[] levels)
        {
            var problems = new List<string>();
            var started = Time.realtimeSinceStartup;
            foreach (var sl in levels)
            {
                var slash = sl.IndexOf('/');
                var level = Build(sl.Substring(0, slash), sl.Substring(slash + 1));
                yield return null;
                var p = Problems(level, out var objects, out var colliders, out var broken);
                Debug.Log($"[cartao83] {sl}: {objects} objetos, {colliders} colisores, {broken} com defeito, {p.Count} problemas");
                foreach (var x in p.Take(6)) problems.Add(sl + ": " + x);
                Unload(level);
            }
            Debug.Log($"[cartao83] lote {first}: {levels.Length} fases em {Time.realtimeSinceStartup - started:F1} s de relógio");
            Assert.IsEmpty(problems, ColisaoProbe.Report(problems, 40));
        }

        /// <summary>Antes e depois: objetos com defeito e colisores por fase, com o cartão 83 desligado e ligado.</summary>
        [UnityTest]
        public IEnumerator Colisao_Fases_AntesEDepois()
        {
            var sb = new StringBuilder("[cartao83] antes/depois (fase: objetos com defeito antes, depois; colisores antes, depois; ms por quadro antes, depois)\n");
            var all = ColisaoCenario.Stories.SelectMany(s => LevelLoader.Levels(s).Select(id => (s, id))).ToList();
            int totalBefore = 0, totalAfter = 0;
            var kindsBefore = new Dictionary<string, int>();
            foreach (var (story, id) in all)
            {
                var counts = new int[2]; var cols = new int[2];
                for (var pass = 0; pass < 2; pass++)
                {
                    ScenerySolid.Off = pass == 0;
                    var level = Build(story, id);
                    foreach (var (kind, root) in ColisaoCenario.Objects(level))
                    {
                        cols[pass] += ColisaoCenario.Colliders(root);
                        if (ColisaoCenario.Holes(kind, root).Count == 0) continue;
                        counts[pass]++;
                        if (pass == 0) kindsBefore[kind] = kindsBefore.TryGetValue(kind, out var k) ? k + 1 : 1;
                    }
                    Unload(level);
                }
                ScenerySolid.Off = false;
                totalBefore += counts[0]; totalAfter += counts[1];
                sb.Append($"{story}/{id}: {counts[0]} -> {counts[1]}; {cols[0]} -> {cols[1]}\n");
                yield return null;
            }
            sb.Append($"TOTAL objetos com defeito: {totalBefore} -> {totalAfter}; tipos com defeito antes: {kindsBefore.Count}\n");
            foreach (var kv in kindsBefore.OrderByDescending(kv => kv.Value)) sb.Append($"  {kv.Key}: {kv.Value}\n");
            Debug.Log(sb.ToString());
            Assert.AreEqual(0, totalAfter, "objetos com defeito depois do cartão 83");
        }

        /// <summary>Custo: ms de relógio por quadro com um corpo correndo na fase, com o cartão 83 desligado e ligado.</summary>
        [UnityTest]
        public IEnumerator Colisao_Fases_CustoPorQuadro()
        {
            var sb = new StringBuilder("[cartao83] custo (fase: colisores antes -> depois; ms/quadro antes -> depois)\n");
            foreach (var id in new[] { "lago-4", "floresta-5", "pantano-3", "caverna-5" })
            {
                var ms = new float[2]; var cols = new int[2];
                for (var pass = 0; pass < 2; pass++)
                {
                    ScenerySolid.Off = pass == 0;
                    var level = Build("nave-do-bipe", id);
                    cols[pass] = level.Root.Find("Scenery").GetComponentsInChildren<Collider>().Length;
                    var motor = PlayerMotor.Create(_games[_games.Count - 1], level.Root);
                    motor.Teleport(level.SpawnPoint, 0f);
                    var input = (ScriptedInput)null;
                    yield return null;
                    var start = Time.realtimeSinceStartup;
                    const int frames = 60;
                    for (var f = 0; f < frames; f++)
                    {
                        for (var k = 0; k < 4; k++) Physics.Simulate(0.02f);
                        yield return null;
                    }
                    ms[pass] = (Time.realtimeSinceStartup - start) * 1000f / frames;
                    Object.DestroyImmediate(motor.gameObject);
                    Unload(level);
                    _ = input;
                }
                ScenerySolid.Off = false;
                sb.Append($"{id}: {cols[0]} -> {cols[1]}; {ms[0]:F2} -> {ms[1]:F2}\n");
            }
            Debug.Log(sb.ToString());
            Assert.Pass(sb.ToString());
        }
    }
}
