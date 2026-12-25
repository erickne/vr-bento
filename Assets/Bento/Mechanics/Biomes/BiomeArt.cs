using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Pequenos ajudantes de visual e de argumentos usados pelas peças dos biomas.</summary>
    internal static class BiomeArt
    {
        /// <summary>Tamanho de uma célula do mapa, em metros (os argumentos "size=LxC" vêm em células).</summary>
        public const float CellMeters = 2f;
        /// <summary>Lados das malhas de revolução: liso o bastante de perto, barato no iPad.</summary>
        private const int LatheSides = 14;
        /// <summary>Teto de partículas de um emissor de peça (o iPad agradece).</summary>
        public const int MaxParticles = 40;

        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        /// <summary>Lê "size=LxC" (largura x comprimento, em células) e devolve metros. Valor ruim vira o padrão.</summary>
        public static Vector2 Size(Params args, Vector2 cells)
        {
            var text = args.GetString("size", "");
            var parts = text.ToLowerInvariant().Split('x');
            if (parts.Length == 2
                && float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w)
                && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var l)
                && w > 0f && l > 0f)
                cells = new Vector2(w, l);
            return cells * CellMeters;
        }

        /// <summary>Lê uma lista de números separados por vírgula ("6,0,2"); o que faltar ou for ruim fica 0.</summary>
        public static float[] List(string text, int count)
        {
            var result = new float[count];
            var parts = (text ?? "").Split(',');
            for (var i = 0; i < count && i < parts.Length; i++)
                float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out result[i]);
            return result;
        }

        /// <summary>Pinta todas as partes visuais de um objeto com a mesma cor.</summary>
        public static void Tint(GameObject root, Color color)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = Art.Paint(color);
        }

        /// <summary>Uma esfera "nuvem" branca para os visuais fofos.</summary>
        public static GameObject Puff(Transform parent, Vector3 at, float size, Color color) =>
            Art.Part(PrimitiveType.Sphere, parent, at, new Vector3(size, size * 0.75f, size), color);

        /// <summary>Tira a sombra de uma peça (fumaça, brilho, água fina: sombra deles suja o chão).</summary>
        public static GameObject NoShadow(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Curva suave de 0 a 1 (começa e termina devagar).</summary>
        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>Sai rápido e chega devagar (queda de "boing" sem quicar).</summary>
        public static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }

        /// <summary>Passa um pouco do fim e volta (estica e amassa ao aparecer).</summary>
        public static float Overshoot(float t)
        {
            t = Mathf.Clamp01(t);
            const float s = 1.9f;
            t -= 1f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }

        // ---- Malhas feitas por código (cache estático de malha é permitido) ----

        /// <summary>
        /// Peça de revolução: o perfil (x = raio, y = altura) gira em volta do eixo y. Malha guardada pelo nome.
        /// Pontos de raio zero fecham a ponta.
        /// </summary>
        public static GameObject Lathe(string key, Vector2[] profile, Transform parent, Vector3 at, Vector3 scale, Color color)
        {
            if (!Meshes.TryGetValue(key, out var mesh) || mesh == null) Meshes[key] = mesh = LatheMesh(key, profile);
            var go = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = Art.Paint(color);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = scale;
            return go;
        }

        private static Mesh LatheMesh(string name, Vector2[] profile)
        {
            var rings = profile.Length;
            var vertices = new Vector3[rings * (LatheSides + 1)];
            var triangles = new List<int>();
            for (var r = 0; r < rings; r++)
                for (var s = 0; s <= LatheSides; s++)
                {
                    var a = s * Mathf.PI * 2f / LatheSides;
                    vertices[r * (LatheSides + 1) + s] = new Vector3(Mathf.Cos(a) * profile[r].x, profile[r].y, Mathf.Sin(a) * profile[r].x);
                }
            for (var r = 0; r < rings - 1; r++)
                for (var s = 0; s < LatheSides; s++)
                {
                    int a = r * (LatheSides + 1) + s, b = a + 1, c = a + LatheSides + 1, d = c + 1;
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                    triangles.Add(b); triangles.Add(c); triangles.Add(d);
                }
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Gota comprida de ponta para baixo: ponta em y=0, raiz em y=1, raio máximo 0,5.</summary>
        public static readonly Vector2[] DropProfile =
        {
            new Vector2(0f, 0f), new Vector2(0.06f, 0.08f), new Vector2(0.14f, 0.3f), new Vector2(0.24f, 0.55f),
            new Vector2(0.34f, 0.76f), new Vector2(0.42f, 0.9f), new Vector2(0.4f, 0.98f), new Vector2(0f, 1.02f),
        };

        /// <summary>Coluna de água com topo arredondado: base em y=0, topo em y=1, raio 0,5.</summary>
        public static readonly Vector2[] ColumnProfile =
        {
            new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0.46f, 0.5f), new Vector2(0.48f, 0.82f),
            new Vector2(0.44f, 0.92f), new Vector2(0.32f, 0.98f), new Vector2(0.16f, 1.01f), new Vector2(0f, 1.02f),
        };

        /// <summary>Boca de pedra (cratera baixa) com borda: diâmetro 1 por fora, buraco de 0,6.</summary>
        public static readonly Vector2[] RimProfile =
        {
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0.12f), new Vector2(0.44f, 0.3f), new Vector2(0.36f, 0.34f),
            new Vector2(0.3f, 0.28f), new Vector2(0.28f, 0.12f), new Vector2(0f, 0.1f),
        };

        /// <summary>Chama: base redonda e ponta fina; base em y=0, ponta em y=1.</summary>
        public static readonly Vector2[] FlameProfile =
        {
            new Vector2(0f, 0f), new Vector2(0.36f, 0.08f), new Vector2(0.46f, 0.24f), new Vector2(0.38f, 0.48f),
            new Vector2(0.22f, 0.72f), new Vector2(0.08f, 0.9f), new Vector2(0f, 1f),
        };

        /// <summary>Anel fino (rosquinha) de diâmetro 1: funil de vento, onda do gongo, aro de aviso.</summary>
        public static readonly Vector2[] RingProfile = MakeRing();

        private static Vector2[] MakeRing()
        {
            var p = new Vector2[9];
            for (var i = 0; i < p.Length; i++)
            {
                var a = i * Mathf.PI * 2f / (p.Length - 1);
                p[i] = new Vector2(0.5f + Mathf.Cos(a) * 0.035f, Mathf.Sin(a) * 0.06f);
            }
            return p;
        }

        /// <summary>Folha retangular de lado 1 dividida em quadradinhos, para a água e a lava ondularem.</summary>
        public static GameObject Sheet(string key, int cellsX, int cellsZ, Transform parent, Vector3 at, Vector2 size, Material material)
        {
            key = $"{key}_{cellsX}x{cellsZ}";
            if (!Meshes.TryGetValue(key, out var mesh) || mesh == null) Meshes[key] = mesh = SheetMesh(key, cellsX, cellsZ);
            var go = new GameObject("Sheet", typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = new Vector3(size.x, 1f, size.y);
            return go;
        }

        // A água do jogo lê a cor dos vértices como "margem": as bordas da folha ganham espuma (crosta na lava).
        private static Mesh SheetMesh(string name, int nx, int nz)
        {
            nx = Mathf.Max(1, nx); nz = Mathf.Max(1, nz);
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (var z = 0; z < nz; z++)
                for (var x = 0; x < nx; x++)
                {
                    var start = vertices.Count;
                    var shore = new Color(x == 0 ? 1f : 0f, x == nx - 1 ? 1f : 0f, z == 0 ? 1f : 0f, z == nz - 1 ? 1f : 0f);
                    for (var k = 0; k < 4; k++)
                    {
                        int dx = k == 1 || k == 2 ? 1 : 0, dz = k >= 2 ? 1 : 0;
                        vertices.Add(new Vector3((x + dx) / (float)nx - 0.5f, 0f, (z + dz) / (float)nz - 0.5f));
                        uvs.Add(new Vector2(dx, dz));
                        colors.Add(shore);
                    }
                    triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 1);
                    triangles.Add(start + 1); triangles.Add(start + 3); triangles.Add(start + 2);
                }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1f, 0.5f, 1f));
            return mesh;
        }

        private static readonly Dictionary<string, Material> Liquids = new Dictionary<string, Material>();

        /// <summary>
        /// Líquido das manchas (lava, lama, areia movediça): o sombreador da água com cores e ritmo próprios.
        /// glow 1 = brilha sozinho (lava); glint 0 = fosco (areia, lama). Guardado pelo nome.
        /// </summary>
        public static Material Liquid(string key, Color shallow, Color deep, Color edge, float glow, float waves, float glint, float height)
        {
            if (Liquids.TryGetValue(key, out var material) && material != null) return material;
            material = new Material(Art.Water(shallow, deep)) { name = "Liquid_" + key };
            material.SetColor("_Shallow", shallow);
            material.SetColor("_Deep", deep);
            material.SetColor("_FoamColor", edge);
            material.SetFloat("_Glow", glow);
            material.SetFloat("_WaveSpeed", waves);
            material.SetFloat("_Glint", glint);
            material.SetFloat("_WaveHeight", height);
            material.SetFloat("_Foam", 0.8f);
            material.SetFloat("_FoamWidth", 0.22f);
            Liquids[key] = material;
            return material;
        }

        // ---- Partículas ----

        /// <summary>
        /// Emissor de partículas quadradinhas (mesmo material do ambiente). rate = por segundo (0 = parado; quem usa
        /// liga e desliga mudando a emissão). speed sai para cima (y) e espalha em xz; gravity puxa para baixo.
        /// </summary>
        public static ParticleSystem Particles(Transform parent, Vector3 at, Color color, float size, float life,
            float rate, Vector3 speed, float radius, float gravity = 0f, int max = MaxParticles)
        {
            var go = new GameObject("Particles", typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Clamp(max, 1, MaxParticles);
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
            main.startColor = color;
            main.startSpeed = 0f;
            main.gravityModifier = gravity / 9.81f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = Mathf.Max(0.01f, radius);
            shape.rotation = new Vector3(90f, 0f, 0f);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-speed.x, speed.x);
            velocity.y = new ParticleSystem.MinMaxCurve(speed.y * 0.7f, speed.y);
            velocity.z = new ParticleSystem.MinMaxCurve(-speed.z, speed.z);
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var grow = ps.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.3f));
            Soften(ps, color, size, gravity);
            ps.Play();
            return ps;
        }

        private const float EmberMaxM = 0.2f;     // até este tamanho, cor quente vira brasa que brilha
        private const float PuffMinM = 0.2f;      // deste tamanho para cima, sem gravidade, vira nuvem (fumaça, vapor)
        private const float PuffGrow = 1.6f;      // a nuvem macia parece menor que a bola antiga: cresce um pouco
        private const float DotGrow = 1.5f;       // idem para o ponto macio

        // Desenho do kit de efeitos (cartão 97), escolhido pelo jeito da partícula: brasa quente brilha,
        // fumaça e vapor viram nuvem fofa que pega a luz do nível e vai com o vento, o resto vira ponto macio.
        private static void Soften(ParticleSystem ps, Color color, float size, float gravity)
        {
            var main = ps.main;
            var ember = color.r > 0.9f && color.g < 0.85f && color.b < 0.5f && size < EmberMaxM;
            var puff = !ember && size >= PuffMinM && Mathf.Abs(gravity) < 0.5f;
            if (ember)
            {
                main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f * DotGrow, size * 1.2f * DotGrow);
                Fx.Style(ps, Fx.Look.Dot, false, true, Fx.NoGround, 0.3f, 1.5f);
                FxEmitter.Attach(ps, windy: true);
                return;
            }
            if (puff)
            {
                main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f * PuffGrow, size * 1.2f * PuffGrow);
                var spin = ps.rotationOverLifetime;
                spin.enabled = true;
                spin.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.2f + size * 0.3f;
                noise.frequency = 0.5f;
                noise.damping = true;
                noise.quality = ParticleSystemNoiseQuality.Low;
                // Cresce mais devagar no fim e some mais cedo: nuvem que se desfaz, não bola que estoura.
                var grow = ps.sizeOverLifetime;
                grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.4f, 1.1f), new Keyframe(1f, 1.6f)));
                var fade = ps.colorOverLifetime;
                fade.color = Fx.Fade(1f, 0.15f, 0.5f);
                Fx.Style(ps, Fx.Look.Puff, true, false);
                FxEmitter.Attach(ps, windy: true);
                return;
            }
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f * DotGrow, size * 1.2f * DotGrow);
            Fx.Style(ps, Fx.Look.Dot, true, false, Fx.NoGround, 0f, 1.1f);
            FxEmitter.Attach(ps);
        }

        private static readonly System.Collections.Generic.Dictionary<Color, Material> Mists = new System.Collections.Generic.Dictionary<Color, Material>();

        /// <summary>Material semitransparente (vento, névoa): a cor com alfa, sem luz nem contorno. Fica em cache por cor.</summary>
        public static Material Mist(Color color)
        {
            if (Mists.TryGetValue(color, out var m) && m != null) return m;
            m = new Material(Ambient.ParticleMaterial()) { color = color, renderQueue = 3000 };
            Mists[color] = m;
            return m;
        }

        /// <summary>Bola de poucos lados (diâmetro 1), para partículas redondas e baratas.</summary>
        public static Mesh BallMesh()
        {
            const string key = "Ball";
            if (Meshes.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            var profile = new Vector2[7];
            for (var i = 0; i < profile.Length; i++)
            {
                var a = Mathf.PI * i / (profile.Length - 1);
                profile[i] = new Vector2(Mathf.Sin(a) * 0.5f, 0.5f - Mathf.Cos(a) * 0.5f - 0.5f);
            }
            Meshes[key] = mesh = LatheMesh(key, profile);
            return mesh;
        }

        /// <summary>Liga ou desliga a emissão (as partículas que já saíram terminam a vida).</summary>
        public static void Rate(ParticleSystem ps, float perSecond)
        {
            if (ps == null) return;
            // Emissor do kit: o pedido passa pela qualidade e pelo teto de partículas do nível.
            var fx = ps.GetComponent<FxEmitter>();
            if (fx != null) { fx.BaseRate = perSecond; return; }
            var emission = ps.emission;
            emission.rateOverTime = perSecond;
        }

        /// <summary>Solta n partículas de uma vez, como um respingo.</summary>
        public static void Puff(ParticleSystem ps, int n)
        {
            if (ps != null) ps.Emit(Mathf.Clamp(n, 1, MaxParticles));
        }

        /// <summary>Peça brilhante (fogo, lava, cristal): sem contorno e sem sombra, para não parecer plástico.</summary>
        public static GameObject Glowing(GameObject go)
        {
            NoShadow(go);
            foreach (var renderer in go.GetComponentsInChildren<Renderer>())
            {
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                block.SetFloat("_Outline", 0f);
                renderer.SetPropertyBlock(block);
            }
            return go;
        }
    }
}
