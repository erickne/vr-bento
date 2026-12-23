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

        /// <summary>Material da cor pedida, compartilhado entre todas as peças dessa cor.</summary>
        public static Material Paint(Color color)
        {
            if (!Materials.TryGetValue(color, out var material) || material == null)
            {
                material = new Material(Resources.Load<Shader>("Shaders/LowPoly")) { color = color, enableInstancing = true };
                Materials[color] = material;
            }
            return material;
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
            return Place(part, parent, localPosition, localScale, color);
        }

        /// <summary>Cone de altura 1 e raio 0,5 antes da escala, com a base na posição pedida.</summary>
        public static GameObject Cone(Transform parent, Vector3 localPosition, Vector3 localScale, Color color)
        {
            var cone = new GameObject("Cone", typeof(MeshFilter), typeof(MeshRenderer));
            cone.GetComponent<MeshFilter>().sharedMesh = _cone != null ? _cone : (_cone = ConeMesh(7));
            return Place(cone, parent, localPosition, localScale, color);
        }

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
            Recolor(model, tint);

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

        private static GameObject Place(GameObject go, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Paint(color);
            return go;
        }

        private static void Recolor(GameObject model, Color? tint)
        {
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var originals = renderer.sharedMaterials;
                var paints = new Material[originals.Length];
                for (var i = 0; i < originals.Length; i++)
                {
                    var color = originals[i] != null && originals[i].HasProperty("_Color") ? originals[i].color : Color.gray;
                    if (tint.HasValue) color = Color.Lerp(color, new Color(tint.Value.r, tint.Value.g, tint.Value.b), tint.Value.a);
                    color.a = 1f;
                    paints[i] = Paint(color);
                }
                renderer.sharedMaterials = paints;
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

        /// <summary>
        /// Material do chão ajustado ao tema: a grama fica com cor e manchas (floresta);
        /// neve, pedra e areia usam só o claro e escuro da textura, mais suave, para não virar chiado.
        /// </summary>
        public static Material Ground(string theme)
        {
            var key = (theme ?? "").ToLowerInvariant();
            if (GroundsByTheme.TryGetValue(key, out var material) && material != null) return material;
            material = new Material(Ground());
            // detail = força da textura, hue = quanto da cor dela fica, soft = desfoque (mip), patches, snow.
            float detail = 0.8f, hue = 1f, soft = 0f, patches = 0f, snow = 0f, gloss = 0f, veins = 0f;
            // Tons das manchas: o padrão do shader é grama funda e grama seca.
            Color? dark = null, light = null;
            switch (key)
            {
                case "forest": patches = 1f; break;
                case "night": patches = 0.6f; break;
                case "mountain": detail = 0.32f; hue = 0f; soft = 2f; snow = 1f; break;
                case "cave": detail = 0.45f; hue = 0f; soft = 1.5f; break;
                case "lake": detail = 0.35f; hue = 0f; soft = 1.5f; break;
                // Deserto: areia lisa com dunas em manchas largas, mais escuras e mais claras.
                case "desert": detail = 0.28f; hue = 0f; soft = 2.5f; patches = 1f; dark = new Color(0.84f, 0.74f, 0.66f); light = new Color(1.10f, 1.05f, 0.92f); break;
                // Vulcão: rocha áspera com veios quentes.
                case "volcano": detail = 0.55f; hue = 0f; soft = 1f; patches = 0.6f; veins = 1f; dark = new Color(0.78f, 0.74f, 0.76f); light = new Color(1.10f, 1.00f, 0.98f); break;
                // Gelo: quase sem textura, brilhante; manchas azuis bem leves.
                case "ice": detail = 0.16f; hue = 0f; soft = 3f; snow = 0.4f; gloss = 1f; patches = 0.7f; dark = new Color(0.86f, 0.94f, 1.04f); light = new Color(1.06f, 1.04f, 1.00f); break;
                // Pântano: lama com poças mais escuras e partes secas.
                case "swamp": detail = 0.6f; hue = 0.35f; soft = 1f; patches = 1f; dark = new Color(0.66f, 0.78f, 0.66f); light = new Color(1.14f, 1.06f, 0.82f); break;
                // Nuvem: fofa e lisa, com manchas rosadas.
                case "clouds": detail = 0.14f; hue = 0f; soft = 3f; snow = 1f; patches = 0.8f; dark = new Color(1.02f, 0.84f, 0.93f); light = new Color(1.04f, 1.04f, 1.06f); break;
                default: patches = 0.4f; break;
            }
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
            GroundsByTheme[key] = material;
            return material;
        }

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
    }
}
