using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Fábrica de robôs: galpão de metal com telhado em dentes de serra e chaminés que soltam fumaça; dentro, esteiras que
    /// levam a criança (e caixas) para a frente, engrenagens gigantes girando, braços de robô que balançam, uma escada até a
    /// passarela que dá a volta lá em cima e um elevador de carga. No fundo, o robô gigante com olhos que brilham.
    /// Dentro, o clima vira oficina quente. Entrada em -z. Args: size=small|medium|large, look (padrão metal), mood.
    /// </summary>
    public sealed class Factory : CastlePiece
    {
        /// <summary>Altura da passarela, em metros.</summary>
        public const float CatwalkM = 4.5f;
        /// <summary>Velocidade das esteiras, em m/s.</summary>
        public const float BeltMps = 1.4f;
        /// <summary>Largura das esteiras, em metros.</summary>
        public const float BeltWM = 1.6f;
        private const float WallM = 0.5f;
        private const float HeightM = 8f;
        private const float BeltTopM = 0.3f;
        private const float WalkWM = 2f;      // largura da passarela

        private struct Belt { public Vector3 From; public float Length; public float Yaw; public List<Transform> Boxes; }
        private readonly List<Belt> _belts = new List<Belt>();

        /// <summary>Quantas esteiras.</summary>
        public int Belts => _belts.Count;

        protected override string DefaultLook => "metal";

        protected override void Make(Params args)
        {
            var size = args.GetString("size", "medium").Trim().ToLowerInvariant();
            var w = size == "large" ? 24f : size == "small" ? 14f : 18f;
            var d = size == "large" ? 18f : size == "small" ? 12f : 14f;
            var hw = w * 0.5f; var hd = d * 0.5f;
            var iw = hw - WallM; var id = hd - WallM;
            var see = Site.See();
            var walls = Site.Group("Walls", Vector3.zero);
            see.Add(walls, false);
            var upper = Site.Group("Upper", Vector3.up * CatwalkM);
            see.Add(upper, true);
            var roof = Site.Group("Roof", Vector3.up * HeightM);
            see.Add(roof, true);

            // Paredes com portão grande no sul e janelas altas.
            var gate = new CastleHole(hw, 4f, 0f, 4f);
            CastleParts.Wall(Site, new Vector3(-hw, 0f, -hd + WallM * 0.5f), new Vector3(hw, 0f, -hd + WallM * 0.5f), HeightM, WallM, Style.Wall, walls, true, gate);
            CastleParts.Wall(Site, new Vector3(hw, 0f, hd - WallM * 0.5f), new Vector3(-hw, 0f, hd - WallM * 0.5f), HeightM, WallM, Style.Wall, walls, true);
            CastleParts.Wall(Site, new Vector3(hw - WallM * 0.5f, 0f, -id), new Vector3(hw - WallM * 0.5f, 0f, id), HeightM, WallM, Style.Wall, walls, true);
            CastleParts.Wall(Site, new Vector3(-hw + WallM * 0.5f, 0f, id), new Vector3(-hw + WallM * 0.5f, 0f, -id), HeightM, WallM, Style.Wall, walls, true);
            for (var x = -hw + 2f; x < hw - 1f; x += 3f)
                foreach (var sz in new[] { -1f, 1f })
                    if (Mathf.Abs(x) > 2.6f || sz > 0f)
                        Site.Block(new Vector3(x, 6.2f, sz * (hd + 0.02f)), new Vector3(1.6f, 1.2f, WallM + 0.06f), Style.Window, 0f, walls);
            foreach (var sx in new[] { -1f, 1f })   // listras amarelas e pretas no portão
                for (var k = 0; k < 6; k++)
                    Site.Cube(new Vector3(sx * 2.25f, 0.35f + k * 0.65f, -hd - 0.05f), new Vector3(0.5f, 0.32f, 0.12f), k % 2 == 0 ? new Color(1f, 0.8f, 0.15f) : new Color(0.15f, 0.15f, 0.18f), 0f, walls);
            Site.Cube(new Vector3(0f, 0.01f, 0f), new Vector3(2f * iw, 0.03f, 2f * id), Style.Floor, 0f, Site.Art);
            Site.Pad(new Vector3(0f, 0.02f, 0f), 2f * iw, 2f * id, "floor");
            Site.Link(new Vector3(0f, 0f, -hd - 1f), new Vector3(0f, 0f, -hd + 1f), true, "gate");

            // Esteiras: uma do portão para dentro e duas cruzando, com caixas que andam.
            // A pequena leva para a outra: quem cai da curta sobe (um degrau) na comprida.
            AddBelt(new Vector3(0f, 0f, -id + 1f), d - 6.5f, 0f, upper);
            AddBelt(new Vector3(iw - 1.5f, 0f, id - 2.2f), w * 0.45f, 270f, upper);
            if (size != "small") AddBelt(new Vector3(-4.4f, 0f, -3f), 3f, 90f, upper);

            // Passarela em U (oeste, norte, leste) com escada no oeste e elevador de carga no leste.
            var cw = WalkWM;
            CastleParts.Floor(Site, new Vector3(-iw + cw * 0.5f, CatwalkM, 0f), cw, 2f * id, Style.Metal, upper, "walkW");
            CastleParts.Floor(Site, new Vector3(iw - cw * 0.5f, CatwalkM, 0f), cw, 2f * id, Style.Metal, upper, "walkE");
            CastleParts.Floor(Site, new Vector3(0f, CatwalkM, id - cw * 0.5f), 2f * (iw - cw), cw, Style.Metal, upper, "walkN");
            Site.Link(new Vector3(-iw + cw * 0.5f, CatwalkM, id - cw * 0.5f), new Vector3(-iw + cw + 0.6f, CatwalkM, id - cw * 0.5f), true, "walk");
            Site.Link(new Vector3(iw - cw * 0.5f, CatwalkM, id - cw * 0.5f), new Vector3(iw - cw - 0.6f, CatwalkM, id - cw * 0.5f), true, "walk");
            var run = Mathf.RoundToInt(CatwalkM / CastleKit.StepRiseM) * CastleParts.TreadM;
            var stairX = -iw + cw + 0.9f;
            var stairBottom = new Vector3(stairX, 0f, -id + 0.6f);
            var stairTop = CastleParts.Stairs(Site, stairBottom, 0f, CatwalkM, 1.6f, Style.Trim, upper);
            var landing = Mathf.Min(1.6f, id - cw - stairTop.z);
            CastleParts.Floor(Site, stairTop + new Vector3(0f, 0f, landing * 0.5f), 1.6f, landing, Style.Metal, upper, "landing");
            if (id - cw - stairTop.z - landing > 0.1f)
                CastleParts.Rail(Site, new Vector3(stairX - 0.8f, CatwalkM, stairTop.z + landing), new Vector3(stairX + 0.85f, CatwalkM, stairTop.z + landing), CatwalkM, upper, Style.Trim);
            Site.Link(stairTop + new Vector3(0f, 0f, landing * 0.5f), new Vector3(-iw + cw * 0.5f, CatwalkM, stairTop.z + landing * 0.5f), true, "walk");
            var innerX = -iw + cw;
            CastleParts.Rail(Site, new Vector3(innerX, CatwalkM, -id), new Vector3(innerX, CatwalkM, stairTop.z - 0.1f), CatwalkM, upper, Style.Trim);
            if (id - cw - stairTop.z - landing > 0.3f)
                CastleParts.Rail(Site, new Vector3(innerX, CatwalkM, stairTop.z + landing + 0.1f), new Vector3(innerX, CatwalkM, id - cw), CatwalkM, upper, Style.Trim);
            CastleParts.Rail(Site, new Vector3(innerX, CatwalkM, id - cw), new Vector3(iw - cw, CatwalkM, id - cw), CatwalkM, upper, Style.Trim);
            CastleParts.Rail(Site, new Vector3(iw - cw, CatwalkM, id - cw), new Vector3(iw - cw, CatwalkM, -id + 4.2f), CatwalkM, upper, Style.Trim);
            CastleParts.Rail(Site, new Vector3(-iw, CatwalkM, -id + 0.05f), new Vector3(-iw + cw, CatwalkM, -id + 0.05f), CatwalkM, upper, Style.Trim);
            CastleParts.Rail(Site, new Vector3(iw - cw, CatwalkM, -id + 0.05f), new Vector3(iw, CatwalkM, -id + 0.05f), CatwalkM, upper, Style.Trim);
            CastleParts.Rail(Site, new Vector3(stairX + 0.85f, CatwalkM, stairTop.z), new Vector3(stairX + 0.85f, CatwalkM, stairTop.z + landing), CatwalkM, upper, Style.Trim);
            Child<Lift>("Lift", new Vector3(iw - cw - 1.35f, 0f, -id + 2.6f), 270f, $"h={CastleKit.F(CatwalkM)};look=metal");

            Robot(new Vector3(iw - 3.7f, 0f, id - 4.3f), upper);
            Gears(hw, hd, walls);
            Arms(iw, id);
            Roof(w, d, roof);
            Site.Apron(Vector3.zero, hw, hd, 3f);
            Site.Walk(new Vector3(0f, 0f, -hd - 1.6f));
            Site.Walk(new Vector3(0f, 0f, -hd + 1.5f));
            Site.Walk(stairBottom + new Vector3(0f, 0f, -0.4f));
            Site.Walk(stairTop + new Vector3(0f, 0f, 0.6f));
            var mood = args.GetString("mood", "volcano");
            if (mood != "none")
                Child<MoodZone>("Mood", Vector3.up * 0.05f, 0f, $"theme={mood};dark=0.35;music=none;ambience=none;w={CastleKit.F(2f * iw)};d={CastleKit.F(2f * id)};h={CastleKit.F(HeightM - 0.2f)}");
        }

        // Esteira de from na direção yaw, com length metros: um degrau baixo com rolos e faixa que corre, mais três caixas.
        private void AddBelt(Vector3 from, float length, float yaw, Transform g)
        {
            var u = CastleKit.Dir(yaw);
            var mid = from + u * (length * 0.5f);
            Site.Block(mid + Vector3.up * (BeltTopM * 0.5f), new Vector3(BeltWM, BeltTopM, length), new Color(0.2f, 0.2f, 0.24f), yaw);
            var side = new Vector3(u.z, 0f, -u.x);
            foreach (var s in new[] { -1f, 1f })
                Site.Block(mid + side * (s * (BeltWM * 0.5f + 0.05f)) + Vector3.up * 0.25f, new Vector3(0.1f, 0.5f, length), new Color(1f, 0.8f, 0.15f), yaw);
            for (var k = 0; k < Mathf.FloorToInt(length / 1.2f); k++)   // setas no chão da esteira
                Site.Cube(from + u * (0.6f + k * 1.2f) + Vector3.up * (BeltTopM + 0.01f), new Vector3(0.5f, 0.02f, 0.2f), new Color(0.9f, 0.9f, 0.95f), yaw);
            var boxes = new List<Transform>();
            Color[] tones = { new Color(0.9f, 0.45f, 0.2f), new Color(0.3f, 0.6f, 0.95f), new Color(0.4f, 0.8f, 0.4f) };
            for (var i = 0; i < 3; i++)
            {
                var box = new GameObject("Box").transform;
                box.SetParent(Site.Live, false);
                Art.Part(PrimitiveType.Cube, box, Vector3.up * 0.25f, Vector3.one * 0.5f, tones[i]);
                box.localRotation = Quaternion.Euler(0f, yaw, 0f);
                boxes.Add(box);
            }
            _belts.Add(new Belt { From = from, Length = length, Yaw = yaw, Boxes = boxes });
            Site.Pad(mid + Vector3.up * BeltTopM, length > BeltWM ? (Mathf.Abs(u.x) > 0.5f ? length : BeltWM) : BeltWM, Mathf.Abs(u.x) > 0.5f ? BeltWM : length, "belt");
            Site.Link(from - u * 0.8f + Vector3.up * 0f, from + u * 0.4f + Vector3.up * BeltTopM, true, "belt");
            Site.Link(from + u * (length - 0.4f) + Vector3.up * BeltTopM, from + u * (length + 0.8f), false, "belt");
        }

        // Robô gigante sentado no fundo: corpo, cabeça que vira, olhos que brilham e antena.
        private void Robot(Vector3 at, Transform g)
        {
            var body = new Color(0.55f, 0.6f, 0.68f);
            Site.Block(at + new Vector3(0f, 1.6f, 0f), new Vector3(3f, 3.2f, 2f), body);
            foreach (var sx in new[] { -1f, 1f })
            {
                Site.Block(at + new Vector3(sx * 1.1f, 0.5f, -1.4f), new Vector3(0.9f, 1f, 1.2f), Style.Trim);
                Site.Block(at + new Vector3(sx * 1.9f, 2.2f, -0.4f), new Vector3(0.6f, 2.2f, 0.6f), body, 0f);
            }
            Site.Cube(at + new Vector3(0f, 2f, -1.02f), new Vector3(1.2f, 0.8f, 0.05f), new Color(0.25f, 0.85f, 0.95f));
            var head = new GameObject("RobotHead").transform;
            head.SetParent(Site.Live, false);
            head.localPosition = at + Vector3.up * 3.2f;
            Art.Part(PrimitiveType.Cube, head, Vector3.up * 0.75f, new Vector3(2f, 1.5f, 1.6f), body);
            foreach (var sx in new[] { -0.45f, 0.45f })
                Art.Part(PrimitiveType.Sphere, head, new Vector3(sx, 0.85f, -0.82f), Vector3.one * 0.45f, new Color(1f, 0.85f, 0.3f));
            Art.Part(PrimitiveType.Cylinder, head, new Vector3(0f, 1.9f, 0f), new Vector3(0.08f, 0.4f, 0.08f), Style.Trim);
            Art.Part(PrimitiveType.Sphere, head, new Vector3(0f, 2.35f, 0f), Vector3.one * 0.3f, new Color(1f, 0.3f, 0.3f));
            head.gameObject.AddComponent<GlowSource>().As(GlowSource.LampTint, 0f).Radius = 6f;
            var look = head.gameObject.AddComponent<CastleMotion>();
            look.Mode = CastleMotion.Kind.Swing; look.Axis = Vector3.up; look.Speed = 0.25f; look.Amount = 30f;
        }

        // Engrenagens gigantes nas paredes, girando em sentidos opostos.
        private void Gears(float hw, float hd, Transform g)
        {
            for (var i = 0; i < 3; i++)
            {
                var gear = new GameObject("Gear").transform;
                gear.SetParent(Site.Live, false);
                gear.localPosition = new Vector3(-hw + WallM + 0.2f, 2.2f + i * 0.4f, -hd + 4f + i * 2.4f);
                var r = 1.1f - i * 0.2f;
                var tone = i % 2 == 0 ? Style.Trim : new Color(0.85f, 0.6f, 0.2f);
                if (Vida.On) Cog(gear, r, tone);
                else
                {
                    Art.Part(PrimitiveType.Cylinder, gear, Vector3.zero, new Vector3(r * 2f, 0.08f, r * 2f), tone)
                        .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    for (var k = 0; k < 4; k++)
                        Art.Part(PrimitiveType.Cube, gear, Vector3.zero, new Vector3(0.12f, r * 2.5f, 0.3f), Style.Metal).transform.localRotation = Quaternion.Euler(k * 45f, 0f, 0f);
                }
                var spin = gear.gameObject.AddComponent<CastleMotion>();
                spin.Axis = Vector3.right; spin.Speed = i % 2 == 0 ? 40f : -55f;
            }
        }

        // Cartão 98: engrenagem de verdade (aro, raios, miolo e dentes), numa malha por cor; o giro continua o de antes.
        private void Cog(Transform gear, float r, Color tone)
        {
            var wheel = new GameObject("Wheel").transform;
            wheel.SetParent(gear, false);
            wheel.localRotation = Quaternion.Euler(0f, 0f, 90f);   // o aro nasce deitado; o eixo da engrenagem é x
            Art.Soft(RoundMesh.Torus(r - CogRimM, CogRimM, 16, 6), wheel, Vector3.zero, tone);
            Art.Part(PrimitiveType.Cylinder, wheel, Vector3.zero, new Vector3(r * 0.5f, 0.09f, r * 0.5f), Style.Metal);
            for (var k = 0; k < 4; k++)
                Art.Soft(RoundMesh.SoftBox(new Vector3(2f * (r - CogRimM), 0.1f, 0.14f), 0.03f, 1), wheel, Vector3.zero, Style.Metal)
                    .transform.localRotation = Quaternion.Euler(0f, k * 45f, 0f);
            for (var k = 0; k < CogTeeth; k++)
            {
                var yaw = k * 360f / CogTeeth;
                var tooth = Art.Soft(RoundMesh.SoftBox(new Vector3(0.3f, 0.2f, 0.26f), 0.04f, 1), wheel, Quaternion.Euler(0f, yaw, 0f) * new Vector3(r + 0.08f, 0f, 0f), tone);
                tooth.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
            Art.Merge(gear);
        }

        private const float CogRimM = 0.12f;   // m de grossura do aro da engrenagem
        private const int CogTeeth = 10;

        // Braços de robô no chão, entre as esteiras, que sobem e descem.
        private void Arms(float iw, float id)
        {
            foreach (var at in new[] { new Vector3(5.2f, 0f, -1f), new Vector3(-1.5f, 0f, id - 5f) })
            {
                Site.Block(at + Vector3.up * 0.4f, new Vector3(0.9f, 0.8f, 0.9f), Style.Trim);
                var arm = new GameObject("Arm").transform;
                arm.SetParent(Site.Live, false);
                arm.localPosition = at + Vector3.up * 0.8f;
                Art.Part(PrimitiveType.Cube, arm, Vector3.up * 0.9f, new Vector3(0.3f, 1.8f, 0.3f), new Color(1f, 0.6f, 0.15f));
                Art.Part(PrimitiveType.Sphere, arm, Vector3.up * 1.85f, Vector3.one * 0.4f, Style.Metal);
                Art.Part(PrimitiveType.Cube, arm, new Vector3(0f, 1.95f, -0.45f), new Vector3(0.25f, 0.25f, 0.9f), new Color(1f, 0.6f, 0.15f));
                var swing = arm.gameObject.AddComponent<CastleMotion>();
                swing.Mode = CastleMotion.Kind.Swing; swing.Axis = Vector3.right; swing.Speed = 0.5f; swing.Amount = 25f;
            }
        }

        // Telhado em dentes de serra (faixas inclinadas com vidro) e chaminés com fumaça.
        private void Roof(float w, float d, Transform g)
        {
            var teeth = Mathf.Max(2, Mathf.RoundToInt(d / 4f));
            var step = d / teeth;
            for (var i = 0; i < teeth; i++)
            {
                var z = -d * 0.5f + step * (i + 0.5f);
                var slope = Site.Cube(new Vector3(0f, HeightM + 0.8f, z), new Vector3(w, 0.2f, step * 1.08f), Style.Roof, 0f, g);
                slope.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                Site.Hull(slope);   // telhado firme
                Site.Block(new Vector3(0f, HeightM + 0.8f, z + step * 0.5f - 0.05f), new Vector3(w - 0.4f, 1.5f, 0.1f), Style.Window, 0f, g);
            }
            // Cartão 114: o desenho do teto sobe 1,5 cm e passa 2 cm de cada lado: o topo não cai no das paredes nem as pontas no plano das telhas.
            Site.Solid(new Vector3(0f, HeightM - 0.1f, 0f), new Vector3(w, 0.2f, d));
            Site.Cube(new Vector3(0f, HeightM - 0.085f, 0f), new Vector3(w + 0.04f, 0.2f, d + 0.04f), Style.Vary(Style.Roof, 0.5f), 0f, g);
            foreach (var x in new[] { -w * 0.3f, w * 0.15f })
            {
                Site.Shape(PrimitiveType.Cylinder, new Vector3(x, HeightM + 2.5f, d * 0.3f), new Vector3(1.2f, 2.5f, 1.2f), new Color(0.6f, 0.35f, 0.3f), 0f, g);
                Site.SolidDisc(new Vector3(x, HeightM + 2.5f, d * 0.3f), 0.6f, 5f);   // chaminé firme
                var smoke = new GameObject("Smoke").transform;
                smoke.SetParent(Site.Live, false);
                smoke.localPosition = new Vector3(x, HeightM + 5f, d * 0.3f);
                smoke.gameObject.AddComponent<CastleSmoke>().Build(new Color(0.85f, 0.85f, 0.88f));
            }
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            var t = Time.time;
            Vector3? push = null;
            var feet = Player != null ? transform.InverseTransformPoint(Player.Body.position) : Vector3.zero;
            foreach (var b in _belts)
            {
                var u = CastleKit.Dir(b.Yaw);
                for (var i = 0; i < b.Boxes.Count; i++)
                {
                    var s = Mathf.Repeat(t * BeltMps + i * b.Length / b.Boxes.Count, b.Length);
                    b.Boxes[i].localPosition = b.From + u * s + Vector3.up * BeltTopM;
                }
                if (Player == null || push.HasValue) continue;
                var rel = feet - b.From;
                var along = Vector3.Dot(rel, u);
                var across = Vector3.Dot(rel, new Vector3(u.z, 0f, -u.x));
                if (along >= 0f && along <= b.Length && Mathf.Abs(across) <= BeltWM * 0.5f && feet.y > BeltTopM - 0.1f && feet.y < BeltTopM + 0.25f)
                    push = transform.TransformVector(u * (BeltMps * dt));
            }
            if (push.HasValue)
            {
                Player.Body.position += push.Value;
                Physics.SyncTransforms();
            }
        }
    }
}
