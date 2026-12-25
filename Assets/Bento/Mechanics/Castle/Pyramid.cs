using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Pirâmide de degraus: por fora, terraços com escadas em zigue-zague até o templo do alto (com uma esfera que brilha);
    /// por dentro do primeiro degrau, corredor de entrada com tochas, a câmara do sarcófago e uma sala escondida atrás de uma
    /// parede falsa que desliza quando a criança encosta. Dentro, o clima vira escuro de tumba. Entrada em -z.
    /// Args: size=small|medium|large, look (padrão sand), mood (none desliga).
    /// </summary>
    public sealed class Pyramid : CastlePiece
    {
        private const float WornCornerM = 0.3f;   // m de quina gasta nos degraus grandes (só no desenho)

        /// <summary>Altura de cada degrau da pirâmide, em metros.</summary>
        public const float TierM = CastleKit.StoreyM;
        /// <summary>Largura de cada terraço, em metros.</summary>
        public const float InsetM = 2.5f;
        /// <summary>Espessura das paredes da câmara, em metros.</summary>
        public const float WallM = 1.5f;
        private const float StairW = 1.6f;
        private const float HiddenM = 4.5f;   // lado da sala escondida
        private const float LandingM = 1.2f;  // m de patamar no alto de cada escada

        /// <summary>Quantos degraus.</summary>
        public int Tiers { get; private set; }
        /// <summary>Altura do topo, no espaço da peça.</summary>
        public float TopY => Tiers * TierM;
        /// <summary>A parede falsa.</summary>
        public SecretDoor Secret { get; private set; }

        protected override string DefaultLook => "sand";

        protected override void Make(Params args)
        {
            var size = args.GetString("size", "small").Trim().ToLowerInvariant();
            Tiers = size == "large" ? 5 : size == "medium" ? 4 : 3;
            var s0 = size == "large" ? 13f : size == "medium" ? 11f : 9f;
            var H = TierM;
            var see = Site.See();
            var walls = Site.Group("Walls", Vector3.zero);
            see.Add(walls, false);
            var upper = Site.Group("Upper", Vector3.up * (H - 0.3f));
            see.Add(upper, true);

            // Primeiro degrau oco: paredes grossas com a porta no sul.
            var ie = s0 - WallM;
            var door = new CastleHole(s0, 2.4f, 0f, 2.6f);
            CastleParts.Wall(Site, new Vector3(-s0, 0f, -s0 + WallM * 0.5f), new Vector3(s0, 0f, -s0 + WallM * 0.5f), H, WallM, Style.Wall, walls, true, door);
            CastleParts.Wall(Site, new Vector3(s0, 0f, s0 - WallM * 0.5f), new Vector3(-s0, 0f, s0 - WallM * 0.5f), H, WallM, Style.Wall, walls, true);
            CastleParts.Wall(Site, new Vector3(s0 - WallM * 0.5f, 0f, -ie), new Vector3(s0 - WallM * 0.5f, 0f, ie), H, WallM, Style.Wall, walls, true);
            CastleParts.Wall(Site, new Vector3(-s0 + WallM * 0.5f, 0f, ie), new Vector3(-s0 + WallM * 0.5f, 0f, -ie), H, WallM, Style.Wall, walls, true);
            foreach (var x in new[] { -1.6f, 1.6f })
                Site.Block(new Vector3(x, 1.5f, -s0 - 0.1f), new Vector3(0.7f, 3f, 0.4f), Style.Trim, 0f, walls);
            Site.Block(new Vector3(0f, 3.1f, -s0 - 0.1f), new Vector3(4f, 0.6f, 0.45f), Style.Trim, 0f, walls);
            Site.Block(new Vector3(0f, 3.1f, -s0 - 0.35f), new Vector3(0.9f, 0.4f, 0.1f), new Color(0.2f, 0.55f, 0.9f), 0f, walls);   // olho pintado
            Site.Cube(new Vector3(0f, 0.01f, 0f), new Vector3(2f * ie, 0.03f, 2f * ie), Style.Floor, 0f, Site.Art);
            Site.Link(new Vector3(0f, 0f, -s0 - 0.8f), new Vector3(0f, 0f, -s0 + WallM + 0.8f), true, "door");

            // Por dentro: corredor de entrada, câmara com sarcófago, colunas e desenhos na parede.
            var corridor = 4f;
            foreach (var x in new[] { -1.6f, 1.6f })
            {
                Site.Block(new Vector3(x, H * 0.5f, -ie + corridor * 0.5f), new Vector3(0.5f, H, corridor), Style.Wall, 0f, walls);
                Site.Torch(new Vector3(x + (x < 0f ? 0.28f : -0.28f), 2.2f, -ie + corridor * 0.5f), x < 0f ? 270f : 90f);
            }
            Site.Block(new Vector3(0f, 0.5f, 1f), new Vector3(1.2f, 1f, 2.4f), Style.Trim, 0f, walls);
            Site.Block(new Vector3(0f, 1.05f, 1f), new Vector3(1.3f, 0.12f, 2.5f), Style.Glow, 0f, walls);
            Site.Block(new Vector3(0f, 1.2f, 0.1f), new Vector3(0.6f, 0.3f, 0.5f), Style.Glow, 0f, walls);
            foreach (var x in new[] { -3f, 3f }) CastleParts.Column(Site, new Vector3(x, 0f, -1.5f), H, 0.35f, walls);
            Color[] paint = { new Color(0.2f, 0.55f, 0.9f), new Color(0.9f, 0.35f, 0.25f), new Color(0.25f, 0.7f, 0.45f) };
            for (var i = 0; i < 6; i++)
                Site.Cube(new Vector3(-ie + 0.06f, 1.4f + (i % 2) * 0.7f, -ie + 2f + i * 1.6f), new Vector3(0.05f, 0.5f, 0.5f), paint[i % 3], 0f, walls);
            Site.Torch(new Vector3(-ie + 0.12f, 2.2f, 2f), 270f);
            Site.Torch(new Vector3(0f, 2.2f, ie - 0.12f), 0f);
            var zw = ie - HiddenM;
            Site.Pad(new Vector3(0f, 0.02f, (-ie + zw) * 0.5f), 2f * ie, zw + ie, "chamber");
            Site.Pad(new Vector3((-ie + ie - HiddenM) * 0.5f, 0.02f, (zw + ie) * 0.5f), 2f * ie - HiddenM, HiddenM, "chamberN");
            Site.Link(new Vector3(-2f, 0f, zw - 0.8f), new Vector3(-2f, 0f, zw + 0.8f), true, "chamber");

            // Sala escondida: a parede falsa no sul dela e uma parede comum no oeste.
            Secret = Child<SecretDoor>("SecretWall", new Vector3(ie - HiddenM * 0.5f, 0f, zw), 0f, $"w=1.6;h=2.4;span={CastleKit.F(HiddenM)}");
            Site.Block(new Vector3(ie - HiddenM, H * 0.5f, (zw + ie) * 0.5f), new Vector3(0.5f, H, HiddenM), Style.Wall, 0f, walls);
            var hidden = new Vector3(ie - HiddenM * 0.5f, 0f, (zw + ie) * 0.5f);
            Site.Pad(hidden + Vector3.up * 0.02f, HiddenM - 0.5f, HiddenM - 0.5f, "hidden");
            var gem = new GameObject("Gem").transform;
            gem.SetParent(Site.Live, false);
            gem.localPosition = hidden + Vector3.up * 1.4f;
            Art.Part(PrimitiveType.Cube, gem, Vector3.zero, Vector3.one * 0.6f, Style.Glow).transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            gem.gameObject.AddComponent<GlowSource>().As(GlowSource.CrystalTint, 0f).Radius = 6f;
            gem.gameObject.AddComponent<CastleMotion>().Speed = 50f;
            Site.Block(hidden + new Vector3(0f, 0.4f, 0f), new Vector3(0.9f, 0.8f, 0.9f), Style.Trim, 0f, walls);

            // Degraus de fora (corpo maciço), terraços e escadas em zigue-zague; o teto da câmara é o primeiro terraço.
            CastleParts.Floor(Site, new Vector3(0f, H, 0f), 2f * s0, 2f * s0, Style.Wall, upper, "", 0f, false);
            for (var k = 1; k < Tiers; k++)
            {
                var s = s0 - k * InsetM;
                var tierSize = new Vector3(2f * s, H - 0.3f, 2f * s);
                var tier = Site.Block(new Vector3(0f, k * H + (H - 0.3f) * 0.5f, 0f), tierSize, Style.Vary(Style.Wall, k % 2 * 0.5f), 0f, upper);
                if (Vida.On)
                {
                    // Cartão 98: quinas gastas pelo vento. Só o desenho arredonda (para dentro); o colisor é a caixa de antes.
                    tier.transform.localScale = Vector3.one;
                    tier.GetComponent<MeshFilter>().sharedMesh = RoundMesh.SoftBox(tierSize, WornCornerM, 2);
                }
                CastleParts.Floor(Site, new Vector3(0f, (k + 1) * H, 0f), 2f * s, 2f * s, Style.Trim, upper, "", 0f, false);
            }
            for (var k = 0; k < Tiers - 1; k++) Terrace(k, s0, upper);
            var sTop = s0 - (Tiers - 1) * InsetM;
            Site.Pad(new Vector3(0f, TopY, 0f), 2f * sTop, 2f * sTop, "top");
            var run = Mathf.RoundToInt(H / CastleKit.StepRiseM) * CastleParts.TreadM;
            var climbX = 2.2f;
            var end = CastleParts.Stairs(Site, new Vector3(climbX, 0f, -s0 - StairW * 0.5f), 90f, H, StairW, Style.Trim, Site.Art);
            Landing(end, 90f, Site.Art);
            Site.Link(end, new Vector3(end.x, H, -s0 + 1f), true, "landing");
            Site.Apron(Vector3.zero, s0, s0, 4f);
            Site.Walk(new Vector3(0f, 0f, -s0 - 3f));
            Site.Walk(new Vector3(climbX - 1f, 0f, -s0 - 0.8f));
            Site.Walk(end + new Vector3(0.3f, 0f, 0f));
            Site.Walk(new Vector3(end.x, H, -s0 + 1f));
            for (var k = 0; k < Tiers - 1; k++)
            {
                var s = s0 - (k + 1) * InsetM;
                var up = k % 2 == 0 ? 270f : 90f;
                var x0 = k % 2 == 0 ? run * 0.5f : -run * 0.5f;
                var z = -s - StairW * 0.5f;
                var y = (k + 1) * H;
                var top = CastleParts.Stairs(Site, new Vector3(x0, y, z), up, H, StairW, Style.Trim, upper);
                Landing(top, up, upper);
                Site.Link(top, new Vector3(top.x, y + H, -s + 1f), true, "landing");
                Site.Walk(new Vector3(x0 + (k % 2 == 0 ? 1f : -1f), y, -s - InsetM + 0.9f));
                Site.Walk(new Vector3(x0 + (k % 2 == 0 ? 0.6f : -0.6f), y, z));
                Site.Walk(top);
                Site.Walk(new Vector3(top.x, y + H, -s + 1f));
            }
            Shrine(sTop, upper);
            var mood = args.GetString("mood", "cave");
            if (mood != "none")
                Child<MoodZone>("Mood", Vector3.up * 0.05f, 0f, $"theme={mood};dark=0.7;music=desert;w={CastleKit.F(2f * ie)};d={CastleKit.F(2f * ie)};h={CastleKit.F(H - 0.4f)}");
        }

        // Patamar maciço no alto de cada escada: a escada corre por fora do degrau e acabava no ar; quem subia reto caía
        // um andar inteiro (cartão 76). Com o patamar, a criança para, vira e entra no terraço.
        private void Landing(Vector3 top, float yaw, Transform g) =>
            Site.Block(top + CastleKit.Dir(yaw) * (LandingM * 0.5f) - Vector3.up * (TierM * 0.5f), new Vector3(StairW, TierM, LandingM), Style.Trim, yaw, g);

        // Terraço em cima do degrau k: quatro faixas (pisos) ligadas nos cantos, com mureta só nas quinas externas.
        private void Terrace(int k, float s0, Transform g)
        {
            var outer = s0 - k * InsetM;
            var inner = outer - InsetM;
            var y = (k + 1) * TierM;
            var mid = (outer + inner) * 0.5f;
            Site.Pad(new Vector3(0f, y, -mid), 2f * outer, InsetM, "terraceS");
            Site.Pad(new Vector3(0f, y, mid), 2f * outer, InsetM, "terraceN");
            Site.Pad(new Vector3(mid, y, 0f), InsetM, 2f * inner, "terraceE");
            Site.Pad(new Vector3(-mid, y, 0f), InsetM, 2f * inner, "terraceW");
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    Site.Link(new Vector3(sx * mid, y, sz * mid), new Vector3(sx * mid, y, sz * (inner - 0.6f)), true, "corner");
            // Vasos e estatuetas de gato nos terraços.
            Site.Shape(PrimitiveType.Cylinder, new Vector3(-mid, y + 0.35f, -mid), new Vector3(0.6f, 0.35f, 0.6f), Style.Roof, 0f, g);
            Site.SolidDisc(new Vector3(-mid, y + 0.35f, -mid), 0.3f, 0.7f);
            Site.Block(new Vector3(mid, y + 0.5f, mid), new Vector3(0.4f, 1f, 0.6f), Style.Metal, 0f, g);
        }

        private void Shrine(float s, Transform g)
        {
            var y = TopY;
            var c = s - 0.7f;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    CastleParts.Column(Site, new Vector3(sx * c, y, sz * c), 2.8f, 0.3f, g);
            // Telhado do santuário firme: quem pula nele fica em cima.
            Site.Block(new Vector3(0f, y + 3f, 0f), new Vector3(2f * s, 0.4f, 2f * s), Style.Trim, 0f, g);
            Site.Hull(Art.Cone(g, new Vector3(0f, y + 3.2f - (TierM - 0.3f), 0f), new Vector3(2f * s - 0.5f, 1.6f, 2f * s - 0.5f), Style.Glow));
            Site.Block(new Vector3(0f, y + 0.4f, 0f), new Vector3(0.9f, 0.8f, 0.9f), Style.Trim, 0f, g);
            var orb = new GameObject("Orb").transform;
            orb.SetParent(Site.Live, false);
            orb.localPosition = new Vector3(0f, y + 1.4f, 0f);
            Art.Part(PrimitiveType.Sphere, orb, Vector3.zero, Vector3.one * 0.7f, Style.Glow);
            orb.gameObject.AddComponent<GlowSource>().As(GlowSource.CrystalTint, 0f).Radius = 7f;
            var bob = orb.gameObject.AddComponent<CastleMotion>();
            bob.Mode = CastleMotion.Kind.Bob; bob.Speed = 0.6f; bob.Amount = 0.25f;
        }
    }
}
