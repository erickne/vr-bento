using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Árvores de bolas (cartão 98, segunda volta): troca a copa facetada por bolas macias sobrepostas (ou cones macios
    /// em pilha, no pinheiro), o tronco por um tubo que afina e abre no pé, e refaz os enfeites de primitivos. Em cache.
    /// </summary>
    public static class ObjetosCopa
    {
        /// <summary>Enfeites de primitivos que ganham malha nova (nome da raiz, sem o arroba).</summary>
        public static readonly string[] PropNames = { "snowpine", "twisted", "bigshroom", "burnt" };
        /// <summary>Variações de uma mesma árvore (a peça escolhe pelo lugar dela).</summary>
        public const int Variants = 2;

        private const int FineSegs = 8, FineRings = 5;      // bola de perto: lados e anéis
        private const int CoarseSegs = 6, CoarseRings = 4;  // bola de longe
        private const float Lump = 0.06f;          // quanto a bola afunda nos gomos (fração do raio; só para dentro)
        private const float LeafDark = 0.66f;      // cor do lado de baixo da copa (1 = sem escurecer)
        private const float BarkDark = 0.72f;      // cor do pé do tronco
        private const float Flare = 1.45f;         // raio do pé do tronco, em raios do tronco
        private const float TopTaper = 0.6f;       // raio do alto do tronco, em raios do tronco
        private const float TintSpread = 0.09f;    // cada bola um pouco mais clara ou escura

        private static readonly Dictionary<(Mesh, int, int), Mesh> Trees = new Dictionary<(Mesh, int, int), Mesh>();
        private static readonly Dictionary<(int, int), Mesh> Props = new Dictionary<(int, int), Mesh>();

        private sealed class Data
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public readonly List<Color> Tints = new List<Color>();
            public readonly List<float> Heights = new List<float>();   // 0 pé da parte, 1 topo; negativo = cópia do modelo
            public readonly List<bool> Leaf = new List<bool>();
            public readonly List<Vector3> Given = new List<Vector3>();  // normal já pronta (cópia do modelo, bola); zero = calcular
            public List<int>[] Subs;
            public System.Random Random;
            public float Next(float a, float b) => a + (float)Random.NextDouble() * (b - a);
        }

        /// <summary>
        /// A árvore de bolas de um modelo: leafMask tem um bit por sub-malha de folha; pine faz cones em pilha; fine usa
        /// mais lados (árvore de perto). Devolve source se o modelo não tem folha ou não dá para ler.
        /// </summary>
        public static Mesh Tree(Mesh source, int leafMask, bool pine, bool fine, int variant)
        {
            if (source == null || !source.isReadable || leafMask == 0) return source;
            var key = (source, leafMask, (pine ? 1 : 0) | (fine ? 2 : 0) | (variant % Variants) << 2 | (Shapes.Fine ? 1 << 8 : 0));
            if (Trees.TryGetValue(key, out var done) && done != null) return done;
            var made = BuildTree(source, leafMask, pine, fine, variant % Variants);
            Trees[key] = made;
            return made;
        }

        private static Mesh BuildTree(Mesh source, int leafMask, bool pine, bool fine, int variant)
        {
            var verts = source.vertices;
            var count = source.subMeshCount;
            var boxes = new Bounds[count];
            var used = new bool[count];
            var tris = new int[count][];
            var leafBox = new Bounds();
            var anyLeaf = false;
            int trunk = -1, leafSubs = 0;
            for (var s = 0; s < count; s++)
            {
                tris[s] = source.GetTriangles(s);
                if (tris[s].Length < 3) continue;
                used[s] = true;
                boxes[s] = new Bounds(verts[tris[s][0]], Vector3.zero);
                foreach (var i in tris[s]) boxes[s].Encapsulate(verts[i]);
                if (IsLeaf(leafMask, s))
                {
                    leafSubs++;
                    if (anyLeaf) leafBox.Encapsulate(boxes[s]); else { leafBox = boxes[s]; anyLeaf = true; }
                }
                else if (trunk < 0 || boxes[s].size.y > boxes[trunk].size.y) trunk = s;
            }
            if (!anyLeaf) return source;

            var data = new Data { Subs = new List<int>[count], Random = new System.Random(source.name.GetHashCode() * 31 + variant * 7919 + 17) };
            for (var s = 0; s < count; s++) data.Subs[s] = new List<int>();
            var colors = source.colors32;
            var normals = source.normals;
            int segs = Shapes.Fine ? 22 : fine ? FineSegs : CoarseSegs, rings = Shapes.Fine ? 14 : fine ? FineRings : CoarseRings;   // Fine: só nas imagens de loja
            for (var s = 0; s < count; s++)
            {
                if (!used[s]) continue;
                var tint = Average(colors, tris[s], verts.Length);
                if (IsLeaf(leafMask, s))
                {
                    if (pine) Cones(data, s, boxes[s], fine ? 4 : 3, segs, tint);
                    else Blobs(data, s, boxes[s], Mathf.Max(2, (fine ? 5 : 3) / leafSubs + (leafSubs > 1 ? 1 : 0)), segs, rings, tint);
                }
                else if (s == trunk) Trunk(data, s, verts, tris[s], boxes[s], leafBox, segs, tint);
                else Copy(data, s, verts, normals, colors, tris[s]);
            }
            return Finish(data, "copa_" + source.name, source.bounds);
        }

        private static bool IsLeaf(int mask, int sub) => sub < 31 && (mask & (1 << sub)) != 0;

        private static Color Average(Color32[] colors, int[] tris, int vertexCount)
        {
            if (colors.Length != vertexCount) return Color.white;
            float r = 0f, g = 0f, b = 0f;
            foreach (var i in tris) { r += colors[i].r; g += colors[i].g; b += colors[i].b; }
            var n = Mathf.Max(1, tris.Length) * 255f;
            return new Color(r / n, g / n, b / n, 1f);
        }

        // Copa de bolas dentro da caixa da copa de antes: uma grande embaixo, uma no alto e as outras em volta.
        // Copa comprida vira pilha. Nada sai da caixa: o colisor e o pé continuam valendo.
        private static void Blobs(Data data, int sub, Bounds box, int count, int segs, int rings, Color tint)
        {
            Vector3 size = box.size, min = box.min;
            var wide = Mathf.Max(size.x, size.z);
            var spin = data.Next(0f, Mathf.PI * 2f);
            if (size.y > 1.5f * wide)
            {
                for (var i = 0; i < count; i++)
                {
                    var t = (i + 0.5f) / count;
                    var fat = Mathf.Lerp(0.44f, 0.30f, t);
                    var radii = new Vector3(size.x * fat, size.y / count * 0.72f, size.z * fat);
                    var off = (0.5f - fat) * 0.9f;
                    var a = spin + i * 2.4f;
                    var center = new Vector3(box.center.x + Mathf.Cos(a) * off * size.x, min.y + size.y * t, box.center.z + Mathf.Sin(a) * off * size.z);
                    center.y = Mathf.Clamp(center.y, min.y + radii.y, box.max.y - radii.y);
                    Blob(data, sub, center, radii, segs, rings, Shade(data, tint), box);
                }
                return;
            }
            var mainRadii = new Vector3(size.x * 0.40f, size.y * 0.36f, size.z * 0.40f);
            Blob(data, sub, new Vector3(box.center.x + data.Next(-0.06f, 0.06f) * size.x, min.y + size.y * 0.40f, box.center.z + data.Next(-0.06f, 0.06f) * size.z),
                mainRadii, segs, rings, Shade(data, tint), box);
            if (count < 2) return;
            var topRadii = new Vector3(size.x * 0.30f, size.y * 0.29f, size.z * 0.30f);
            Blob(data, sub, new Vector3(box.center.x + data.Next(-0.1f, 0.1f) * size.x, box.max.y - topRadii.y, box.center.z + data.Next(-0.1f, 0.1f) * size.z),
                topRadii, segs, rings, Shade(data, tint), box);
            for (var i = 2; i < count; i++)
            {
                var fat = data.Next(0.24f, 0.29f);
                var radii = new Vector3(size.x * fat, size.y * data.Next(0.22f, 0.27f), size.z * fat);
                var a = spin + (i - 2) * Mathf.PI * 2f / Mathf.Max(1, count - 2) + data.Next(-0.3f, 0.3f);
                var reach = 0.5f - fat;
                var center = new Vector3(box.center.x + Mathf.Cos(a) * reach * size.x, min.y + size.y * data.Next(0.30f, 0.52f), box.center.z + Mathf.Sin(a) * reach * size.z);
                center.y = Mathf.Clamp(center.y, min.y + radii.y, box.max.y - radii.y);
                Blob(data, sub, center, radii, segs, rings, Shade(data, tint), box);
            }
        }

        private static Color Shade(Data data, Color tint)
        {
            var k = Mathf.Min(1f, 1f - TintSpread + data.Next(0f, TintSpread * 2f));
            return new Color(tint.r * k, tint.g * k, tint.b * k, 1f);
        }

        // Pinheiro: cones macios em pilha, cada andar menor que o de baixo, com a saia arredondada.
        private static void Cones(Data data, int sub, Bounds box, int tiers, int segs, Color tint)
        {
            var size = box.size;
            var height = size.y * (tiers == 1 ? 1f : 1.9f / (tiers + 0.9f));
            for (var i = 0; i < tiers; i++)
            {
                var t = tiers == 1 ? 0f : (float)i / (tiers - 1);
                var k = Mathf.Lerp(1f, 0.5f, t);
                var foot = new Vector3(box.center.x, box.min.y + (size.y - height) * t, box.center.z);
                Cone(data, sub, foot, size.x * 0.5f * k, size.z * 0.5f * k, height, segs, Shade(data, tint), box, true);
            }
        }

        // Um cone macio: fundo fechado, saia redonda, ponta arredondada. Cabe em raio rx, rz e altura h a partir de foot.
        private static void Cone(Data data, int sub, Vector3 foot, float rx, float rz, float h, int segs, Color tint, Bounds box, bool leaf)
        {
            var top = Mathf.Min(foot.y + h, box.max.y);
            h = top - foot.y;
            var centers = new[]
            {
                foot + new Vector3(0f, h * 0.04f, 0f), foot + new Vector3(0f, h * 0.10f, 0f), foot + new Vector3(0f, h * 0.24f, 0f),
                foot + new Vector3(0f, h * 0.62f, 0f), foot + new Vector3(0f, h * 0.93f, 0f),
            };
            var k = new[] { 0.80f, 1.0f, 0.90f, 0.46f, 0.10f };
            var a = new float[k.Length];
            var b = new float[k.Length];
            for (var i = 0; i < k.Length; i++) { a[i] = rx * k[i]; b[i] = rz * k[i]; }
            Lathe(data, sub, centers, a, b, segs, foot, foot + new Vector3(0f, h, 0f), tint, leaf, box.min.y, box.max.y);
        }

        // Uma bola com gomos (só para dentro), de centro e raios dados.
        private const float MinRadiusM = 1e-4f;   // m: raio mínimo de bola na conta da normal

        private static void Blob(Data data, int sub, Vector3 center, Vector3 radii, int segs, int rings, Color tint, Bounds box)
        {
            var seed = new Vector3(data.Next(0f, 40f), data.Next(0f, 40f), data.Next(0f, 40f));
            var first = data.Points.Count;
            float low = box.min.y, span = Mathf.Max(1e-5f, box.size.y);
            void Add(Vector3 dir)
            {
                var k = 1f - Lump * ObjetosMesh.Noise(dir * 1.6f + seed);
                var p = center + Vector3.Scale(dir, radii) * k;
                // Normal da bola lisa, não a dos gomos: com poucos lados, é o que tira a cara de facetado.
                // Copa chata (raio zero num eixo) dividia por zero e a normal saía sem número.
                var n = new Vector3(dir.x / Mathf.Max(radii.x, MinRadiusM), dir.y / Mathf.Max(radii.y, MinRadiusM), dir.z / Mathf.Max(radii.z, MinRadiusM)).normalized;
                data.Points.Add(p); data.Tints.Add(tint); data.Leaf.Add(true); data.Given.Add(n);
                data.Heights.Add(Mathf.Clamp01((p.y - low) / span));
            }
            Add(Vector3.up);
            for (var j = 1; j < rings; j++)
            {
                var phi = Mathf.PI * j / rings;
                for (var s = 0; s < segs; s++)
                {
                    var theta = Mathf.PI * 2f * s / segs;
                    Add(new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta)));
                }
            }
            Add(Vector3.down);
            var list = data.Subs[sub];
            int Ring(int j, int s) => first + 1 + (j - 1) * segs + (s % segs);
            var bottom = data.Points.Count - 1;
            for (var s = 0; s < segs; s++)
            {
                list.Add(first); list.Add(Ring(1, s + 1)); list.Add(Ring(1, s));
                for (var j = 1; j < rings - 1; j++)
                {
                    int u0 = Ring(j, s), u1 = Ring(j, s + 1), l0 = Ring(j + 1, s), l1 = Ring(j + 1, s + 1);
                    list.Add(u0); list.Add(u1); list.Add(l0);
                    list.Add(u1); list.Add(l1); list.Add(l0);
                }
                list.Add(bottom); list.Add(Ring(rings - 1, s)); list.Add(Ring(rings - 1, s + 1));
            }
        }

        // Torno: anéis ao longo de um caminho (de baixo para cima), fechado nas duas pontas por um ponto.
        private static void Lathe(Data data, int sub, Vector3[] centers, float[] a, float[] b, int segs, Vector3 bottomTip, Vector3 topTip,
            Color tint, bool leaf, float low, float high)
        {
            var first = data.Points.Count;
            var span = Mathf.Max(1e-5f, high - low);
            void Add(Vector3 p)
            {
                data.Points.Add(p); data.Tints.Add(tint); data.Leaf.Add(leaf); data.Given.Add(Vector3.zero);
                data.Heights.Add(Mathf.Clamp01((p.y - low) / span));
            }
            for (var j = 0; j < centers.Length; j++)
            {
                var dir = (centers[Mathf.Min(j + 1, centers.Length - 1)] - centers[Mathf.Max(j - 1, 0)]).normalized;
                if (dir.sqrMagnitude < 0.5f) dir = Vector3.up;
                var u = Vector3.Cross(dir, Mathf.Abs(dir.z) > 0.9f ? Vector3.right : Vector3.forward).normalized;
                var v = Vector3.Cross(u, dir);
                for (var s = 0; s < segs; s++)
                {
                    var theta = Mathf.PI * 2f * s / segs;
                    Add(centers[j] + u * (Mathf.Cos(theta) * a[j]) + v * (Mathf.Sin(theta) * b[j]));
                }
            }
            int bottom = data.Points.Count, top = bottom + 1;
            Add(bottomTip); Add(topTip);
            var list = data.Subs[sub];
            int Ring(int j, int s) => first + j * segs + (s % segs);
            var last = centers.Length - 1;
            for (var s = 0; s < segs; s++)
            {
                list.Add(bottom); list.Add(Ring(0, s)); list.Add(Ring(0, s + 1));
                for (var j = 0; j < last; j++)
                {
                    int l0 = Ring(j, s), l1 = Ring(j, s + 1), u0 = Ring(j + 1, s), u1 = Ring(j + 1, s + 1);
                    list.Add(u0); list.Add(u1); list.Add(l0);
                    list.Add(u1); list.Add(l1); list.Add(l0);
                }
                list.Add(top); list.Add(Ring(last, s + 1)); list.Add(Ring(last, s));
            }
        }

        // Tronco: tubo do pé do tronco de antes até dentro da copa, que afina para cima e abre no pé (raiz).
        private static void Trunk(Data data, int sub, Vector3[] verts, int[] tris, Bounds box, Bounds leafBox, int segs, Color tint)
        {
            float low = box.min.y, tall = Mathf.Max(1e-5f, box.size.y);
            Vector3 foot = Vector3.zero, head = Vector3.zero;
            int feet = 0, heads = 0;
            foreach (var i in tris)
            {
                var t = (verts[i].y - low) / tall;
                if (t < 0.25f) { foot += verts[i]; feet++; }
                if (t > 0.75f) { head += verts[i]; heads++; }
            }
            foot = feet > 0 ? foot / feet : box.center;
            head = heads > 0 ? head / heads : box.center;
            var radius = 0f;
            var n = 0;
            foreach (var i in tris)
            {
                if ((verts[i].y - low) / tall >= 0.25f) continue;
                radius += new Vector2(verts[i].x - foot.x, verts[i].z - foot.z).magnitude;
                n++;
            }
            radius = n > 0 ? radius / n : Mathf.Min(box.size.x, box.size.z) * 0.3f;
            radius = Mathf.Clamp(radius, tall * 0.03f, Mathf.Min(box.size.x, box.size.z) * 0.5f / Flare + tall * 0.02f);
            foot.y = low;
            // O alto do tronco some dentro da copa, puxado para o meio dela.
            var topY = Mathf.Max(box.max.y, leafBox.min.y + leafBox.size.y * 0.25f);
            var end = new Vector3(Mathf.Lerp(head.x, leafBox.center.x, 0.6f), topY, Mathf.Lerp(head.z, leafBox.center.z, 0.6f));
            var at = new[] { 0f, 0.05f, 0.14f, 0.5f, 1f };
            var fat = new[] { Flare, 1.15f, 1f, 0.82f, TopTaper };
            var centers = new Vector3[at.Length];
            var a = new float[at.Length];
            for (var i = 0; i < at.Length; i++)
            {
                // Sobe reto no pé e só entorta do meio para cima.
                var bend = Mathf.SmoothStep(0f, 1f, at[i]);
                centers[i] = new Vector3(Mathf.Lerp(foot.x, end.x, bend), Mathf.Lerp(low, topY, at[i]), Mathf.Lerp(foot.z, end.z, bend));
                a[i] = radius * fat[i];
            }
            Lathe(data, sub, centers, a, a, Mathf.Max(5, segs - 2), foot, end, tint, false, low, topY);
        }

        // Sub-malha que não é copa nem tronco (fruta, ninho): fica como veio.
        private static void Copy(Data data, int sub, Vector3[] verts, Vector3[] normals, Color32[] colors, int[] tris)
        {
            var map = new Dictionary<int, int>();
            var hasColors = colors.Length == verts.Length;
            foreach (var i in tris)
            {
                if (!map.TryGetValue(i, out var id))
                {
                    id = data.Points.Count;
                    map[i] = id;
                    data.Points.Add(verts[i]);
                    data.Tints.Add(hasColors ? (Color)colors[i] : Color.white);
                    data.Leaf.Add(false);
                    data.Heights.Add(-1f);
                    data.Given.Add(i < normals.Length ? normals[i] : Vector3.up);
                }
                data.Subs[sub].Add(id);
            }
        }

        // Fecha a malha: normais lisas, cor com o claro em cima e o escuro embaixo, alfa = altura na peça (vento).
        private static Mesh Finish(Data data, string name, Bounds whole)
        {
            var count = data.Points.Count;
            var normals = new Vector3[count];
            foreach (var list in data.Subs)
                for (var i = 0; i + 2 < list.Count; i += 3)
                {
                    int a = list[i], b = list[i + 1], c = list[i + 2];
                    var n = Vector3.Cross(data.Points[b] - data.Points[a], data.Points[c] - data.Points[a]);
                    normals[a] += n; normals[b] += n; normals[c] += n;
                }
            var colors = new Color32[count];
            var tall = Mathf.Max(1e-5f, whole.size.y);
            for (var i = 0; i < count; i++)
            {
                if (data.Heights[i] < 0f || data.Given[i] != Vector3.zero) normals[i] = data.Given[i];
                else
                {
                    var length = Mathf.Sqrt(normals[i].x * normals[i].x + normals[i].y * normals[i].y + normals[i].z * normals[i].z);
                    normals[i] = length > 1e-18f ? normals[i] / length : Vector3.up;
                }
                float shade;
                if (data.Heights[i] < 0f) shade = 1f;
                else if (data.Leaf[i])
                    shade = Mathf.Lerp(LeafDark, 1f, Mathf.SmoothStep(0f, 1f, 0.55f * (normals[i].y * 0.5f + 0.5f) + 0.45f * data.Heights[i]));
                else
                    shade = Mathf.Lerp(BarkDark, 1f, Mathf.SmoothStep(0f, 1f, data.Heights[i] * 3f)) * Mathf.Lerp(0.86f, 1f, normals[i].y * 0.5f + 0.5f);
                var tint = data.Tints[i] * shade;
                var alpha = Mathf.Clamp01((data.Points[i].y - whole.min.y) / tall);
                colors[i] = new Color32((byte)Mathf.Clamp(tint.r * 255f, 0f, 255f), (byte)Mathf.Clamp(tint.g * 255f, 0f, 255f),
                    (byte)Mathf.Clamp(tint.b * 255f, 0f, 255f), (byte)(alpha * 255f));
            }
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(data.Points);
            mesh.SetNormals(normals);
            mesh.colors32 = colors;
            mesh.subMeshCount = data.Subs.Length;
            for (var s = 0; s < data.Subs.Length; s++) mesh.SetTriangles(data.Subs[s], s, false);
            mesh.RecalculateBounds();
            ObjetosEstilo.Mark(mesh);
            return mesh;
        }

        /// <summary>Quantas sub-malhas (materiais) tem a malha nova do enfeite: 0 se o nome não é um dos refeitos.</summary>
        public static int PropParts(string name)
        {
            switch (name)
            {
                case "snowpine": return 3;   // tronco, folha, neve
                case "twisted": return 2;    // tronco, folha
                case "bigshroom": return 2;  // pé, chapéu
                case "burnt": return 1;      // carvão
                default: return 0;
            }
        }

        /// <summary>
        /// Malha nova de um enfeite de primitivos, no espaço da raiz dele, com as medidas de SceneryBuilder (o colisor
        /// continua o das partes de antes). Devolve null se o nome não é um dos refeitos.
        /// </summary>
        public static Mesh Prop(string name, int variant)
        {
            var index = System.Array.IndexOf(PropNames, name);
            if (index < 0) return null;
            variant = 0;   // nenhum enfeite daqui tem mais de uma forma (os galhos do queimado ficaram os de antes)
            if (Props.TryGetValue((index, variant), out var done) && done != null) return done;
            var data = new Data { Subs = new List<int>[PropParts(name)], Random = new System.Random(index * 131 + variant * 17 + 5) };
            for (var s = 0; s < data.Subs.Length; s++) data.Subs[s] = new List<int>();
            Bounds whole;
            switch (name)
            {
                case "snowpine":
                {
                    whole = new Bounds(new Vector3(0f, 0.52f, 0f), new Vector3(0.62f, 1.04f, 0.62f));
                    Tube(data, 0, new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0.03f, 0f), new Vector3(0f, 0.2f, 0f) }, new[] { 0.06f, 0.045f, 0.035f }, 6, false, 0f, 0.2f);
                    for (var i = 0; i < 3; i++)
                    {
                        var w = 0.62f - i * 0.16f;
                        var y = 0.14f + i * 0.24f;
                        Cone(data, 1, new Vector3(0f, y, 0f), w * 0.5f, w * 0.5f, 0.42f, 8, Color.white, whole, true);
                        // Neve: um chapéu macio em cima de cada andar, um pouco caído para os lados.
                        Cone(data, 2, new Vector3(0f, y + 0.19f, 0f), w * 0.30f, w * 0.30f, 0.25f, 8, Color.white, whole, true);
                    }
                    break;
                }
                case "twisted":
                {
                    whole = new Bounds(new Vector3(-0.08f, 0.51f, 0f), new Vector3(0.74f, 1.02f, 0.62f));
                    // O primeiro trecho sobe reto: com ele inclinado o anel do pé afundava 2 cm no chão.
                    Tube(data, 0, new[] { new Vector3(0.08f, 0f, 0f), new Vector3(0.08f, 0.04f, 0f), new Vector3(0f, 0.38f, 0f), new Vector3(0.09f, 0.6f, 0f), new Vector3(0.02f, 0.8f, 0f) },
                        new[] { 0.085f, 0.065f, 0.055f, 0.05f, 0.04f }, 6, false, 0f, 0.8f);
                    var crown = new Bounds(new Vector3(-0.05f, 0.845f, 0.02f), new Vector3(0.8f, 0.35f, 0.66f));
                    Blob(data, 1, new Vector3(-0.08f, 0.82f, 0f), new Vector3(0.35f, 0.15f, 0.31f), 8, 5, Color.white, crown);
                    Blob(data, 1, new Vector3(0.18f, 0.9f, 0.1f), new Vector3(0.23f, 0.12f, 0.22f), 8, 5, new Color(0.94f, 0.94f, 0.94f), crown);
                    Blob(data, 1, new Vector3(-0.27f, 0.88f, -0.08f), new Vector3(0.15f, 0.09f, 0.15f), 6, 4, new Color(0.88f, 0.88f, 0.88f), crown);
                    break;
                }
                case "bigshroom":
                {
                    whole = new Bounds(new Vector3(0f, 0.435f, 0f), new Vector3(0.8f, 0.87f, 0.8f));
                    Tube(data, 0, new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0.05f, 0f), new Vector3(0f, 0.35f, 0f), new Vector3(0f, 0.66f, 0f) }, new[] { 0.10f, 0.075f, 0.06f, 0.065f }, 8, false, 0f, 0.66f);
                    // Chapéu: aba virada para baixo e cúpula redonda.
                    var y = new[] { 0.60f, 0.585f, 0.62f, 0.70f, 0.79f, 0.85f };
                    var r = new[] { 0.16f, 0.34f, 0.395f, 0.36f, 0.25f, 0.11f };
                    var centers = new Vector3[y.Length];
                    for (var i = 0; i < y.Length; i++) centers[i] = new Vector3(0f, y[i], 0f);
                    Lathe(data, 1, centers, r, r, 10, new Vector3(0f, 0.63f, 0f), new Vector3(0f, 0.868f, 0f), Color.white, false, 0.3f, 0.66f);
                    break;
                }
                default:
                {
                    whole = new Bounds(new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.9f, 0.5f));
                    Tube(data, 0, new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0.04f, 0f), new Vector3(0.01f, 0.45f, 0f), new Vector3(-0.01f, 0.84f, 0f) }, new[] { 0.06f, 0.042f, 0.034f, 0.014f }, 6, false, 0f, 0.84f);
                    // Os galhos ficam os de antes (varetas soltas, de atravessar): dentro desta malha eles contavam
                    // como parte do tronco, que segura, e não tinham colisor.
                    break;
                }
            }
            var mesh = Finish(data, "copa_" + name, whole);
            Props[(index, variant)] = mesh;
            return mesh;
        }

        // Tubo redondo por um caminho, com um raio por ponto.
        private static void Tube(Data data, int sub, Vector3[] path, float[] radius, int segs, bool leaf, float low, float high) =>
            Lathe(data, sub, path, radius, radius, segs, path[0], path[path.Length - 1], Color.white, leaf, low, high);
    }
}
