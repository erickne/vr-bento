using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Navio pirata (ou naufrágio, com wreck=1) encalhado: sobe-se pela prancha até o convés, desce-se pelo alçapão até o
    /// porão (que também tem uma porta de carga no casco), sobe-se a escada até o tombadilho com o timão e a escada de mão do
    /// mastro até o cesto da gávea. Embaixo do tombadilho fica a cabine do capitão com o baú que brilha. A proa aponta +z;
    /// a prancha fica a bombordo (-x). Args: size=small|medium|large, wreck=1, look (padrão wood).
    /// </summary>
    public sealed class Ship : CastlePiece
    {
        private const float SailBillowM = 0.1f;       // m de onda na beira de baixo da vela de pano (cartão 98)
        private const float SailBillowSpeed = 0.35f;  // vela grande ondula devagar (1 = bandeirola)

        /// <summary>Altura do convés, em metros.</summary>
        public const float DeckM = 3f;
        /// <summary>Largura do casco, em metros.</summary>
        public const float BeamM = 7f;
        /// <summary>Altura do tombadilho acima do convés, em metros.</summary>
        public const float PoopM = 2.5f;
        private const float HullTM = 0.4f;
        private const float PoopLenM = 5f;
        private const float BowLenM = 4f;
        private const float NestUpM = 7f;     // cesto da gávea acima do convés
        private const float PlankLenM = 5.5f;

        /// <summary>Comprimento do casco, em metros.</summary>
        public float Length { get; private set; }
        /// <summary>Altura do cesto da gávea, no espaço da peça.</summary>
        public float NestY => DeckM + NestUpM;
        /// <summary>É naufrágio.</summary>
        public bool Wreck { get; private set; }

        protected override string DefaultLook => "wood";

        protected override void Make(Params args)
        {
            var size = args.GetString("size", "medium").Trim().ToLowerInvariant();
            Length = size == "large" ? 26f : size == "small" ? 18f : 22f;
            Wreck = args.GetBool("wreck", false);
            var L = Length; var hb = BeamM * 0.5f; var D = DeckM;
            var stern = -L * 0.5f; var bowStart = L * 0.5f - BowLenM;
            var see = Site.See();
            var hull = Site.Group("Hull", Vector3.zero);
            see.Add(hull, false);
            var deck = Site.Group("Deck", Vector3.up * (D - 0.3f));
            see.Add(deck, true);
            var poop = Site.Group("Poop", Vector3.up * (D + PoopM - 0.3f));
            see.Add(poop, true);
            var hullColor = Style.Wood;
            var stripe = Wreck ? Style.Vary(Style.Trim, 0.6f) : new Color(0.95f, 0.8f, 0.3f);

            // Casco: costados com faixa, popa e proa em bico. Porta de carga a bombordo, perto da popa.
            var cargoAt = 4f;
            var cargo = new CastleHole(cargoAt, 2.2f, 0f, 2.4f);
            var plankZ = 0f;
            CastleParts.Wall(Site, new Vector3(-hb, 0f, stern), new Vector3(-hb, 0f, bowStart), D + 1f, HullTM, hullColor, hull, true,
                cargo, new CastleHole(plankZ - stern, 1.8f, D, D + 1.2f));
            CastleParts.Wall(Site, new Vector3(hb, 0f, bowStart), new Vector3(hb, 0f, stern), D + 1f, HullTM, hullColor, hull, true,
                Wreck ? new[] { new CastleHole(L * 0.45f, 2.4f, 0f, 2.2f) } : System.Array.Empty<CastleHole>());
            CastleParts.Wall(Site, new Vector3(hb, 0f, stern), new Vector3(-hb, 0f, stern), D + PoopM + 1f, HullTM, hullColor, hull, true);
            var tip = new Vector3(0f, 0f, L * 0.5f);
            CastleParts.Wall(Site, new Vector3(-hb, 0f, bowStart), tip, D + 1f, HullTM, hullColor, hull, true);
            CastleParts.Wall(Site, tip, new Vector3(hb, 0f, bowStart), D + 1f, HullTM, hullColor, hull, true);
            foreach (var sx in new[] { -1f, 1f })
            {
                Site.Cube(new Vector3(sx * (hb + 0.03f), D - 0.6f, (stern + bowStart) * 0.5f), new Vector3(HullTM, 0.35f, bowStart - stern + 0.04f), stripe, 0f, hull);
                for (var i = 0; i < 4; i++)   // vigias redondas
                {
                    var port = Site.Shape(PrimitiveType.Cylinder, new Vector3(sx * (hb + 0.05f), 1.6f, stern + 6f + i * 3f), new Vector3(0.6f, 0.05f, 0.6f), Style.Window, 0f, hull);
                    port.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Site.BoxLike(port, 1f);   // vigia firme (caixa fina), sem casco de cilindro
                }
            }
            Site.Block(new Vector3(0f, D + 0.6f, L * 0.5f + 1.2f), new Vector3(0.3f, 0.3f, 3f), Style.Trim, 0f, hull);   // gurupés

            // Porão: chão, barris, caixotes e lanterna; alçapão para o convés.
            Site.Cube(new Vector3(0f, 0.01f, (stern + bowStart) * 0.5f), new Vector3(BeamM - 2f * HullTM, 0.03f, bowStart - stern), Style.Vary(Style.Floor, 0.5f), 0f, hull);
            Site.Pad(new Vector3(0f, 0.02f, (stern + bowStart) * 0.5f), BeamM - 2f * HullTM, bowStart - stern - 0.4f, "hold");
            for (var i = 0; i < 4; i++)
            {
                var at = new Vector3(hb - 1f, 0.5f, stern + 2f + i * 1.3f);
                Site.Shape(PrimitiveType.Cylinder, at, new Vector3(0.9f, 0.5f, 0.9f), Style.Vary(Style.Wood, i % 2 * 0.6f), 0f, hull);
                Site.Solid(at, new Vector3(0.8f, 1f, 0.8f));
            }
            Site.Block(new Vector3(-hb + 1.2f, 0.5f, bowStart - 2.5f), new Vector3(1.2f, 1f, 1.2f), Style.Trim, 15f, hull);
            Site.Block(new Vector3(-hb + 1.2f, 1.4f, bowStart - 2.5f), new Vector3(0.8f, 0.8f, 0.8f), Style.Wood, 40f, hull);
            Lantern(new Vector3(0f, D - 0.9f, 2f));
            var hatch = new Rect(-2.3f, -2.6f, 1.6f, 2f);   // x, z, largura, fundo (buraco do alçapão)
            CastleParts.Ladder(Site, new Vector3(hatch.center.x, 0f, hatch.yMax - 0.1f), 0f, D);
            Site.Link(new Vector3(-hb - 0.8f, 0f, stern + cargoAt), new Vector3(-hb + 0.9f, 0f, stern + cargoAt), true, "cargo");

            // Convés (com o buraco do alçapão), bico da proa e tombadilho.
            var mainFrom = stern + PoopLenM; var mainTo = bowStart;
            var iw = BeamM - 2f * HullTM;
            DeckPiece(new Rect(-iw * 0.5f, mainFrom, hatch.xMin + iw * 0.5f, mainTo - mainFrom), deck);
            DeckPiece(new Rect(hatch.xMax, mainFrom, iw * 0.5f - hatch.xMax, mainTo - mainFrom), deck);
            DeckPiece(new Rect(hatch.xMin, mainFrom, hatch.width, hatch.yMin - mainFrom), deck);
            DeckPiece(new Rect(hatch.xMin, hatch.yMax, hatch.width, mainTo - hatch.yMax), deck);
            Site.Pad(new Vector3(0f, D, (mainFrom + mainTo) * 0.5f), iw, mainTo - mainFrom, "deck");
            CastleParts.Floor(Site, new Vector3(0f, D, bowStart + 1.3f), iw * 0.6f, 2.6f, Style.Floor, deck, "bow");
            Site.Link(new Vector3(0f, D, bowStart - 0.6f), new Vector3(0f, D, bowStart + 0.6f), true, "bow");
            var bowYaw = Mathf.Atan2(hb, BowLenM) * Mathf.Rad2Deg;
            foreach (var sx in new[] { -1f, 1f })
                Site.Block(new Vector3(sx * hb * 0.5f, D - 0.15f, bowStart + BowLenM * 0.5f), new Vector3(1.6f, 0.3f, BowLenM * 0.9f), Style.Floor, -sx * bowYaw, deck);
            foreach (var x in new[] { hatch.xMin, hatch.xMax })
                CastleParts.Rail(Site, new Vector3(x, D, hatch.yMin), new Vector3(x, D, hatch.yMax - 0.4f), D, deck, Style.Trim);
            CastleParts.Rail(Site, new Vector3(hatch.xMin, D, hatch.yMin), new Vector3(hatch.xMax, D, hatch.yMin), D, deck, Style.Trim);

            // Amurada: corrimão de guarda nos dois bordos, com vão da prancha a bombordo.
            CastleParts.Rail(Site, new Vector3(-hb + 0.25f, D, stern + PoopLenM), new Vector3(-hb + 0.25f, D, plankZ - 0.9f), D, deck, Style.Trim);
            CastleParts.Rail(Site, new Vector3(-hb + 0.25f, D, plankZ + 0.9f), new Vector3(-hb + 0.25f, D, bowStart), D, deck, Style.Trim);
            CastleParts.Rail(Site, new Vector3(hb - 0.25f, D, bowStart), new Vector3(hb - 0.25f, D, stern + PoopLenM), D, deck, Style.Trim);
            CastleParts.Rail(Site, new Vector3(-hb, D, bowStart), tip + Vector3.up * D, D, deck, Style.Trim);
            CastleParts.Rail(Site, tip + Vector3.up * D, new Vector3(hb, D, bowStart), D, deck, Style.Trim);

            // Prancha: do chão até o vão da amurada.
            var plankFoot = new Vector3(-hb - PlankLenM, 0f, plankZ);
            var plankTop = new Vector3(-hb, D, plankZ);
            Site.Ramp(plankFoot, plankTop, 1.4f);
            var along = plankTop - plankFoot;
            var plank = Site.Cube((plankFoot + plankTop) * 0.5f, new Vector3(along.magnitude, 0.12f, 1.4f), Style.Floor);
            plank.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            Site.Link(plankFoot - Vector3.right * 0.6f, plankTop + Vector3.right * 0.8f, true, "gangplank");

            Site.Apron(new Vector3(0f, 0f, 0.75f), hb, L * 0.5f + 0.75f, PlankLenM + 1.5f);
            Site.Walk(plankFoot - Vector3.right * 1.5f);
            Site.Walk(plankFoot + new Vector3(0.3f, 0f, 0f));
            Site.Walk(plankTop + new Vector3(0.6f, 0f, 0f));
            Site.Walk(new Vector3(0f, D, 1f));
            Poop(stern, hb, iw, poop, deck);
            Masts(stern, bowStart);
            Child<MoodZone>("Mood", Vector3.up * 0.05f, 0f, $"theme=cave;dark=0.55;music=lake;ambience=lake;w={CastleKit.F(iw)};d={CastleKit.F(bowStart - stern)};h={CastleKit.F(D - 0.5f)}")
                .transform.localPosition = new Vector3(0f, 0.05f, (stern + bowStart) * 0.5f);
            if (Wreck) Wreckage(stern, hb);
        }

        private void DeckPiece(Rect r, Transform g)
        {
            if (r.width <= 0.05f || r.height <= 0.05f) return;
            CastleParts.Floor(Site, new Vector3(r.center.x, DeckM, r.center.y), r.width, r.height, Style.Floor, g, "", 0f, false);
        }

        private void Lantern(Vector3 at)
        {
            var lamp = new GameObject("Lantern").transform;
            lamp.SetParent(Site.Live, false);
            lamp.localPosition = at;
            Art.Part(PrimitiveType.Cube, lamp, Vector3.zero, new Vector3(0.3f, 0.4f, 0.3f), new Color(1f, 0.85f, 0.4f));
            Art.Part(PrimitiveType.Cube, lamp, Vector3.up * 0.4f, new Vector3(0.03f, 0.5f, 0.03f), Style.Metal);
            lamp.gameObject.AddComponent<GlowSource>().As(GlowSource.LampTint, 0.6f).Radius = 6f;
            var swing = lamp.gameObject.AddComponent<CastleMotion>();
            swing.Mode = CastleMotion.Kind.Swing; swing.Axis = Vector3.forward; swing.Speed = 0.5f; swing.Amount = 8f;
        }

        // Tombadilho em cima da cabine do capitão; escada larga do convés e timão que balança.
        private void Poop(float stern, float hb, float iw, Transform g, Transform deck)
        {
            var D = DeckM; var top = D + PoopM;
            var front = stern + PoopLenM;
            var cabin = Site.Group("Cabin", Vector3.up * D);
            Site.See().Add(cabin, false);
            CastleParts.Floor(Site, new Vector3(0f, D, stern + PoopLenM * 0.5f), iw, PoopLenM, Style.Floor, deck, "cabin");
            CastleParts.Wall(Site, new Vector3(-hb + HullTM, D, front), new Vector3(hb - HullTM, D, front), PoopM, 0.3f, Style.Trim, cabin, true,
                new CastleHole(iw * 0.5f - 1.4f, 1.2f, 0f, 2.1f));
            Site.Link(new Vector3(-1.4f, D, front + 0.7f), new Vector3(-1.4f, D, front - 0.9f), true, "door");
            var chest = new GameObject("Chest").transform;
            chest.SetParent(Site.Live, false);
            chest.localPosition = new Vector3(1.6f, D, stern + 1.4f);
            Art.Part(PrimitiveType.Cube, chest, Vector3.up * 0.3f, new Vector3(1f, 0.6f, 0.6f), new Color(0.55f, 0.33f, 0.15f));
            Art.Part(PrimitiveType.Cube, chest, Vector3.up * 0.65f, new Vector3(1.05f, 0.12f, 0.65f), new Color(1f, 0.8f, 0.25f));
            chest.gameObject.AddComponent<GlowSource>().As(GlowSource.LampTint, 0f).Radius = 4f;
            Site.Solid(new Vector3(1.6f, D + 0.35f, stern + 1.4f), new Vector3(1f, 0.7f, 0.6f));
            Lantern(new Vector3(0f, top - 0.6f, stern + 2.5f));

            CastleParts.Floor(Site, new Vector3(0f, top, stern + PoopLenM * 0.5f), iw, PoopLenM, Style.Floor, g, "poop");
            var stairW = 1.6f;
            var run = Mathf.RoundToInt(PoopM / CastleKit.StepRiseM) * CastleParts.TreadM;
            var sx = hb - HullTM - stairW * 0.5f - 0.05f;
            var end = CastleParts.Stairs(Site, new Vector3(sx, D, front + run), 180f, PoopM, stairW, Style.Trim, deck);
            CastleParts.Rail(Site, new Vector3(-hb + HullTM, top, front - 0.1f), new Vector3(sx - stairW * 0.5f - 0.05f, top, front - 0.1f), top, g, Style.Trim);
            CastleParts.Rail(Site, new Vector3(-hb + 0.25f, top, stern + 0.2f), new Vector3(-hb + 0.25f, top, front), top, g, Style.Trim);
            CastleParts.Rail(Site, new Vector3(hb - 0.25f, top, front), new Vector3(hb - 0.25f, top, stern + 0.2f), top, g, Style.Trim);
            CastleParts.Rail(Site, new Vector3(hb, top, stern + 0.2f), new Vector3(-hb, top, stern + 0.2f), top, g, Style.Trim);
            var wheel = new GameObject("Wheel").transform;
            wheel.SetParent(Site.Live, false);
            wheel.localPosition = new Vector3(0f, top + 1.1f, stern + 2f);
            Art.Part(PrimitiveType.Cylinder, wheel, Vector3.zero, new Vector3(1.2f, 0.06f, 1.2f), Style.Trim).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (var i = 0; i < 4; i++)
                Art.Part(PrimitiveType.Cube, wheel, Vector3.zero, new Vector3(1.5f, 0.08f, 0.08f), Style.Wood).transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
            var turn = wheel.gameObject.AddComponent<CastleMotion>();
            turn.Mode = CastleMotion.Kind.Swing; turn.Axis = Vector3.forward; turn.Speed = 0.3f; turn.Amount = 40f;
            Site.Block(new Vector3(0f, top + 0.5f, stern + 2.1f), new Vector3(0.3f, 1f, 0.3f), Style.Wood, 0f, g);
            Site.Walk(new Vector3(sx, D, front + run + 0.8f));
            Site.Walk(end + new Vector3(0f, 0f, -0.8f));
            Site.Walk(new Vector3(0f, top, stern + 3f));
        }

        // Mastros com velas que ondulam; no principal, escada de mão até o cesto da gávea com bandeira.
        private void Masts(float stern, float bowStart)
        {
            var D = DeckM;
            var mainZ = stern + PoopLenM + 4.5f;
            var foreZ = bowStart - 1.5f;
            var sail = Wreck ? new Color(0.75f, 0.72f, 0.62f) : new Color(0.97f, 0.95f, 0.9f);
            Mast(mainZ, Wreck ? NestUpM + 2f : NestUpM + 4f, sail, true);
            if (!Wreck) Mast(foreZ, NestUpM, sail, false);
            else
            {
                var broken = Site.Shape(PrimitiveType.Cylinder, new Vector3(1.5f, D + 1.6f, foreZ), new Vector3(0.5f, 2f, 0.5f), Style.Wood);
                broken.transform.localRotation = Quaternion.Euler(0f, 0f, 55f);
                Site.Hull(broken);   // mastro quebrado firme
            }
        }

        private void Mast(float z, float height, Color sail, bool nest)
        {
            var D = DeckM;
            Site.Shape(PrimitiveType.Cylinder, new Vector3(0f, D + height * 0.5f, z), new Vector3(0.5f, height * 0.5f, 0.5f), Style.Wood);
            Site.Solid(new Vector3(0f, D + height * 0.5f, z), new Vector3(0.45f, height, 0.45f));   // o mastro inteiro, também acima do cesto
            var sails = new GameObject("Sails").transform;
            sails.SetParent(Site.Live, false);
            sails.localPosition = new Vector3(0f, D + 2.6f, z + 0.35f);
            var levels = Wreck ? 1 : 2;
            for (var i = 0; i < levels; i++)
            {
                var y = i * 2.6f;
                var w = 5.6f - i * 1.4f;
                Art.Part(PrimitiveType.Cube, sails, new Vector3(0f, y + 2.3f, -0.2f), new Vector3(w + 0.6f, 0.15f, 0.15f), Style.Wood);
                var drop = Wreck ? 1.2f : 2.2f;
                if (Vida.On)
                {
                    // Cartão 98: vela de pano presa na verga (o lado preso do pano fica em cima), que enfuna devagar.
                    var soft = Art.Soft(RoundMesh.Cloth(drop, w, 6, 6), sails, new Vector3(0f, y + 1.15f + drop * 0.5f, 0.1f), sail);
                    soft.transform.localRotation = Quaternion.Euler(0f, 0f, (Wreck ? 12f : 0f) - 90f);
                    Vida.Mark(soft, Vida.Kind.Cloth, SailBillowM, SailBillowSpeed);
                    continue;
                }
                var cloth = Art.Part(PrimitiveType.Cube, sails, new Vector3(0f, y + 1.15f, 0.1f), new Vector3(w, drop, 0.08f), sail);
                if (Wreck) cloth.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            }
            if (!Wreck)   // caveira simpática: um círculo e dois olhos
            {
                // Com a vela de pano a caveira fica um palmo à frente, para a onda do pano não engolir.
                var front = Vida.On ? SailBillowM : 0f;
                Art.Part(PrimitiveType.Cylinder, sails, new Vector3(0f, 1.2f, 0.16f + front), new Vector3(1f, 0.02f, 1f), new Color(0.2f, 0.2f, 0.25f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                foreach (var x in new[] { -0.2f, 0.2f })
                    Art.Part(PrimitiveType.Sphere, sails, new Vector3(x, 1.3f, 0.2f + front), Vector3.one * 0.18f, Color.white);
            }
            var billow = sails.gameObject.AddComponent<CastleMotion>();
            billow.Mode = CastleMotion.Kind.Swing; billow.Axis = Vector3.right; billow.Speed = 0.35f; billow.Amount = 4f;
            if (!nest) return;

            // Cesto da gávea: chão com buraco para a escada, corrimão com vão e bandeira no topo.
            var y0 = D + NestUpM;
            var g = Site.Group("Nest", Vector3.up * y0);
            var half = 1.6f;
            CastleParts.Floor(Site, new Vector3(0f, y0, z + (half - 0.9f) * 0.5f), 2f * half, half + 0.9f, Style.Floor, g, "nest");
            CastleParts.Floor(Site, new Vector3(-1.05f, y0, z - 1.25f), 1.1f, 0.7f, Style.Floor, g, "", 0f, false);
            CastleParts.Floor(Site, new Vector3(1.05f, y0, z - 1.25f), 1.1f, 0.7f, Style.Floor, g, "", 0f, false);
            CastleParts.Rail(Site, new Vector3(-half, y0, z - half), new Vector3(-half, y0, z + half), y0, g, Style.Trim);
            CastleParts.Rail(Site, new Vector3(-half, y0, z + half), new Vector3(half, y0, z + half), y0, g, Style.Trim);
            CastleParts.Rail(Site, new Vector3(half, y0, z + half), new Vector3(half, y0, z - half), y0, g, Style.Trim);
            CastleParts.Rail(Site, new Vector3(half, y0, z - half), new Vector3(0.6f, y0, z - half), y0, g, Style.Trim);
            CastleParts.Rail(Site, new Vector3(-0.6f, y0, z - half), new Vector3(-half, y0, z - half), y0, g, Style.Trim);
            CastleParts.Ladder(Site, new Vector3(0f, D, z - 1.3f), 0f, NestUpM);
            var flag = new GameObject("Flag").transform;
            flag.SetParent(Site.Live, false);
            flag.localPosition = new Vector3(0f, D + height, z);
            flag.gameObject.AddComponent<CastleFlag>().Build(1.6f, 1.6f, 1f, Wreck ? new Color(0.4f, 0.4f, 0.4f) : new Color(0.15f, 0.15f, 0.2f), Style.Wood);
        }

        // Naufrágio: algas, areia amontoada e tábuas soltas em volta.
        private void Wreckage(float stern, float hb)
        {
            var green = new Color(0.25f, 0.6f, 0.35f);
            for (var i = 0; i < 8; i++)
            {
                var z = stern + 2f + i * (Length - 4f) / 8f;
                var sx = i % 2 == 0 ? -1f : 1f;
                var weed = new GameObject("Seaweed").transform;
                weed.SetParent(Site.Live, false);
                weed.localPosition = new Vector3(sx * (hb + 0.35f), 0f, z);
                Art.Part(PrimitiveType.Cube, weed, Vector3.up * 0.7f, new Vector3(0.15f, 1.4f, 0.4f), green);
                var sway = weed.gameObject.AddComponent<CastleMotion>();
                sway.Mode = CastleMotion.Kind.Swing; sway.Axis = Vector3.forward; sway.Speed = 0.4f + i * 0.05f; sway.Amount = 10f;
            }
            Site.Hull(Site.Shape(PrimitiveType.Sphere, new Vector3(hb + 1.5f, 0f, stern + 4f), new Vector3(4f, 1.6f, 6f), Style.Vary(new Color(0.9f, 0.8f, 0.55f), 0.3f)));   // monte de areia firme
            for (var i = 0; i < 4; i++)
                Site.Cube(new Vector3(-hb - 2f - i * 0.8f, 0.06f, stern + 8f + i * 2.5f), new Vector3(2f, 0.1f, 0.4f), Style.Wood, 25f * i);
        }
    }
}
