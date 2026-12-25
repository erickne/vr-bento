using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Malhas macias das peças de pegar (cartão 100): porca, engrenagem, coração, cristal, estrela, raio. Uma malha
    /// por tipo, em cache, já em metros e em pé (o giro do Vida é no eixo y). A cor do vértice escurece os fundos
    /// (furo, pé) e o alfa guarda a altura, para um material só por tipo dar conta do degradê.
    /// </summary>
    internal static class PecaMesh
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        private const float PillowTilt = 0.8f;   // quanto a normal da beirada deita para fora (0 = chapa, 1 = bem gordo)

        /// <summary>Porca sextavada com furo, em pé no plano xy. 96 triângulos.</summary>
        public static Mesh Nut()
        {
            if (Made("nut", out var mesh)) return mesh;
            // Doze pontos: seis quinas e seis meios de face (a normal lisa arredonda as quinas).
            var outline = new List<Vector2>();
            for (var i = 0; i < 12; i++)
            {
                var a = i * Mathf.PI / 6f;
                var r = i % 2 == 0 ? 0.2f : 0.2f * Mathf.Cos(Mathf.PI / 6f);
                outline.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            return Keep("nut", Ring("pecaNut", outline, 0.085f, 0.055f, 0.66f));
        }

        /// <summary>Engrenagem de oito dentes redondos com furo, em pé no plano xy. 256 triângulos.</summary>
        public static Mesh Gear()
        {
            if (Made("gear", out var mesh)) return mesh;
            const int teeth = 8;
            const float tip = 0.37f, root = 0.27f;
            var outline = new List<Vector2>();
            for (var j = 0; j < teeth; j++)
            {
                var a = j * 360f / teeth;
                outline.Add(Polar(a - 16f, root));
                outline.Add(Polar(a - 8f, tip));
                outline.Add(Polar(a + 8f, tip));
                outline.Add(Polar(a + 16f, root));
            }
            return Keep("gear", Ring("pecaGear", outline, 0.11f, 0.06f, 0.6f));
        }

        /// <summary>Coração de verdade (curva do coração), gordinho no meio. 160 triângulos.</summary>
        public static Mesh Heart()
        {
            if (Made("heart", out var mesh)) return mesh;
            const int points = 20;
            const float scale = 0.0185f;   // a curva vai de -16 a 16: 0,59 m de largura
            var outline = new List<Vector2>();
            for (var i = 0; i < points; i++)
            {
                var t = i * Mathf.PI * 2f / points;
                var s = Mathf.Sin(t);
                var x = 16f * s * s * s;
                var y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                outline.Add(new Vector2(x, y + 2.5f) * scale);
            }
            return Keep("heart", Pillow("pecaHeart", outline, new Vector2(0f, 0.03f), 0.11f, 0.04f, 0.82f));
        }

        /// <summary>Estrela de cinco pontas gordinha. 80 triângulos.</summary>
        public static Mesh Star(float outerM = 0.5f)
        {
            var key = "star" + Mathf.RoundToInt(outerM * 100f);
            if (Made(key, out var mesh)) return mesh;
            var outline = new List<Vector2>();
            for (var i = 0; i < 10; i++) outline.Add(Polar(90f + i * 36f, i % 2 == 0 ? outerM : outerM * 0.48f));
            return Keep(key, Pillow("pecaStar", outline, Vector2.zero, outerM * 0.26f, outerM * 0.07f, 0.85f));
        }

        /// <summary>Raio em zigue-zague, gordinho. 56 triângulos.</summary>
        public static Mesh Bolt()
        {
            if (Made("bolt", out var mesh)) return mesh;
            // Em volta de (0.02, 0.01), de onde se vê o contorno inteiro (a almofada precisa disso).
            var outline = new List<Vector2>
            {
                new Vector2(0.02f, 0.38f), new Vector2(-0.17f, -0.045f), new Vector2(-0.01f, -0.045f), new Vector2(-0.09f, -0.38f),
                new Vector2(0.19f, 0.07f), new Vector2(0.07f, 0.07f), new Vector2(0.19f, 0.38f),
            };
            return Keep("bolt", Pillow("pecaBolt", outline, new Vector2(0.02f, 0.01f), 0.09f, 0.045f, 0.85f));
        }

        /// <summary>Cristal de seis lados, liso entre as faces; o pé mais escuro. 48 triângulos.</summary>
        public static Mesh Crystal(Color foot)
        {
            if (Made("crystal", out var mesh)) return mesh;
            return Keep("crystal", Turn("pecaCrystal", 6, false,
                (0f, -0.28f, foot), (0.12f, -0.1f, foot), (0.19f, 0.02f, Color.Lerp(foot, Color.white, 0.5f)), (0.11f, 0.24f, Color.white), (0f, 0.42f, Color.white)));
        }

        /// <summary>Pedra de fogo: gota com a ponta de chama; o pé mais escuro. 80 triângulos.</summary>
        public static Mesh Firestone(Color foot)
        {
            if (Made("firestone", out var mesh)) return mesh;
            return Keep("firestone", Turn("pecaFirestone", 8, false,
                (0f, -0.18f, foot), (0.15f, -0.13f, foot), (0.21f, 0f, foot), (0.17f, 0.11f, Color.Lerp(foot, Color.white, 0.6f)),
                (0.07f, 0.22f, Color.white), (0f, 0.36f, Color.white)));
        }

        /// <summary>Bala embrulhada, deitada no eixo x: bola no meio (cor ball) e papel torcido nas pontas. 128 triângulos.</summary>
        public static Mesh Candy(Color ball)
        {
            if (Made("candy", out var mesh)) return mesh;
            var paper = Color.white;
            return Keep("candy", Turn("pecaCandy", 8, true,
                (0f, -0.44f, paper), (0.12f, -0.46f, paper), (0.035f, -0.2f, paper), (0.12f, -0.15f, ball), (0.18f, 0f, ball),
                (0.12f, 0.15f, ball), (0.035f, 0.2f, paper), (0.12f, 0.46f, paper), (0f, 0.44f, paper)));
        }

        /// <summary>Joia redonda de oito gomos, para os tipos sem desenho próprio. 80 triângulos.</summary>
        public static Mesh Gem()
        {
            if (Made("gem", out var mesh)) return mesh;
            var foot = new Color(0.7f, 0.7f, 0.7f);
            return Keep("gem", Turn("pecaGem", 8, false,
                (0f, -0.2f, foot), (0.13f, -0.15f, foot), (0.2f, 0f, Color.white), (0.15f, 0.13f, Color.white), (0.07f, 0.19f, Color.white), (0f, 0.2f, Color.white)));
        }

        /// <summary>
        /// Pedestal de torno (pé largo, cintura e tampo) com o aro de cima na cor rim. Fica dentro do cilindro de antes:
        /// raio radiusM e altura heightM, com o pé em y = 0.
        /// </summary>
        public static void Pedestal(Transform parent, float radiusM, float heightM, Color stone, Color rim)
        {
            float r = radiusM, h = heightM, lip = Mathf.Min(0.07f, h * 0.2f);
            Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(r, 0f), new Vector2(r, lip * 0.6f), new Vector2(r * 0.8f, lip * 1.6f),
                new Vector2(r * 0.72f, h - lip * 2f), new Vector2(r * 0.9f, h - lip), new Vector2(0f, h - lip),
            }), parent, Vector3.zero, stone);
            Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, h - lip), new Vector2(r * 0.95f, h - lip), new Vector2(r, h - lip * 0.5f), new Vector2(r * 0.95f, h), new Vector2(0f, h),
            }), parent, Vector3.zero, rim);
        }

        private static Vector2 Polar(float degrees, float radius)
        {
            var a = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }

        private static bool Made(string key, out Mesh mesh) => Cache.TryGetValue(key, out mesh) && mesh != null;

        private static Mesh Keep(string key, Mesh mesh)
        {
            mesh.hideFlags = HideFlags.DontSave;
            Cache[key] = mesh;
            return mesh;
        }

        // ---- Construtores ----

        // Rascunho de malha: cada triângulo se vira sozinho para o lado das normais dos seus vértices.
        private sealed class Draft
        {
            public readonly List<Vector3> Verts = new List<Vector3>();
            public readonly List<Vector3> Norms = new List<Vector3>();
            public readonly List<Color> Tints = new List<Color>();
            public readonly List<int> Tris = new List<int>();

            public int Add(Vector3 p, Vector3 n, Color tint)
            {
                Verts.Add(p); Norms.Add(n.normalized); Tints.Add(tint);
                return Verts.Count - 1;
            }

            public void Tri(int a, int b, int c)
            {
                var face = Vector3.Cross(Verts[b] - Verts[a], Verts[c] - Verts[a]);
                if (face.sqrMagnitude < 1e-14f) return;
                if (Vector3.Dot(face, Norms[a] + Norms[b] + Norms[c]) >= 0f) { Tris.Add(a); Tris.Add(b); Tris.Add(c); }
                else { Tris.Add(a); Tris.Add(c); Tris.Add(b); }
            }

            public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

            public Mesh Bake(string name)
            {
                float bottom = float.MaxValue, top = float.MinValue;
                foreach (var v in Verts) { bottom = Mathf.Min(bottom, v.y); top = Mathf.Max(top, v.y); }
                var colors = new Color32[Verts.Count];
                for (var i = 0; i < colors.Length; i++)
                {
                    Color32 c = Tints[i];
                    c.a = (byte)Mathf.RoundToInt(255f * Mathf.InverseLerp(bottom, top, Verts[i].y));
                    colors[i] = c;
                }
                var mesh = new Mesh { name = name };
                mesh.SetVertices(Verts);
                mesh.SetNormals(Norms);
                mesh.colors32 = colors;
                mesh.SetTriangles(Tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // Normal para fora de cada ponto de um contorno (em qualquer sentido de volta).
        private static Vector2[] Outward(IList<Vector2> outline)
        {
            var area = 0f;
            for (var i = 0; i < outline.Count; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % outline.Count];
                area += p.x * q.y - q.x * p.y;
            }
            var sign = area >= 0f ? 1f : -1f;
            var normals = new Vector2[outline.Count];
            for (var i = 0; i < outline.Count; i++)
            {
                var along = outline[(i + 1) % outline.Count] - outline[(i + outline.Count - 1) % outline.Count];
                normals[i] = new Vector2(along.y, -along.x).normalized * sign;
            }
            return normals;
        }

        // Chapa com furo redondo no meio (porca, engrenagem), no plano xy, com a beirada de normal deitada (gordinha).
        // holeTint escurece o furo.
        private static Mesh Ring(string name, IList<Vector2> outline, float holeM, float halfThickM, float holeTint)
        {
            var draft = new Draft();
            var outward = Outward(outline);
            var dark = new Color(holeTint, holeTint, holeTint);
            var count = outline.Count;
            for (var i = 0; i < count; i++)
            {
                Vector3 p = outline[i], n = outward[i] * PillowTilt;
                Vector3 radial = ((Vector2)p).normalized;
                var q = radial * holeM;
                draft.Add(p + Vector3.forward * halfThickM, n + Vector3.forward, Color.white);
                draft.Add(p + Vector3.back * halfThickM, n + Vector3.back, Color.white);
                draft.Add(q + Vector3.forward * halfThickM, -radial * PillowTilt + Vector3.forward, dark);
                draft.Add(q + Vector3.back * halfThickM, -radial * PillowTilt + Vector3.back, dark);
            }
            for (var i = 0; i < count; i++)
            {
                int a = i * 4, b = (i + 1) % count * 4;
                draft.Quad(a, b, b + 2, a + 2);          // face da frente
                draft.Quad(a + 1, b + 1, b + 3, a + 3);  // face de trás
                draft.Quad(a, b, b + 1, a + 1);          // beirada de fora
                draft.Quad(a + 2, b + 2, b + 3, a + 3);  // parede do furo
            }
            return draft.Bake(name);
        }

        // Almofada: o contorno no plano xy, fino na beirada e gordo no meio. center precisa enxergar o contorno inteiro.
        private static Mesh Pillow(string name, IList<Vector2> outline, Vector2 center, float halfThickM, float edgeHalfM, float edgeTint)
        {
            const float inner = 0.55f;   // o anel de dentro, como fração do contorno
            var draft = new Draft();
            var outward = Outward(outline);
            var edge = new Color(edgeTint, edgeTint, edgeTint);
            var count = outline.Count;
            Vector3 c = center;
            for (var i = 0; i < count; i++)
            {
                Vector3 p = outline[i], n = outward[i];
                var mid = Vector3.Lerp(c, p, inner);
                draft.Add(p + Vector3.forward * edgeHalfM, n + Vector3.forward * 0.5f, edge);
                draft.Add(p + Vector3.back * edgeHalfM, n + Vector3.back * 0.5f, edge);
                draft.Add(mid + Vector3.forward * halfThickM * 0.85f, n * 0.35f + Vector3.forward, Color.white);
                draft.Add(mid + Vector3.back * halfThickM * 0.85f, n * 0.35f + Vector3.back, Color.white);
            }
            var front = draft.Add(c + Vector3.forward * halfThickM, Vector3.forward, Color.white);
            var back = draft.Add(c + Vector3.back * halfThickM, Vector3.back, Color.white);
            for (var i = 0; i < count; i++)
            {
                int a = i * 4, b = (i + 1) % count * 4;
                draft.Quad(a, b, b + 1, a + 1);          // beirada
                draft.Quad(a, b, b + 2, a + 2);          // da beirada ao anel, frente
                draft.Quad(a + 1, b + 1, b + 3, a + 3);  // e trás
                draft.Tri(a + 2, b + 2, front);
                draft.Tri(a + 3, b + 3, back);
            }
            return draft.Bake(name);
        }

        // Peça de torno com cor por ponto do perfil: (raio, altura, cor), de baixo para cima. alongX deita no eixo x.
        private static Mesh Turn(string name, int sides, bool alongX, params (float r, float y, Color tint)[] profile)
        {
            var draft = new Draft();
            var ring = sides + 1;
            for (var k = 0; k < profile.Length; k++)
            {
                var next = profile[Mathf.Min(k + 1, profile.Length - 1)];
                var prev = profile[Mathf.Max(k - 1, 0)];
                var along = new Vector2(next.r - prev.r, next.y - prev.y);
                var n = new Vector2(along.y, -along.x).normalized;
                for (var s = 0; s <= sides; s++)
                {
                    var a = s * Mathf.PI * 2f / sides;
                    float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                    var p = new Vector3(cos * profile[k].r, profile[k].y, sin * profile[k].r);
                    var normal = new Vector3(cos * n.x, n.y, sin * n.x);
                    // Deitada: o eixo y do torno vira o x da peça.
                    if (alongX) { p = new Vector3(p.y, p.x, p.z); normal = new Vector3(normal.y, normal.x, normal.z); }
                    draft.Add(p, normal, profile[k].tint);
                }
            }
            for (var k = 0; k < profile.Length - 1; k++)
                for (var s = 0; s < sides; s++)
                {
                    int a = k * ring + s, b = a + 1, c = a + ring, d = c + 1;
                    draft.Tri(a, c, b);
                    draft.Tri(b, c, d);
                }
            return draft.Bake(name);
        }
    }
}
