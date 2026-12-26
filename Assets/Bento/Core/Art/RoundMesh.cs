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
        private static int RoundSides => Shapes.Fine ? 40 : 12;      // lados do cilindro e do cone
        private static int SphereRings => Shapes.Fine ? 28 : 10;
        private const float Quantum = 50f;      // passos de cache por unidade de raio (2%)

        private static readonly Dictionary<(Shape, int, int, int), Mesh> CacheNormal = new Dictionary<(Shape, int, int, int), Mesh>(), CacheFine = new Dictionary<(Shape, int, int, int), Mesh>();
        private static Dictionary<(Shape, int, int, int), Mesh> Cache => Shapes.Fine ? CacheFine : CacheNormal;

        /// <summary>Malhas diferentes já criadas (para a medição).</summary>
        public static int Cached => CacheNormal.Count + CacheFine.Count;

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

        // ---- Formas macias em metros (cartão 98, terceira volta) ----
        // Diferente das de cima, estas já saem no tamanho pedido: a peça fica com escala 1 e a curva não deforma.
        // Todas com normais contínuas, altura no alfa do vértice e cache pelo tamanho (passos de 1 cm).

        private const float SoftQuantumM = 0.01f;   // m: passo do cache das formas macias
        private static int SoftSides => Shapes.Fine ? 40 : 12;           // lados das formas de torno
        private static int HalfRings => Shapes.Fine ? 14 : 4;            // anéis de cada meia esfera (cápsula, cúpula)

        private static readonly Dictionary<string, Mesh> SoftNormal = new Dictionary<string, Mesh>(), SoftFine = new Dictionary<string, Mesh>();
        private static Dictionary<string, Mesh> Soft => Shapes.Fine ? SoftFine : SoftNormal;

        /// <summary>Formas macias diferentes já criadas (para a medição).</summary>
        public static int SoftCached => SoftNormal.Count + SoftFine.Count;

        private static float Q(float meters) => Mathf.Round(meters / SoftQuantumM) * SoftQuantumM;

        private static bool Made(string key, out Mesh mesh) => Soft.TryGetValue(key, out mesh) && mesh != null;

        private static Mesh Keep(string key, Mesh mesh)
        {
            mesh.hideFlags = HideFlags.DontSave;
            Soft[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Caixa de quinas redondas de verdade (steps divisões por quarto de curva), centrada na origem, do tamanho
        /// pedido em metros. bevelM é o raio da quina; negativo usa a fração padrão sem o teto de 14 cm.
        /// Com steps = 2 são 108 triângulos (a caixa de Art.Part tem 44).
        /// </summary>
        public static Mesh SoftBox(Vector3 sizeM, float bevelM = -1f, int steps = 2)
        {
            var size = new Vector3(Q(Mathf.Abs(sizeM.x)), Q(Mathf.Abs(sizeM.y)), Q(Mathf.Abs(sizeM.z)));
            var least = Mathf.Min(size.x, size.y, size.z);
            var r = Mathf.Min(Q(bevelM < 0f ? BevelFraction * least : bevelM), least * 0.5f);
            steps = Mathf.Clamp(steps, 1, 6);
            var key = $"box {size.x:0.00} {size.y:0.00} {size.z:0.00} {r:0.00} {steps}";
            if (Made(key, out var mesh)) return mesh;
            // Uma esfera de raio r cortada em oito, com cada oitavo empurrado para a sua quina: as faces planas
            // aparecem sozinhas entre os anéis e colunas repetidos.
            var half = size * 0.5f - Vector3.one * r;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            int rings = 2 * (steps + 1), cols = 4 * (steps + 1);
            for (var j = 0; j < rings; j++)
            {
                var top = j <= steps;
                var phi = (top ? j : j - 1) * Mathf.PI * 0.5f / steps;
                for (var c = 0; c < cols; c++)
                {
                    var quad = c / (steps + 1);
                    var theta = (quad * steps + c % (steps + 1)) * Mathf.PI * 0.5f / steps;
                    var n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    var corner = new Vector3(quad == 0 || quad == 3 ? half.x : -half.x, top ? half.y : -half.y, quad < 2 ? half.z : -half.z);
                    verts.Add(corner + n * r);
                    norms.Add(n);
                }
            }
            for (var j = 0; j < rings - 1; j++)
                for (var c = 0; c < cols; c++)
                {
                    int a = j * cols + c, b = j * cols + (c + 1) % cols, d = a + cols, e = b + cols;
                    Face(verts, tris, a, b, d);
                    Face(verts, tris, b, e, d);
                }
            // Tampas: o primeiro e o último anel são os quatro cantos da face de cima e da de baixo.
            for (var side = 0; side < 2; side++)
            {
                var first = side == 0 ? 0 : (rings - 1) * cols;
                int At(int quad) => first + quad * (steps + 1);
                Face(verts, tris, At(0), At(1), At(2));
                Face(verts, tris, At(0), At(2), At(3));
            }
            return Keep(key, Build("softBox", verts, norms, tris, -size.y * 0.5f, size.y * 0.5f));
        }

        // Triângulo virado para fora de uma forma convexa centrada na origem; ignora os de área nula (polos).
        private static void Face(List<Vector3> verts, List<int> tris, int i, int j, int k)
        {
            var f = Vector3.Cross(verts[j] - verts[i], verts[k] - verts[i]);
            if (f.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(f, verts[i] + verts[j] + verts[k]) >= 0f) { tris.Add(i); tris.Add(j); tris.Add(k); }
            else { tris.Add(i); tris.Add(k); tris.Add(j); }
        }

        /// <summary>Cápsula em pé com a base em y = 0: poste, perna, braço. heightM é a altura total.</summary>
        public static Mesh Capsule(float radiusM, float heightM)
        {
            var r = Mathf.Max(Q(radiusM), SoftQuantumM);
            var h = Mathf.Max(Q(heightM), r * 2f);
            var key = $"capsule {r:0.00} {h:0.00}";
            if (Made(key, out var mesh)) return mesh;
            var profile = new List<Vector2>();
            for (var k = 0; k <= HalfRings; k++)
            {
                var a = k * Mathf.PI * 0.5f / HalfRings;
                profile.Add(new Vector2(Mathf.Sin(a) * r, r - Mathf.Cos(a) * r));
            }
            for (var k = 0; k <= HalfRings; k++)
            {
                var a = k * Mathf.PI * 0.5f / HalfRings;
                profile.Add(new Vector2(Mathf.Cos(a) * r, h - r + Mathf.Sin(a) * r));
            }
            return Keep(key, Turn("softCapsule", profile, SoftSides));
        }

        /// <summary>Meia bola (ou meio ovo, se a altura for outra) com a base fechada em y = 0: cúpula, tampa, monte.</summary>
        public static Mesh Dome(float radiusM, float heightM)
        {
            var r = Mathf.Max(Q(radiusM), SoftQuantumM);
            var h = Mathf.Max(Q(heightM), SoftQuantumM);
            var key = $"dome {r:0.00} {h:0.00}";
            if (Made(key, out var mesh)) return mesh;
            var profile = new List<Vector2> { Vector2.zero, new Vector2(r, 0f), new Vector2(r, 0f) };   // ponto repetido = quina viva
            for (var k = 1; k <= HalfRings; k++)
            {
                var a = k * Mathf.PI * 0.5f / HalfRings;
                profile.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * h));
            }
            return Keep(key, Turn("softDome", profile, SoftSides));
        }

        /// <summary>Rosca deitada (eixo y), centrada na origem: porca, aro, boia, roda.</summary>
        public static Mesh Torus(float ringRadiusM, float tubeRadiusM, int sides = 16, int tubeSides = 8)
        {
            var ring = Mathf.Max(Q(ringRadiusM), SoftQuantumM);
            var tube = Mathf.Max(Q(tubeRadiusM), SoftQuantumM);
            var key = $"torus {ring:0.00} {tube:0.00} {sides} {tubeSides}";
            if (Made(key, out var mesh)) return mesh;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            for (var i = 0; i <= sides; i++)
            {
                var a = i * Mathf.PI * 2f / sides;
                var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (var j = 0; j <= tubeSides; j++)
                {
                    var b = j * Mathf.PI * 2f / tubeSides;
                    var n = outward * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    verts.Add(outward * ring + n * tube);
                    norms.Add(n);
                }
            }
            var row = tubeSides + 1;
            for (var i = 0; i < sides; i++)
                for (var j = 0; j < tubeSides; j++)
                {
                    int a = i * row + j, b = a + 1, c = a + row, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            return Keep(key, Build("softTorus", verts, norms, tris, -tube, tube));
        }

        /// <summary>
        /// Peça de torno: gira o perfil em volta do eixo y. Cada ponto é (raio, altura) em metros, de baixo para cima;
        /// comece e termine com raio 0 para fechar. Repita um ponto para ter quina viva ali (o resto sai liso).
        /// </summary>
        public static Mesh Lathe(IList<Vector2> profile, int sides = 0)
        {
            if (sides <= 0) sides = SoftSides;
            var key = new System.Text.StringBuilder("lathe ").Append(sides);
            foreach (var p in profile) key.Append(' ').Append(Q(p.x).ToString("0.00")).Append(',').Append(Q(p.y).ToString("0.00"));
            var name = key.ToString();
            if (Made(name, out var mesh)) return mesh;
            return Keep(name, Turn("softLathe", profile, sides));
        }

        // Torno de baixo para cima, com a normal tirada da inclinação do perfil em cada ponto.
        private static Mesh Turn(string name, IList<Vector2> profile, int sides)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            float bottom = float.MaxValue, top = float.MinValue;
            for (var k = 0; k < profile.Count; k++)
            {
                var p = profile[k];
                bottom = Mathf.Min(bottom, p.y); top = Mathf.Max(top, p.y);
                var along = profile[Mathf.Min(k + 1, profile.Count - 1)] - profile[Mathf.Max(k - 1, 0)];
                // Ponto repetido: cada cópia olha só para o seu lado do perfil.
                if (k > 0 && (profile[k - 1] - p).sqrMagnitude < 1e-10f) along = profile[Mathf.Min(k + 1, profile.Count - 1)] - p;
                else if (k < profile.Count - 1 && (profile[k + 1] - p).sqrMagnitude < 1e-10f) along = p - profile[Mathf.Max(k - 1, 0)];
                var n = Safe(new Vector2(along.y, -along.x), Vector2.right);
                for (var s = 0; s <= sides; s++)
                {
                    var a = s * Mathf.PI * 2f / sides;
                    float c = Mathf.Cos(a), si = Mathf.Sin(a);
                    verts.Add(new Vector3(c * p.x, p.y, si * p.x));
                    norms.Add(new Vector3(c * n.x, n.y, si * n.x).normalized);
                }
            }
            var ring = sides + 1;
            for (var k = 0; k < profile.Count - 1; k++)
                for (var s = 0; s < sides; s++)
                {
                    int a = k * ring + s, b = a + 1, c = a + ring, d = c + 1;
                    Solid(verts, tris, a, c, b);
                    Solid(verts, tris, b, c, d);
                }
            return Build(name, verts, norms, tris, bottom, top);
        }

        private static void Solid(List<Vector3> verts, List<int> tris, int i, int j, int k)
        {
            if (Vector3.Cross(verts[j] - verts[i], verts[k] - verts[i]).sqrMagnitude < 1e-12f) return;
            tris.Add(i); tris.Add(j); tris.Add(k);
        }

        /// <summary>
        /// Telhado de duas águas com a cumeeira redonda, ao longo do eixo z: base em y = 0, largura em x, altura riseM
        /// e comprimento depthM. Fechado por baixo e nas duas pontas.
        /// </summary>
        public static Mesh Roof(float widthM, float riseM, float depthM, float ridgeRoundM = 0.12f)
        {
            float w = Q(widthM) * 0.5f, h = Mathf.Max(Q(riseM), SoftQuantumM), d = Q(depthM) * 0.5f;
            var round = Mathf.Clamp(Q(ridgeRoundM), 0f, Mathf.Min(w, h) * 0.5f);
            var key = $"roof {w:0.00} {h:0.00} {d:0.00} {round:0.00}";
            if (Made(key, out var mesh)) return mesh;
            var slope = new Vector2(h, w).normalized;            // normal da água da direita
            var run = new Vector2(-w, h).normalized;             // direção da água da direita, do beiral para a cumeeira
            // Corte do telhado, do beiral direito ao esquerdo, com três pontos na curva da cumeeira.
            var section = new List<(Vector2 p, Vector2 n)>
            {
                (new Vector2(w, 0f), slope),
                (new Vector2(0f, h) - run * round, slope),
                (new Vector2(0f, h - round * 0.35f), Vector2.up),
                (new Vector2(0f, h) - new Vector2(-run.x, run.y) * round, new Vector2(-slope.x, slope.y)),
                (new Vector2(-w, 0f), new Vector2(-slope.x, slope.y)),
            };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            foreach (var (p, n) in section)
                for (var z = -1; z <= 1; z += 2) { verts.Add(new Vector3(p.x, p.y, z * d)); norms.Add(new Vector3(n.x, n.y, 0f)); }
            for (var k = 0; k < section.Count - 1; k++)
            {
                int a = k * 2, b = a + 1, c = a + 2, e = a + 3;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(e);
            }
            // Pontas (empenas) e fundo, com a normal reta de cada um.
            for (var z = -1; z <= 1; z += 2)
            {
                var first = verts.Count;
                foreach (var (p, _) in section) { verts.Add(new Vector3(p.x, p.y, z * d)); norms.Add(new Vector3(0f, 0f, z)); }
                for (var k = 1; k < section.Count - 1; k++)
                {
                    if (z > 0) { tris.Add(first); tris.Add(first + k); tris.Add(first + k + 1); }
                    else { tris.Add(first); tris.Add(first + k + 1); tris.Add(first + k); }
                }
            }
            var under = verts.Count;
            verts.Add(new Vector3(w, 0f, -d)); verts.Add(new Vector3(w, 0f, d)); verts.Add(new Vector3(-w, 0f, d)); verts.Add(new Vector3(-w, 0f, -d));
            for (var k = 0; k < 4; k++) norms.Add(Vector3.down);
            tris.Add(under); tris.Add(under + 1); tris.Add(under + 2);
            tris.Add(under); tris.Add(under + 2); tris.Add(under + 3);
            return Keep(key, Build("softRoof", verts, norms, tris, 0f, h));
        }

        /// <summary>
        /// Pano em grade (bandeira, toldo, vela): no plano xy, preso em x = 0 e solto em x = widthM, centrado em y.
        /// O alfa do vértice é a distância do lado preso (0 a 1), que é por onde a onda do Vida.Kind.Cloth cresce.
        /// </summary>
        public static Mesh Cloth(float widthM, float heightM, int cols = 8, int rows = 3)
        {
            float w = Mathf.Max(Q(widthM), SoftQuantumM), h = Mathf.Max(Q(heightM), SoftQuantumM);
            cols = Mathf.Clamp(cols, 1, 32); rows = Mathf.Clamp(rows, 1, 16);
            var key = $"cloth {w:0.00} {h:0.00} {cols} {rows}";
            if (Made(key, out var mesh)) return mesh;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            var free = new List<float>();
            for (var y = 0; y <= rows; y++)
                for (var x = 0; x <= cols; x++)
                {
                    verts.Add(new Vector3(w * x / cols, h * (y / (float)rows - 0.5f), 0f));
                    norms.Add(Vector3.back);
                    free.Add(x / (float)cols);
                }
            var row = cols + 1;
            for (var y = 0; y < rows; y++)
                for (var x = 0; x < cols; x++)
                {
                    int a = y * row + x, b = a + 1, c = a + row, e = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(e);
                }
            return Keep(key, Build("softCloth", verts, norms, tris, 0f, 1f, free));
        }

        private static Mesh Build(string name, List<Vector3> verts, List<Vector3> norms, List<int> tris, float bottom, float top, List<float> alpha = null)
        {
            var colors = new Color32[verts.Count];
            for (var i = 0; i < verts.Count; i++)
                colors[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * (alpha != null ? alpha[i] : Mathf.InverseLerp(bottom, top, verts[i].y))));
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
