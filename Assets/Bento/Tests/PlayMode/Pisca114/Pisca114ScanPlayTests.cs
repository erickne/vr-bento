using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 114 (pisca-pisca): varre cada nível das duas historinhas atrás de faces quase coplanares de peças diferentes
    /// (a causa do pisca-pisca por briga de profundidade) e fotografa pontos do jogo.
    /// Só roda com BENTO_PISCA_RELATORIO=arquivo (varredura) ou BENTO_PISCA_FOTOS=pasta (fotos); sem elas passa em branco.
    /// BENTO_PISCA_NIVEIS=a,b refaz só alguns níveis; BENTO_PISCA_SPOTS="nivel:x,y,z,nx,ny,nz;..." escolhe os pontos das fotos.
    /// </summary>
    public class Pisca114ScanPlayTests
    {
        private const float MinAreaM2 = 0.05f;       // área sobreposta mínima para contar
        private const float ExactM = 0.001f;         // planos a menos disso (1 mm): briga de profundidade de verdade
        private const float NearM = 0.01f;           // 1 cm: pode brigar longe ou em aparelho de profundidade curta
        private const float PlaneEpsM = 0.06f;       // planos a menos disso: "rente" (o relevo do chão corta a peça)
        private const float NormalCos = 0.99985f;    // ~1 grau
        private const float MinTriM2 = 0.002f;       // triângulos menores que isso não entram
        private static readonly string[] Stories = { "nave-do-bipe", "espaco" };

        private struct Tri
        {
            public Vector3 a, b, c, n;
            public float d, area;
            public Bounds box;
            public int owner;
        }

        private class Hit
        {
            public string key, cls, level, a, b, mech, ex;
            public float area;
            public int count;
            public Vector3 where, normal;
        }

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Pisca114_varredura()
        {
            var report = System.Environment.GetEnvironmentVariable("BENTO_PISCA_RELATORIO");
            if (string.IsNullOrEmpty(report)) yield break;
            Directory.CreateDirectory(Path.GetDirectoryName(report));
            LogAssert.ignoreFailingMessages = true;
            var only = System.Environment.GetEnvironmentVariable("BENTO_PISCA_NIVEIS");
            var all = new Dictionary<string, Hit>();
            var perLevel = new List<string>();
            foreach (var story in Stories)
            {
                foreach (var level in LevelLoader.Levels(story))
                {
                    if (!string.IsNullOrEmpty(only) && System.Array.IndexOf(only.Split(','), level) < 0) continue;
                    var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter(level);
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(1.5f);
                    var game = app.Game;
                    if (game?.LevelRoot == null) { perLevel.Add($"{story}/{level}: sem nível"); Object.Destroy(app.gameObject); yield return null; continue; }
                    var found = new Dictionary<string, Hit>();
                    Scan(game.LevelRoot.gameObject, level, found);
                    var n = 0;
                    foreach (var kv in found)
                    {
                        n += kv.Value.count;
                        if (!all.TryGetValue(kv.Key, out var g)) { g = new Hit { key = kv.Key, cls = kv.Value.cls, ex = kv.Value.ex, a = kv.Value.a, b = kv.Value.b, mech = kv.Value.mech, level = kv.Value.level, where = kv.Value.where, normal = kv.Value.normal }; all[kv.Key] = g; }
                        g.count += kv.Value.count;
                        g.area += kv.Value.area;
                        if (kv.Value.area > 0f && !g.level.Contains(level) && g.level.Split(',').Length < 6) g.level += "," + level;
                    }
                    var arenaIn = game.LevelRoot.GetComponentInChildren<Arena>();
                    if (arenaIn != null)
                    {
                        // luta começada: o portão sobe e a arena muda (cena de entrada, fogueiras)
                        game.Player.Teleport(arenaIn.transform.TransformPoint(new Vector3(0f, 0.2f, 2f)), 0f);
                        yield return new WaitForSeconds(0.4f);
                        var fight = new Dictionary<string, Hit>();
                        Scan(game.LevelRoot.gameObject, level + "#luta", fight);
                        foreach (var kv in fight)
                        {
                            if (found.ContainsKey(kv.Key)) continue;     // o que já veio parado não conta de novo
                            found[kv.Key] = kv.Value; n += kv.Value.count;
                        }
                    }
                    perLevel.Add($"{story}/{level}: {n} pares");
                    Object.Destroy(app.gameObject);
                    yield return null;
                    yield return null;
                }
            }
            var list = new List<Hit>(all.Values);
            list.Sort((x, y) => y.count.CompareTo(x.count));
            int total = 0, tExato = 0, tPerto = 0, tRente = 0, tBaixo = 0, tIgual = 0, tLasca = 0, tQuase = 0;
            foreach (var h in list) { if (h.cls != "igual") total += h.count; if (h.cls == "exato") tExato += h.count; else if (h.cls == "perto") tPerto += h.count; else if (h.cls == "rente") tRente += h.count; else if (h.cls == "igual") tIgual += h.count; else if (h.cls == "lasca") tLasca += h.count; else if (h.cls == "quase") tQuase += h.count; else tBaixo += h.count; if (h.cls != "igual") total += 0; }
            var sb = new StringBuilder();
            sb.AppendLine($"TOTAL pares de peças com face quase coplanar sobreposta: {total}  ({list.Count} tipos)  exato(<1mm)={tExato}  perto(1mm-1cm)={tPerto}  rente(1-6cm)={tRente}  baixo(face p/ baixo)={tBaixo}  lasca(topo <2,5cm do chão)={tLasca}  quase(2,5-6cm)={tQuase}  | ignorados mesma cor={tIgual}");
            sb.AppendLine("Critério: mesma normal (~1 grau), planos a menos de 6 cm (exato: 1 mm, perto: 1 cm), sobreposição acima de 0,05 m2, peças (renderers) diferentes; só opacas.");
            sb.AppendLine("Cada nível é varrido duas vezes: parado e com a luta de chefão começada (portão fechando).");
            sb.AppendLine();
            sb.AppendLine("== POR TIPO (peça A | peça B | mecânica) ==");
            foreach (var h in list)
                sb.AppendLine($"{h.count,5} pares  {h.area,8:0.00} m2  [{h.cls}] {h.a} | {h.b}  [{h.mech}]  ex.: {h.level}  em ({h.where.x:0.0},{h.where.y:0.00},{h.where.z:0.0}) n=({h.normal.x:0.0},{h.normal.y:0.0},{h.normal.z:0.0})");
            if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("BENTO_PISCA_DETALHE"))) foreach (var h in list) if (h.cls == "exato") sb.AppendLine("      " + h.key + " :: " + h.ex);
            sb.AppendLine();
            sb.AppendLine("== POR NÍVEL ==");
            foreach (var l in perLevel) sb.AppendLine(l);
            File.WriteAllText(report, sb.ToString());
            Debug.Log($"PISCA114 total={total} exato={tExato} perto={tPerto} rente={tRente} baixo={tBaixo} tipos={list.Count}");
        }

        // Objetos que precisam de apoio (BENTO_PISCA_APOIO=arquivo): de parede (tocha) olham para trás; os de chão olham para baixo.
        private static readonly HashSet<string> WallKinds = new HashSet<string> { "Torch" };
        private static readonly HashSet<string> RestKinds = new HashSet<string> { "StandTorch", "Brazier", "LampPost", "Bonfire", "Campfire", "Crate", "PushCrate", "Chest", "Gong", "Cannon", "Prop", "Workshop", "Mirror", "Lantern" };

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Pisca114_apoio()
        {
            var report = System.Environment.GetEnvironmentVariable("BENTO_PISCA_APOIO");
            if (string.IsNullOrEmpty(report)) yield break;
            LogAssert.ignoreFailingMessages = true;
            var only = System.Environment.GetEnvironmentVariable("BENTO_PISCA_NIVEIS");
            var sb = new StringBuilder();
            var perType = new SortedDictionary<string, int[]>();
            foreach (var story in Stories)
                foreach (var level in LevelLoader.Levels(story))
                {
                    if (!string.IsNullOrEmpty(only) && System.Array.IndexOf(only.Split(','), level) < 0) continue;
                    var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter(level);
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(1.5f);
                    var game = app.Game;
                    if (game?.LevelRoot != null)
                        foreach (var m in game.LevelRoot.GetComponentsInChildren<MechanicBehaviour>())
                        {
                            var kind = m.GetType().Name;
                            var wall = WallKinds.Contains(kind);
                            if (!wall && !RestKinds.Contains(kind)) continue;
                            if (!perType.TryGetValue(kind, out var c)) perType[kind] = c = new int[2];
                            c[0]++;
                            if (Unsupported(m.transform, wall, out var why)) { c[1]++; sb.AppendLine($"{story}/{level} {kind} em ({m.transform.position.x:0.0},{m.transform.position.y:0.00},{m.transform.position.z:0.0}) yaw={m.transform.eulerAngles.y:0}: {why}"); }
                        }
                    Object.Destroy(app.gameObject);
                    yield return null;
                }
            var head = new StringBuilder("== SEM APOIO por tipo (sem apoio / total) ==\n");
            foreach (var kv in perType) head.AppendLine($"{kv.Key}: {kv.Value[1]} / {kv.Value[0]}");
            File.WriteAllText(report, head + "\n" + sb);
        }

        private static bool Unsupported(Transform t, bool wall, out string why)
        {
            why = null;
            if (wall)
            {
                if (t.Find("Post") != null) return false;   // tocha firmada num poste até o chão
                // placa a 1,6 m: precisa de superfície a até 0,35 m atrás (a placa fica 0,05 atrás do ponto)
                var o = t.position + Vector3.up * 1.6f;
                foreach (var h in Physics.RaycastAll(o, -t.forward, 0.6f, ~0, QueryTriggerInteraction.Ignore))
                    if (!h.transform.IsChildOf(t) && h.collider is not CharacterController && h.distance < 0.35f) return false;
                why = "sem parede atrás";
                return true;
            }
            var min = float.MaxValue; var any = false; Bounds box = default;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || r.name.StartsWith("Glow") || r.GetComponent<ParticleSystem>() != null) continue;
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
            if (!any) return false;
            min = box.min.y;
            var best = float.MaxValue;
            var pts = new[] { box.center, box.center + new Vector3(box.extents.x * 0.7f, 0, 0), box.center - new Vector3(box.extents.x * 0.7f, 0, 0), box.center + new Vector3(0, 0, box.extents.z * 0.7f), box.center - new Vector3(0, 0, box.extents.z * 0.7f) };
            foreach (var p in pts)
            {
                var from = new Vector3(p.x, min + 0.1f, p.z);
                foreach (var h in Physics.RaycastAll(from, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore))
                    if (!h.transform.IsChildOf(t) && h.collider is not CharacterController) best = Mathf.Min(best, min - h.point.y);
            }
            if (best > 0.05f) { why = best == float.MaxValue ? "nada embaixo" : $"vão de {best:0.00} m"; return true; }
            return false;
        }

        // Enfeite sozinho (BENTO_PISCA_PROP="@stall,@hut"): varre as peças do desenho e escreve os pares em BENTO_PISCA_PROP_OUT.
        [UnityTest]
        public IEnumerator Pisca114_prop()
        {
            var names = System.Environment.GetEnvironmentVariable("BENTO_PISCA_PROP");
            if (string.IsNullOrEmpty(names)) yield break;
            LogAssert.ignoreFailingMessages = true;
            var sb = new StringBuilder();
            foreach (var name in names.Split(','))
                foreach (var yaw in new[] { 0f, 30f })
                {
                    var root = new GameObject("prop");
                    SceneryBuilder.Make(name, root.transform, Vector3.zero, 2f, yaw, 7, true);
                    yield return null;
                    var found = new Dictionary<string, Hit>();
                    Scan(root, name, found);
                    foreach (var h in found.Values) sb.AppendLine($"{name} yaw={yaw} [{h.cls}] x{h.count} {h.ex}");
                    Object.Destroy(root);
                    yield return null;
                }
            File.WriteAllText(System.Environment.GetEnvironmentVariable("BENTO_PISCA_PROP_OUT") ?? "/tmp/prop.txt", sb.ToString());
        }

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Pisca114_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_PISCA_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var tag = System.Environment.GetEnvironmentVariable("BENTO_PISCA_TAG") ?? "foto";
            var spots = System.Environment.GetEnvironmentVariable("BENTO_PISCA_SPOTS") ?? "";
            Hud109Tela.SetSize(1024, 768);
            for (var i = 0; i < 20; i++) yield return null;
            var n = 0;
            foreach (var raw in spots.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var p = raw.Split(':');
                var level = p[0];
                var kind = p[1];                       // "portao" (relativo à arena) ou "mundo"
                var v = p[2].Split(',');
                var f = new float[v.Length];
                for (var i = 0; i < v.Length; i++) f[i] = float.Parse(v[i], CultureInfo.InvariantCulture);
                var story = level == "marte-2" ? "espaco" : "nave-do-bipe";
                var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(level);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(2f);
                var game = app.Game;
                Vector3 eye, look;
                if (kind == "portao" || kind == "luta")
                {
                    var arena = game.LevelRoot.GetComponentInChildren<Arena>();
                    var t = arena.transform;
                    // f = camera local (x,y,z) e alvo local (x,y,z) no espaço da arena (z = para o portão)
                    eye = t.TransformPoint(new Vector3(f[0], f[1], f[2]));
                    look = t.TransformPoint(new Vector3(f[3], f[4], f[5]));
                }
                else { eye = new Vector3(f[0], f[1], f[2]); look = new Vector3(f[3], f[4], f[5]); }
                if (kind == "portao" && System.Environment.GetEnvironmentVariable("BENTO_PISCA_DUMP") == "1")
                {
                    var gt = game.LevelRoot.GetComponentInChildren<Arena>().transform;
                    var box = new Bounds(gt.TransformPoint(new Vector3(0f, 0.5f, 8f)), new Vector3(8f, 3f, 8f));
                    foreach (var r in game.LevelRoot.GetComponentsInChildren<Renderer>(true))
                        if (r.bounds.Intersects(box) && r.bounds.size.y < 1.2f)
                            Debug.Log($"PISCA114DUMP {r.name} parent={(r.transform.parent != null ? r.transform.parent.name : "-")} active={r.gameObject.activeInHierarchy} enabled={r.enabled} center={r.bounds.center} size={r.bounds.size} mat={r.sharedMaterial?.name} q={r.sharedMaterial?.renderQueue}");
                }
                if (kind == "luta")
                {
                    // entra no anel: a luta começa e o portão sobe; espera f[6] s e fotografa
                    var at = game.LevelRoot.GetComponentInChildren<Arena>().transform;
                    game.Player.Teleport(at.TransformPoint(new Vector3(0f, 0.2f, 2f)), 0f);
                    yield return new WaitForSeconds(f[6]);
                }
                else
                {
                    game.Player.Teleport(eye + Vector3.down * 40f, 0f);
                    yield return new WaitForSeconds(0.3f);
                }
                var cam = game.Camera.Camera;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                Hud109Tela.Capture(cam, Path.Combine(dir, $"{tag}-{n++:00}-{level}.ppm"));
                Object.Destroy(app.gameObject);
                yield return null;
                yield return null;
            }
        }

        // ---------- varredura ----------

        private static void Scan(GameObject root, string level, Dictionary<string, Hit> found)
        {
            var renderers = new List<MeshRenderer>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
                if (r.enabled && r.sharedMaterial != null && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null && r.sharedMaterial.renderQueue < 3000) renderers.Add(r);
            Slivers(renderers, level, found);
            var tris = new List<Tri>(4096);
            for (var o = 0; o < renderers.Count; o++) Collect(renderers[o], o, tris);
            // bucket por normal quantizada + plano quantizado
            var buckets = new Dictionary<long, List<int>>();
            for (var i = 0; i < tris.Count; i++)
            {
                var t = tris[i];
                var key = Key(t.n, t.d, 0, 0, 0, 0);
                if (!buckets.TryGetValue(key, out var l)) buckets[key] = l = new List<int>();
                l.Add(i);
            }
            var pairArea = new Dictionary<long, float>();
            var pairExact = new Dictionary<long, float>();
            var pairNear = new Dictionary<long, float>();
            var pairNormal = new Dictionary<long, Vector3>();
            var pairWhere = new Dictionary<long, Vector3>();
            var pairD = new Dictionary<long, float>();
            foreach (var kv in buckets)
            {
                // vizinhos: o mesmo balde e os de plano/normal ao lado (por simplicidade compara contra todos os vizinhos de d)
                var list = kv.Value;
                var neighbours = new List<List<int>> { list };
                var first = tris[list[0]];
                for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                for (var dz = -1; dz <= 1; dz++)
                for (var dd = -1; dd <= 1; dd++)
                {
                    if (dx == 0 && dy == 0 && dz == 0 && dd == 0) continue;
                    if (buckets.TryGetValue(Key(first.n, first.d, dx, dy, dz, dd), out var other) && Key(first.n, first.d, dx, dy, dz, dd) > kv.Key) neighbours.Add(other);
                }
                foreach (var other in neighbours)
                {
                    var same = ReferenceEquals(other, list);
                    for (var i = 0; i < list.Count; i++)
                    {
                        var a = tris[list[i]];
                        for (var j = same ? i + 1 : 0; j < other.Count; j++)
                        {
                            var b = tris[other[j]];
                            if (a.owner == b.owner) continue;
                            if (Vector3.Dot(a.n, b.n) < NormalCos) continue;
                            if (Mathf.Abs(Vector3.Dot(b.a, a.n) - a.d) > PlaneEpsM || Mathf.Abs(Vector3.Dot(b.b, a.n) - a.d) > PlaneEpsM || Mathf.Abs(Vector3.Dot(b.c, a.n) - a.d) > PlaneEpsM) continue;
                            if (!a.box.Intersects(b.box)) continue;
                            var area = Overlap(a, b, out var where);
                            if (area <= 0f) continue;
                            var dist = Mathf.Max(Mathf.Abs(Vector3.Dot(b.a, a.n) - a.d), Mathf.Abs(Vector3.Dot(b.b, a.n) - a.d), Mathf.Abs(Vector3.Dot(b.c, a.n) - a.d));
                            var lo = Mathf.Min(a.owner, b.owner); var hi = Mathf.Max(a.owner, b.owner);
                            var pk = (long)lo * 1000000L + hi;
                            pairArea.TryGetValue(pk, out var s);
                            pairArea[pk] = s + area;
                            if (dist <= ExactM) { var firstEx = !pairExact.ContainsKey(pk); pairExact.TryGetValue(pk, out var s0); pairExact[pk] = s0 + area; if (firstEx) { pairNormal[pk] = a.n; pairWhere[pk] = where; pairD[pk] = a.d; } }
                            if (dist <= NearM) { pairNear.TryGetValue(pk, out var s1); pairNear[pk] = s1 + area; }
                            if (!pairNormal.ContainsKey(pk)) { pairNormal[pk] = a.n; pairWhere[pk] = where; pairD[pk] = a.d; }
                        }
                    }
                }
            }
            foreach (var kv in pairArea)
            {
                if (kv.Value < MinAreaM2) continue;
                pairExact.TryGetValue(kv.Key, out var exact);
                pairNear.TryGetValue(kv.Key, out var near);
                var cls = pairNormal[kv.Key].y < -0.7f ? "baixo" : SameLook(renderers[(int)(kv.Key / 1000000L)], renderers[(int)(kv.Key % 1000000L)]) ? "igual" : exact >= MinAreaM2 ? "exato" : near >= MinAreaM2 ? "perto" : "rente";
                var ra = renderers[(int)(kv.Key / 1000000L)]; var rb = renderers[(int)(kv.Key % 1000000L)];
                string na = Label(ra), nb = Label(rb);
                if (string.CompareOrdinal(na, nb) > 0) { var tmp = na; na = nb; nb = tmp; }
                var mech = Mechanic(ra) + (Mechanic(rb) != Mechanic(ra) ? "+" + Mechanic(rb) : "");
                var key = "[" + cls + "] " + na + " | " + nb;
                if (!found.TryGetValue(key, out var h)) found[key] = h = new Hit { key = key, cls = cls, a = na, b = nb, mech = mech, level = level, where = pairWhere[kv.Key], normal = pairNormal[kv.Key], ex = $"plano d={pairD[kv.Key]:0.000} ex={Describe(ra)}  <>  {Describe(rb)}" };
                h.count++;
                h.area += kv.Value;
            }
        }

        // Cor média (material x cores de vértice): faces coplanares da mesma cor e do mesmo shader não se distinguem.
        private static Color Look(MeshRenderer r)
        {
            var m = r.sharedMaterial;
            var c = m.HasProperty("_Color") ? m.color : Color.white;
            if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null && mf.sharedMesh.isReadable)
            {
                var cs = mf.sharedMesh.colors;
                if (cs.Length > 0) { Vector4 sum = Vector4.zero; foreach (var k in cs) sum += (Vector4)k; sum /= cs.Length; c *= new Color(sum.x, sum.y, sum.z, 1f); }
            }
            return c;
        }

        private static bool SameLook(MeshRenderer a, MeshRenderer b)
        {
            if (a.sharedMaterial.shader != b.sharedMaterial.shader) return false;
            var x = Look(a); var y = Look(b);
            return Mathf.Abs(x.r - y.r) + Mathf.Abs(x.g - y.g) + Mathf.Abs(x.b - y.b) < 0.05f;
        }

        // Lasca (como o portão): peça que só põe a ponta para fora do terreno: o topo dela fica de 2 mm a 6 cm acima do chão
        // (raio no colisor "Tops") e o corpo desce mais de 5 cm para dentro dele. É o que o relevo corta e faz piscar.
        private static void Slivers(List<MeshRenderer> renderers, string level, Dictionary<string, Hit> found)
        {
            Physics.SyncTransforms();
            foreach (var r in renderers)
            {
                if (r.name == "Tops" || r.name == "Sides" || r.name == "Water" || r.name.EndsWith("Detail")) continue;
                var b = r.bounds;
                if (b.size.x * b.size.z < 0.05f) continue;
                var ground = float.NaN;
                foreach (var h in Physics.RaycastAll(new Vector3(b.center.x, b.max.y + 0.07f, b.center.z), Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore))
                    if (h.collider.name == "Tops") { ground = h.point.y; break; }
                if (float.IsNaN(ground)) continue;
                var above = b.max.y - ground;
                if (above < 0.002f || above > 0.06f || b.min.y > ground - 0.05f) continue;
                var cl = above <= 0.025f ? "lasca" : "quase"; var na = Label(r); var key = "[" + cl + "] " + na;
                if (!found.TryGetValue(key, out var hh)) found[key] = hh = new Hit { key = key, cls = cl, a = na, b = "-", mech = Mechanic(r), level = level, where = b.center, normal = Vector3.up, ex = Describe(r) };
                hh.count++; hh.area += b.size.x * b.size.z;
            }
        }

        private static long Key(Vector3 n, float d, int dx, int dy, int dz, int dd)
        {
            long qx = Mathf.RoundToInt(n.x * 40f) + dx + 100, qy = Mathf.RoundToInt(n.y * 40f) + dy + 100, qz = Mathf.RoundToInt(n.z * 40f) + dz + 100;
            long qd = Mathf.RoundToInt(d / 0.08f) + dd + 100000;
            return ((qx * 256 + qy) * 256 + qz) * 4000000L + qd;
        }

        private static void Collect(MeshRenderer r, int owner, List<Tri> into)
        {
            if (!r.TryGetComponent<MeshFilter>(out var mf)) return;
            var mesh = mf.sharedMesh;
            if (mesh == null || !mesh.isReadable) return;
            var m = r.transform.localToWorldMatrix;
            var verts = mesh.vertices;
            for (var sub = 0; sub < mesh.subMeshCount; sub++)
            {
                if (mesh.GetTopology(sub) != MeshTopology.Triangles) continue;
                var idx = mesh.GetTriangles(sub);
                for (var i = 0; i + 2 < idx.Length; i += 3)
                {
                    var a = m.MultiplyPoint3x4(verts[idx[i]]);
                    var b = m.MultiplyPoint3x4(verts[idx[i + 1]]);
                    var c = m.MultiplyPoint3x4(verts[idx[i + 2]]);
                    var cross = Vector3.Cross(b - a, c - a);
                    var area = cross.magnitude * 0.5f;
                    if (area < MinTriM2) continue;
                    var n = cross.normalized;
                    var box = new Bounds(a, Vector3.zero); box.Encapsulate(b); box.Encapsulate(c); box.Expand(PlaneEpsM * 2f);
                    into.Add(new Tri { a = a, b = b, c = c, n = n, d = Vector3.Dot(n, a), area = area, box = box, owner = owner });
                }
            }
        }

        // Área da sobreposição de dois triângulos coplanares (recorte de polígono convexo no plano).
        private static float Overlap(Tri a, Tri b, out Vector3 where)
        {
            var n = a.n;
            var u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var v = Vector3.Cross(n, u);
            var pa = new List<Vector2> { P(a.a, u, v), P(a.b, u, v), P(a.c, u, v) };
            var pb = new List<Vector2> { P(b.a, u, v), P(b.b, u, v), P(b.c, u, v) };
            if (Signed(pa) < 0f) pa.Reverse();
            if (Signed(pb) < 0f) pb.Reverse();
            var poly = pa;
            for (var i = 0; i < pb.Count && poly.Count > 0; i++)
            {
                var e0 = pb[i]; var e1 = pb[(i + 1) % pb.Count];
                var input = poly; poly = new List<Vector2>();
                for (var k = 0; k < input.Count; k++)
                {
                    var cur = input[k]; var prev = input[(k + input.Count - 1) % input.Count];
                    var curIn = Side(e0, e1, cur) >= 0f; var prevIn = Side(e0, e1, prev) >= 0f;
                    if (curIn != prevIn) poly.Add(Cross(prev, cur, e0, e1));
                    if (curIn) poly.Add(cur);
                }
            }
            where = (a.a + a.b + a.c) / 3f;
            return poly.Count < 3 ? 0f : Mathf.Abs(Signed(poly));
        }

        private static Vector2 P(Vector3 p, Vector3 u, Vector3 v) => new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v));
        private static float Side(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
        private static float Signed(List<Vector2> p)
        {
            var s = 0f;
            for (var i = 0; i < p.Count; i++) { var q = p[(i + 1) % p.Count]; s += p[i].x * q.y - q.x * p[i].y; }
            return s * 0.5f;
        }
        private static Vector2 Cross(Vector2 p1, Vector2 p2, Vector2 e0, Vector2 e1)
        {
            var d1 = p2 - p1; var d2 = e1 - e0;
            var den = d1.x * d2.y - d1.y * d2.x;
            if (Mathf.Abs(den) < 1e-9f) return p1;
            var t = ((e0.x - p1.x) * d2.y - (e0.y - p1.y) * d2.x) / den;
            return p1 + d1 * t;
        }

        private static string Describe(Renderer r)
        {
            var b = r.bounds;
            var path = r.name;
            var t = r.transform.parent;
            for (var i = 0; i < 3 && t != null; i++, t = t.parent) path = t.name + "/" + path;
            return $"{path} c=({b.center.x:0.00},{b.center.y:0.00},{b.center.z:0.00}) s=({b.size.x:0.00},{b.size.y:0.00},{b.size.z:0.00})";
        }

        private static string Label(Renderer r)
        {
            var t = r.transform;
            var s = Clean(t.name);
            if (t.parent != null && t.parent.parent != null) s = Clean(t.parent.name) + "/" + s;
            return s;
        }

        private static string Clean(string s)
        {
            s = s.Replace("(Clone)", "");
            var sb = new StringBuilder();
            foreach (var ch in s) if (!char.IsDigit(ch) && ch != ' ' && ch != '(' && ch != ')') sb.Append(ch);
            return sb.ToString().Trim('_', '-');
        }

        private static string Mechanic(Renderer r)
        {
            var mb = r.GetComponentInParent<MechanicBehaviour>();
            return mb != null ? mb.GetType().Name : "-";
        }
    }
}
