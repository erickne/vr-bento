using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Mechanics
{
    /// <summary>
    /// Todas as manchas de chão especial da fase (cartão 92), na raiz do nível. Junta as do mesmo tipo numa malha só
    /// (uma chamada de desenho por tipo), funde as que se encostam numa mancha única e responde, pelo mesmo contorno,
    /// se um ponto está em cima e de qual mancha ele é.
    /// </summary>
    public sealed class PatchField : MonoBehaviour
    {
        /// <summary>Quanto além da borda desenhada a mancha ainda vale, em metros (a beirada fina do sombreador).</summary>
        public const float ZoneSlackM = 0.05f;
        /// <summary>Lado do quadradinho da malha perto da borda, em metros.</summary>
        public const float FineStepM = 0.25f;
        /// <summary>Quadradinhos finos por bloco grosso (o miolo usa um bloco inteiro).</summary>
        public const int CoarseCells = 4;
        /// <summary>Altura da malha acima do chão, em metros (sem brigar com o chão).</summary>
        public const float LiftM = 0.02f;
        /// <summary>Manchas com alturas mais diferentes que isto não se fundem, em metros.</summary>
        public const float SameFloorM = 0.3f;
        /// <summary>Folga do miolo: bloco grosso só onde a beirada já ficou bem para trás, em metros.</summary>
        private const float DeepMarginM = 0.9f;
        /// <summary>A faixa só aparece onde há chão a no máximo isto da mancha, em metros (não flutua na beira do barranco).</summary>
        private const float GroundToleranceM = 0.12f;

        private readonly List<SurfacePatch> _patches = new List<SurfacePatch>();
        private readonly Dictionary<string, MeshFilter> _meshes = new Dictionary<string, MeshFilter>();
        private readonly RaycastHit[] _hits = new RaycastHit[6];
        private bool _dirty;

        /// <summary>Quantas manchas estão inscritas.</summary>
        public int Count => _patches.Count;

        /// <summary>O campo da raiz do nível (criado na primeira mancha).</summary>
        public static PatchField For(Transform levelRoot)
        {
            var field = levelRoot.GetComponent<PatchField>();
            return field != null ? field : levelRoot.gameObject.AddComponent<PatchField>();
        }

        /// <summary>Inscreve a mancha; a malha é refeita no fim do quadro.</summary>
        public void Add(SurfacePatch patch)
        {
            if (!_patches.Contains(patch)) _patches.Add(patch);
            _dirty = true;
        }

        /// <summary>Tira a mancha (destruída).</summary>
        public void Remove(SurfacePatch patch)
        {
            if (_patches.Remove(patch)) _dirty = true;
        }

        private void LateUpdate()
        {
            if (_dirty) Rebuild();
        }

        /// <summary>Distância com sinal do ponto do mundo às manchas do tipo da mancha dada (fundidas), em metros.</summary>
        public float Distance(SurfacePatch kindOf, Vector3 world)
        {
            var d = float.MaxValue;
            var type = kindOf.GetType();
            for (var i = 0; i < _patches.Count; i++)
            {
                var p = _patches[i];
                if (p == null || p.GetType() != type || Mathf.Abs(p.transform.position.y - kindOf.transform.position.y) > SameFloorM) continue;
                var own = p.OwnDistance(world);
                d = d == float.MaxValue ? own : PatchShape.Union(d, own);
            }
            return d;
        }

        /// <summary>A mancha do mesmo tipo mais "dentro" no ponto: só ela age ali (duas fundidas não afundam o boneco duas vezes).</summary>
        public SurfacePatch Owner(SurfacePatch kindOf, Vector3 world)
        {
            SurfacePatch best = null;
            var bestD = float.MaxValue;
            var type = kindOf.GetType();
            for (var i = 0; i < _patches.Count; i++)
            {
                var p = _patches[i];
                if (p == null || p.GetType() != type || Mathf.Abs(p.transform.position.y - kindOf.transform.position.y) > SameFloorM) continue;
                var own = p.OwnDistance(world);
                if (own < bestD) { bestD = own; best = p; }
            }
            return best;
        }

        /// <summary>Verdadeiro se o ponto está em cima das manchas deste tipo e pertence a esta mancha.</summary>
        public bool Covers(SurfacePatch patch, Vector3 world) =>
            Distance(patch, world) <= ZoneSlackM && Owner(patch, world) == patch;

        /// <summary>A malha do tipo (para os testes e a medida de custo); nula se não há mancha desse tipo.</summary>
        public Mesh MeshOf(string kind) => _meshes.TryGetValue(kind, out var f) && f != null ? f.sharedMesh : null;

        /// <summary>Refaz agora as malhas de todos os tipos.</summary>
        public void Rebuild()
        {
            _dirty = false;
            var kinds = new Dictionary<string, List<SurfacePatch>>();
            foreach (var p in _patches)
            {
                if (p == null || p.Look == null) continue;
                var k = p.GetType().Name;
                if (!kinds.TryGetValue(k, out var list)) kinds[k] = list = new List<SurfacePatch>();
                list.Add(p);
            }
            foreach (var pair in _meshes)
                if (pair.Value != null && !kinds.ContainsKey(pair.Key)) pair.Value.sharedMesh = null;
            foreach (var pair in kinds) Build(pair.Key, pair.Value);
        }

        private void Build(string kind, List<SurfacePatch> patches)
        {
            var look = patches[0].Look;
            var data = new Data();
            // Grupos de manchas que se encostam: cada grupo tem a sua grade; longe, nada de grade vazia no meio.
            var group = new int[patches.Count];
            for (var i = 0; i < group.Length; i++) group[i] = i;
            int Root(int i) { while (group[i] != i) i = group[i] = group[group[i]]; return i; }
            var reach = look.BandWidth + PatchShape.BlendM;
            for (var i = 0; i < patches.Count; i++)
                for (var j = i + 1; j < patches.Count; j++)
                {
                    var a = Rect(patches[i], reach); var b = Rect(patches[j], reach);
                    if (a.Overlaps(b) && Mathf.Abs(patches[i].transform.position.y - patches[j].transform.position.y) <= SameFloorM)
                        group[Root(i)] = Root(j);
                }
            for (var g = 0; g < patches.Count; g++)
            {
                if (Root(g) != g) continue;
                var members = new List<SurfacePatch>();
                for (var i = 0; i < patches.Count; i++) if (Root(i) == g) members.Add(patches[i]);
                Grid(members, look, data);
            }
            if (!_meshes.TryGetValue(kind, out var filter) || filter == null)
            {
                var go = new GameObject("Patches_" + kind, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(transform, false);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = look.Material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                filter = go.GetComponent<MeshFilter>();
                _meshes[kind] = filter;
            }
            filter.sharedMesh = data.ToMesh("Patches_" + kind);
        }

        // Retângulo no chão (x, z do mundo) que cobre a mancha girada, crescido de margin.
        private static Rect Rect(SurfacePatch p, float margin)
        {
            var t = p.transform;
            var half = p.Extent * 0.5f;
            var ax = t.right * half.x; var az = t.forward * half.y;
            var ex = Mathf.Abs(ax.x) + Mathf.Abs(az.x) + margin;
            var ez = Mathf.Abs(ax.z) + Mathf.Abs(az.z) + margin;
            return new Rect(t.position.x - ex, t.position.z - ez, ex * 2f, ez * 2f);
        }

        // Grade do grupo: blocos grossos no miolo, quadradinhos finos perto da borda, nada longe dela.
        private void Grid(List<SurfacePatch> members, PatchLook look, Data data)
        {
            var box = Rect(members[0], look.BandWidth + FineStepM);
            foreach (var p in members)
            {
                var r = Rect(p, look.BandWidth + FineStepM);
                box = UnityEngine.Rect.MinMaxRect(Mathf.Min(box.xMin, r.xMin), Mathf.Min(box.yMin, r.yMin), Mathf.Max(box.xMax, r.xMax), Mathf.Max(box.yMax, r.yMax));
            }
            var step = FineStepM;
            var blocksX = Mathf.CeilToInt(box.width / (step * CoarseCells));
            var blocksZ = Mathf.CeilToInt(box.height / (step * CoarseCells));
            int nx = blocksX * CoarseCells, nz = blocksZ * CoarseCells;
            var index = new int[(nx + 1) * (nz + 1)];
            for (var i = 0; i < index.Length; i++) index[i] = -1;
            var y0 = members[0].transform.position.y;
            var reference = members[0];

            int Vertex(int ix, int iz)
            {
                var k = iz * (nx + 1) + ix;
                if (index[k] >= 0) return index[k];
                var w = new Vector3(box.xMin + ix * step, y0, box.yMin + iz * step);
                var d = Distance(reference, w);
                var owner = Owner(reference, w);
                var oy = owner != null ? owner.transform.position.y : y0;
                var y = oy + LiftM + look.LipHeight * Bump(d, look.LipWidth);
                var ground = d < 0f ? 1f : Ground(new Vector3(w.x, oy, w.z));
                var c = owner != null ? owner.transform.position : w;
                var radius = owner != null ? Mathf.Min(owner.Extent.x, owner.Extent.y) * 0.5f : 1f;
                return index[k] = data.Add(new Vector3(w.x, y, w.z), new Vector2(d, ground), new Vector4(c.x, c.z, radius, 0f));
            }

            float Sample(float x, float z) => Distance(reference, new Vector3(x, y0, z));

            var blockSize = step * CoarseCells;
            var halfDiag = blockSize * 0.7072f;
            for (var bz = 0; bz < blocksZ; bz++)
                for (var bx = 0; bx < blocksX; bx++)
                {
                    var dc = Sample(box.xMin + (bx + 0.5f) * blockSize, box.yMin + (bz + 0.5f) * blockSize);
                    if (dc > halfDiag * 1.5f + look.BandWidth) continue;
                    int ix0 = bx * CoarseCells, iz0 = bz * CoarseCells;
                    if (dc < -(halfDiag * 1.5f + DeepMarginM + look.LipWidth))
                    {
                        data.Quad(Vertex(ix0, iz0), Vertex(ix0, iz0 + CoarseCells), Vertex(ix0 + CoarseCells, iz0 + CoarseCells), Vertex(ix0 + CoarseCells, iz0));
                        continue;
                    }
                    for (var cz = 0; cz < CoarseCells; cz++)
                        for (var cx = 0; cx < CoarseCells; cx++)
                        {
                            int ix = ix0 + cx, iz = iz0 + cz;
                            var x = box.xMin + ix * step; var z = box.yMin + iz * step;
                            // Quadradinho inteiro longe da borda por fora: não desenha (economiza triângulo).
                            var near = Mathf.Min(Mathf.Min(Sample(x, z), Sample(x + step, z)), Mathf.Min(Sample(x, z + step), Sample(x + step, z + step)));
                            if (near > look.BandWidth) continue;
                            data.Quad(Vertex(ix, iz), Vertex(ix, iz + 1), Vertex(ix + 1, iz + 1), Vertex(ix + 1, iz));
                        }
                }
        }

        // Beirada: um calombo macio pouco antes da borda (miolo mais fundo que ela), descendo rente ao chão por fora.
        private static float Bump(float d, float width)
        {
            var w = Mathf.Max(0.05f, width * 0.45f);
            var x = (d + w) / w;
            return Mathf.Exp(-x * x);
        }

        // 1 se há chão de cenário perto da altura da mancha embaixo do ponto (sem plataforma, sem peça que anda).
        private float Ground(Vector3 at)
        {
            var n = Physics.RaycastNonAlloc(at + Vector3.up * 0.5f, Vector3.down, _hits, 1f, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++)
                if (_hits[i].collider.attachedRigidbody == null && Mathf.Abs(_hits[i].point.y - at.y) <= GroundToleranceM) return 1f;
            return 0f;
        }

        private sealed class Data
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Vector2> _edge = new List<Vector2>();
            private readonly List<Vector4> _center = new List<Vector4>();
            private readonly List<int> _triangles = new List<int>();

            public int Add(Vector3 p, Vector2 edge, Vector4 center)
            {
                _vertices.Add(p); _edge.Add(edge); _center.Add(center);
                return _vertices.Count - 1;
            }

            // a, b, c, d no sentido que deixa a face olhando para cima.
            public void Quad(int a, int b, int c, int d)
            {
                _triangles.Add(a); _triangles.Add(b); _triangles.Add(c);
                _triangles.Add(a); _triangles.Add(c); _triangles.Add(d);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(_vertices);
                mesh.SetUVs(0, _edge);
                mesh.SetUVs(1, _center);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
