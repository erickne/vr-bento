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
            // Os números de cada tema moram no ThemeDef (BuiltinThemes ou themes.json).
            var style = ThemeRegistry.Get(key).Ground;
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
