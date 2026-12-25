using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Malha com volume de um modelo orgânico do cenário (cartão 98): subdivisão que arredonda a silhueta, copa com
    /// gomos, e a cor dos vértices com o lado de baixo e o fundo entre os gomos mais escuros. Em cache por origem.
    /// </summary>
    public static class ObjetosMesh
    {
        /// <summary>Malha com mais triângulos que isto já é redonda o bastante: fica como está.</summary>
        public const int MaxSourceTriangles = 420;
        private const float FootFraction = 0.03f;   // fração da altura, a partir da base, que não sai do lugar (pedra, toco)
        private const float LeafBump = 0.05f;       // fração do tamanho da malha que os gomos da copa sobem ou descem
        private const float LeafLumps = 3.2f;       // gomos ao longo do tamanho da malha
        private const float UnderLeaf = 0.86f;      // cor do lado de baixo da copa (1 = sem escurecer; o shader escurece o resto)
        private const float UnderOther = 0.84f;     // cor do lado de baixo de tronco e pedra
        private const float ValleyShade = 0.80f;    // cor no fundo entre dois gomos
        private const float FlatFraction = 0.25f;   // altura menor que isto vezes a largura = peça chata (sem degradê)

        private static readonly Dictionary<(Mesh, int, bool), Mesh> Done = new Dictionary<(Mesh, int, bool), Mesh>();

        private struct Edge { public int A, B, C0, C1, Count, Mid; }

        /// <summary>
        /// A malha com volume de source; leafMask tem um bit ligado por sub-malha de folha. Com folha, só a copa é
        /// subdividida (o tronco fica); sem folha (pedra, toco), a malha inteira. Uma volta, ou duas com fine.
        /// Devolve source se ela não dá para ler, é grande demais ou não tem triângulos.
        /// </summary>
        public static Mesh Volume(Mesh source, int leafMask, bool fine = false)
        {
            if (source == null || !source.isReadable) return source;
            var key = (source, leafMask, fine);
            if (Done.TryGetValue(key, out var done) && done != null) return done;
            var made = Build(source, leafMask, key.Item3);
            Done[key] = made;
            return made;
        }

        private static int Triangles(Mesh mesh)
        {
            var n = 0L;
            for (var s = 0; s < mesh.subMeshCount; s++) n += mesh.GetIndexCount(s) / 3;
            return (int)n;
        }

        private static Mesh Build(Mesh source, int leafMask, bool fine)
        {
            var total = Triangles(source);
            if (total == 0 || total > MaxSourceTriangles) return source;
            var verts = source.vertices;
            var old = source.colors32;
            var hasColors = old.Length == verts.Length;

            // Solda os vértices no mesmo lugar: as quinas vivas do modelo viram uma superfície só.
            var weld = new Dictionary<Vector3Int, int>();
            var map = new int[verts.Length];
            var points = new List<Vector3>();
            var tint = new List<Vector3>();
            var uses = new List<int>();
            var size = Mathf.Max(source.bounds.size.x, source.bounds.size.y, source.bounds.size.z, 1e-5f);
            var grid = 2000f / size;
            for (var i = 0; i < verts.Length; i++)
            {
                var k = new Vector3Int(Mathf.RoundToInt(verts[i].x * grid), Mathf.RoundToInt(verts[i].y * grid), Mathf.RoundToInt(verts[i].z * grid));
                if (!weld.TryGetValue(k, out var id))
                {
                    id = points.Count;
                    weld[k] = id;
                    points.Add(verts[i]); tint.Add(Vector3.zero); uses.Add(0);
                }
                map[i] = id;
                var c = hasColors ? old[i] : new Color32(255, 255, 255, 255);
                tint[id] += new Vector3(c.r, c.g, c.b);
                uses[id]++;
            }
            for (var i = 0; i < points.Count; i++) tint[i] /= Mathf.Max(1, uses[i]);

            var subs = new List<int>[source.subMeshCount];
            var leaf = new List<bool>();
            var other = new List<bool>();
            for (var i = 0; i < points.Count; i++) { leaf.Add(false); other.Add(false); }
            for (var s = 0; s < subs.Length; s++)
            {
                subs[s] = new List<int>();
                var isLeaf = s < 31 && (leafMask & (1 << s)) != 0;
                var tris = source.GetTriangles(s);
                for (var i = 0; i + 2 < tris.Length; i += 3)
                {
                    int a = map[tris[i]], b = map[tris[i + 1]], c = map[tris[i + 2]];
                    if (a == b || b == c || a == c) continue;
                    subs[s].Add(a); subs[s].Add(b); subs[s].Add(c);
                    if (isLeaf) { leaf[a] = leaf[b] = leaf[c] = true; }
                    else { other[a] = other[b] = other[c] = true; }
                }
            }
            // Com folha, só as sub-malhas de folha são subdivididas (uma ou duas voltas); sem folha, tudo, uma volta.
            // Na divisa entre copa e tronco a aresta fica reta e os vértices dela não saem do lugar: não abre fresta.
            var hasLeaf = leafMask != 0;
            var rounds = new int[subs.Length];
            var most = 0;
            for (var s = 0; s < subs.Length; s++)
            {
                var isLeaf = s < 31 && (leafMask & (1 << s)) != 0;
                rounds[s] = subs[s].Count == 0 ? 0 : !hasLeaf || isLeaf ? (fine ? 2 : 1) : 0;
                most = Mathf.Max(most, rounds[s]);
            }
            if (most == 0) return source;
            var before = Box(points, leaf, hasLeaf);
            // Pedra e toco: o pé não sai do chão.
            var floorY = hasLeaf ? float.NegativeInfinity : before.min.y + before.size.y * FootFraction;
            for (var round = 0; round < most; round++)
                Subdivide(points, tint, leaf, other, rounds, subs, round, floorY);

            // A subdivisão encolhe um pouco: a copa volta para a caixa de antes. Pedra e toco não: esticados, sairiam
            // do colisor (a pedra alta ficava gorda no meio); a subdivisão sozinha nunca sai da malha de antes.
            var after = Box(points, leaf, hasLeaf);
            for (var i = 0; i < points.Count; i++)
            {
                if (!hasLeaf || !leaf[i]) continue;
                var p = points[i];
                for (var axis = 0; axis < 3; axis++)
                    if (after.size[axis] > 1e-5f)
                        p[axis] = before.min[axis] + (p[axis] - after.min[axis]) / after.size[axis] * before.size[axis];
                points[i] = p;
            }

            // Gomos na copa: só os vértices que são folha e não tocam tronco.
            var normals = Normals(points, subs);
            var lump = new float[points.Count];
            for (var i = 0; i < points.Count; i++)
            {
                lump[i] = 0.5f;
                if (!leaf[i] || other[i]) continue;
                lump[i] = Noise3(points[i] * (LeafLumps / size) + new Vector3(3.1f, 7.7f, 1.3f));
                points[i] += normals[i] * ((lump[i] - 0.5f) * 2f * LeafBump * size);
            }
            if (hasLeaf) normals = Normals(points, subs);

            var whole = source.bounds;
            var flat = whole.size.y < FlatFraction * Mathf.Max(whole.size.x, whole.size.z);
            var colors = new Color32[points.Count];
            for (var i = 0; i < points.Count; i++)
            {
                var isLeaf = leaf[i] && !other[i];
                var shade = isLeaf
                    ? Mathf.Lerp(UnderLeaf, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.7f, 0.6f, normals[i].y))) * Mathf.Lerp(ValleyShade, 1.04f, Mathf.Clamp01(lump[i] * 1.6f))
                    : Mathf.Lerp(UnderOther, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.8f, 0.2f, normals[i].y)));
                var alpha = flat ? 255f : 255f * Mathf.InverseLerp(whole.min.y, whole.max.y, points[i].y);
                colors[i] = new Color32((byte)Mathf.Clamp(tint[i].x * shade, 0f, 255f), (byte)Mathf.Clamp(tint[i].y * shade, 0f, 255f),
                    (byte)Mathf.Clamp(tint[i].z * shade, 0f, 255f), (byte)Mathf.Clamp(alpha, 0f, 255f));
            }

            var mesh = new Mesh { name = "volume_" + source.name, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.colors32 = colors;
            mesh.subMeshCount = subs.Length;
            for (var s = 0; s < subs.Length; s++) mesh.SetTriangles(subs[s], s, false);
            mesh.RecalculateBounds();
            ObjetosEstilo.Mark(mesh);
            return mesh;
        }

        // Caixa do que vai ser subdividido: as folhas (com a divisa) ou a malha inteira.
        private static Bounds Box(List<Vector3> points, List<bool> leaf, bool onlyLeaf)
        {
            var box = new Bounds();
            var any = false;
            for (var i = 0; i < points.Count; i++)
            {
                if (onlyLeaf && !leaf[i]) continue;
                if (any) box.Encapsulate(points[i]); else { box = new Bounds(points[i], Vector3.zero); any = true; }
            }
            return box;
        }

        // Uma volta da regra de Loop nos triângulos das sub-malhas que ainda têm voltas: o vértice antigo vai para a
        // média dos vizinhos, cada aresta ganha um vértice no meio; beirada aberta fica onde está.
        private static void Subdivide(List<Vector3> points, List<Vector3> tint, List<bool> leaf, List<bool> other,
            int[] rounds, List<int>[] subs, int round, float floorY)
        {
            var edges = new Dictionary<long, Edge>();
            void Touch(int a, int b, int c)
            {
                var k = a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a;
                edges.TryGetValue(k, out var e);
                if (e.Count == 0) { e.A = a; e.B = b; e.C0 = c; }
                else if (e.Count == 1) e.C1 = c;
                e.Count++;
                edges[k] = e;
            }
            for (var s = 0; s < subs.Length; s++)
            {
                if (rounds[s] <= round) continue;
                var list = subs[s];
                for (var i = 0; i < list.Count; i += 3)
                {
                    Touch(list[i], list[i + 1], list[i + 2]);
                    Touch(list[i + 1], list[i + 2], list[i]);
                    Touch(list[i + 2], list[i], list[i + 1]);
                }
            }

            var count = points.Count;
            var sum = new Vector3[count];
            var valence = new int[count];
            var pinned = new bool[count];
            foreach (var e in edges.Values)
            {
                sum[e.A] += points[e.B]; sum[e.B] += points[e.A];
                valence[e.A]++; valence[e.B]++;
                if (e.Count != 2) pinned[e.A] = pinned[e.B] = true;
            }
            var moved = new Vector3[count];
            for (var i = 0; i < count; i++)
            {
                var n = valence[i];
                if (pinned[i] || n < 3 || points[i].y <= floorY) { moved[i] = points[i]; continue; }
                var beta = n == 3 ? 3f / 16f : 3f / (8f * n);
                moved[i] = points[i] * (1f - n * beta) + sum[i] * beta;
            }
            var keys = new List<long>(edges.Keys);
            foreach (var k in keys)
            {
                var e = edges[k];
                e.Mid = points.Count;
                points.Add(e.Count == 2
                    ? (points[e.A] + points[e.B]) * 0.375f + (points[e.C0] + points[e.C1]) * 0.125f
                    : (points[e.A] + points[e.B]) * 0.5f);
                tint.Add((tint[e.A] + tint[e.B]) * 0.5f);
                leaf.Add(leaf[e.A] && leaf[e.B]);
                other.Add(other[e.A] || other[e.B]);
                edges[k] = e;
            }
            for (var i = 0; i < count; i++) points[i] = moved[i];
            int Mid(int a, int b) => edges[a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a].Mid;
            for (var s = 0; s < subs.Length; s++)
            {
                if (rounds[s] <= round) continue;
                var list = subs[s];
                var next = new List<int>(list.Count * 4);
                for (var i = 0; i < list.Count; i += 3)
                {
                    int a = list[i], b = list[i + 1], c = list[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.Add(a); next.Add(ab); next.Add(ca);
                    next.Add(ab); next.Add(b); next.Add(bc);
                    next.Add(ca); next.Add(bc); next.Add(c);
                    next.Add(ab); next.Add(bc); next.Add(ca);
                }
                subs[s] = next;
            }
        }

        // Normais lisas: soma das faces (pesada pela área) em cada vértice soldado.
        private static Vector3[] Normals(List<Vector3> points, List<int>[] subs)
        {
            var normals = new Vector3[points.Count];
            foreach (var list in subs)
                for (var i = 0; i < list.Count; i += 3)
                {
                    int a = list[i], b = list[i + 1], c = list[i + 2];
                    var n = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                    normals[a] += n; normals[b] += n; normals[c] += n;
                }
            // Divide na mão: Vector3.normalized zera vetor pequeno, e modelo miúdo tem face de área minúscula.
            for (var i = 0; i < normals.Length; i++)
            {
                var length = Mathf.Sqrt(normals[i].x * normals[i].x + normals[i].y * normals[i].y + normals[i].z * normals[i].z);
                normals[i] = length > 1e-18f ? normals[i] / length : Vector3.up;
            }
            return normals;
        }

        /// <summary>Ruído de valor em 3D, de 0 a 1, igual em toda execução.</summary>
        public static float Noise(Vector3 p) => Noise3(p);

        // Ruído de valor em 3D, de 0 a 1, igual em toda execução.
        private static float Noise3(Vector3 p)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float fx = p.x - x, fy = p.y - y, fz = p.z - z;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy); fz = fz * fz * (3f - 2f * fz);
            float a = Mathf.Lerp(Hash(x, y, z), Hash(x + 1, y, z), fx), b = Mathf.Lerp(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx);
            float c = Mathf.Lerp(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), d = Mathf.Lerp(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx);
            return Mathf.Lerp(Mathf.Lerp(a, b, fy), Mathf.Lerp(c, d, fy), fz);
        }

        private static float Hash(int x, int y, int z)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
