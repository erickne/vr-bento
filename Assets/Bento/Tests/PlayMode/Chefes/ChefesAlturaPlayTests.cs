using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Chefões e vilões no chão (cartão 88): cada fase das duas historinhas é montada pelo carregador de verdade e cada
    /// vilão, bicho e chefão de arena tem que começar em pé num chão: nem enterrado, nem no ar, nem dentro de um sólido.
    /// O chefão ainda tem que estar dentro do anel, no chão da arena, e a criança tem que chegar até ele andando do portão.
    /// Voador, nadador e quem mergulha (toupeira, rei da lava) são julgados pelo chão debaixo de casa (StartPoint);
    /// o corpo deles só conta para "dentro de um sólido" quando não está escondido de propósito embaixo do chão.
    /// As fases são divididas em lotes pela ordem da lista: reordenar as fases não quebra o teste.
    /// </summary>
    public class ChefesAlturaPlayTests
    {
        private static readonly string[] Stories = { "nave-do-bipe", "espaco" };
        private const int Batch = 8;                 // fases por teste (cada uma leva poucos quadros)
        private const float FeetSlackM = 0.35f;      // pés até tanto acima ou abaixo do chão ainda contam como em pé
        private const float FlatNormal = 0.6f;       // chão de pisar: normal mais para cima que isto
        private const float BodyRadiusM = 0.25f;     // coluna do meio do corpo, para "dentro de um sólido"
        private const float GridM = 0.5f;            // passo da grade da arena
        private const float ChildRadiusM = 0.3f;
        private const float ChildStepM = 0.6f;       // degrau que a criança sobe andando
        private const float RingMarginM = 1f;        // chefão pelo menos tanto para dentro do muro

        private static IEnumerable<string> All() =>
            Stories.SelectMany(story => LevelLoader.Levels(story).Select(level => story + "/" + level));

        /// <summary>Lotes de fases, na ordem da lista.</summary>
        public static IEnumerable<TestCaseData> Batches()
        {
            var all = All().ToList();
            for (var i = 0; i < all.Count; i += Batch)
            {
                var part = all.Skip(i).Take(Batch).ToArray();
                yield return new TestCaseData(string.Join(",", part)).Returns(null).SetName($"Chefes_no_chao_lote{i / Batch + 1:00}");
            }
        }

        [UnityTest, TestCaseSource(nameof(Batches))]
        public IEnumerator Chefes_no_chao(string levels)
        {
            var problems = new List<string>();
            var errors = 0;
            void OnLog(string message, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception) errors++; }
            // Erros de log de outras peças não são o assunto daqui (são contados e anotados).
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
            try
            {
                foreach (var entry in levels.Split(','))
                {
                    var slash = entry.IndexOf('/');
                    var story = entry.Substring(0, slash);
                    var id = entry.Substring(slash + 1);
                    var def = LevelLoader.Load(story, id);
                    if (def == null) { problems.Add($"{entry}: não carregou"); continue; }
                    var game = TestKit.Game(out var fake, out _);
                    MechanicPacks.RegisterAll(game.Mechanics, typeof(BasicMechanics).Assembly);
                    var scratch = game.LevelRoot.gameObject;
                    var level = LevelBuilder.Build(game, def, null);
                    fake.Teleport(Far, 0f);   // longe: ninguém persegue nem abre a luta
                    yield return null;
                    yield return null;        // os colisores do visual (Art.Part) já saíram
                    Physics.SyncTransforms();
                    var count = 0;
                    var seen = new HashSet<GameObject>();
                    foreach (var piece in Pieces(level.Root)) { count++; seen.Add(piece.Go); CheckPiece(entry, piece, problems); }

                    foreach (var arena in level.Root.GetComponentsInChildren<Arena>())
                    {
                        var t = arena.transform;
                        fake.Teleport(t.position + t.forward * (arena.Radius - 3f), Yaw(-t.forward));
                        yield return null;
                        yield return null;
                        Physics.SyncTransforms();
                        var boss = arena.Boss;
                        if (boss == null) { problems.Add($"{entry}: arena em {t.position} sem chefão depois de entrar"); }
                        else CheckBoss(entry, arena, boss, problems);
                        // Quem mais entrou na luta (ajudantes do chefão) também tem que estar em pé.
                        foreach (var piece in Pieces(level.Root))
                            if (piece.Go != boss && seen.Add(piece.Go)) CheckPiece(entry + " (luta)", piece, problems);
                        fake.Teleport(Far, 0f);
                        yield return null;
                    }
                    Debug.Log($"CHEFES {entry}: {count} peças conferidas");
                    LevelBuilder.Unload(game, level);
                    Object.Destroy(scratch);
                    Object.Destroy(fake.Body.gameObject);
                    yield return null;
                }
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
                LogAssert.ignoreFailingMessages = false;
            }
            if (errors > 0) Debug.Log($"CHEFES {levels}: {errors} erros de log de outras peças (não contam aqui)");
            foreach (var p in problems) Debug.Log("CHEFES-PROBLEMA " + p);
            Assert.IsEmpty(problems, "\n" + string.Join("\n", problems));
        }

        /// <summary>Fases com arena do rei da lava (que começa mergulhado, de propósito, SunkM vezes o tamanho embaixo do chão).</summary>
        public static IEnumerable<TestCaseData> MagmaLevels() =>
            All().Where(e =>
            {
                var slash = e.IndexOf('/');
                var def = LevelLoader.Load(e.Substring(0, slash), e.Substring(slash + 1));
                return def != null && def.entities.Any(x => x.type == "arena" && x.args.Contains("boss=boss_magma"));
            }).Select(e => new TestCaseData(e).Returns(null).SetName($"Chefes_rei_da_lava_sobe_no_chao({e})"));

        // O rei da lava some na lava ao nascer: com a criança no meio do anel ele tem que subir até o chão da arena.
        [UnityTest, TestCaseSource(nameof(MagmaLevels))]
        public IEnumerator Chefes_rei_da_lava_sobe_no_chao(string entry)
        {
            LogAssert.ignoreFailingMessages = true;
            var slash = entry.IndexOf('/');
            var def = LevelLoader.Load(entry.Substring(0, slash), entry.Substring(slash + 1));
            var game = TestKit.Game(out var fake, out _);
            MechanicPacks.RegisterAll(game.Mechanics, typeof(BasicMechanics).Assembly);
            var scratch = game.LevelRoot.gameObject;
            var level = LevelBuilder.Build(game, def, null);
            try
            {
                fake.Teleport(Far, 0f);
                yield return null;
                var arena = level.Root.GetComponentsInChildren<Arena>().First(a => a.Boss == null);
                var t = arena.transform;
                fake.Teleport(t.position + t.forward * (arena.Radius - 3f), Yaw(-t.forward));
                yield return null;
                var king = arena.Boss != null ? arena.Boss.GetComponent<MagmaKing>() : null;
                Assert.IsNotNull(king, "o rei da lava não nasceu");
                Assert.AreEqual(t.position.y, king.StartPoint.y, FeetSlackM, "casa do rei no chão da arena");
                // A criança anda para o meio (fora da zona segura do portão) e espera.
                fake.Teleport(t.position, Yaw(-t.forward));
                var rose = false;
                for (var clock = 0f; clock < 7f && !rose; clock += Time.deltaTime)
                {
                    yield return null;
                    rose = !king.Hidden && king.transform.position.y >= king.StartPoint.y - FeetSlackM;
                }
                Assert.IsTrue(rose, $"o rei ficou embaixo do chão: y={king.transform.position.y:0.00}, chão {king.StartPoint.y:0.00}");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                LevelBuilder.Unload(game, level);
                Object.Destroy(scratch);
                Object.Destroy(fake.Body.gameObject);
            }
        }

        private static readonly Vector3 Far = new Vector3(5000f, 0f, 5000f);

        // ---------- Quem conferir ----------

        private struct Piece
        {
            public GameObject Go;
            public string Name;
            public Vector3 Feet;      // onde os pés começam
            public Vector3 Body;      // onde o corpo está agora
            public float Height;
            public bool Hidden;       // embaixo do chão de propósito (mergulho)
        }

        private static IEnumerable<Piece> Pieces(Transform root)
        {
            foreach (var b in root.GetComponentsInChildren<Baddie>())
            {
                if (b.State == BaddieState.Captured) continue;
                var pos = b.transform.position;
                yield return new Piece { Go = b.gameObject, Name = b.GetType().Name, Feet = b.StartPoint, Body = pos, Height = b.HeightM,
                    Hidden = pos.y < b.StartPoint.y - FeetSlackM };
            }
            foreach (var v in root.GetComponentsInChildren<Villain>())
                yield return new Piece { Go = v.gameObject, Name = "Villain", Feet = v.Home, Body = v.transform.position, Height = 1.4f };
            foreach (var t in root.GetComponentsInChildren<Thief>())
                yield return new Piece { Go = t.gameObject, Name = "Thief", Feet = t.transform.position, Body = t.transform.position, Height = 1.2f };
            foreach (var c in root.GetComponentsInChildren<Creature>())
                yield return new Piece { Go = c.gameObject, Name = "Creature:" + c.Species, Feet = c.transform.position, Body = c.transform.position, Height = 0.7f };
        }

        // ---------- Regras ----------

        private static void CheckPiece(string level, Piece p, List<string> problems)
        {
            var self = p.Go.transform;
            var label = $"{level}: {p.Name} começa em {Fmt(p.Feet)}";
            if (!Standing(p.Feet, self, out _)) problems.Add($"{label}: sem chão nos pés ({Around(p.Feet, self)})");
            var solid = Inside(p.Feet, Mathf.Min(p.Height, 1.6f), self);
            if (solid != null) problems.Add($"{label}: pés dentro de {solid}");
            if (!p.Hidden && (p.Body - p.Feet).sqrMagnitude > 0.01f)
            {
                var air = Inside(p.Body, Mathf.Min(p.Height, 1.6f), self);
                if (air != null) problems.Add($"{label}: corpo em {Fmt(p.Body)} dentro de {air}");
            }
        }

        private static void CheckBoss(string level, Arena arena, GameObject boss, List<string> problems)
        {
            var b = boss.GetComponent<Baddie>();
            var t = arena.transform;
            var feet = b != null ? b.StartPoint : boss.transform.position;
            var label = $"{level}: chefão {boss.name} começa em {Fmt(feet)} (arena em {Fmt(t.position)}, raio {arena.Radius:0.#})";
            var piece = new Piece { Go = boss, Name = boss.name, Feet = feet, Body = boss.transform.position, Height = b != null ? b.HeightM : 2f,
                Hidden = boss.transform.position.y < feet.y - FeetSlackM };
            var before = problems.Count;
            CheckPiece(level, piece, problems);
            if (Mathf.Abs(feet.y - t.position.y) > FeetSlackM) problems.Add($"{label}: fora do chão da arena ({feet.y - t.position.y:+0.00;-0.00} m)");
            if (Planar(feet - t.position) > arena.Radius - RingMarginM) problems.Add($"{label}: fora do anel");
            if (problems.Count == before && !Reachable(arena, boss.transform, feet, b != null ? Mathf.Max(1.5f, b.Scale * 0.9f) : 1.5f, out var why))
                problems.Add($"{label}: a criança não chega nele do portão ({why})");
        }

        // Pés num chão de pisar: algo sólido, virado para cima, logo abaixo (ou rente) aos pés.
        private static bool Standing(Vector3 feet, Transform self, out float y)
        {
            y = feet.y;
            var hits = Physics.RaycastAll(feet + Vector3.up * 0.5f, Vector3.down, 0.5f + FeetSlackM + 0.05f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            foreach (var h in hits)
            {
                if (Skip(h.collider, self) || h.normal.y < FlatNormal) continue;
                if (Mathf.Abs(h.point.y - feet.y) > FeetSlackM) continue;
                if (h.distance < best) { best = h.distance; y = h.point.y; }
            }
            return best < float.MaxValue;
        }

        // Para o relatório: o chão mais perto acima e abaixo dos pés.
        private static string Around(Vector3 feet, Transform self)
        {
            var hits = Physics.RaycastAll(feet + Vector3.up * 40f, Vector3.down, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float? above = null, below = null;
            string aboveName = "", belowName = "";
            foreach (var h in hits)
            {
                if (Skip(h.collider, self)) continue;
                var y = h.point.y;
                if (y > feet.y && (above == null || y < above)) { above = y; aboveName = h.collider.name; }
                if (y <= feet.y && (below == null || y > below)) { below = y; belowName = h.collider.name; }
            }
            return $"acima: {(above.HasValue ? $"{above:0.00} {aboveName} (+{above - feet.y:0.00} m)" : "nada")}, " +
                   $"abaixo: {(below.HasValue ? $"{below:0.00} {belowName} (-{feet.y - below:0.00} m)" : "nada")}";
        }

        private static readonly Collider[] Overlaps = new Collider[32];

        // Nome do sólido que ocupa a coluna do meio do corpo, ou null.
        private static string Inside(Vector3 feet, float height, Transform self)
        {
            var low = feet + Vector3.up * (0.2f + BodyRadiusM);
            var high = feet + Vector3.up * Mathf.Max(0.2f + BodyRadiusM, height - BodyRadiusM);
            var n = Physics.OverlapCapsuleNonAlloc(low, high, BodyRadiusM, Overlaps, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++)
            {
                var c = Overlaps[i];
                if (Skip(c, self)) continue;
                return Path(c.transform);
            }
            return null;
        }

        private static bool Skip(Collider c, Transform self) =>
            (self != null && c.transform.IsChildOf(self)) || c.GetComponentInParent<Creature>() != null || c.GetComponentInParent<Baddie>() != null
            || c.GetComponentInParent<Villain>() != null || c.GetComponentInParent<Thief>() != null;

        // A criança anda do portão até perto do chefão? Grade de 0,5 m dentro do anel: chão na altura da arena, coluna
        // da criança livre e degraus até ChildStepM.
        private static bool Reachable(Arena arena, Transform boss, Vector3 feet, float reach, out string why)
        {
            var t = arena.transform;
            var c = t.position;
            var r = arena.Radius;
            var n = Mathf.CeilToInt(r / GridM);
            var size = n * 2 + 1;
            var ground = new float?[size, size];
            var walkable = 0;
            var ring = 0;
            for (var i = 0; i < size; i++)
                for (var j = 0; j < size; j++)
                {
                    var x = (i - n) * GridM;
                    var z = (j - n) * GridM;
                    if (x * x + z * z > (r - 0.7f) * (r - 0.7f)) continue;
                    ring++;
                    var p = c + t.right * x + t.forward * z;
                    if (!ArenaGround(p, c.y, boss, out var y)) continue;
                    if (Blocked(p, y, boss)) continue;
                    ground[i, j] = y;
                    walkable++;
                }
            var gate = c + t.forward * (r - 1.5f);
            var start = Cell(t, c, gate, n);
            var queue = new Queue<(int, int)>();
            var seen = new bool[size, size];
            if (!Valid(start, size) || ground[start.Item1, start.Item2] == null)
            {
                why = $"sem chão livre logo dentro do portão; {walkable}/{ring} pontos do anel livres";
                return false;
            }
            queue.Enqueue(start);
            seen[start.Item1, start.Item2] = true;
            while (queue.Count > 0)
            {
                var (i, j) = queue.Dequeue();
                var here = c + t.right * ((i - n) * GridM) + t.forward * ((j - n) * GridM);
                if (Planar(here - feet) <= reach) { why = null; return true; }
                for (var di = -1; di <= 1; di++)
                    for (var dj = -1; dj <= 1; dj++)
                    {
                        var a = i + di;
                        var b = j + dj;
                        if ((di == 0 && dj == 0) || !Valid((a, b), size) || seen[a, b] || ground[a, b] == null) continue;
                        if (Mathf.Abs(ground[a, b].Value - ground[i, j].Value) > ChildStepM) continue;
                        seen[a, b] = true;
                        queue.Enqueue((a, b));
                    }
            }
            why = $"{walkable}/{ring} pontos do anel livres, nenhum caminho até {reach:0.0} m dele";
            return false;
        }

        private static bool ArenaGround(Vector3 p, float floorY, Transform boss, out float y)
        {
            y = floorY;
            var hits = Physics.RaycastAll(new Vector3(p.x, floorY + 1f, p.z), Vector3.down, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            foreach (var h in hits)
            {
                if (Skip(h.collider, boss) || h.distance >= best) continue;
                best = h.distance;
                y = h.point.y;
            }
            return best < float.MaxValue && Mathf.Abs(y - floorY) <= ChildStepM;
        }

        private static bool Blocked(Vector3 p, float y, Transform boss)
        {
            var feet = new Vector3(p.x, y, p.z);
            var n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (0.25f + ChildRadiusM), feet + Vector3.up * 1.2f, ChildRadiusM, Overlaps,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++)
            {
                var c = Overlaps[i];
                if (Skip(c, boss)) continue;
                // Peças de outra mecânica dentro do anel (mola, coração) a criança pisa ou pega.
                var m = c.GetComponentInParent<MechanicBehaviour>();
                if (m != null && !(m is Arena) && m.GetComponentInParent<Arena>() == null) continue;
                return true;
            }
            return false;
        }

        private static (int, int) Cell(Transform t, Vector3 c, Vector3 p, int n)
        {
            var d = p - c;
            return (Mathf.RoundToInt(Vector3.Dot(d, t.right) / GridM) + n, Mathf.RoundToInt(Vector3.Dot(d, t.forward) / GridM) + n);
        }

        private static bool Valid((int, int) cell, int size) => cell.Item1 >= 0 && cell.Item2 >= 0 && cell.Item1 < size && cell.Item2 < size;

        private static float Planar(Vector3 v) { v.y = 0f; return v.magnitude; }

        private static float Yaw(Vector3 dir) { dir.y = 0f; return dir.sqrMagnitude < 0.0001f ? 0f : Quaternion.LookRotation(dir).eulerAngles.y; }

        private static string Fmt(Vector3 v) => $"({v.x:0.#}, {v.y:0.##}, {v.z:0.#})";

        private static string Path(Transform t)
        {
            var parts = new List<string>();
            for (var i = 0; t != null && i < 3; i++, t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
