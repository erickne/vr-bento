using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Formas macias para personagens (cartão 68): bola lisa, caixa de cantos redondos, ovo, membro afinando e
    /// chifre. As malhas são feitas por código uma vez e guardadas; a cor dos vértices escurece a barriga e
    /// clareia o alto (e com gloss faz um brilho suave), para o boneco não parecer pilha de primitivas.
    /// </summary>
    public static class Shapes
    {
        private const int BallRings = 12;
        private const int BallSegments = 18;
        private const int BoxGrid = 5;          // quadradinhos por lado de cada face da caixa
        private const int LimbSegments = 12;
        private const int CapRings = 4;
        private const float ShadeLow = 0.8f;    // cor dos vértices na barriga
        private const float GlossLow = 0.74f;
        private const float GlossSpot = 0.16f;  // quanto o brilho soma no ponto mais claro
        private const float Brighten = 1.12f;   // compensa o escurecido para a cor média ficar a pedida
        private static readonly Vector3 GlossDir = new Vector3(0.35f, 0.8f, 0.5f).normalized;

        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        /// <summary>Bola lisa de diâmetro size (por eixo) com centro em localPosition.</summary>
        public static GameObject Ball(Transform parent, Vector3 localPosition, Vector3 size, Color color, bool gloss = false) =>
            Place("Ball", Cached("ball" + gloss, () => Revolve(BallProfile(0f), gloss)), parent, localPosition, size, color);

        /// <summary>Ovo: como a bola, mas taper > 0 alarga embaixo e afina em cima (barriga de boneco, cabeça de bicho).</summary>
        public static GameObject Egg(Transform parent, Vector3 localPosition, Vector3 size, float taper, Color color, bool gloss = false)
        {
            var k = Mathf.Round(taper * 20f) / 20f;
            return Place("Egg", Cached("egg" + k + gloss, () => Revolve(BallProfile(k), gloss)), parent, localPosition, size, color);
        }

        /// <summary>Caixa de tamanho size com cantos arredondados de raio round (metros).</summary>
        public static GameObject Box(Transform parent, Vector3 localPosition, Vector3 size, float round, Color color, bool gloss = false)
        {
            var r = new Vector3(Q(round / Mathf.Max(size.x, 0.001f)), Q(round / Mathf.Max(size.y, 0.001f)), Q(round / Mathf.Max(size.z, 0.001f)));
            r = Vector3.Min(r, Vector3.one * 0.5f);
            return Place("Box", Cached($"box{r.x}_{r.y}_{r.z}{gloss}", () => RoundBox(r, gloss)), parent, localPosition, size, color);
        }

        /// <summary>Membro pendurado: começa em top e desce length metros, com raio topRadius no alto e bottomRadius embaixo.</summary>
        public static GameObject Limb(Transform parent, Vector3 top, float length, float topRadius, float bottomRadius, Color color)
        {
            var key = $"limb{Mathf.RoundToInt(length * 200f)}_{Mathf.RoundToInt(topRadius * 400f)}_{Mathf.RoundToInt(bottomRadius * 400f)}";
            var mesh = Cached(key, () => Revolve(LimbProfile(length, topRadius, bottomRadius), false));
            return Place("Limb", mesh, parent, top, Vector3.one, color);
        }

        /// <summary>Chifre ou espinho de altura height e raio radius na base, apontando para +Y a partir de localPosition.</summary>
        public static GameObject Spike(Transform parent, Vector3 localPosition, float height, float radius, Color color) =>
            Place("Spike", Cached("spike", () => Revolve(SpikeProfile(), false)), parent, localPosition, new Vector3(radius * 2f, height, radius * 2f), color);

        // ---------- Montagem ----------

        private static GameObject Place(string name, Mesh mesh, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var bright = new Color(Mathf.Min(1f, color.r * Brighten), Mathf.Min(1f, color.g * Brighten), Mathf.Min(1f, color.b * Brighten), 1f);
            go.GetComponent<MeshRenderer>().sharedMaterial = Art.Paint(bright);
            return go;
        }

        /// <summary>Troca a cor de uma peça feita aqui (ou por Art.Part), mantendo a compensação do sombreado.</summary>
        public static void Repaint(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            var shaded = renderer.GetComponent<MeshFilter>()?.sharedMesh?.colors32?.Length > 0;
            var k = shaded ? Brighten : 1f;
            renderer.sharedMaterial = Art.Paint(new Color(Mathf.Min(1f, color.r * k), Mathf.Min(1f, color.g * k), Mathf.Min(1f, color.b * k), 1f));
        }

        private static float Q(float v) => Mathf.Round(v * 50f) / 50f;

        private static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (Meshes.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            mesh = make();
            mesh.name = key;
            Meshes[key] = mesh;
            return mesh;
        }

        private static Color32 Shade(Vector3 n, bool gloss)
        {
            var up = n.y * 0.5f + 0.5f;
            float v;
            if (gloss)
            {
                var spot = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, GlossDir)), 6f);
                v = GlossLow + (1f - GlossLow - GlossSpot) * up + GlossSpot * spot;
            }
            else v = ShadeLow + (1f - ShadeLow) * Mathf.Sqrt(up);
            var b = (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
            return new Color32(b, b, b, 255);
        }

        // ---------- Perfis de revolução (x = raio, y = altura) ----------

        // Bola de diâmetro 1; taper alarga a metade de baixo e afina a de cima.
        private static List<Vector2> BallProfile(float taper)
        {
            var points = new List<Vector2>();
            for (var i = 0; i <= BallRings; i++)
            {
                var a = Mathf.PI * i / BallRings;              // 0 = topo, pi = fundo
                var y = Mathf.Cos(a) * 0.5f;
                var r = Mathf.Sin(a) * 0.5f * (1f - taper * y * 1.2f);
                points.Add(new Vector2(r, y));
            }
            return points;
        }

        private static List<Vector2> LimbProfile(float length, float r0, float r1)
        {
            var points = new List<Vector2>();
            for (var i = 0; i <= CapRings; i++)
            {
                var a = Mathf.PI * 0.5f * i / CapRings;        // tampa de cima
                points.Add(new Vector2(Mathf.Sin(a) * r0, Mathf.Cos(a) * r0));
            }
            for (var i = 1; i <= CapRings; i++)
            {
                var a = Mathf.PI * 0.5f + Mathf.PI * 0.5f * i / CapRings;   // tampa de baixo
                points.Add(new Vector2(Mathf.Sin(a) * r1, -length + Mathf.Cos(a) * r1));
            }
            return points;
        }

        // Altura 1, raio 0,5 na base, barriga leve e ponta redonda.
        private static List<Vector2> SpikeProfile()
        {
            var points = new List<Vector2> { new Vector2(0f, 1f) };
            const int steps = 6;
            for (var i = 1; i <= steps; i++)
            {
                var t = (float)i / steps;
                var y = 1f - t;
                var r = 0.5f * Mathf.Pow(t, 0.8f) * (1f + 0.15f * Mathf.Sin(t * Mathf.PI));
                points.Add(new Vector2(Mathf.Min(0.5f, r), y));
            }
            points.Add(new Vector2(0f, 0f));
            return points;
        }

        // Gira o perfil em volta do eixo Y; normais calculadas e sombreado nos vértices.
        private static Mesh Revolve(List<Vector2> profile, bool gloss)
        {
            var segments = profile.Count > 10 ? BallSegments : LimbSegments;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var i = 0; i < profile.Count; i++)
                for (var s = 0; s <= segments; s++)
                {
                    var a = Mathf.PI * 2f * s / segments;
                    vertices.Add(new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x));
                }
            var row = segments + 1;
            for (var i = 0; i < profile.Count - 1; i++)
                for (var s = 0; s < segments; s++)
                {
                    int a = i * row + s, b = a + 1, c = a + row, d = c + 1;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    triangles.Add(b); triangles.Add(d); triangles.Add(c);
                }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            // A costura (s = 0 e s = segments) tem vértices repetidos: iguala as normais para não aparecer risco.
            var normals = mesh.normals;
            for (var i = 0; i < profile.Count; i++)
            {
                var n = (normals[i * row] + normals[i * row + segments]).normalized;
                normals[i * row] = normals[i * row + segments] = n;
            }
            mesh.normals = normals;
            var colors = new Color32[vertices.Count];
            for (var i = 0; i < colors.Length; i++) colors[i] = Shade(normals[i], gloss);
            mesh.colors32 = colors;
            mesh.RecalculateBounds();
            return mesh;
        }

        // Cubo de lado 1 com cantos arredondados; r é o raio por eixo (em fração do lado), para ficar redondo depois da escala.
        private static Mesh RoundBox(Vector3 r, bool gloss)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var inner = Vector3.one * 0.5f - r;
            var dirs = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var n in dirs)
            {
                var u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                var v = Vector3.Cross(n, u);
                var start = vertices.Count;
                for (var i = 0; i <= BoxGrid; i++)
                    for (var j = 0; j <= BoxGrid; j++)
                    {
                        var p = n * 0.5f + u * (i / (float)BoxGrid - 0.5f) + v * (j / (float)BoxGrid - 0.5f);
                        var c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        var d = p - c;
                        // Direção do canto medida em "raios" de cada eixo, para virar quarto de círculo depois da escala.
                        var e = new Vector3(r.x > 0f ? d.x / r.x : 0f, r.y > 0f ? d.y / r.y : 0f, r.z > 0f ? d.z / r.z : 0f);
                        if (e.sqrMagnitude < 1e-6f) e = n;
                        e.Normalize();
                        vertices.Add(c + Vector3.Scale(e, r));
                        normals.Add(e);
                    }
                for (var i = 0; i < BoxGrid; i++)
                    for (var j = 0; j < BoxGrid; j++)
                    {
                        int a = start + i * (BoxGrid + 1) + j, b = a + 1, c = a + BoxGrid + 1, d = c + 1;
                        triangles.Add(a); triangles.Add(c); triangles.Add(b);
                        triangles.Add(b); triangles.Add(c); triangles.Add(d);
                    }
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            var colors = new Color32[vertices.Count];
            for (var i = 0; i < colors.Length; i++) colors[i] = Shade(normals[i], gloss);
            mesh.colors32 = colors;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
