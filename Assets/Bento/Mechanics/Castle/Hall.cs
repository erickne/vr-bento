using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Salão de dois andares: mezanino em U com corrimão, colunas, escadaria larga no meio, lustre de velas que balança,
    /// lareira acesa, mesa comprida e telhado de duas águas (ou telhado andável). Porta ao sul (-z).
    /// Args: w (16), d (12), base (m abaixo do piso onde está o chão de fora; põe escadaria na frente), roof=gable|walk,
    /// balcony=1, secret=1 (estante giratória para uma sala escondida a oeste), stairdown=1 (vão com escada para a masmorra embaixo), look.
    /// </summary>
    public sealed class Hall : CastlePiece
    {
        /// <summary>Espessura das paredes, em metros.</summary>
        public const float WallTM = 0.5f;
        /// <summary>Fundo do mezanino, em metros.</summary>
        public const float MezzanineM = 3f;
        private const float StairWidthM = 3f;

        private float _w, _d;

        /// <summary>Piso mais alto andável (mezanino ou telhado), no espaço da peça.</summary>
        public float TopY { get; private set; }

        protected override void Make(Params args)
        {
            _w = Mathf.Max(12f, args.GetFloat("w", 16f));
            _d = Mathf.Max(10f, args.GetFloat("d", 12f));
            var baseDrop = Mathf.Max(0f, args.GetFloat("base", 0f));
            var walkRoof = args.GetString("roof", "gable").ToLowerInvariant() == "walk";
            var stairDown = args.GetBool("stairdown", false);
            var hw = _w * 0.5f; var hd = _d * 0.5f;
            var iw = hw - WallTM; var id = hd - WallTM;
            var H = CastleKit.StoreyM;
            var see = Site.See();
            var g0 = Site.Group("Ground", Vector3.zero);
            var g1 = Site.Group("Upper", Vector3.up * H);
            var g2 = Site.Group("Roof", Vector3.up * 2f * H);
            see.Add(g0, true); see.Add(g1, true); see.Add(g2, true);

            // Piso de baixo (com vão para a masmorra, se pedido).
            if (stairDown)
            {
                const float holeX0 = -1.4f;
                CastleParts.Floor(Site, new Vector3((holeX0 + iw) * 0.5f, 0f, 0f), iw - holeX0, _d - 2f * WallTM, Style.Floor, g0, "", 0f, false);
                CastleParts.Floor(Site, new Vector3((-iw + holeX0) * 0.5f, 0f, (1.5f + id) * 0.5f), holeX0 + iw, id - 1.5f, Style.Floor, g0, "", 0f, false);
                CastleParts.Floor(Site, new Vector3((-iw + holeX0) * 0.5f, 0f, -(1.5f + id) * 0.5f), holeX0 + iw, id - 1.5f, Style.Floor, g0, "", 0f, false);
                CastleParts.Rail(Site, new Vector3(-iw, 0f, 1.55f), new Vector3(holeX0, 0f, 1.55f), 0f, g0, Style.Trim);
                CastleParts.Rail(Site, new Vector3(-iw, 0f, -1.55f), new Vector3(holeX0, 0f, -1.55f), 0f, g0, Style.Trim);
            }
            else CastleParts.Floor(Site, Vector3.zero, _w - 0.2f, _d - 0.2f, Style.Floor, g0, "", 0f, false);
            Site.Pad(Vector3.zero, iw * 2f, id * 2f, "hall");
            // Tapete vermelho da porta até a escada.
            Site.Cube(new Vector3(0f, 0.015f, -hd * 0.45f), new Vector3(2.2f, 0.02f, hd * 0.9f), Style.Flag, 0f, g0);

            // Paredes: porta grande ao sul; sacada a leste em cima; estante a oeste embaixo.
            var balcony = args.GetBool("balcony", false);
            var secret = args.GetBool("secret", false);
            var door = new CastleHole(hw, 3f, 0f, 3.2f);
            Walls(0f, H, g0, Style.Wall, south: new[] { door }, west: secret ? new[] { new CastleHole(1.6f, 2f, 0f, 2.9f) } : null);
            Walls(H, H, g1, Style.Vary(Style.Wall, 0.3f), east: balcony ? new[] { new CastleHole(hd - WallTM, 1.6f, 0f, CastleKit.DoorHeightM) } : null, windows: true);
            Site.Link(new Vector3(0f, 0f, -hd - 0.7f), new Vector3(0f, 0f, -id + 0.8f), true, "door");
            if (baseDrop > 0f)
            {
                var run = Mathf.RoundToInt(baseDrop / CastleKit.StepRiseM) * CastleParts.TreadM;
                CastleParts.Stairs(Site, new Vector3(0f, -baseDrop, -hd - run), 0f, baseDrop, 4f, Style.Trim, g0);
                Site.Walk(new Vector3(0f, -baseDrop, -hd - run - 1.5f));
            }
            else Site.Walk(new Vector3(0f, 0f, -hd - 1.2f));
            Site.Walk(new Vector3(0f, 0f, -id + 1f));

            // Mezanino em U e escadaria no meio.
            var mz = id - MezzanineM;
            CastleParts.Floor(Site, new Vector3(0f, H, (id + mz) * 0.5f), iw * 2f, MezzanineM, Style.Floor, g1, "mezzN");
            CastleParts.Floor(Site, new Vector3(iw - MezzanineM * 0.5f, H, (mz - id) * 0.5f), MezzanineM, mz + id, Style.Floor, g1, "mezzE");
            CastleParts.Floor(Site, new Vector3(-iw + MezzanineM * 0.5f, H, (mz - id) * 0.5f), MezzanineM, mz + id, Style.Floor, g1, "mezzW");
            Site.Link(new Vector3(0f, H, (id + mz) * 0.5f), new Vector3(iw - MezzanineM * 0.5f, H, mz - 1f), true, "mezz");
            Site.Link(new Vector3(0f, H, (id + mz) * 0.5f), new Vector3(-iw + MezzanineM * 0.5f, H, mz - 1f), true, "mezz");
            var run2 = Mathf.RoundToInt(H / CastleKit.StepRiseM) * CastleParts.TreadM;
            CastleParts.Stairs(Site, new Vector3(0f, 0f, mz - run2), 0f, H, StairWidthM, Style.Trim, g0);
            var ix = iw - MezzanineM;
            var sx = StairWidthM * 0.5f;
            CastleParts.Rail(Site, new Vector3(-ix, H, mz), new Vector3(-sx, H, mz), H, g1, Style.Wood);
            CastleParts.Rail(Site, new Vector3(sx, H, mz), new Vector3(ix, H, mz), H, g1, Style.Wood);
            CastleParts.Rail(Site, new Vector3(ix, H, mz), new Vector3(ix, H, -id), H, g1, Style.Wood);
            CastleParts.Rail(Site, new Vector3(-ix, H, -id), new Vector3(-ix, H, mz), H, g1, Style.Wood);
            foreach (var x in new[] { -ix, ix })
                foreach (var z in new[] { -id + 1.5f, (mz - id) * 0.5f + 0.5f, mz })
                    CastleParts.Column(Site, new Vector3(x, 0f, z), H - CastleKit.SlabM, 0.3f, g0);
            foreach (var x in new[] { -sx - 1f, sx + 1f }) CastleParts.Column(Site, new Vector3(x, 0f, mz), H - CastleKit.SlabM, 0.3f, g0);
            Site.Walk(new Vector3(0f, 0f, mz - run2 - 1f));
            for (var k = 1; k <= 3; k++) Site.Walk(new Vector3(0f, H * k / 3f, mz - run2 + run2 * k / 3f));
            Site.Walk(new Vector3(0f, H, (id + mz) * 0.5f));
            TopY = H;

            Furnish(iw, id, H);
            Chandelier(new Vector3(0f, 2f * H - 0.2f, -1f));
            if (walkRoof)
            {
                // Teto com alçapão no canto noroeste, por onde sobe a escada de mão do mezanino.
                var hz = id - 0.9f;
                var hx0 = -iw + 0.4f; var hx1 = -iw + 2.2f;
                CastleParts.Floor(Site, new Vector3(0f, 2f * H, (-hd + hz) * 0.5f), _w, hz + hd, Style.Floor, g2, "hallroof");
                CastleParts.Floor(Site, new Vector3((hx1 + hw) * 0.5f, 2f * H, (hz + hd) * 0.5f), hw - hx1, hd - hz, Style.Floor, g2, "", 0f, false);
                CastleParts.Floor(Site, new Vector3((-hw + hx0) * 0.5f, 2f * H, (hz + hd) * 0.5f), hx0 + hw, hd - hz, Style.Floor, g2, "", 0f, false);
                var px = hw - 0.2f; var pz = hd - 0.2f;
                CastleParts.Parapet(Site, new Vector3(-px, 2f * H, -pz), new Vector3(px, 2f * H, -pz), 2f * H, g2, true, Style.Wall);
                CastleParts.Parapet(Site, new Vector3(px, 2f * H, -pz), new Vector3(px, 2f * H, pz), 2f * H, g2, true, Style.Wall);
                CastleParts.Parapet(Site, new Vector3(px, 2f * H, pz), new Vector3(-px, 2f * H, pz), 2f * H, g2, true, Style.Wall);
                CastleParts.Parapet(Site, new Vector3(-px, 2f * H, pz), new Vector3(-px, 2f * H, -pz), 2f * H, g2, true, Style.Wall);
                var chimney = new Vector3(hw - 2f, 2f * H, -1f);
                Site.Block(chimney + Vector3.up * 1f, new Vector3(1.2f, 2f, 1.2f), Style.Trim, 0f, g2);
                var smoke = new GameObject("Smoke").transform;
                smoke.SetParent(Site.Live, false);
                smoke.localPosition = chimney + Vector3.up * 2.1f;
                smoke.gameObject.AddComponent<CastleSmoke>().Build(new Color(0.6f, 0.6f, 0.65f));
                // Escada de mão do mezanino norte até o telhado, por um alçapão no canto.
                CastleParts.Ladder(Site, new Vector3(-iw + 1.3f, H, id - 0.6f), 180f, H);
                TopY = 2f * H;
            }
            else Gable(g2);
            if (balcony) Child<Balcony>("Balcony", new Vector3(hw, 0f, 0f), 90f, $"h={CastleKit.F(H)};w=3.2;d=2;look={Style.Name}");
            if (secret) SecretRoom(hw, hd, id, baseDrop);
        }

        // Quatro paredes do andar: base em y, altura h, com vãos opcionais por face.
        private void Walls(float y, float h, Transform g, Color color, CastleHole[] south = null, CastleHole[] north = null,
            CastleHole[] east = null, CastleHole[] west = null, bool windows = false)
        {
            var hw = _w * 0.5f; var hd = _d * 0.5f; var m = WallTM * 0.5f;
            CastleParts.Wall(Site, new Vector3(-hw, y, -hd + m), new Vector3(hw, y, -hd + m), h, WallTM, color, g, true, south ?? System.Array.Empty<CastleHole>());
            CastleParts.Wall(Site, new Vector3(hw, y, hd - m), new Vector3(-hw, y, hd - m), h, WallTM, color, g, true, north ?? System.Array.Empty<CastleHole>());
            CastleParts.Wall(Site, new Vector3(hw - m, y, -hd + WallTM), new Vector3(hw - m, y, hd - WallTM), h, WallTM, color, g, true, east ?? System.Array.Empty<CastleHole>());
            CastleParts.Wall(Site, new Vector3(-hw + m, y, hd - WallTM), new Vector3(-hw + m, y, -hd + WallTM), h, WallTM, color, g, true, west ?? System.Array.Empty<CastleHole>());
            // Cinta de pedra em volta, na altura do piso de cima: quatro faixas (uma placa cheia taparia o salão).
            var top = y + h - 0.15f;
            Site.Block(new Vector3(0f, top, -hd - 0.05f), new Vector3(_w + 0.3f, 0.3f, 0.2f), Style.Trim, 0f, g);
            Site.Block(new Vector3(0f, top, hd + 0.05f), new Vector3(_w + 0.3f, 0.3f, 0.2f), Style.Trim, 0f, g);
            Site.Block(new Vector3(hw + 0.05f, top, 0f), new Vector3(0.2f, 0.3f, _d + 0.3f), Style.Trim, 0f, g);
            Site.Block(new Vector3(-hw - 0.05f, top, 0f), new Vector3(0.2f, 0.3f, _d + 0.3f), Style.Trim, 0f, g);
            if (!windows) return;
            for (var i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                Window(new Vector3(i * _w * 0.18f, y + 1.6f, -hd), 0f, g);
                Window(new Vector3(i * _w * 0.18f, y + 1.6f, hd), 180f, g);
            }
        }

        private void Window(Vector3 at, float yaw, Transform g)
        {
            Site.Block(at, new Vector3(1f, 1.6f, WallTM + 0.08f), Style.Window, yaw, g);   // vidro sai da parede: firme
            Site.Block(at + Vector3.up * 0.9f, new Vector3(1.3f, 0.2f, WallTM + 0.14f), Style.Trim, yaw, g);
            Site.Block(at - Vector3.up * 0.85f, new Vector3(1.3f, 0.12f, WallTM + 0.14f), Style.Trim, yaw, g);
        }

        private void Furnish(float iw, float id, float h)
        {
            var g = Site.Art;
            // Lareira acesa na parede oeste do térreo.
            var hearth = new Vector3(-iw + 0.4f, 0f, -id + 3.2f);
            Site.Block(hearth + new Vector3(0f, 1.2f, 0f), new Vector3(0.8f, 2.4f, 2.6f), Style.Trim);
            Site.Cube(hearth + new Vector3(0.42f, 0.6f, 0f), new Vector3(0.05f, 1.1f, 1.6f), Style.Window, 0f, g);
            var fire = new GameObject("Hearth").transform;
            fire.SetParent(Site.Live, false);
            fire.localPosition = hearth + new Vector3(0.7f, 0.05f, 0f);
            fire.gameObject.AddComponent<CastleFire>().Build(0.8f);
            fire.gameObject.AddComponent<GlowSource>().As(GlowSource.FireTint, 1f).Radius = 7f;
            // Mesa comprida com bancos.
            var table = new Vector3(iw * 0.38f, 0f, -id * 0.35f);
            Site.Block(table + new Vector3(0f, 0.8f, 0f), new Vector3(1.2f, 0.12f, 4.5f), Style.Wood);
            foreach (var z in new[] { -1.8f, 1.8f }) Site.Block(table + new Vector3(0f, 0.4f, z), new Vector3(0.9f, 0.8f, 0.15f), Style.Wood, 0f, g);
            foreach (var x in new[] { -1.1f, 1.1f }) Site.Block(table + new Vector3(x, 0.25f, 0f), new Vector3(0.4f, 0.5f, 4f), Style.Trim);
            for (var k = 0; k < 3; k++)
                Site.Shape(PrimitiveType.Sphere, table + new Vector3(0f, 1f, -1.4f + k * 1.4f), new Vector3(0.45f, 0.25f, 0.45f),
                    k == 1 ? new Color(0.95f, 0.6f, 0.2f) : new Color(0.9f, 0.85f, 0.6f), 0f, g);
            // Estandartes pendurados no alto.
            for (var i = -1; i <= 1; i += 2)
            {
                var banner = new GameObject("Banner").transform;
                banner.SetParent(Site.Live, false);
                banner.localPosition = new Vector3(i * 2.5f, 2f * h - 0.6f, id - 0.1f);
                Art.Part(PrimitiveType.Cube, banner, new Vector3(0f, -1f, 0f), new Vector3(1.2f, 2f, 0.05f), Style.Flag);
                Art.Part(PrimitiveType.Cube, banner, new Vector3(0f, -1f, -0.03f), new Vector3(0.5f, 0.5f, 0.04f), new Color(1f, 0.85f, 0.3f));
                var m = banner.gameObject.AddComponent<CastleMotion>();
                m.Mode = CastleMotion.Kind.Swing; m.Axis = Vector3.right; m.Speed = 0.3f; m.Amount = 3f;
            }
        }

        private void Chandelier(Vector3 hook)
        {
            var pivot = new GameObject("Chandelier").transform;
            pivot.SetParent(Site.Live, false);
            pivot.localPosition = hook;
            Art.Part(PrimitiveType.Cube, pivot, new Vector3(0f, -0.9f, 0f), new Vector3(0.05f, 1.8f, 0.05f), Style.Metal);
            Art.Part(PrimitiveType.Cylinder, pivot, new Vector3(0f, -1.85f, 0f), new Vector3(1.8f, 0.05f, 1.8f), Style.Metal);
            for (var i = 0; i < 6; i++)
            {
                var at = CastleKit.Dir(i * 60f) * 0.85f + new Vector3(0f, -1.8f, 0f);
                Art.Part(PrimitiveType.Cylinder, pivot, at + Vector3.up * 0.12f, new Vector3(0.1f, 0.12f, 0.1f), new Color(0.96f, 0.94f, 0.85f));
                var flame = new GameObject("Candle" + i).transform;
                flame.SetParent(pivot, false);
                flame.localPosition = at + Vector3.up * 0.25f;
                flame.gameObject.AddComponent<CastleFire>().Build(0.16f);
            }
            pivot.gameObject.AddComponent<GlowSource>().As(GlowSource.FireTint, 1f).Radius = 8f;
            var swing = pivot.gameObject.AddComponent<CastleMotion>();
            swing.Mode = CastleMotion.Kind.Swing; swing.Axis = Vector3.forward; swing.Speed = 0.35f; swing.Amount = 4f;
        }

        private void Gable(Transform g)
        {
            var hw = _w * 0.5f + 0.4f; var hd = _d * 0.5f + 0.4f;
            const float rise = 3.4f;
            var slope = Mathf.Sqrt(hd * hd + rise * rise);
            var angle = Mathf.Atan2(rise, hd) * Mathf.Rad2Deg;
            foreach (var s in new[] { -1f, 1f })
            {
                var part = Site.Cube(new Vector3(0f, 2f * CastleKit.StoreyM + rise * 0.5f, s * hd * 0.5f), new Vector3(hw * 2f, 0.3f, slope), Style.Roof, 0f, g);
                part.transform.localRotation = Quaternion.Euler(s * angle, 0f, 0f);
                Site.Hull(part);   // telhado firme: não se atravessa nem de lado nem de cima
            }
            // Empenas: pilha de faixas que afinam, fechando o triângulo.
            for (var i = 0; i < 5; i++)
            {
                var y = 2f * CastleKit.StoreyM + (i + 0.5f) * rise / 5f;
                var width = 2f * (hd - 0.4f) * (1f - (i + 0.5f) / 5f);
                foreach (var x in new[] { -_w * 0.5f + 0.25f, _w * 0.5f - 0.25f })
                    Site.Block(new Vector3(x, y, 0f), new Vector3(0.5f, rise / 5f + 0.01f, width), Style.Wall, 0f, g);
            }
        }

        private void SecretRoom(float hw, float hd, float id, float baseDrop)
        {
            // Sala escondida colada na parede oeste: a estante é a porta.
            var z = id - 1.6f;
            var g = Site.Group("Secret", Vector3.zero);
            Site.See().Add(g, false);
            var x0 = -hw - 4f;
            CastleParts.Floor(Site, new Vector3(-hw - 2f, 0f, z), 4f, 4f, Style.Floor, g, "secretroom");
            CastleParts.Wall(Site, new Vector3(x0, 0f, z - 2f), new Vector3(-hw, 0f, z - 2f), 3.2f, 0.4f, Style.Wall, g, true);
            CastleParts.Wall(Site, new Vector3(-hw, 0f, z + 2f), new Vector3(x0, 0f, z + 2f), 3.2f, 0.4f, Style.Wall, g, true);
            CastleParts.Wall(Site, new Vector3(x0 + 0.2f, 0f, z + 2f), new Vector3(x0 + 0.2f, 0f, z - 2f), 3.2f, 0.4f, Style.Wall, g, true);
            Site.Cube(new Vector3(-hw - 2f, 3.35f, z), new Vector3(4.4f, 0.3f, 4.4f), Style.Roof, 0f, g);
            // Em cima de outra peça (masmorra), a sala ganha um pilar maciço até o chão.
            if (baseDrop > 0f) Site.Block(new Vector3(-hw - 2f, -baseDrop * 0.5f - 0.15f, z), new Vector3(4f, baseDrop - 0.3f, 4f), Style.Trim, 0f, g);
            Site.Solid(new Vector3(-hw - 2f, 3.35f, z), new Vector3(4.4f, 0.3f, 4.4f));
            var gem = new GameObject("Gem").transform;
            gem.SetParent(Site.Live, false);
            gem.localPosition = new Vector3(-hw - 2.5f, 1f, z);
            Art.Part(PrimitiveType.Sphere, gem, Vector3.zero, new Vector3(0.5f, 0.7f, 0.5f), new Color(0.4f, 0.9f, 1f));
            gem.gameObject.AddComponent<GlowSource>().As(GlowSource.CrystalTint, 0f).Radius = 5f;
            var spin = gem.gameObject.AddComponent<CastleMotion>();
            spin.Speed = 60f;
            Child<Bookcase>("Bookcase", new Vector3(-hw + WallTM * 0.5f, 0f, z), 270f, "w=2;h=2.9;span=0;look=wood");
        }
    }
}
