using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Peças visuais baratas: formas simples com um material por cor e os modelos do Kenney
    /// (CC0, ver docs/licenses) que estão em Resources/Kenney. Nada aqui cria colisor,
    /// a não ser que o parâmetro solid peça.
    /// </summary>
    public static class Art
    {
        private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();
        private static Mesh _cone;
        private static Material _ground;

        /// <summary>
        /// Material da cor pedida, compartilhado entre todas as peças dessa cor. É o das peças de jogo e personagens:
        /// plástico do estilo (cartão 70) com contorno fino; a cor não muda.
        /// </summary>
        public static Material Paint(Color color)
        {
            if (!ToyLook.Off) return ToyLook.Paint(color, ToyLook.Finish.Matte, ToyLook.Kind.Plastic, true);
            if (!Materials.TryGetValue(color, out var material) || material == null)
            {
                material = new Material(Resources.Load<Shader>("Shaders/LowPoly")) { color = color, enableInstancing = true };
                Materials[color] = material;
            }
            return material;
        }

        // Cenário (modelos e pedras): sem contorno, textura pelo tipo de cor, cor puxada para o estilo.
        // Enfeite pequeno de chão (flor, cogumelo) fica com a cor original: nada berrante onde se anda.
        private const float QuietDecorM = 0.6f;
        private static Material Scenery(Color color, float size)
        {
            if (ToyLook.Off) return Paint(color);
            var kind = ToyLook.KindOf(color);
            return ToyLook.Paint(size >= QuietDecorM ? Palette.Toyify(color) : color, ToyLook.Finish.Matte, kind, false);
        }

        /// <summary>Material do chão: grama por cima e pedra dos lados, tingidas pela cor dos vértices.</summary>
        public static Material Ground()
        {
            if (_ground != null) return _ground;
            _ground = new Material(Resources.Load<Shader>("Shaders/Terrain"));
            _ground.SetTexture("_TopTex", Resources.Load<Texture2D>("Textures/grass"));
            _ground.SetTexture("_SideTex", Resources.Load<Texture2D>("Textures/rock"));
            return _ground;
        }

        /// <summary>Cubo, esfera, cilindro ou cápsula, sem colisor, em posição e escala locais.</summary>
        public static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale, Color color)
        {
            var part = GameObject.CreatePrimitive(type);
            // Na hora, e não no fim do quadro: um colisor fantasma atrapalha raios lançados no mesmo quadro.
            Object.DestroyImmediate(part.GetComponent<Collider>());
            var placed = Place(part, parent, localPosition, localScale, color);
            Round(placed, type == PrimitiveType.Cube ? RoundMesh.Shape.Box : type == PrimitiveType.Cylinder ? RoundMesh.Shape.Cylinder : (RoundMesh.Shape?)null);
            if (type == PrimitiveType.Cube || type == PrimitiveType.Cylinder) Surface(placed, type == PrimitiveType.Cylinder, color);
            return placed;
        }

        private const float BigPartM = 2f;   // m: peça maior que isto (parede, torre, plataforma) ganha textura pela cor
        private const float StoneMaxValue = 0.8f;   // 0..1: cinza mais claro que isto é pintura (foguete, neve), não pedra

        // Peça grande de plástico liso vira chapa sem graça (cartão 77): cinza ganha textura de pedra.
        // Contorno e cor ficam; as cores com significado (perigo, mexer, coletável) são vivas e continuam plástico.
        private static void Surface(GameObject go, bool cylinder, Color color)
        {
            if (ToyLook.Off) return;
            var s = go.transform.lossyScale;
            var size = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y) * (cylinder ? 2f : 1f), Mathf.Abs(s.z));
            if (size < BigPartM) return;
            // Só pedra: o veio de madeira esticado num chão ou parede grande vira um zigue-zague tremido.
            var kind = ToyLook.KindOf(color);
            if (kind != ToyLook.Kind.Stone) return;
            Color.RGBToHSV(color, out _, out _, out var value);
            if (value > StoneMaxValue) return;
            go.GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(color, ToyLook.Finish.Matte, kind, true);
        }

        /// <summary>Cone de altura 1 e raio 0,5 antes da escala, com a base na posição pedida.</summary>
        public static GameObject Cone(Transform parent, Vector3 localPosition, Vector3 localScale, Color color)
        {
            var cone = new GameObject("Cone", typeof(MeshFilter), typeof(MeshRenderer));
            cone.GetComponent<MeshFilter>().sharedMesh = _cone != null ? _cone : (_cone = ConeMesh(7));
            var placed = Place(cone, parent, localPosition, localScale, color);
            // Cone pequeno (pinheiro em pilha, espinho) fica com os 7 lados: muitos, e a ponta não pede chanfro.
            var size = placed.transform.lossyScale;
            if (Mathf.Max(size.x, size.y, size.z) >= RoundConeMinM) Round(placed, RoundMesh.Shape.Cone);
            return placed;
        }

        /// <summary>
        /// Peça com uma malha macia que já vem em metros (RoundMesh.SoftBox, Capsule, Dome, Torus, Lathe, Roof, Cloth),
        /// sem colisor e com escala 1; quem chama gira se precisar. outline = false é o material de cenário (sem contorno).
        /// </summary>
        public static GameObject Soft(Mesh mesh, Transform parent, Vector3 localPosition, Color color, bool outline = true)
        {
            var go = new GameObject(mesh != null ? mesh.name : "Soft", typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var size = mesh != null ? Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.y, mesh.bounds.size.z) : 0f;
            go.GetComponent<MeshRenderer>().sharedMaterial = outline ? Paint(color) : Scenery(color, size);
            return go;
        }

        private static readonly Dictionary<string, List<(Material material, Mesh mesh)>> Merged = new Dictionary<string, List<(Material, Mesh)>>();

        /// <summary>
        /// Junta as peças paradas debaixo de root numa malha por material (menos peças para desenhar, mesmos materiais).
        /// Fica de fora quem tem script, mais de um material ou um pai com script (peça que mexe). Colisores não mudam:
        /// o objeto com colisor continua no lugar, só sem o desenho. key guarda a malha para os próximos enfeites
        /// iguais (só passe se a forma for sempre a mesma). Chame depois de montar tudo e antes de guardar referências.
        /// </summary>
        public static void Merge(Transform root, string key = null)
        {
            if (root == null) return;
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var order = new List<Material>();
            var toRoot = root.worldToLocalMatrix;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (filter.transform == root || renderer == null || !renderer.enabled || filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
                if (renderer.sharedMaterials.Length != 1 || renderer.sharedMaterial == null || Moves(filter.transform, root)) continue;
                if (!groups.TryGetValue(renderer.sharedMaterial, out var list))
                {
                    groups[renderer.sharedMaterial] = list = new List<CombineInstance>();
                    order.Add(renderer.sharedMaterial);
                }
                list.Add(new CombineInstance { mesh = filter.sharedMesh, transform = toRoot * filter.transform.localToWorldMatrix });
                var go = filter.gameObject;
                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
                if (go.transform.childCount == 0 && go.GetComponents<Component>().Length == 1) Object.DestroyImmediate(go);
            }
            if (order.Count == 0) return;
            if (key == null || !Merged.TryGetValue(key, out var made) || made.Count != order.Count || made[0].mesh == null)
            {
                made = new List<(Material, Mesh)>();
                foreach (var material in order)
                {
                    var mesh = new Mesh { name = "merged_" + (key ?? root.name), hideFlags = HideFlags.DontSave };
                    var parts = groups[material];
                    var vertices = 0;
                    foreach (var part in parts) vertices += part.mesh.vertexCount;
                    if (vertices > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.CombineMeshes(parts.ToArray(), true, true);
                    made.Add((material, mesh));
                }
                if (key != null) Merged[key] = made;
            }
            for (var i = 0; i < order.Count; i++)
            {
                var go = new GameObject("Merged", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.layer = root.gameObject.layer;
                go.GetComponent<MeshFilter>().sharedMesh = made[i].mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial = order[i];
            }
        }

        // Peça que alguém mexe: tem script nela ou num pai abaixo de root.
        private static bool Moves(Transform part, Transform root)
        {
            for (var t = part; t != null && t != root; t = t.parent)
                if (t.GetComponent<MonoBehaviour>() != null) return true;
            return false;
        }

        /// <summary>Verdadeiro se existe um modelo do Kenney com esse nome.</summary>
        public static bool HasModel(string name) => !string.IsNullOrEmpty(name) && Resources.Load<GameObject>("Kenney/" + name) != null;

        /// <summary>
        /// Modelo do Kenney pelo nome do arquivo sem extensão ("tree_oak", "rock_largeA"...).
        /// A maior dimensão fica igual a size, em metros, e a base fica em localPosition.
        /// Devolve null (com aviso no log) se o modelo não existir.
        /// </summary>
        /// <param name="tint">Mistura a cor original com tint.rgb na proporção tint.a (null = cores originais).</param>
        /// <param name="solid">Adiciona um colisor de cápsula no tronco.</param>
        public static GameObject Model(string name, Transform parent, Vector3 localPosition, float size,
            float yaw = 0f, Color? tint = null, bool solid = false)
        {
            var prefab = Resources.Load<GameObject>("Kenney/" + name);
            if (prefab == null)
            {
                Debug.LogWarning($"Bento: modelo '{name}' não encontrado.");
                return null;
            }

            var model = Object.Instantiate(prefab, parent, false);
            model.name = name;
            model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Recolor(model, tint, size);

            var bounds = Bounds(model);
            var scale = size / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z, 0.001f);
            model.transform.localScale = Vector3.one * scale;
            bounds = Bounds(model);
            var target = parent != null ? parent.TransformPoint(localPosition) : localPosition;
            model.transform.position += target - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            if (solid)
            {
                var body = model.AddComponent<CapsuleCollider>();
                body.radius = Mathf.Min(bounds.size.x, bounds.size.z) * 0.15f / scale;
                body.height = bounds.size.y / scale;
                body.center = new Vector3(0f, body.height * 0.5f, 0f);
            }
            return model;
        }

        private const float RoundConeMinM = 1.2f;   // m: cone menor que isto não é arredondado

        // Cantos arredondados (cartão 70): mesma caixa que o primitivo ocupa, só sem quina viva.
        // O raio sai da escala no mundo de agora; peça minúscula fica com o primitivo.
        private static void Round(GameObject go, RoundMesh.Shape? shape)
        {
            if (ToyLook.Off || !shape.HasValue) return;
            var mesh = RoundMesh.For(shape.Value, go.transform.lossyScale);
            if (mesh != null) go.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private static GameObject Place(GameObject go, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Paint(color);
            return go;
        }

        private static void Recolor(GameObject model, Color? tint, float size)
        {
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var originals = renderer.sharedMaterials;
                Color[] colors;
                // Modelo com textura de paleta (kits da cidade e do pirata): cada cor da paleta vira um pedaço da malha
                // com o material liso de sempre, porque o shader do jogo não lê textura.
                var filter = renderer.GetComponent<MeshFilter>();
                var atlas = Atlas(originals);
                if (atlas != null && filter != null && filter.sharedMesh != null)
                {
                    var split = Split(filter.sharedMesh, atlas, originals);
                    filter.sharedMesh = split.Mesh;
                    colors = split.Colors;
                }
                else
                {
                    colors = new Color[originals.Length];
                    for (var i = 0; i < originals.Length; i++)
                        colors[i] = originals[i] != null && originals[i].HasProperty("_Color") ? originals[i].color : Color.gray;
                }
                var paints = new Material[colors.Length];
                for (var i = 0; i < colors.Length; i++)
                {
                    var color = colors[i];
                    if (tint.HasValue) color = Color.Lerp(color, new Color(tint.Value.r, tint.Value.g, tint.Value.b), tint.Value.a);
                    // Cor arredondada: menos materiais diferentes, mais desenhos juntos no iPad.
                    color = new Color(Mathf.Round(color.r * 64f) / 64f, Mathf.Round(color.g * 64f) / 64f, Mathf.Round(color.b * 64f) / 64f, 1f);
                    paints[i] = Scenery(color, size);
                }
                renderer.sharedMaterials = paints;
                // Normais lisas e degradê: o modelo facetado fica redondo sem mudar a silhueta.
                if (!ToyLook.Off && filter != null) filter.sharedMesh = ToyLook.Smooth(filter.sharedMesh);
            }
        }

        // ---- Modelos com textura de paleta (cartão 69) ----
        private struct SplitMesh { public Mesh Mesh; public Color[] Colors; }
        private static readonly Dictionary<Mesh, SplitMesh> Splits = new Dictionary<Mesh, SplitMesh>();
        private static readonly Dictionary<Texture, Texture2D> Readable = new Dictionary<Texture, Texture2D>();

        private static Texture2D Atlas(Material[] materials)
        {
            foreach (var m in materials)
                if (m != null && m.HasProperty("_MainTex") && m.mainTexture is Texture2D t) return t;
            return null;
        }

        // Uma cópia que dá para ler na CPU (a importada não precisa ficar legível; a paleta é pequena).
        private static Texture2D ReadableCopy(Texture2D source)
        {
            if (source.isReadable) return source;
            if (Readable.TryGetValue(source, out var copy) && copy != null) return copy;
            copy = null;
            try
            {
                var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(source, rt);
                var keep = RenderTexture.active;
                RenderTexture.active = rt;
                copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                copy.Apply();
                RenderTexture.active = keep;
                RenderTexture.ReleaseTemporary(rt);
            }
            catch (System.Exception)
            {
                copy = null; // sem placa de vídeo (testes em lote): fica cinza
            }
            Readable[source] = copy;
            return copy;
        }

        // Separa os triângulos pela cor da paleta embaixo deles. Guardada por malha: cada modelo só é separado uma vez.
        private static SplitMesh Split(Mesh mesh, Texture2D atlas, Material[] materials)
        {
            if (Splits.TryGetValue(mesh, out var done) && done.Mesh != null) return done;
            var tint = materials.Length > 0 && materials[0] != null && materials[0].HasProperty("_Color") ? materials[0].color : Color.white;
            var pixels = ReadableCopy(atlas);
            var uv = mesh.uv;
            var groups = new Dictionary<int, List<int>>();
            var order = new List<int>();
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                var tris = mesh.GetTriangles(s);
                for (var i = 0; i + 2 < tris.Length; i += 3)
                {
                    var key = 0;
                    if (pixels != null && uv.Length == mesh.vertexCount)
                    {
                        var at = (uv[tris[i]] + uv[tris[i + 1]] + uv[tris[i + 2]]) / 3f;
                        var c = (Color32)pixels.GetPixelBilinear(at.x, at.y);
                        key = (c.r >> 3) << 10 | (c.g >> 3) << 5 | (c.b >> 3);
                    }
                    if (!groups.TryGetValue(key, out var list)) { list = new List<int>(); groups[key] = list; order.Add(key); }
                    list.Add(tris[i]); list.Add(tris[i + 1]); list.Add(tris[i + 2]);
                }
            }
            var split = new Mesh { name = mesh.name + "_paleta", indexFormat = mesh.indexFormat };
            split.vertices = mesh.vertices;
            split.normals = mesh.normals;
            split.subMeshCount = order.Count;
            var colors = new Color[order.Count];
            for (var g = 0; g < order.Count; g++)
            {
                split.SetTriangles(groups[order[g]], g);
                var key = order[g];
                colors[g] = pixels == null ? Color.gray
                    : new Color(((key >> 10) & 31) / 31f, ((key >> 5) & 31) / 31f, (key & 31) / 31f) * tint;
            }
            split.RecalculateBounds();
            done = new SplitMesh { Mesh = split, Colors = colors };
            Splits[mesh] = done;
            return done;
        }

        // ---- Pedra facetada (cartão 69): pedra de verdade em vez de bola ----
        /// <summary>Quantos formatos de pedra facetada existem.</summary>
        public const int RockShapes = 6;
        private const float RockBump = 0.28f;      // fração do raio que cada canto sobe ou desce
        private const int RockStrata = 5;          // faixas de cor (estratos) da base ao topo
        private static readonly Mesh[] RockMeshes = new Mesh[RockShapes * 2];

        /// <summary>
        /// Pedra facetada de cor color, com estratos e facetas de brilhos diferentes, sem colisor. Ocupa exatamente
        /// size (caixa) em volta de localPosition (o centro); shape escolhe um dos RockShapes formatos.
        /// </summary>
        public static GameObject Rock(Transform parent, Vector3 localPosition, Vector3 size, Color color, float yaw = 0f, int shape = 0)
        {
            var rock = new GameObject("Rock", typeof(MeshFilter), typeof(MeshRenderer));
            rock.GetComponent<MeshFilter>().sharedMesh = ToyLook.Off ? RockMesh(shape) : ToyLook.Smooth(RockMesh(shape));
            var go = Place(rock, parent, localPosition, size, color);
            go.GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Off ? Paint(color) : ToyLook.Paint(Palette.Toyify(color), ToyLook.Finish.Matte, ToyLook.Kind.Stone, false);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        /// <summary>
        /// Malha da pedra facetada (caixa de lado 1 centrada na origem; a cor dos vértices traz estratos e facetas).
        /// coarse: 32 faces em vez de 128, para as muitas pedras das paredes de cenário.
        /// </summary>
        public static Mesh RockMesh(int shape, bool coarse = false)
        {
            shape = ((shape % RockShapes) + RockShapes) % RockShapes;
            var slot = shape + (coarse ? RockShapes : 0);
            if (RockMeshes[slot] != null) return RockMeshes[slot];
            // Octaedro dividido duas vezes, cantos empurrados para dentro ou para fora, base meio achatada.
            var points = new List<Vector3> { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            var faces = new List<int> { 0, 4, 3, 0, 3, 5, 0, 5, 2, 0, 2, 4, 1, 3, 4, 1, 5, 3, 1, 2, 5, 1, 4, 2 };
            for (var level = 0; level < (coarse ? 1 : 2); level++)
            {
                var mids = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    var key = a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a;
                    if (mids.TryGetValue(key, out var m)) return m;
                    points.Add(((points[a] + points[b]) * 0.5f).normalized);
                    mids[key] = points.Count - 1;
                    return points.Count - 1;
                }
                var next = new List<int>();
                for (var i = 0; i < faces.Count; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                }
                faces = next;
            }
            for (var i = 0; i < points.Count; i++)
            {
                var p = points[i] * (1f + (Noise(shape, i) - 0.5f) * 2f * RockBump);
                p.y = Mathf.Max(p.y, -0.55f);              // base chata para assentar
                p.x *= 1f + shape * 0.06f; p.z *= 1.1f - shape * 0.04f;
                points[i] = p;
            }
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) bounds.Encapsulate(p);
            var vertices = new Vector3[faces.Count];
            var colors = new Color32[faces.Count];
            var triangles = new int[faces.Count];
            for (var i = 0; i < faces.Count; i += 3)
            {
                for (var k = 0; k < 3; k++)
                {
                    var p = points[faces[i + k]] - bounds.center;
                    vertices[i + k] = new Vector3(p.x / bounds.size.x, p.y / bounds.size.y, p.z / bounds.size.z);
                    triangles[i + k] = i + k;
                }
                var mid = (vertices[i] + vertices[i + 1] + vertices[i + 2]) / 3f;
                var normal = Vector3.Cross(vertices[i + 1] - vertices[i], vertices[i + 2] - vertices[i]).normalized;
                var band = Mathf.FloorToInt((mid.y + 0.5f) * RockStrata + Noise(shape + 7, i) * 0.6f);
                var shade = (band % 2 == 0 ? 1f : 0.84f) - Noise(shape + 13, i) * 0.12f;
                if (normal.y > 0.6f) shade = Mathf.Min(1f, shade + 0.08f); // o alto pega luz e poeira
                var b = (byte)Mathf.RoundToInt(Mathf.Clamp01(shade) * 255f);
                colors[i] = colors[i + 1] = colors[i + 2] = new Color32(b, b, b, 255);
            }
            var mesh = new Mesh { name = "rock" + slot, vertices = vertices, triangles = triangles, colors32 = colors };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            RockMeshes[slot] = mesh;
            return mesh;
        }

        // Ruído fixo de 0 a 1 por (semente, índice): o mesmo formato em toda execução.
        private static float Noise(int seed, int i)
        {
            unchecked
            {
                var h = (uint)(seed * 73856093) ^ (uint)(i * 19349663) ^ 0x9e3779b9u;
                h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; h ^= h >> 15;
                return (h & 0xffffff) / (float)0xffffff;
            }
        }

        private static Bounds Bounds(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static Mesh ConeMesh(int sides)
        {
            var vertices = new Vector3[sides * 3];
            var triangles = new int[sides * 3];
            var apex = new Vector3(0f, 1f, 0f);
            for (var i = 0; i < sides; i++)
            {
                var a = i * Mathf.PI * 2f / sides;
                var b = (i + 1) * Mathf.PI * 2f / sides;
                vertices[i * 3] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.5f;
                vertices[i * 3 + 1] = apex;
                vertices[i * 3 + 2] = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 0.5f;
                for (var v = 0; v < 3; v++) triangles[i * 3 + v] = i * 3 + v;
            }
            var mesh = new Mesh { name = "cone", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        // ---- Chão por tema e água (cartão 39) ----
        private static readonly Dictionary<string, Material> GroundsByTheme = new Dictionary<string, Material>();
        private static readonly Dictionary<(Color, Color), Material> Waters = new Dictionary<(Color, Color), Material>();
        private static readonly Dictionary<(Color, Color, Color, Color), Material> Lakes = new Dictionary<(Color, Color, Color, Color), Material>();

        /// <summary>
        /// Material do chão ajustado ao tema: a grama fica com cor e manchas (floresta);
        /// neve, pedra e areia usam só o claro e escuro da textura, mais suave, para não virar chiado.
        /// </summary>
        private const float SoftGroundDetail = 0.5f;   // força máxima da textura do chão
        private const float SoftGroundBlur = 1.4f;     // desfoque mínimo (nível de mip)
        private const float SoftGroundHue = 0.5f;      // quanto da cor da textura fica, no máximo
        private const float SoftGroundPatches = 0.8f;  // manchas grandes, no mínimo
        private static readonly Color CaveFloorDark = new Color(0.58f, 0.62f, 0.64f);   // pedra úmida, fria
        private static readonly Color CaveFloorLight = new Color(0.76f, 0.80f, 0.80f);  // pedra seca, sem bege

        public static Material Ground(string theme)
        {
            var key = (theme ?? "").ToLowerInvariant() + (ToyLook.Off ? "#antes" : "");
            if (GroundsByTheme.TryGetValue(key, out var material) && material != null) return material;
            material = new Material(Ground());
            // detail = força da textura, hue = quanto da cor dela fica, soft = desfoque (mip), patches, snow.
            // Os números de cada tema moram no ThemeDef (BuiltinThemes ou themes.json).
            var style = ThemeRegistry.Get((theme ?? "").ToLowerInvariant()).Ground;
            float detail = style.Detail, hue = style.Hue, soft = style.Soft, patches = style.Patches, snow = style.Snow, gloss = style.Gloss, veins = style.Veins;
            Color? dark = style.Dark, light = style.Light;
            material.SetFloat("_Detail", detail);
            material.SetFloat("_TexHue", hue);
            material.SetFloat("_Soft", soft);
            material.SetFloat("_Patches", patches);
            material.SetFloat("_Snow", snow);
            material.SetFloat("_Gloss", gloss);
            material.SetFloat("_Veins", veins);
            if (dark.HasValue) material.SetColor("_PatchDark", dark.Value);
            if (light.HasValue) material.SetColor("_PatchLight", light.Value);
            if (veins > 0f) material.SetColor("_VeinColor", new Color(1f, 0.48f, 0.12f));
            if (!ToyLook.Off)
            {
                // Estilo (cartão 70): menos chiado fino, mais manchas grandes de tom.
                material.SetFloat("_Detail", Mathf.Min(detail, SoftGroundDetail));
                material.SetFloat("_Soft", Mathf.Max(soft, SoftGroundBlur));
                material.SetFloat("_TexHue", Mathf.Min(hue, SoftGroundHue));
                // Manchas de grama funda e seca só onde há grama (cor da textura) ou o tema tem tons próprios.
                if (hue > 0.5f || dark.HasValue || light.HasValue) material.SetFloat("_Patches", Mathf.Max(patches, SoftGroundPatches));
                // Caverna (cartão 77): chão de pedra mais fundo e sem o bege, com manchas de pedra úmida.
                // Continua mais claro que as paredes, para o caminho se ler no escuro.
                if (Palette.For(theme).Underground && !dark.HasValue && !light.HasValue)
                {
                    material.SetFloat("_Patches", 1f);
                    material.SetColor("_PatchDark", CaveFloorDark);
                    material.SetColor("_PatchLight", CaveFloorLight);
                }
            }
            GroundsByTheme[key] = material;
            return material;
        }

        /// <summary>Material novo do chão especial (cartão 92: areia movediça, lama, gelo, lava); quem chama guarda em cache.</summary>
        public static Material GroundPatch() => new Material(Resources.Load<Shader>("Shaders/Patch"));

        /// <summary>Material da água com ondinhas: cor das cristas (shallow) e dos vales (deep).</summary>
        public static Material Water(Color shallow, Color deep)
        {
            if (Waters.TryGetValue((shallow, deep), out var material) && material != null) return material;
            material = new Material(Resources.Load<Shader>("Shaders/Water"));
            material.SetColor("_Shallow", shallow);
            material.SetColor("_Deep", deep);
            // Lava e lama: o tema dono da cor diz como o líquido se comporta.
            var style = LevelTheme.ByWater(shallow);
            if (style != null)
            {
                material.SetFloat("_Glow", style.WaterGlow);
                material.SetColor("_FoamColor", style.WaterFoam);
                material.SetFloat("_WaveSpeed", style.WaterWaves);
                material.SetFloat("_Glint", style.WaterGlint);
            }
            Waters[(shallow, deep)] = material;
            return material;
        }

        private static Material _mist;

        /// <summary>Material da bruma e da poeira dos abismos (cartão 95, shader Bento/Mist).</summary>
        public static Material Mist()
        {
            if (_mist == null) _mist = new Material(Resources.Load<Shader>("Shaders/Mist")) { name = "AbyssMist" };
            return _mist;
        }

        /// <summary>
        /// Material da água de verdade (cartão 95, shader Bento/Lake): beira clara, meio escuro, sem fundo longe da
        /// terra, reflexo e espuma na margem. Lava, lama e areia continuam com Water.
        /// </summary>
        public static Material Lake(Color shallow, Color deep, Color abyss, Color sand)
        {
            if (Lakes.TryGetValue((shallow, deep, abyss, sand), out var material) && material != null) return material;
            material = new Material(Resources.Load<Shader>("Shaders/Lake"));
            material.SetColor("_Shallow", shallow);
            material.SetColor("_Deep", deep);
            material.SetColor("_Abyss", abyss);
            material.SetColor("_Sand", sand);
            material.SetColor("_Bottom", Color.Lerp(sand, Color.white, 0.35f));
            Lakes[(shallow, deep, abyss, sand)] = material;
            return material;
        }
    }
}
