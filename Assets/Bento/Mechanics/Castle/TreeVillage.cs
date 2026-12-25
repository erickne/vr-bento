using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Vila nas árvores: troncos grossos com plataformas em alturas diferentes, uma casinha em cada uma, escadas de mão do
    /// chão e pontes de tábua entre as plataformas (subindo de leve quando as alturas mudam). Lanternas e copas por cima.
    /// Começa em x=0 e segue para +x. Args: size=small|medium|large (3, 4 ou 6 árvores), look (padrão jungle).
    /// </summary>
    public sealed class TreeVillage : CastlePiece
    {
        private const float CrownSwayM = 0.12f;   // m de balanço no alto da copa (só no desenho)

        /// <summary>Lado das plataformas, em metros.</summary>
        public const float PlatformM = 6f;
        /// <summary>Raio do tronco, em metros.</summary>
        public const float TrunkRM = 0.8f;
        /// <summary>Largura das pontes, em metros.</summary>
        public const float BridgeWM = 1.4f;
        private const float HutM = 2.6f;
        private const float HutHM = 2.4f;

        private struct Tree { public Vector3 At; public float H; }
        private readonly List<Tree> _trees = new List<Tree>();
        // Vãos no corrimão de cada plataforma: (árvore, lado 0=S 1=E 2=N 3=W, posição ao longo do lado).
        private Vector3 _arrived;                    // onde o caminho de exemplo chegou pela última ponte
        private const float DetourClearM = 1f;       // m de folga do tronco no caminho de exemplo

        private readonly List<(int tree, int side, float at)> _gaps = new List<(int, int, float)>();

        /// <summary>Quantas árvores.</summary>
        public int Trees => _trees.Count;
        /// <summary>Altura da plataforma mais alta, no espaço da peça.</summary>
        public float TopY { get; private set; }

        protected override string DefaultLook => "jungle";

        protected override void Make(Params args)
        {
            var size = args.GetString("size", "medium").Trim().ToLowerInvariant();
            var plan = size == "large"
                ? new[] { (0f, 0f, 4f), (10f, 3f, 6.5f), (20f, 0f, 9f), (20f, 11f, 6.5f), (10f, 13f, 9f), (0f, 11f, 6.5f) }
                : size == "small"
                    ? new[] { (0f, 0f, 4f), (10f, 3f, 6.5f), (20f, 0f, 4.5f) }
                    : new[] { (0f, 0f, 4f), (10f, 3f, 6.5f), (20f, 0f, 9f), (29f, 4f, 6f) };
            foreach (var (x, z, h) in plan) _trees.Add(new Tree { At = new Vector3(x, 0f, z), H = h });
            Site.Walk(_trees[0].At + new Vector3(0f, 0f, -PlatformM * 0.5f - 2f));
            Site.Walk(_trees[0].At + new Vector3(-1.4f, 0f, -PlatformM * 0.5f - 0.4f));
            for (var i = 0; i + 1 < _trees.Count; i++) Bridge(i, i + 1);
            if (_trees.Count == 6) Bridge(5, 0);
            for (var i = 0; i < _trees.Count; i++) Platform(i);
            var lo = _trees[0].At; var hi = lo;
            foreach (var t in _trees) { lo = Vector3.Min(lo, t.At); hi = Vector3.Max(hi, t.At); }
            var margin = PlatformM * 0.5f + 3f;
            var ground = new Vector3((lo.x + hi.x) * 0.5f, 0.01f, (lo.z + hi.z) * 0.5f);
            var area = new Vector2(hi.x - lo.x + 2f * margin, hi.z - lo.z + 2f * margin);
            Site.Cube(ground, new Vector3(area.x, 0.02f, area.y), Style.Vary(Style.Floor, 0.4f));
            Site.Pad(ground + Vector3.up * 0.01f, area.x, area.y, "ground");
        }

        private static int SideOf(Vector3 dir) =>
            Mathf.Abs(dir.x) > Mathf.Abs(dir.z) ? (dir.x > 0f ? 1 : 3) : (dir.z > 0f ? 2 : 0);

        // Ponta da plataforma no lado que olha para dir, e a posição ao longo desse lado.
        private (Vector3 edge, float along) Edge(int i, Vector3 dir)
        {
            var t = _trees[i];
            var half = PlatformM * 0.5f;
            var side = SideOf(dir);
            var normal = side switch { 0 => Vector3.back, 1 => Vector3.right, 2 => Vector3.forward, _ => Vector3.left };
            var tangent = new Vector3(normal.z, 0f, -normal.x);
            // Onde a reta do centro na direção dir cruza o lado, limitada para a ponte caber no lado.
            var cos = Vector3.Dot(dir, normal);
            var along = Mathf.Clamp(Vector3.Dot(dir, tangent) / Mathf.Max(0.2f, cos) * half, -half + BridgeWM, half - BridgeWM);
            // A casinha ocupa o canto norte-leste: pontes nesses lados chegam na metade livre.
            if (side == 1) along = Mathf.Max(along, 0.4f);
            if (side == 2) along = Mathf.Min(along, -0.4f);
            return (t.At + normal * half + tangent * along + Vector3.up * t.H, along);
        }

        private void Bridge(int a, int b)
        {
            var dir = (_trees[b].At - _trees[a].At).normalized;
            var (from, alongA) = Edge(a, dir);
            var (to, alongB) = Edge(b, -dir);
            _gaps.Add((a, SideOf(dir), alongA));
            _gaps.Add((b, SideOf(-dir), alongB));
            var flat = to - from; flat.y = 0f;
            var yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            Site.Ramp(from, to, BridgeWM);
            var span = to - from;
            var n = Mathf.Max(3, Mathf.RoundToInt(flat.magnitude / 0.5f));
            for (var k = 0; k < n; k++)
            {
                var p = from + span * ((k + 0.5f) / n) + Vector3.down * 0.06f;
                Site.Cube(p, new Vector3(BridgeWM, 0.1f, flat.magnitude / n - 0.08f), Style.Vary(Style.Wood, (k % 3) * 0.3f), yaw);
            }
            var side = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, -Mathf.Sin(yaw * Mathf.Deg2Rad));
            foreach (var s in new[] { -1f, 1f })
            {
                var off = side * (s * (BridgeWM * 0.5f + 0.05f));
                // Corda: uma barra inclinada à altura do corrimão; o colisor de guarda é vertical e alto.
                var mid = (from + to) * 0.5f + off + Vector3.up * 0.9f;
                var rope = Site.Cube(mid, new Vector3(0.06f, 0.06f, span.magnitude), Style.Trim);
                rope.transform.localRotation = Quaternion.LookRotation(span.normalized);
                var lo = Mathf.Min(from.y, to.y);
                var hi = Mathf.Max(from.y, to.y);
                Site.Solid(new Vector3(mid.x, (lo + hi) * 0.5f + CastleKit.GuardM * 0.5f, mid.z), new Vector3(0.12f, hi - lo + CastleKit.GuardM, flat.magnitude), yaw);
                for (var k = 0; k <= 4; k++)
                    Site.Cube(from + span * (k / 4f) + off + Vector3.up * 0.45f, new Vector3(0.08f, 0.9f, 0.08f), Style.Wood);
            }
            Site.Link(from - dir * 0.6f, to + dir * 0.6f, true, "bridge");
            if (a > 0) Detour(a, _arrived, from - dir * 0.6f);
            Site.Walk(from - dir * 0.6f);
            Site.Walk(to + dir * 0.8f);
            _arrived = to + dir * 0.8f;
        }

        // Caminho de exemplo de uma ponte à outra pela plataforma: a reta passava pelo tronco do meio e entrava no canto
        // entre o tronco e a casinha (nordeste), de onde quem anda reto não sai. Contorna o tronco pelo lado livre.
        private void Detour(int i, Vector3 a, Vector3 b)
        {
            var c = _trees[i].At + Vector3.up * _trees[i].H;
            var ab = b - a; ab.y = 0f;
            if (ab.sqrMagnitude < 1e-4f) return;
            var t = Mathf.Clamp01(Vector3.Dot(c - a, ab) / ab.sqrMagnitude);
            var near = a + ab * t - c; near.y = 0f;
            if (near.magnitude > TrunkRM + DetourClearM) return;
            var perp = new Vector3(-ab.z, 0f, ab.x).normalized;
            if (Vector3.Dot(perp, new Vector3(1f, 0f, 1f)) > 0f) perp = -perp;   // longe da casinha
            Site.Walk(c + perp * (TrunkRM + DetourClearM));
        }

        private void Platform(int i)
        {
            var t = _trees[i];
            var c = t.At; var h = t.H; var half = PlatformM * 0.5f;
            TopY = Mathf.Max(TopY, h);
            var g = Site.Group("Tree" + i, c + Vector3.up * h);
            Site.See().Add(g, true);
            // Tronco com raízes; copa de folhas por cima.
            Site.Shape(PrimitiveType.Cylinder, c + Vector3.up * ((h + HutHM + 2f) * 0.5f), new Vector3(TrunkRM * 2f, (h + HutHM + 2f) * 0.5f, TrunkRM * 2f), Style.Wood);
            Site.SolidDisc(c + Vector3.up * ((h + HutHM + 2f) * 0.5f), TrunkRM, h + HutHM + 2f);   // tronco firme do tamanho do desenho
            for (var k = 0; k < 4; k++)
                Site.Block(c + CastleKit.Dir(k * 90f + 45f) * (TrunkRM + 0.3f) + Vector3.up * 0.2f, new Vector3(0.4f, 0.4f, 1.2f), Style.Wood, k * 90f + 45f);   // raiz firme
            for (var k = 0; k < 5; k++)
            {
                var off = k == 0 ? Vector3.zero : CastleKit.Dir(k * 90f) * 2.2f;
                // Copa firme: quem pula da casinha para as folhas pousa nelas.
                var crown = Site.Shape(PrimitiveType.Sphere, c + off + Vector3.up * (h + HutHM + 3f + (k == 0 ? 1f : 0f)), new Vector3(4.2f, 3f, 4.2f),
                    Style.Vary(Style.Roof, k * 0.2f), 0f, g);
                Site.Hull(crown);
                // Cartão 98: a copa balança no vento, só no desenho (o colisor fica parado onde a criança pousa).
                if (Vida.On) Vida.Mark(crown, Vida.Kind.Sway, CrownSwayM, 0.8f);
            }
            // Plataforma, vigas por baixo e corrimão com vãos.
            CastleParts.Floor(Site, c + Vector3.up * h, PlatformM, PlatformM, Style.Floor, g, "platform");
            foreach (var s in new[] { -1f, 1f })
                Site.Block(c + new Vector3(s * (half - 0.4f), h - 0.55f, 0f), new Vector3(0.3f, 0.4f, PlatformM), Style.Wood, 0f, g);
            var ladderAt = -half + 1.6f;
            _gaps.Add((i, 0, -ladderAt));   // no lado sul a tangente aponta para -x
            for (var side = 0; side < 4; side++) Railing(i, side, g);
            CastleParts.Ladder(Site, c + new Vector3(ladderAt, 0f, -half - 0.05f), 0f, h);
            // Casinha no canto norte-leste, porta para o sul.
            var hut = c + new Vector3(half - HutM * 0.5f - 0.3f, h, half - HutM * 0.5f - 0.3f);
            var hw = HutM * 0.5f;
            var door = new CastleHole(hw, 1.1f, 0f, 1.9f);
            CastleParts.Wall(Site, hut + new Vector3(-hw, 0f, -hw), hut + new Vector3(hw, 0f, -hw), HutHM, 0.2f, Style.Wall, g, true, door);
            CastleParts.Wall(Site, hut + new Vector3(hw, 0f, -hw), hut + new Vector3(hw, 0f, hw), HutHM, 0.2f, Style.Wall, g, true,
                new CastleHole(hw, 0.7f, 1.1f, 1.8f));
            CastleParts.Wall(Site, hut + new Vector3(hw, 0f, hw), hut + new Vector3(-hw, 0f, hw), HutHM, 0.2f, Style.Wall, g, true);
            CastleParts.Wall(Site, hut + new Vector3(-hw, 0f, hw), hut + new Vector3(-hw, 0f, -hw), HutHM, 0.2f, Style.Wall, g, true,
                new CastleHole(hw, 0.7f, 1.1f, 1.8f));
            Site.Hull(Art.Cone(g, hut - c - Vector3.up * h + Vector3.up * HutHM, new Vector3(HutM * 1.5f, 1.6f, HutM * 1.5f), Style.Roof));   // telhado da casinha firme
            Site.Pad(hut + Vector3.up * 0.02f, HutM - 0.4f, HutM - 0.4f, "hut");
            Site.Link(hut + new Vector3(0f, 0f, -hw - 0.7f), hut + new Vector3(0f, 0f, -hw + 0.6f), true, "door");
            var lamp = new GameObject("Lantern").transform;
            lamp.SetParent(Site.Live, false);
            lamp.localPosition = hut + new Vector3(-hw - 0.4f, 2.2f, -hw - 0.3f);
            Art.Part(PrimitiveType.Sphere, lamp, Vector3.zero, Vector3.one * 0.35f, new Color(1f, 0.85f, 0.45f));
            Art.Part(PrimitiveType.Cube, lamp, Vector3.up * 0.3f, new Vector3(0.03f, 0.4f, 0.03f), Style.Metal);
            lamp.gameObject.AddComponent<GlowSource>().As(GlowSource.LampTint, 0.6f).Radius = 5f;
            var swing = lamp.gameObject.AddComponent<CastleMotion>();
            swing.Mode = CastleMotion.Kind.Swing; swing.Axis = Vector3.forward; swing.Speed = 0.4f + i * 0.07f; swing.Amount = 7f;
        }

        // Corrimão de um lado da plataforma, aberto nos vãos (pontes e escada).
        private void Railing(int i, int side, Transform g)
        {
            var t = _trees[i];
            var half = PlatformM * 0.5f;
            var normal = side switch { 0 => Vector3.back, 1 => Vector3.right, 2 => Vector3.forward, _ => Vector3.left };
            var tangent = new Vector3(normal.z, 0f, -normal.x);
            var cuts = new List<float>();
            foreach (var gap in _gaps) if (gap.tree == i && gap.side == side) cuts.Add(gap.at);
            cuts.Sort();
            var start = -half;
            var y = t.H;
            var basePt = t.At + normal * (half - 0.08f) + Vector3.up * y;
            foreach (var at in cuts)
            {
                var stop = at - BridgeWM * 0.5f - 0.15f;
                if (stop - start > 0.3f) CastleParts.Rail(Site, basePt + tangent * start, basePt + tangent * stop, y, g, Style.Wood);
                start = at + BridgeWM * 0.5f + 0.15f;
            }
            if (half - start > 0.3f) CastleParts.Rail(Site, basePt + tangent * start, basePt + tangent * half, y, g, Style.Wood);
        }
    }
}
