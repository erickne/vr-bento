using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Bento.Core;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// Varredura de sobreposição de uma fase montada (cartão 91): roda o próprio Update de cada peça por um ciclo inteiro
    /// de tempo de jogo (passos de StepS dentro de um quadro) e mede, a cada SampleEvery passos, quanto o volume sólido
    /// (colisores) e o desenhado (vértices da malha) entram no chão, no cenário, na borda ou em outra peça.
    /// </summary>
    public sealed class SobreposicaoSweep
    {
        /// <summary>Uma entrada: o pior encontro de uma peça com um alvo.</summary>
        public sealed class Hit
        {
            public int Piece;
            public string Kind;
            public string Target;      // "chão", "cenário", "borda" ou o tipo da outra peça
            public string TargetName;
            public string Part;
            public float Depth;
            public float AtS;          // s de jogo da pior medida
            public Vector3 Where;
            public bool Moving;        // a peça se mexeu durante a varredura
            public bool Static;        // já estava assim no começo
            public bool Ai;            // a peça anda por IA (fica de fora)
            public bool TargetAi;      // o alvo é uma peça que anda por IA
            public override string ToString() =>
                $"{Kind}#{Piece}{(Moving ? "" : "(parada)")} entra {Depth:F2} m em {Target} ({TargetName}) pela parte {Part} aos {AtS:F1} s em {Where:F1}";
        }

        /// <summary>Uma peça nascida pelo registro.</summary>
        public sealed class Piece
        {
            public int Id;
            public string Kind;
            public GameObject Root;
            public bool Moved;
            public bool Ai;
            public int Errors;
            public override string ToString() => $"{Kind}#{Id}";
        }

        private sealed class Part
        {
            public Piece Piece;
            public Transform T;
            public Collider Col;
            public MeshFilter Mesh;
            public Renderer Rend;
            public Vector3 P0;
            public Quaternion R0;
            public bool Moved;
        }

        public readonly List<Piece> Pieces = new List<Piece>();
        public readonly List<Hit> Hits = new List<Hit>();
        /// <summary>Tampos coplanares com o chão (z-fighting).</summary>
        public readonly List<string> Coplanar = new List<string>();
        /// <summary>Erros dos Update das peças durante a simulação (tipo: mensagem).</summary>
        public readonly Dictionary<string, string> Errors = new Dictionary<string, string>();

        private readonly LevelInstance _level;
        private readonly LevelDef _def;
        private readonly Dictionary<GameObject, string> _kinds;
        private readonly List<Part> _parts = new List<Part>();
        private readonly HashSet<Component> _known = new HashSet<Component>();
        private readonly Dictionary<Collider, (string cat, Piece piece)> _cats = new Dictionary<Collider, (string, Piece)>();
        private readonly Dictionary<(Part, string, string), Hit> _worst = new Dictionary<(Part, string, string), Hit>();
        private readonly List<(Piece piece, MonoBehaviour mb, Action fixedU, Action u, Action late)> _ticks =
            new List<(Piece, MonoBehaviour, Action, Action, Action)>();
        private readonly HashSet<MonoBehaviour> _ticked = new HashSet<MonoBehaviour>();
        private readonly Collider[] _overlap = new Collider[256];
        private static readonly Dictionary<Mesh, Vector3[]> Vertices = new Dictionary<Mesh, Vector3[]>();
        private static readonly Dictionary<Type, (MethodInfo f, MethodInfo u, MethodInfo l)> Methods =
            new Dictionary<Type, (MethodInfo, MethodInfo, MethodInfo)>();
        private float _now;

        public SobreposicaoSweep(LevelInstance level, Dictionary<GameObject, string> kinds)
        {
            _level = level;
            _def = level.Def;
            _kinds = kinds;
            var id = 0;
            foreach (var go in level.Spawned)
                if (go != null)
                    Pieces.Add(new Piece { Id = id++, Kind = kinds.TryGetValue(go, out var k) ? k : go.name, Root = go, Ai = SobreposicaoRegras.IsAi(go) });
        }

        /// <summary>Simula CycleS segundos e junta os encontros.</summary>
        public void Run()
        {
            Refresh();
            Sample(true);
            CheckCoplanar();
            var steps = Mathf.CeilToInt(SobreposicaoRegras.CycleS / SobreposicaoRegras.StepS);
            for (var s = 1; s <= steps; s++)
            {
                _now = s * SobreposicaoRegras.StepS;
                if (s % 50 == 0) Refresh();
                Physics.Simulate(SobreposicaoRegras.StepS);
                Tick(0); Tick(1); Tick(2);
                Physics.SyncTransforms();
                if (s % SobreposicaoRegras.SampleEvery == 0) Sample(false);
            }
            foreach (var p in _parts) if (p.Moved) p.Piece.Moved = true;
            // Um encontro por peça, alvo e "parte que mexe ou parada": o pior de cada.
            var merged = new Dictionary<(int, string, string, bool), Hit>();
            foreach (var kv in _worst)
            {
                var h = kv.Value;
                h.Moving = kv.Key.Item1.Moved;
                h.Ai = Pieces[h.Piece].Ai;
                var key = (h.Piece, h.Target, kv.Key.Item3, h.Moving);
                if (merged.TryGetValue(key, out var old))
                {
                    old.Static |= h.Static; old.TargetAi |= h.TargetAi;
                    if (h.Depth <= old.Depth) continue;
                    h.Static = old.Static; h.TargetAi = old.TargetAi;
                }
                merged[key] = h;
            }
            Hits.AddRange(merged.Values);
        }

        // Peças, partes, categorias dos colisores e Update a rodar (o nível cria coisas no caminho).
        private void Refresh()
        {
            foreach (var piece in Pieces)
            {
                if (piece.Root == null) continue;
                foreach (var c in piece.Root.GetComponentsInChildren<Collider>(true))
                {
                    _cats[c] = ("peça", piece);
                    if (_known.Add(c)) _parts.Add(NewPart(piece, c.transform, c, null));
                }
                foreach (var f in piece.Root.GetComponentsInChildren<MeshFilter>(true))
                    if (_known.Add(f)) _parts.Add(NewPart(piece, f.transform, null, f));
                foreach (var mb in piece.Root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || !_ticked.Add(mb)) continue;
                    var m = MethodsOf(mb.GetType());
                    _ticks.Add((piece, mb, Bind(mb, m.f), Bind(mb, m.u), Bind(mb, m.l)));
                }
            }
            foreach (var c in _level.Root.GetComponentsInChildren<Collider>(true))
            {
                if (_cats.ContainsKey(c)) continue;
                _cats[c] = (CategoryOf(c.transform), null);
            }
        }

        private string CategoryOf(Transform t)
        {
            for (; t != null && t != _level.Root; t = t.parent)
            {
                if (t.parent != _level.Root) continue;
                if (t.name == "Tops" || t.name == "Sides") return "chão";
                if (t.name == "Scenery") return "cenário";
                if (t.name.StartsWith("Border")) return "borda";
                return "outro:" + t.name;
            }
            return "outro";
        }

        private static Part NewPart(Piece piece, Transform t, Collider c, MeshFilter f) =>
            new Part { Piece = piece, T = t, Col = c, Mesh = f, Rend = f != null ? f.GetComponent<Renderer>() : null, P0 = t.position, R0 = t.rotation };

        private static (MethodInfo f, MethodInfo u, MethodInfo l) MethodsOf(Type type)
        {
            if (Methods.TryGetValue(type, out var m)) return m;
            MethodInfo Find(string name)
            {
                for (var t = type; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                {
                    var mi = t.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                        null, Type.EmptyTypes, null);
                    if (mi != null) return mi;
                }
                return null;
            }
            return Methods[type] = (Find("FixedUpdate"), Find("Update"), Find("LateUpdate"));
        }

        private static Action Bind(MonoBehaviour mb, MethodInfo mi) =>
            mi == null ? null : (Action)Delegate.CreateDelegate(typeof(Action), mb, mi, false);

        private void Tick(int which)
        {
            for (var i = 0; i < _ticks.Count; i++)
            {
                var (piece, mb, f, u, l) = _ticks[i];
                var a = which == 0 ? f : which == 1 ? u : l;
                if (a == null || mb == null || !mb.isActiveAndEnabled) continue;
                try { a(); }
                catch (Exception e)
                {
                    piece.Errors++;
                    if (!Errors.ContainsKey(piece.Kind)) Errors[piece.Kind] = mb.GetType().Name + ": " + e.GetType().Name + " " + e.Message;
                    _ticks[i] = (piece, mb, which == 0 ? null : f, which == 1 ? null : u, which == 2 ? null : l);
                }
            }
        }

        private void Sample(bool first)
        {
            foreach (var p in _parts)
            {
                if (p.T == null || !p.T.gameObject.activeInHierarchy) continue;
                var moved = (p.T.position - p.P0).sqrMagnitude > 1e-4f || Quaternion.Angle(p.T.rotation, p.R0) > 0.5f;
                if (moved) p.Moved = true;
                if (!first && !moved) continue;
                if (p.Mesh != null) CheckVertices(p, first);
                if (p.Col != null) CheckCollider(p, first);
            }
        }

        private Hit Record(Part p, string target, string targetName, float depth, Vector3 where, bool first)
        {
            if (depth <= 0.001f) return null;
            if (SobreposicaoRegras.ExemptNow(p.Piece.Root, target)) return null;
            var key = (p, target, target == "chão" || target == "borda" ? target : targetName);
            if (!_worst.TryGetValue(key, out var h))
                _worst[key] = h = new Hit { Piece = p.Piece.Id, Kind = p.Piece.Kind, Target = target, TargetName = targetName, Depth = -1f };
            if (first && depth > SobreposicaoRegras.ToleranceM) h.Static = true;
            if (depth <= h.Depth) return h;
            h.Depth = depth; h.AtS = _now; h.Where = where; h.Part = p.T.name;
            return h;
        }

        // Volume desenhado contra o chão (colunas do mapa de alturas) e contra a beira do mapa, vértice por vértice.
        private void CheckVertices(Part p, bool first)
        {
            if (p.Rend == null || !p.Rend.enabled) return;
            var mesh = p.Mesh.sharedMesh;
            if (mesh == null) return;
            if (!Vertices.TryGetValue(mesh, out var verts))
            {
                verts = mesh.isReadable ? mesh.vertices : Corners(mesh.bounds);
                if (verts.Length > 4000) verts = verts.Where((v, i) => i % (verts.Length / 2000) == 0).ToArray();
                Vertices[mesh] = verts;
            }
            var m = _level.Root.worldToLocalMatrix * p.T.localToWorldMatrix;
            var worst = 0f; var at = Vector3.zero; var cell = "";
            var outside = 0f; var outAt = Vector3.zero;
            var halfX = _def.Columns * _def.cell * 0.5f; var halfZ = _def.Rows * _def.cell * 0.5f;
            foreach (var v0 in verts)
            {
                var v = m.MultiplyPoint3x4(v0);
                var o = Mathf.Max(Mathf.Abs(v.x) - halfX, Mathf.Abs(v.z) - halfZ);
                if (o > outside) { outside = o; outAt = v; }
                var d = TerrainDepth(v, out var r, out var c);
                if (d > worst) { worst = d; at = v; cell = $"célula {r},{c}"; }
            }
            if (worst > 0f) Record(p, "chão", cell, worst, _level.Root.TransformPoint(at), first);
            if (outside > 0f) Record(p, "borda", "fora do mapa", outside, _level.Root.TransformPoint(outAt), first);
        }

        private static Vector3[] Corners(Bounds b)
        {
            var list = new Vector3[8];
            for (var i = 0; i < 8; i++)
                list[i] = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            return list;
        }

        /// <summary>Quanto o ponto (espaço do nível) está dentro da coluna de chão onde cai: o menor caminho para sair dela.</summary>
        public float TerrainDepth(Vector3 v, out int row, out int column)
        {
            column = Mathf.RoundToInt(v.x / _def.cell + (_def.Columns - 1) * 0.5f);
            row = Mathf.RoundToInt((_def.Rows - 1) * 0.5f - v.z / _def.cell);
            if (_def.HeightAt(row, column) < 0) return 0f;
            var top = TerrainMesher.TopY(_def, row, column);
            if (v.y >= top || v.y <= TerrainMesher.BottomY) return 0f;
            var depth = top - v.y;
            var center = _def.CellCenter(row, column);
            var half = _def.cell * 0.5f;
            float Side(int r, int c) => TerrainMesher.TopY(_def, r, c);
            if (Side(row, column - 1) <= v.y) depth = Mathf.Min(depth, v.x - (center.x - half));
            if (Side(row, column + 1) <= v.y) depth = Mathf.Min(depth, center.x + half - v.x);
            if (Side(row - 1, column) <= v.y) depth = Mathf.Min(depth, center.z + half - v.z);
            if (Side(row + 1, column) <= v.y) depth = Mathf.Min(depth, v.z - (center.z - half));
            return Mathf.Max(0f, depth);
        }

        // Volume sólido contra tudo o que tem colisor: chão, cenário, borda e as outras peças.
        private void CheckCollider(Part p, bool first)
        {
            var a = p.Col;
            if (!a.enabled || a.isTrigger) return;
            if (a is MeshCollider ma && !ma.convex) return; // malha côncava contra malha: fica com a medida dos vértices
            var b = a.bounds;
            var n = Physics.OverlapBoxNonAlloc(b.center, b.extents + Vector3.one * 0.01f, _overlap, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++)
            {
                var o = _overlap[i];
                if (o == a || !_cats.TryGetValue(o, out var cat)) continue;
                if (cat.piece == p.Piece) continue;
                if (cat.cat.StartsWith("outro")) continue;
                if (!Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, o, o.transform.position, o.transform.rotation, out _, out var d))
                    continue;
                var target = cat.piece != null ? cat.piece.Kind : cat.cat;
                var name = cat.piece != null ? cat.piece.ToString() : o.name;
                var hit = Record(p, target, cat.piece != null ? name : cat.cat == "chão" ? "malha do chão" : name, d, a.bounds.center, first);
                if (hit != null && cat.piece != null && cat.piece.Ai) hit.TargetAi = true;
            }
        }

        // Tampo em pé rente ao topo do chão: os dois brigam pelo mesmo pixel.
        private void CheckCoplanar()
        {
            foreach (var p in _parts)
            {
                if (p.Mesh == null || p.Rend == null || !p.Rend.enabled || p.Mesh.sharedMesh == null) continue;
                if (Vector3.Dot(p.T.up, Vector3.up) < 0.999f) continue;
                var mesh = p.Mesh.sharedMesh;
                var b = mesh.bounds;
                var s = Vector3.Scale(b.size, p.T.lossyScale);
                if (Mathf.Min(Mathf.Abs(s.x), Mathf.Abs(s.z)) < SobreposicaoRegras.CoplanarMinSizeM) continue;
                var top = _level.Root.InverseTransformPoint(p.T.TransformPoint(new Vector3(b.center.x, b.max.y, b.center.z)));
                var c = Mathf.RoundToInt(top.x / _def.cell + (_def.Columns - 1) * 0.5f);
                var r = Mathf.RoundToInt((_def.Rows - 1) * 0.5f - top.z / _def.cell);
                if (_def.HeightAt(r, c) < 0 || _def.IsWater(r, c)) continue;
                var ground = TerrainMesher.TopY(_def, r, c);
                if (Mathf.Abs(top.y - ground) < SobreposicaoRegras.CoplanarM)
                    Coplanar.Add($"{p.Piece}: tampo de {p.T.name} ({s.x:F1}x{s.z:F1} m) a {top.y - ground:+0.000;-0.000} m do chão na célula {r},{c}");
            }
        }
    }
}
