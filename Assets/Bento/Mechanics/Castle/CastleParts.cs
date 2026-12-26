using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Um vão numa parede reta: posição ao longo dela (do começo), largura, de baixo e até onde (m).</summary>
    public struct CastleHole
    {
        public float At, Width, Bottom, Top;
        public CastleHole(float at, float width, float bottom, float top) { At = at; Width = width; Bottom = bottom; Top = top; }
    }

    /// <summary>Peças de obra que toda construção usa: parede com vãos, parapeito, corrimão, escada, piso, escada de mão.</summary>
    public static class CastleParts
    {
        /// <summary>Distância entre ameias, em metros.</summary>
        public const float MerlonEveryM = 1.4f;
        /// <summary>Corrida de cada degrau das escadas retas, em metros (degrau de 0,25 m a 32°).</summary>
        public static readonly float TreadM = CastleKit.StepRiseM / Mathf.Tan(CastleKit.StairSlopeDeg * Mathf.Deg2Rad);

        private static float YawOf(Vector3 dir) => Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

        /// <summary>
        /// Parede reta de a até c (base em a.y), espessura t. Visual no grupo g (null não desenha); solid=false não põe colisor.
        /// Os vãos viram portas e janelas de verdade.
        /// </summary>
        public static void Wall(CastleBuild b, Vector3 a, Vector3 c, float h, float t, Color color, Transform g, bool solid, params CastleHole[] holes)
        {
            var flat = new Vector3(c.x - a.x, 0f, c.z - a.z);
            var length = flat.magnitude;
            if (length < 0.01f) return;
            var u = flat / length;
            var yaw = YawOf(u);
            var list = new List<CastleHole>(holes ?? System.Array.Empty<CastleHole>());
            list.Sort((x, y) => x.At.CompareTo(y.At));
            var from = 0f;
            var i = 0;
            // Cartão 114: paredes que se cruzam no canto têm o mesmo topo e as mesmas faces; cada parede do prédio engrossa o desenho
            // (só o desenho, o colisor fica como está) em passos de 6 mm, e as faces deixam de ser coplanares.
            var grow = 0.006f * (b.WallSeq++ % 5);
            void Box(float s0, float s1, float y0, float y1)
            {
                if (s1 - s0 < 0.01f || y1 - y0 < 0.01f) return;
                var mid = a + u * ((s0 + s1) * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f);
                var size = new Vector3(t, y1 - y0, s1 - s0);
                if (g != null) b.Cube(mid, size + new Vector3(grow * 2f, grow * 2f, 0f), b.Style.Vary(color, CastleKit.Hash(i++, (int)(s0 * 10f)) * 0.5f), yaw, g);
                if (solid) b.Solid(mid, size, yaw);
            }
            foreach (var hole in list)
            {
                var s0 = Mathf.Clamp(hole.At - hole.Width * 0.5f, 0f, length);
                var s1 = Mathf.Clamp(hole.At + hole.Width * 0.5f, 0f, length);
                Box(from, s0, 0f, h);
                Box(s0, s1, 0f, Mathf.Min(hole.Bottom, h));
                Box(s0, s1, Mathf.Max(hole.Top, 0f), h);
                from = Mathf.Max(from, s1);
            }
            Box(from, length, 0f, h);
        }

        /// <summary>Parapeito de a até c sobre baseY: mureta de 0,9 m (com ameias, se pedido) e parede invisível até 2,7 m.</summary>
        public static void Parapet(CastleBuild b, Vector3 a, Vector3 c, float baseY, Transform g, bool merlons, Color color)
        {
            var flat = new Vector3(c.x - a.x, 0f, c.z - a.z);
            var length = flat.magnitude;
            if (length < 0.05f) return;
            var u = flat / length;
            var yaw = YawOf(u);
            var mid = (a + c) * 0.5f;
            mid.y = baseY;
            b.Cube(mid + Vector3.up * (CastleKit.ParapetM * 0.5f), new Vector3(CastleKit.ParapetThickM, CastleKit.ParapetM, length), color, yaw, g);
            b.Solid(mid + Vector3.up * (CastleKit.GuardM * 0.5f), new Vector3(CastleKit.ParapetThickM, CastleKit.GuardM, length), yaw);
            if (!merlons) return;
            var count = Mathf.FloorToInt(length / MerlonEveryM);
            for (var k = 0; k < count; k++)
            {
                var s = (k + 0.5f) * length / count - length * 0.5f;
                b.Cube(mid + u * s + Vector3.up * (CastleKit.ParapetM + 0.3f), new Vector3(CastleKit.ParapetThickM + 0.04f, 0.6f, 0.65f), color, yaw, g);
            }
        }

        /// <summary>Corrimão leve de a até c sobre baseY (postes e barra), com parede invisível até 2,7 m.</summary>
        public static void Rail(CastleBuild b, Vector3 a, Vector3 c, float baseY, Transform g, Color color)
        {
            var flat = new Vector3(c.x - a.x, 0f, c.z - a.z);
            var length = flat.magnitude;
            if (length < 0.05f) return;
            var u = flat / length;
            var yaw = YawOf(u);
            var mid = (a + c) * 0.5f;
            mid.y = baseY;
            b.Cube(mid + Vector3.up * 0.9f, new Vector3(0.12f, 0.1f, length), color, yaw, g);
            b.Cube(mid + Vector3.up * 0.45f, new Vector3(0.06f, 0.06f, length), color, yaw, g);
            var posts = Mathf.Max(1, Mathf.RoundToInt(length / 1.5f));
            for (var k = 0; k <= posts; k++)
            {
                var at = a + u * (length * k / posts) + Vector3.up * (baseY - a.y + 0.45f);
                // Cartão 114: o poste do canto é de dois corrimãos; só o primeiro o desenha (dois iguais no mesmo lugar brigam).
                if (!b.Posts.Add(Vector3Int.RoundToInt(at * 20f))) continue;
                b.Cube(at, new Vector3(0.1f, 0.9f, 0.1f), color, yaw, g);
            }
            b.Solid(mid + Vector3.up * (CastleKit.GuardM * 0.5f), new Vector3(0.15f, CastleKit.GuardM, length), yaw);
        }

        /// <summary>
        /// Escada reta que sobe rise metros a partir de bottom, na direção yaw, com largura w. Degraus de 0,25 m desenhados
        /// e uma rampa só de colisor por baixo. Devolve o ponto de cima (onde a escada chega).
        /// </summary>
        public static Vector3 Stairs(CastleBuild b, Vector3 bottom, float yaw, float rise, float w, Color color, Transform g)
        {
            var n = Mathf.Max(1, Mathf.RoundToInt(rise / CastleKit.StepRiseM));
            var r = rise / n;
            var u = CastleKit.Dir(yaw);
            var run = n * TreadM;
            for (var k = 0; k < n; k++)
            {
                var top = (k + 1) * r;
                b.Cube(bottom + u * ((k + 0.5f) * TreadM) + Vector3.up * (top * 0.5f), new Vector3(w, top, TreadM + 0.02f),
                    b.Style.Vary(color, (k % 2) * 0.4f), yaw, g);
                // O degrau desenhado vai até o chão: o miolo embaixo da rampa também é sólido, senão quem anda de lado
                // contra a escada entra nela por baixo da rampa.
                if (k > 0)
                    b.Solid(bottom + u * ((k + 0.5f) * TreadM) + Vector3.up * (k * r * 0.5f), new Vector3(w, k * r, TreadM + 0.02f), yaw);
            }
            var half = Vector3.up * (r * 0.5f);
            var end = bottom + u * run + Vector3.up * rise;
            b.Ramp(bottom + half - u * 0.1f, end + half, w);
            b.Link(bottom - u * 0.6f, end + u * 0.6f, true, "stairs");
            return end;
        }

        private const float FloorLiftM = 0.03f;

        /// <summary>Piso retangular com o topo em top (largura w em x, fundo d em z, girado yaw). Anota o piso para o alcance.</summary>
        public static GameObject Floor(CastleBuild b, Vector3 top, float w, float d, Color color, Transform g, string name = "", float yaw = 0f, bool pad = true)
        {
            if (pad) b.Pad(top, w, d, name);
            // Cartão 114: o desenho do piso sobe 1,5 cm sobre o colisor: o topo das paredes e dos blocos desse andar acaba na mesma
            // altura do piso e as duas faces brigavam.
            var c = top - Vector3.up * (CastleKit.SlabM * 0.5f);
            var size = new Vector3(w, CastleKit.SlabM, d);
            // O colisor sobe junto com o desenho: o pé fica em cima do piso, não afundado 3 cm.
            b.Solid(c + Vector3.up * (FloorLiftM * 0.5f), size + new Vector3(0f, FloorLiftM, 0f), yaw);
            return b.Cube(c + Vector3.up * FloorLiftM, size + new Vector3(0.04f, 0f, 0.04f), color, yaw, g);   // 2 cm a mais por lado: a borda não fica no plano da face da parede
        }

        /// <summary>Escada de mão (a peça ladder) em at, de frente para yaw, com h metros. Anota a passagem.</summary>
        public static GameObject Ladder(CastleBuild b, Vector3 at, float yaw, float h)
        {
            var world = b.Root.TransformPoint(at);
            var ctx = new SpawnContext
            {
                Game = b.Game, Parent = b.Root, Position = world, Yaw = b.Root.eulerAngles.y + yaw,
                Args = new Params("h=" + CastleKit.F(h))
            };
            var go = MechanicBehaviour.Create<Ladder>(ctx, "Ladder");
            var u = CastleKit.Dir(yaw);
            b.Link(at - u * 0.6f, at + u * 0.7f + Vector3.up * h, true, "ladder");
            return go;
        }

        /// <summary>Janela estreita (seteira) que atravessa a parede: um rasgo escuro com moldura.</summary>
        public static void Slit(CastleBuild b, Vector3 center, float yaw, float depth, Transform g)
        {
            b.Cube(center, new Vector3(0.45f, 1.1f, depth + 0.06f), b.Style.Window, yaw, g);
            b.Cube(center + Vector3.up * 0.62f, new Vector3(0.7f, 0.14f, depth + 0.1f), b.Style.Trim, yaw, g);
        }

        /// <summary>Coluna redonda de base em at, com h metros, capitel e base.</summary>
        public static void Column(CastleBuild b, Vector3 at, float h, float r, Transform g)
        {
            b.Shape(PrimitiveType.Cylinder, at + Vector3.up * (h * 0.5f), new Vector3(r * 2f, h * 0.5f, r * 2f), b.Style.Wall, 0f, g);
            b.Cube(at + Vector3.up * 0.15f, new Vector3(r * 2.6f, 0.3f, r * 2.6f), b.Style.Trim, 0f, g);
            b.Cube(at + Vector3.up * (h - 0.14f), new Vector3(r * 2.6f, 0.3f, r * 2.6f), b.Style.Trim, 0f, g);   // cartão 114: capitel 1 cm acima do topo da coluna
            b.Solid(at + Vector3.up * (h * 0.5f), new Vector3(r * 2f, h, r * 2f));
        }
    }
}
