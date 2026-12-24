using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Malhas gordinhas feitas por código e em cache (cartão 70): caixa chanfrada, cilindro e cone de bordas
    /// suaves e esfera. Têm o mesmo tamanho dos primitivos do Unity (caixa e esfera de 1, cilindro de 1 x 2,
    /// cone de 1 de altura com raio 0,5) e guardam na cor do vértice (alfa) a altura para o degradê do shader.
    /// O chanfro é proporcional ao lado menor da peça, com teto, e não deforma com escala desigual.
    /// </summary>
    public static class RoundMesh
    {
        /// <summary>Forma da malha.</summary>
        public enum Shape { Box, Cylinder, Cone, Sphere }

        /// <summary>Raio do chanfro como fração do lado menor da peça.</summary>
        public const float BevelFraction = 0.22f;
        /// <summary>Teto do chanfro, em metros: peças grandes não viram sabonete.</summary>
        public const float BevelCapM = 0.14f;
        /// <summary>Abaixo deste tamanho (m, maior lado) a peça fica com o primitivo cru: não se vê o chanfro.</summary>
        public const float TinyM = 0.35f;

        private const int BevelSteps = 1;       // divisões em cada quarto de curva
        private const int RoundSides = 12;      // lados do cilindro e do cone
        private const int SphereRings = 10;
        private const float Quantum = 50f;      // passos de cache por unidade de raio (2%)

        private static readonly Dictionary<(Shape, int, int, int), Mesh> Cache = new Dictionary<(Shape, int, int, int), Mesh>();

        /// <summary>Malhas diferentes já criadas (para a medição).</summary>
        public static int Cached => Cache.Count;

        /// <summary>
        /// Malha da forma para uma peça com esta escala no mundo (m). Devolve null se a peça é miúda demais
        /// para valer a pena (quem chama mantém o primitivo).
        /// </summary>
        public static Mesh For(Shape shape, Vector3 worldScale)
        {
            var s = new Vector3(Mathf.Abs(worldScale.x), Mathf.Abs(worldScale.y), Mathf.Abs(worldScale.z));
            if (Mathf.Max(s.x, s.y, s.z) < TinyM) return null;
            // Tamanho real de cada eixo: o cilindro tem 2 de altura e o cone e a esfera, diâmetro 1.
            var size = shape == Shape.Cylinder ? new Vector3(s.x, s.y * 2f, s.z) : s;
            var bevel = Mathf.Min(BevelCapM, BevelFraction * Mathf.Min(size.x, size.y, size.z));
            // Raio no espaço local de cada eixo (divide pela escala), com folga para não cruzar o meio.
            var r = new Vector3(Local(bevel, s.x, 0.5f), Local(bevel, s.y, shape == Shape.Cylinder ? 1f : 0.5f), Local(bevel, s.z, 0.5f));
            var key = (shape, Mathf.RoundToInt(r.x * Quantum), Mathf.RoundToInt(r.y * Quantum), Mathf.RoundToInt(r.z * Quantum));
            if (shape == Shape.Sphere) key = (shape, 0, 0, 0);
            if (Cache.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            r = new Vector3(key.Item2, key.Item3, key.Item4) / Quantum;
            switch (shape)
            {
                case Shape.Box: mesh = Box(r); break;
                case Shape.Cylinder: mesh = Cylinder(Mathf.Min(r.x, r.z), r.y); break;
                case Shape.Cone: mesh = Cone(Mathf.Min(r.x, r.z), r.y); break;
                default: mesh = Sphere(); break;
            }
            mesh.hideFlags = HideFlags.DontSave;
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>Forma que substitui um primitivo pelo nome da malha do Unity ("Cube", "Cylinder"...), ou null.</summary>
        public static Shape? ShapeOf(Mesh mesh)
        {
            if (mesh == null) return null;
            switch (mesh.name)
            {
                case "Cube": return Shape.Box;
                case "Cylinder": return Shape.Cylinder;
                case "Sphere": return Shape.Sphere;
                case "cone": return Shape.Cone;
                default: return null;
            }
        }

        private static float Local(float bevel, float scale, float half) => Mathf.Min(bevel / Mathf.Max(scale, 1e-4f), half * 0.9f);

        // Caixa chanfrada (cartão 77): 24 vértices, um por quina de cada face, com a normal da face. As faces ficam
        // recuadas do chanfro, cada aresta é uma tira e cada quina um triângulo; a luz interpolada entre as normais
        // faz a tira parecer redonda. 44 triângulos (a grade de antes tinha 108 e estourava o custo nas fases cheias).
        // A face continua em ±0,5: a caixa ocupa exatamente o cubo do Unity. Raio zero só junta vértices, sem conta inválida.
        private static Mesh Box(Vector3 r)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            // Índice do vértice da face (eixo a, lado sa) na quina com sinal s nos outros dois eixos.
            var index = new Dictionary<(int, int, int, int, int), int>();
            int Vert(int a, int sa, int sx, int sy, int sz)
            {
                var s = new Vector3Int(sx, sy, sz);
                s[a] = sa;
                var key = (a, sa, s.x, s.y, s.z);
                if (index.TryGetValue(key, out var i)) return i;
                var p = new Vector3(s.x * (0.5f - r.x), s.y * (0.5f - r.y), s.z * (0.5f - r.z));
                p[a] = sa * 0.5f;
                var n = Vector3.zero;
                n[a] = sa;
                index[key] = verts.Count;
                verts.Add(p);
                norms.Add(n);
                return verts.Count - 1;
            }
            // Triângulo virado para fora (a caixa é convexa e centrada na origem).
            void Tri(int i, int j, int k)
            {
                if (i == j || j == k || i == k) return;
                var c = verts[i] + verts[j] + verts[k];
                var f = Vector3.Cross(verts[j] - verts[i], verts[k] - verts[i]);
                if (f.sqrMagnitude < 1e-14f) return;
                if (Vector3.Dot(f, c) >= 0f) { tris.Add(i); tris.Add(j); tris.Add(k); }
                else { tris.Add(i); tris.Add(k); tris.Add(j); }
            }
            void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

            for (var a = 0; a < 3; a++)
                for (var sa = -1; sa <= 1; sa += 2)
                {
                    int u = (a + 1) % 3, v = (a + 2) % 3;
                    int V(int su, int sv) { var s = new Vector3Int(); s[u] = su; s[v] = sv; return Vert(a, sa, s.x, s.y, s.z); }
                    Quad(V(-1, -1), V(1, -1), V(1, 1), V(-1, 1));
                }
            // Arestas: entre a face (a, sa) e a face (b, sb), ao longo do terceiro eixo c.
            for (var a = 0; a < 3; a++)
                for (var b = a + 1; b < 3; b++)
                {
                    var c = 3 - a - b;
                    for (var sa = -1; sa <= 1; sa += 2)
                        for (var sb = -1; sb <= 1; sb += 2)
                        {
                            int E(int face, int sf, int sc)
                            {
                                var s = new Vector3Int();
                                s[a] = sa; s[b] = sb; s[c] = sc;
                                return Vert(face, sf, s.x, s.y, s.z);
                            }
                            Quad(E(a, sa, -1), E(a, sa, 1), E(b, sb, 1), E(b, sb, -1));
                        }
                }
            // Quinas: um triângulo com o vértice de cada uma das três faces.
            for (var sx = -1; sx <= 1; sx += 2)
                for (var sy = -1; sy <= 1; sy += 2)
                    for (var sz = -1; sz <= 1; sz += 2)
                        Tri(Vert(0, sx, sx, sy, sz), Vert(1, sy, sx, sy, sz), Vert(2, sz, sx, sy, sz));
            return Build("roundBox", verts, norms, tris, -0.5f, 0.5f);
        }

        // Divisão que aguenta raio zero: num lado comprido o chanfro some no arredondamento do cache, e a conta
        // sem isto dava vértice inválido (a peça fina desenhava e colidia mais fina do que é).
        private static float Over(float a, float b) => b > 1e-6f ? a / b : 0f;

        private static Vector2 Safe(Vector2 v, Vector2 fallback) => v.sqrMagnitude > 1e-12f ? v.normalized : fallback;

        // Cilindro de raio 0,5 e altura 2 (como o do Unity), com a borda das tampas arredondada.
        private static Mesh Cylinder(float rr, float ry)
        {
            var profile = new List<(Vector2 p, Vector2 n)> { (new Vector2(0f, 1f), Vector2.up) };
            Arc(profile, new Vector2(0.5f - rr, 1f - ry), rr, ry, 90f, 0f);
            Arc(profile, new Vector2(0.5f - rr, -1f + ry), rr, ry, 0f, -90f);
            profile.Add((new Vector2(0f, -1f), Vector2.down));
            return Lathe("roundCylinder", profile, -1f, 1f);
        }

        // Cone de raio 0,5 e altura 1 com a base em y = 0, borda da base arredondada e ponta macia.
        private static Mesh Cone(float rr, float ry)
        {
            var slope = new Vector2(1f, 0.5f).normalized;   // normal da encosta (raio 0,5 por 1 de altura)
            var profile = new List<(Vector2 p, Vector2 n)> { (new Vector2(0f, 1f), Vector2.up) };
            var tip = 0.08f;
            profile.Add((new Vector2(tip * 0.5f, 1f - tip), Vector2.Lerp(Vector2.up, slope, 0.6f).normalized));
            var foot = new Vector2(0.5f - rr * 0.6f, ry * 1.2f);
            profile.Add((foot, slope));
            Arc(profile, new Vector2(0.5f - rr, ry), rr, ry, Mathf.Atan2(slope.y, slope.x) * Mathf.Rad2Deg, -90f);
            profile.Add((new Vector2(0f, 0f), Vector2.down));
            return Lathe("roundCone", profile, 0f, 1f);
        }

        private static void Arc(List<(Vector2 p, Vector2 n)> profile, Vector2 center, float rr, float ry, float fromDeg, float toDeg)
        {
            for (var k = 0; k <= BevelSteps; k++)
            {
                var a = Mathf.Lerp(fromDeg, toDeg, k / (float)BevelSteps) * Mathf.Deg2Rad;
                var e = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                profile.Add((center + new Vector2(e.x * rr, e.y * ry), Safe(new Vector2(Over(e.x, rr), Over(e.y, ry)), e)));
            }
        }

        // Gira o perfil (x = raio, y = altura) em volta do eixo y. Cada ponto do perfil vira um anel.
        private static Mesh Lathe(string name, List<(Vector2 p, Vector2 n)> profile, float bottom, float top)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            for (var k = 0; k < profile.Count; k++)
                for (var s = 0; s <= RoundSides; s++)
                {
                    var a = s * Mathf.PI * 2f / RoundSides;
                    float c = Mathf.Cos(a), si = Mathf.Sin(a);
                    var (p, n) = profile[k];
                    verts.Add(new Vector3(c * p.x, p.y, si * p.x));
                    norms.Add(new Vector3(c * n.x, n.y, si * n.x).normalized);
                }
            var ring = RoundSides + 1;
            for (var k = 0; k < profile.Count - 1; k++)
                for (var s = 0; s < RoundSides; s++)
                {
                    int a = k * ring + s, b = a + 1, c = a + ring, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            return Build(name, verts, norms, tris, bottom, top);
        }

        private static Mesh Sphere()
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            var sides = RoundSides;
            for (var j = 0; j <= SphereRings; j++)
            {
                var phi = Mathf.PI * j / SphereRings;
                for (var s = 0; s <= sides; s++)
                {
                    var a = s * Mathf.PI * 2f / sides;
                    var n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(a), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(a));
                    verts.Add(n * 0.5f);
                    norms.Add(n);
                }
            }
            var ring = sides + 1;
            for (var j = 0; j < SphereRings; j++)
                for (var s = 0; s < sides; s++)
                {
                    int a = j * ring + s, b = a + 1, c = a + ring, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            return Build("roundSphere", verts, norms, tris, -0.5f, 0.5f);
        }

        private static Mesh Build(string name, List<Vector3> verts, List<Vector3> norms, List<int> tris, float bottom, float top)
        {
            var colors = new Color32[verts.Count];
            for (var i = 0; i < verts.Count; i++)
                colors[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.InverseLerp(bottom, top, verts[i].y)));
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.colors32 = colors;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
