using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Peças do estilo "brinquedo" (cartão 70): materiais do shader Bento/Toy em cache (um por cor, acabamento,
    /// textura e contorno), a textura de ruído compartilhada, a luz do bioma e a sombra de contato.
    /// Ainda não é o padrão do jogo: Art.Paint continua no material antigo até o dono aprovar a prévia.
    /// </summary>
    public static class ToyLook
    {
        /// <summary>Acabamento da superfície.</summary>
        public enum Finish { Matte, Glossy, Metal, Emissive }

        /// <summary>Textura procedural por tipo de material (mesma ordem do _Kind do shader).</summary>
        public enum Kind { Plastic, Wood, Stone, Fur, Leaf }

        private const int NoiseSize = 128;              // px da textura de ruído (repete sem emenda)
        private const float GamePieceNeutral = 0.65f;  // quanto a luz das peças de jogo perde a cor do tema
        private const float ContactAlpha = 0.5f;       // escuridão no meio da sombra de contato
        private const float ContactLift = 0.03f;        // m acima do chão, contra z-fighting
        private static readonly Color ContactColor = new Color(0.10f, 0.10f, 0.22f);

        /// <summary>
        /// Verdadeiro desliga o estilo e volta ao visual antigo. Só para comparar antes e depois (foto da prévia);
        /// vale para as peças montadas depois da troca.
        /// </summary>
        public static bool Off;

        private static readonly Dictionary<(Color, Finish, Kind, bool), Material> Materials = new Dictionary<(Color, Finish, Kind, bool), Material>();
        private static Shader _shader;
        private static Texture2D _noise, _soft;
        private static Material _contact;

        /// <summary>Material do estilo, compartilhado entre todas as peças iguais.</summary>
        public static Material Paint(Color color, Finish finish = Finish.Matte, Kind kind = Kind.Plastic, bool outline = false)
        {
            color.a = 1f;
            var key = (color, finish, kind, outline);
            if (Materials.TryGetValue(key, out var material) && material != null) return material;
            if (_shader == null) _shader = Resources.Load<Shader>("Shaders/Toy");
            material = new Material(_shader) { color = color, enableInstancing = true, name = "Toy" };
            material.SetFloat("_Gloss", finish == Finish.Glossy ? 0.85f : finish == Finish.Metal ? 0.6f : kind == Kind.Plastic ? 0.3f : kind == Kind.Wood ? 0.1f : 0f);
            material.SetFloat("_Metal", finish == Finish.Metal ? 1f : 0f);
            material.SetFloat("_Emit", finish == Finish.Emissive ? 1f : 0f);
            material.SetFloat("_Kind", (float)kind);
            material.SetFloat("_Outline", outline ? 1f : 0f);
            // Peça com contorno é peça de jogo ou personagem: a luz do tema não muda a cor dela.
            material.SetFloat("_Neutral", outline ? GamePieceNeutral : 0f);
            // Sem contorno, a passada nem entra na fila: não paga a chamada de desenho.
            material.SetShaderPassEnabled("Always", outline);
            Materials[key] = material;
            return material;
        }

        /// <summary>Quantos materiais do estilo existem (para a medição).</summary>
        public static int MaterialCount => Materials.Count;

        // Globais não definidos valem preto: sem isto, o que for desenhado antes da primeira fase sai com sombra preta.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Defaults() => SetGlobals(Palette.For("forest"), 0f);

        private static readonly int CaveId = Shader.PropertyToID("_VrCave");

        /// <summary>
        /// Clima de caverna no shader (cartão 77), de 0 a 1: sombra cinza-quente no lugar da azul, breu mais fundo
        /// no cenário e poças de luz quentes perto das tochas. As zonas de clima misturam o valor ao entrar e sair.
        /// </summary>
        public static void SetCave(float amount) => Shader.SetGlobalFloat(CaveId, Mathf.Clamp01(amount));

        /// <summary>Clima de caverna ligado agora (0 a 1).</summary>
        public static float Cave => Shader.GetGlobalFloat(CaveId);

        private static void SetGlobals(Palette.Biome biome, float night)
        {
            SetCave(biome.Underground ? 1f : 0f);
            Shader.SetGlobalColor("_VrShadowTint", Color.Lerp(biome.Shadow, biome.Shadow * 0.7f, night));
            Shader.SetGlobalColor("_VrFillTint", biome.Fill);
            Shader.SetGlobalTexture("_VrToyNoise", Noise());
        }

        /// <summary>Quanto da cor do sol do bioma entra na cor do sol do tema (o resto segue a hora do dia).</summary>
        private const float BiomeSunMix = 0.85f;
        private const float SmoothBias = 0.08f, SmoothNormalBias = 0.5f;   // folga mínima da sombra nas malhas lisas

        /// <summary>
        /// Liga a luz do bioma nos shaders (cor da sombra, preenchimento, ruído) e esquenta o sol do tema.
        /// O rumo do sol continua sendo o do tema (hora do dia); o hemisfério vem do LookSetup.
        /// </summary>
        public static void ApplyLight(Palette.Biome biome, Light sun, float dark)
        {
            var night = Mathf.Clamp01(dark);
            SetGlobals(biome, night);
            if (sun == null) return;
            sun.color = Color.Lerp(sun.color, biome.Sun, BiomeSunMix * (1f - night));
            sun.shadows = LightShadows.Soft;
            // Malhas lisas pedem um pouco mais de folga na sombra, senão listras aparecem no lado do sol.
            sun.shadowBias = Mathf.Max(sun.shadowBias, SmoothBias);
            sun.shadowNormalBias = Mathf.Max(sun.shadowNormalBias, SmoothNormalBias);
        }

        /// <summary>Textura de cenário pela cor: cinza vira pedra, marrom vira madeira, verde vira folha.</summary>
        public static Kind KindOf(Color color)
        {
            Color.RGBToHSV(color, out var h, out var s, out var v);
            if (s < 0.18f) return Kind.Stone;
            if (h > 0.02f && h < 0.13f && v < 0.8f) return Kind.Wood;
            if (h > 0.18f && h < 0.55f) return Kind.Leaf;
            return Kind.Plastic;
        }

        private static readonly Dictionary<Mesh, Mesh> Smoothed = new Dictionary<Mesh, Mesh>();
        private const int SmoothMaxVertices = 20000;
        private const float FlatFraction = 0.25f;   // altura menor que isto vezes a largura = peça chata

        /// <summary>
        /// Cópia lisa de um modelo facetado: vértices na mesma posição somam as normais, e o alfa da cor do vértice
        /// guarda a altura (0 pé, 1 topo) para o degradê. A silhueta não muda. Malha que não dá para ler volta igual.
        /// </summary>
        public static Mesh Smooth(Mesh source)
        {
            if (source == null || !source.isReadable || source.vertexCount > SmoothMaxVertices) return source;
            if (Smoothed.TryGetValue(source, out var done) && done != null) return done;
            var verts = source.vertices;
            var normals = source.normals;
            if (normals.Length != verts.Length) { Smoothed[source] = source; return source; }
            var mesh = Object.Instantiate(source);
            mesh.name = "smooth_" + source.name;
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1000f), Mathf.RoundToInt(p.y * 1000f), Mathf.RoundToInt(p.z * 1000f));
            for (var i = 0; i < verts.Length; i++)
            {
                var k = Key(verts[i]);
                sum[k] = (sum.TryGetValue(k, out var acc) ? acc : Vector3.zero) + normals[i];
            }
            var bounds = source.bounds;
            var flat = bounds.size.y < FlatFraction * Mathf.Max(bounds.size.x, bounds.size.z);
            var old = source.colors32;
            var colors = new Color32[verts.Length];
            for (var i = 0; i < verts.Length; i++)
            {
                var n = sum[Key(verts[i])];
                // Quina muito fechada (folha fina dos dois lados) fica com a normal original.
                normals[i] = n.sqrMagnitude > 0.04f ? n.normalized : normals[i];
                var c = old.Length == verts.Length ? old[i] : new Color32(255, 255, 255, 255);
                // Peça chata (disco, tapete, placa) não ganha degradê: ficaria toda com a cor do pé, mais escura.
                c.a = flat ? (byte)255 : (byte)Mathf.RoundToInt(255f * Mathf.InverseLerp(bounds.min.y, bounds.max.y, verts[i].y));
                colors[i] = c;
            }
            mesh.normals = normals;
            mesh.colors32 = colors;
            Smoothed[source] = mesh;
            return mesh;
        }

        /// <summary>
        /// Sombra de contato: mancha macia e escura no chão sob a peça, feita uma vez (peças paradas).
        /// size = largura e fundura em metros; a mancha é filha de parent e fica em ground (no mundo).
        /// </summary>
        public static GameObject ContactShadow(Transform parent, Vector3 ground, Vector2 size)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "ContactShadow";
            quad.transform.SetParent(parent, true);
            quad.transform.position = ground + Vector3.up * ContactLift;
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var p = parent != null ? parent.lossyScale : Vector3.one;
            quad.transform.localScale = new Vector3(size.x / Mathf.Max(p.x, 1e-4f), size.y / Mathf.Max(p.z, 1e-4f), 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = ContactMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return quad;
        }

        private static Material ContactMaterial()
        {
            if (_contact != null) return _contact;
            var color = ContactColor;
            color.a = ContactAlpha;
            _contact = new Material(Shader.Find("Sprites/Default")) { name = "ContactShadow", mainTexture = Soft(), color = color, renderQueue = 2900 };
            return _contact;
        }

        // Mancha redonda que esmaece até a borda.
        private static Texture2D Soft()
        {
            if (_soft != null) return _soft;
            const int n = 64;
            _soft = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "ContactSoft" };
            var px = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var dx = (x + 0.5f) / n * 2f - 1f;
                    var dy = (y + 0.5f) / n * 2f - 1f;
                    var t = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.2f) / 0.8f);
                    px[y * n + x] = new Color(1f, 1f, 1f, 1f - t * t * (3f - 2f * t));
                }
            _soft.SetPixels(px);
            _soft.Apply();
            return _soft;
        }

        /// <summary>
        /// Ruído que repete sem emenda: r = pinta fina, g = manchas, b = veio de madeira, a = pelo.
        /// Feito uma vez por código (nada de arquivo de imagem).
        /// </summary>
        public static Texture2D Noise()
        {
            if (_noise != null) return _noise;
            _noise = new Texture2D(NoiseSize, NoiseSize, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2,
                hideFlags = HideFlags.HideAndDontSave, name = "ToyNoise",
            };
            var px = new Color[NoiseSize * NoiseSize];
            for (var y = 0; y < NoiseSize; y++)
                for (var x = 0; x < NoiseSize; x++)
                {
                    float u = x / (float)NoiseSize, v = y / (float)NoiseSize;
                    var fine = Fbm(u, v, 16, 2);
                    var blotch = Fbm(u, v, 4, 3);
                    var warp = Fbm(u, v, 2, 2);
                    var wood = 0.5f + 0.5f * Mathf.Sin((u * 6f + warp * 1.5f) * Mathf.PI * 2f);
                    wood = Mathf.Lerp(wood, fine, 0.25f);
                    var fur = Fbm(u, v, 32, 2);
                    px[y * NoiseSize + x] = new Color(fine, blotch, wood, fur);
                }
            _noise.SetPixels(px);
            _noise.Apply(true);
            return _noise;
        }

        // Ruído de valor periódico (repete a cada 1 em u e v), somado em oitavas, de 0 a 1.
        private static float Fbm(float u, float v, int cells, int octaves)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (var o = 0; o < octaves; o++)
            {
                sum += amp * Value(u * cells, v * cells, cells);
                norm += amp;
                amp *= 0.5f;
                cells *= 2;
            }
            return sum / norm;
        }

        private static float Value(float x, float y, int period)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(x0, y0, period), b = Hash(x0 + 1, y0, period), c = Hash(x0, y0 + 1, period), d = Hash(x0 + 1, y0 + 1, period);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Hash(int x, int y, int period)
        {
            x = ((x % period) + period) % period;
            y = ((y % period) + period) % period;
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + period * 2147483);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }
    }
}
