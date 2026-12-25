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
    public static class PecaMesh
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

        /// <summary>
        /// Caixa crua de 1 m de lado centrada na origem (a peça escala): 12 triângulos, sem quina redonda.
        /// Para risco e lasca fininha, onde o chanfro de 44 triângulos não se vê.
        /// </summary>
        public static Mesh PlainBox()
        {
            const string key = "plainbox";
            if (Made(key, out var mesh)) return mesh;
            var draft = new Draft();
            for (var axis = 0; axis < 3; axis++)
                for (var side = -1; side <= 1; side += 2)
                {
                    var n = Vector3.zero; n[axis] = side;
                    var u = Vector3.zero; u[(axis + 1) % 3] = 0.5f;
                    var v = Vector3.zero; v[(axis + 2) % 3] = 0.5f;
                    var c = n * 0.5f;
                    draft.Quad(draft.Add(c - u - v, n, Color.white), draft.Add(c + u - v, n, Color.white),
                        draft.Add(c + u + v, n, Color.white), draft.Add(c - u + v, n, Color.white));
                }
            return Keep(key, draft.Bake("pecaPlainBox"));
        }

        // ---- Bloco C: bola leve e peça só com colisor ----

        /// <summary>
        /// Bola de 1 m de diâmetro centrada na origem (a peça escala para o tamanho), feita no torno: 100 triângulos
        /// com 10 lados e 6 anéis, no lugar dos 768 da esfera pronta.
        /// </summary>
        public static Mesh Ball(int sides = 10, int rings = 6)
        {
            var profile = new List<Vector2>(rings + 1);
            for (var i = 0; i <= rings; i++)
            {
                var a = Mathf.PI * i / rings;
                profile.Add(i == 0 || i == rings ? new Vector2(0f, i == 0 ? -0.5f : 0.5f) : new Vector2(Mathf.Sin(a) * 0.5f, -Mathf.Cos(a) * 0.5f));
            }
            return RoundMesh.Lathe(profile, sides);
        }

        /// <summary>Bola (ou ovo, com tamanhos diferentes) de sizeM metros com o centro em at.</summary>
        public static GameObject BallPart(Transform parent, Vector3 at, Vector3 sizeM, Color color, int sides = 10, int rings = 6)
        {
            var go = Art.Soft(Ball(sides, rings), parent, at, color);
            go.transform.localScale = sizeM;
            return go;
        }

        /// <summary>Tira o desenho da peça e deixa o resto (colisor) como está: o desenho macio entra ao lado.</summary>
        public static GameObject Bare(GameObject part)
        {
            Object.DestroyImmediate(part.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(part.GetComponent<MeshFilter>());
            return part;
        }

        // ---- Bloco B: peças de pisar (tábua, vareta, corda, mola, toco, folha, tampa) ----

        /// <summary>
        /// Escala de lado das varetas e cordas: a malha é feita mais larga e o objeto afina de volta. As varreduras de
        /// colisão tratam por vareta (não é piso) o desenho com escala menor que 0,15, como as barras de antes.
        /// </summary>
        public const float ThinScale = 0.1f;

        private const float PlankInsetStepM = 0.02f;   // m: passo do recuo de cada ponta da tábua
        private const int PlankInsetSteps = 4;         // recuos de 0, 2, 4 ou 6 cm (menos que meia casa da varredura de piso)
        private const float PlankBevelM = 0.05f;       // m: raio máximo da quina da tábua
        private const float RopeSwayM = 0.07f;         // m que o meio da corda balança no vento
        private const int RopeSegments = 10, RopeSides = 5;
        private const int CoilPerTurn = 8, CoilSides = 4;
        private const float LogChamferM = 0.14f;       // m: chanfro do cilindro que é o colisor do toco (RoundMesh.BevelCapM)
        private const float LogInsideSides = 0.95f;    // o topo plano fica dentro do polígono de 12 lados do colisor
        private const float LogShoulderSlope = 1.3f;   // queda por metro do ombro do toco: íngreme, não conta como piso

        // Número de 0 a 32767 que só depende de n: a mesma tábua sai sempre igual.
        private static int Hash(int n)
        {
            unchecked
            {
                var h = (uint)n * 2654435761u;
                h ^= h >> 15;
                return (int)(h & 0x7fff);
            }
        }

        /// <summary>
        /// Tábua macia no lugar da caixa de antes: quinas redondas e pontas recuadas de 0 a 6 cm cada uma (comprimentos
        /// desiguais), nunca maior que a caixa. center e sizeM são os da caixa; seed é o número da tábua.
        /// </summary>
        public static GameObject Plank(Transform parent, Vector3 center, Vector3 sizeM, Color color, int seed, int steps = 2)
        {
            var alongX = sizeM.x >= sizeM.z;
            float a = PlankInsetStepM * (Hash(seed * 2) % PlankInsetSteps), b = PlankInsetStepM * (Hash(seed * 2 + 1) % PlankInsetSteps);
            var size = sizeM;
            if (alongX) { size.x = Mathf.Max(0.1f, size.x - a - b); center.x += (a - b) * 0.5f; }
            else { size.z = Mathf.Max(0.1f, size.z - a - b); center.z += (a - b) * 0.5f; }
            var bevel = Mathf.Min(PlankBevelM, Mathf.Min(size.y, alongX ? size.z : size.x) * 0.4f);
            return Art.Soft(RoundMesh.SoftBox(size, bevel, steps), parent, center, color);
        }

        /// <summary>
        /// Vareta de torno em pé, com o pé em y = 0 e pontas redondas; capM > 0 põe uma bola desse raio no topo.
        /// widen alarga só os raios (para a peça afinar de volta com ThinScale).
        /// </summary>
        public static Mesh Rod(float radiusM, float lengthM, int sides = 6, float capM = 0f, float widen = 1f)
        {
            float r = radiusM, length = lengthM, round = Mathf.Min(r, length * 0.25f);
            var profile = new List<Vector2> { Vector2.zero, new Vector2(r * 0.75f * widen, round * 0.3f), new Vector2(r * widen, round) };
            if (capM > 0f)
            {
                profile.Add(new Vector2(r * widen, length - capM * 1.7f));
                profile.Add(new Vector2(capM * 0.8f * widen, length - capM * 1.45f));
                profile.Add(new Vector2(capM * widen, length - capM * 0.85f));
                profile.Add(new Vector2(capM * 0.7f * widen, length - capM * 0.2f));
            }
            else
            {
                profile.Add(new Vector2(r * widen, length - round));
                profile.Add(new Vector2(r * 0.75f * widen, length - round * 0.3f));
            }
            profile.Add(new Vector2(0f, length));
            return RoundMesh.Lathe(profile, sides);
        }

        /// <summary>
        /// Vareta (poste, corrimão, degrau) do pé foot até lengthM adiante na direção along (padrão: para cima), já com a
        /// escala fina. capM > 0 põe a bola no fim.
        /// </summary>
        public static GameObject Stick(Transform parent, Vector3 foot, float radiusM, float lengthM, Color color, float capM = 0f, int sides = 6, Vector3? along = null)
        {
            var go = Art.Soft(Rod(radiusM, lengthM, sides, capM, 1f / ThinScale), parent, foot, color);
            go.transform.localScale = new Vector3(ThinScale, 1f, ThinScale);
            if (along.HasValue) go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, along.Value);
            return go;
        }

        /// <summary>
        /// Corda com barriga entre dois pontos da mesma altura: sai de from e vai lengthM no eixo z, descendo sagM no
        /// meio. As pontas ficam presas e o meio balança no vento (vida no shader). Já vem com a escala fina.
        /// </summary>
        public static GameObject Rope(Transform parent, Vector3 from, float lengthM, float sagM, Color color, float radiusM = 0.03f)
        {
            var length = Mathf.Max(0.1f, Mathf.Round(lengthM * 10f) / 10f);
            var key = $"rope {length:0.0} {sagM:0.00} {radiusM:0.000}";
            if (!Made(key, out var mesh))
            {
                var draft = new Draft();
                for (var k = 0; k <= RopeSegments; k++)
                {
                    var u = k / (float)RopeSegments;
                    var belly = 4f * u * (1f - u);
                    var center = new Vector3(0f, -sagM * belly, length * u);
                    var tangent = new Vector3(0f, -sagM * 4f * (1f - 2f * u), length).normalized;
                    var up = new Vector3(0f, tangent.z, -tangent.y);
                    for (var s = 0; s <= RopeSides; s++)
                    {
                        var a = s * Mathf.PI * 2f / RopeSides;
                        float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                        // x mais largo na malha (o objeto afina); a normal compensa para sair redonda no mundo.
                        draft.Add(center + new Vector3(cos * radiusM / ThinScale, 0f, 0f) + up * (sin * radiusM),
                            new Vector3(cos * ThinScale, 0f, 0f) + up * sin, Color.white, belly);
                    }
                }
                var ring = RopeSides + 1;
                for (var k = 0; k < RopeSegments; k++)
                    for (var s = 0; s < RopeSides; s++)
                    {
                        int i = k * ring + s;
                        draft.Quad(i, i + 1, i + ring + 1, i + ring);
                    }
                mesh = Keep(key, draft.Bake("pecaRope"));
            }
            var go = Art.Soft(mesh, parent, from, color);
            go.transform.localScale = new Vector3(ThinScale, 1f, 1f);
            Vida.Mark(go, Vida.Kind.Sway, RopeSwayM);
            return go;
        }

        /// <summary>Mola de arame em espiral, em pé, do y = 0 até heightM: raio da espiral, voltas e raio do arame.</summary>
        public static Mesh Coil(float radiusM, float heightM, int turns, float wireM)
        {
            var key = $"coil {radiusM:0.00} {heightM:0.00} {turns} {wireM:0.000}";
            if (Made(key, out var mesh)) return mesh;
            var draft = new Draft();
            var segments = turns * CoilPerTurn;
            var twist = turns * Mathf.PI * 2f;
            for (var k = 0; k <= segments; k++)
            {
                var u = k / (float)segments;
                float cos = Mathf.Cos(u * twist), sin = Mathf.Sin(u * twist);
                var radial = new Vector3(cos, 0f, sin);
                var center = radial * radiusM + Vector3.up * (u * heightM);
                var tangent = new Vector3(-sin * radiusM * twist, heightM, cos * radiusM * twist).normalized;
                var across = Vector3.Cross(tangent, radial);
                for (var s = 0; s <= CoilSides; s++)
                {
                    var a = s * Mathf.PI * 2f / CoilSides;
                    var dir = radial * Mathf.Cos(a) + across * Mathf.Sin(a);
                    draft.Add(center + dir * wireM, dir, Color.white);
                }
            }
            var ring = CoilSides + 1;
            for (var k = 0; k < segments; k++)
                for (var s = 0; s < CoilSides; s++)
                {
                    int i = k * ring + s;
                    draft.Quad(i, i + 1, i + ring + 1, i + ring);
                }
            return Keep(key, draft.Bake("pecaCoil"));
        }

        /// <summary>
        /// Toco de árvore com o topo em y = 0 e heightM para baixo, dentro do cilindro de raio radiusM: casca mais
        /// escura (bark, fração da cor do material), beirada redonda e anéis no corte de cima.
        /// </summary>
        public static Mesh Log(float radiusM, float heightM, Color bark)
        {
            var key = $"log {radiusM:0.00} {heightM:0.00}";
            if (Made(key, out var mesh)) return mesh;
            float r = radiusM, h = heightM;
            // O colisor do toco é o cilindro chanfrado de 12 lados: o topo plano dele acaba LogChamferM antes da beira.
            // O topo desenhado acaba no mesmo lugar e dali desce num ombro íngreme (não é piso): nada de madeira
            // plana onde o pé não segura.
            var flat = Mathf.Max(r * 0.3f, (r - LogChamferM) * LogInsideSides);
            var drop = Mathf.Min(h * 0.5f, (r - flat) * LogShoulderSlope);
            Color wood = Color.white, ring = new Color(0.8f, 0.78f, 0.74f);
            return Keep(key, Turn("pecaLog", 12, false,
                (0f, -h, bark), (r * 0.92f, -h, bark), (r * 0.92f, -drop - 0.2f, bark), (r, -drop - 0.06f, bark), (r, -drop, bark), (flat, 0f, bark),
                (flat, 0f, wood), (flat * 0.68f, 0f, ring), (flat * 0.6f, 0f, wood), (flat * 0.32f, 0f, ring), (flat * 0.24f, 0f, wood), (0f, 0f, wood)));
        }

        /// <summary>
        /// Folha de vitória-régia: disco de raio radiusM com o topo em y = 0, fundo em -thickM, borda levantada e nervuras
        /// claras em estrela. O material leva a cor clara; rim e leaf são as frações que escurecem a borda e a folha.
        /// </summary>
        public static Mesh Pad(float radiusM, float thickM, Color leaf, Color rim)
        {
            const int Sides = 16;
            var key = $"pad {radiusM:0.00} {thickM:0.00}";
            if (Made(key, out var mesh)) return mesh;
            float r = radiusM, lip = 0.16f;
            // (raio, altura, cor); a penúltima volta alterna clara e escura: são as nervuras.
            var profile = new (float r, float y, Color tint)[]
            {
                (0f, -thickM, rim), (r * 0.86f, -thickM, rim), (r * 0.98f, -thickM * 0.4f, rim), (r, 0.06f, rim), (r * 0.96f, lip, rim),
                (r * 0.9f, lip * 0.85f, rim), (r * 0.84f, 0f, leaf), (r * 0.5f, 0f, leaf), (r * 0.12f, 0f, Color.white), (0f, 0f, Color.white),
            };
            var draft = new Draft();
            var ringSize = Sides + 1;
            for (var k = 0; k < profile.Length; k++)
            {
                var next = profile[Mathf.Min(k + 1, profile.Length - 1)];
                var prev = profile[Mathf.Max(k - 1, 0)];
                var n = new Vector2(next.y - prev.y, -(next.r - prev.r)).normalized;
                for (var s = 0; s <= Sides; s++)
                {
                    var a = s * Mathf.PI * 2f / Sides;
                    float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                    var tint = k == 7 && s % 2 == 0 ? Color.white : profile[k].tint;
                    draft.Add(new Vector3(cos * profile[k].r, profile[k].y, sin * profile[k].r), new Vector3(cos * n.x, n.y, sin * n.x), tint);
                }
            }
            for (var k = 0; k < profile.Length - 1; k++)
                for (var s = 0; s < Sides; s++)
                {
                    int i = k * ringSize + s;
                    draft.Quad(i, i + ringSize, i + ringSize + 1, i + 1);
                }
            return Keep(key, draft.Bake("pecaPad"));
        }

        /// <summary>Flor de oito pétalas gordinhas com miolo, numa malha só (o material leva a cor clara das pétalas). 82 triângulos.</summary>
        public static Mesh Flower()
        {
            const int Petals = 8, CoreSides = 6;
            if (Made("flower", out var mesh)) return mesh;
            var draft = new Draft();
            var dark = new Color(1f, 0.78f, 0.89f);
            var yolk = new Color(1f, 1f, 0.4f);
            for (var i = 0; i < Petals; i++)
            {
                var a = i * Mathf.PI * 2f / Petals;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var side = new Vector3(dir.z, 0f, -dir.x);
                var tint = i % 2 == 0 ? dark : Color.white;
                var mid = dir * 0.2f + Vector3.up * 0.11f;
                var root = draft.Add(dir * 0.05f + Vector3.up * 0.07f, Vector3.up * 0.3f - dir, tint);
                var tip = draft.Add(dir * 0.34f + Vector3.up * 0.2f, Vector3.up * 0.3f + dir, tint);
                var left = draft.Add(mid + side * 0.09f, side, tint);
                var right = draft.Add(mid - side * 0.09f, -side, tint);
                var top = draft.Add(mid + Vector3.up * 0.05f, Vector3.up, tint);
                var under = draft.Add(mid - Vector3.up * 0.04f, Vector3.down, tint);
                draft.Tri(root, left, top); draft.Tri(root, top, right); draft.Tri(left, tip, top); draft.Tri(top, tip, right);
                draft.Tri(root, under, left); draft.Tri(root, right, under); draft.Tri(left, under, tip); draft.Tri(under, right, tip);
            }
            var rings = new (float r, float y)[] { (0.08f, 0.1f), (0.06f, 0.17f), (0f, 0.19f) };
            var first = draft.Verts.Count;
            for (var k = 0; k < rings.Length; k++)
                for (var s = 0; s <= CoreSides; s++)
                {
                    var a = s * Mathf.PI * 2f / CoreSides;
                    var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    draft.Add(outward * rings[k].r + Vector3.up * rings[k].y, outward * (1f - k * 0.5f) + Vector3.up * (k * 0.5f + 0.1f), yolk);
                }
            for (var k = 0; k < rings.Length - 1; k++)
                for (var s = 0; s < CoreSides; s++)
                {
                    int i = first + k * (CoreSides + 1) + s;
                    draft.Quad(i, i + CoreSides + 1, i + CoreSides + 2, i + 1);
                }
            return Keep("flower", draft.Bake("pecaFlower"));
        }

        /// <summary>
        /// Tampa abaulada de baú: meio cano deitado no eixo x, com a dobradiça em z = 0, a frente em z = depthM e a base
        /// em y = 0, subindo riseM no meio. As pontas levam uma cinta de bandM na cor band (fração da cor do material).
        /// </summary>
        public static Mesh Lid(float widthM, float depthM, float riseM, float bandM, Color band)
        {
            const int Arc = 6;
            var key = $"lid {widthM:0.00} {depthM:0.00} {riseM:0.00} {bandM:0.00}";
            if (Made(key, out var mesh)) return mesh;
            var draft = new Draft();
            float half = widthM * 0.5f, reach = depthM * 0.5f;
            var stations = new (float x, Color tint)[]
            {
                (-half, band), (-half + bandM, band), (-half + bandM, Color.white), (half - bandM, Color.white), (half - bandM, band), (half, band),
            };
            foreach (var (x, tint) in stations)
                for (var k = 0; k <= Arc; k++)
                {
                    var a = k * Mathf.PI / Arc;
                    draft.Add(new Vector3(x, Mathf.Sin(a) * riseM, reach - Mathf.Cos(a) * reach), new Vector3(0f, Mathf.Sin(a) / riseM, -Mathf.Cos(a) / reach), tint);
                }
            for (var i = 0; i < stations.Length - 1; i++)
                for (var k = 0; k < Arc; k++)
                {
                    int v = i * (Arc + 1) + k;
                    draft.Quad(v, v + 1, v + Arc + 2, v + Arc + 1);
                }
            // Pontas fechadas (leque) e fundo chato.
            for (var end = -1; end <= 1; end += 2)
            {
                var normal = Vector3.right * end;
                var hub = draft.Add(new Vector3(half * end, 0f, reach), normal, band);
                var rim = draft.Verts.Count;
                for (var k = 0; k <= Arc; k++)
                {
                    var a = k * Mathf.PI / Arc;
                    draft.Add(new Vector3(half * end, Mathf.Sin(a) * riseM, reach - Mathf.Cos(a) * reach), normal, band);
                }
                for (var k = 0; k < Arc; k++) draft.Tri(hub, rim + k, rim + k + 1);
            }
            var floor = draft.Add(new Vector3(-half, 0f, 0f), Vector3.down, band);
            draft.Add(new Vector3(half, 0f, 0f), Vector3.down, band);
            draft.Add(new Vector3(half, 0f, depthM), Vector3.down, band);
            draft.Add(new Vector3(-half, 0f, depthM), Vector3.down, band);
            draft.Quad(floor, floor + 1, floor + 2, floor + 3);
            return Keep(key, draft.Bake("pecaLid"));
        }

        // ---- Construtores ----

        // Rascunho de malha: cada triângulo se vira sozinho para o lado das normais dos seus vértices.
        private sealed class Draft
        {
            public readonly List<Vector3> Verts = new List<Vector3>();
            public readonly List<Vector3> Norms = new List<Vector3>();
            public readonly List<Color> Tints = new List<Color>();
            public readonly List<int> Tris = new List<int>();

            // Alfa posto à mão (corda: quanto cada ponto balança); vazio = altura da peça, como nas outras.
            public readonly List<float> Alphas = new List<float>();

            public int Add(Vector3 p, Vector3 n, Color tint)
            {
                Verts.Add(p); Norms.Add(n.normalized); Tints.Add(tint);
                return Verts.Count - 1;
            }

            public int Add(Vector3 p, Vector3 n, Color tint, float alpha)
            {
                Alphas.Add(alpha);
                return Add(p, n, tint);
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
                    c.a = (byte)Mathf.RoundToInt(255f * (Alphas.Count == Verts.Count ? Mathf.Clamp01(Alphas[i]) : Mathf.InverseLerp(bottom, top, Verts[i].y)));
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
