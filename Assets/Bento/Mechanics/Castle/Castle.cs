using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Castelo pronto: torres nos cantos ligadas por muralhas, portão com grade e ponte levadiça sobre o fosso, alavanca
    /// do lado de fora e pátio; o médio ganha salão (sacada e estante secreta), elevador e escada na muralha; o grande ganha
    /// torres do meio, torre de menagem, masmorra embaixo do salão e telhado andável. A entrada fica em -z.
    /// Args: size=small|medium|large, look (light|dark|wood|ice|sand...), signal (padrão gate), spires=1 (torres com cone).
    /// </summary>
    public sealed class Castle : CastlePiece
    {
        /// <summary>Altura das muralhas: o segundo andar das torres, em metros.</summary>
        public const float WallHeightM = 2f * CastleKit.StoreyM;
        /// <summary>Quanto a muralha entra na torre, medido do centro dela, em metros.</summary>
        public const float WallInsetM = 3.65f;
        /// <summary>Comprimento do portão, em metros.</summary>
        public const float GateLengthM = 8f;
        private const float BridgeLenM = 6.6f;
        private const float PocketM = 2.7f;     // chão firme entre o portão e o fosso

        /// <summary>Meia largura (x) e meio fundo (z) entre os centros das torres de canto.</summary>
        public float HalfX { get; private set; }
        public float HalfZ { get; private set; }
        /// <summary>Tamanho pedido.</summary>
        public string Size { get; private set; }
        /// <summary>Ponto do lado de fora, além da ponte (no mundo): onde começa o passeio.</summary>
        public Vector3 Outside { get; private set; }
        /// <summary>As torres criadas.</summary>
        public readonly List<CastleTower> Towers = new List<CastleTower>();
        /// <summary>O portão.</summary>
        public CastleGate CastleGate { get; private set; }
        /// <summary>A ponte levadiça.</summary>
        public Drawbridge Bridge { get; private set; }

        private string _look;

        protected override void Make(Params args)
        {
            Size = args.GetString("size", "small").Trim().ToLowerInvariant();
            if (Size != "medium" && Size != "large") Size = "small";
            _look = Style.Name;
            var signal = args.GetString("signal", "gate");
            var spires = args.GetBool("spires", _look == "ice");
            float X, Z; int corner;
            switch (Size)
            {
                case "large": X = 22f; Z = 20f; corner = 4; break;
                case "medium": X = 17f; Z = 15f; corner = 3; break;
                default: X = 13f; Z = 13f; corner = 3; break;
            }
            HalfX = X; HalfZ = Z;
            var large = Size == "large";
            var medium = Size == "medium";
            var roof = spires ? "cone" : "flat";

            // Torres de canto: porta na diagonal para o pátio, saídas no 2º andar para as duas muralhas.
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                {
                    var toX = sx > 0f ? 270f : 90f;
                    var toZ = sz > 0f ? 180f : 0f;
                    var door = Mathf.Atan2(-sx, -sz) * Mathf.Rad2Deg;
                    var floors = corner + (spires ? 1 : 0);
                    Towers.Add(Child<CastleTower>("CastleTower", new Vector3(sx * X, 0f, sz * Z), 0f,
                        $"floors={floors};door={CastleKit.F(Mathf.Repeat(door, 360f))};exits={CastleKit.F(toX)}:2,{CastleKit.F(toZ)}:2;roof={roof};look={_look}"));
                }
            if (large)
                foreach (var sx in new[] { -1f, 1f })
                    Towers.Add(Child<CastleTower>("MidTower", new Vector3(sx * X, 0f, 0f), 0f,
                        $"floors={3 + (spires ? 1 : 0)};door={(sx > 0f ? 270 : 90)};exits=0:2,180:2;roof={roof};look={_look}"));

            // Muralhas no sentido anti-horário (o lado de dentro fica à esquerda de quem anda).
            var liftZ = large ? -Z * 0.5f : -Z * 0.4f;
            var southL = new Vector3(-X + WallInsetM, 0f, -Z);
            var southR = new Vector3(X - WallInsetM, 0f, -Z);
            Wall(southL, new Vector3(-GateLengthM * 0.5f, 0f, -Z), "");
            Wall(new Vector3(GateLengthM * 0.5f, 0f, -Z), southR, "");
            if (large)
            {
                Wall(new Vector3(X, 0f, -Z + WallInsetM), new Vector3(X, 0f, -WallInsetM), "gaps=" + CastleKit.F(liftZ + Z * 0.5f));
                Wall(new Vector3(X, 0f, WallInsetM), new Vector3(X, 0f, Z - WallInsetM), "");
                Wall(new Vector3(-X, 0f, Z - WallInsetM), new Vector3(-X, 0f, WallInsetM), "access=stairs");
                Wall(new Vector3(-X, 0f, -WallInsetM), new Vector3(-X, 0f, -Z + WallInsetM), "");
            }
            else
            {
                Wall(new Vector3(X, 0f, -Z + WallInsetM), new Vector3(X, 0f, Z - WallInsetM), medium ? "gaps=" + CastleKit.F(liftZ) : "");
                Wall(new Vector3(-X, 0f, Z - WallInsetM), new Vector3(-X, 0f, -Z + WallInsetM), medium ? "access=stairs" : "");
            }
            Wall(new Vector3(X - WallInsetM, 0f, Z), new Vector3(-X + WallInsetM, 0f, Z), "");

            // Portão, chão firme, fosso com ponte levadiça e alavanca do lado de fora.
            CastleGate = Child<CastleGate>("CastleGate", new Vector3(0f, 0f, -Z), 0f, $"length={CastleKit.F(GateLengthM)};h={CastleKit.F(WallHeightM)};signal={signal};look={_look}");
            var pocketZ = -Z - CastleWall.ThickM * 0.5f - PocketM * 0.5f;
            var pocketW = 2f * (X - CastleTower.OuterRM);
            Site.Cube(new Vector3(0f, 0.015f, pocketZ), new Vector3(pocketW, 0.03f, PocketM), Style.Floor, 0f, Site.Art);
            Site.Pad(new Vector3(0f, 0.02f, pocketZ), pocketW, PocketM, "pocket");
            var hinge = -Z - CastleWall.ThickM * 0.5f - PocketM;
            Bridge = Child<Drawbridge>("Drawbridge", new Vector3(0f, 0f, hinge), 0f,
                $"len={CastleKit.F(BridgeLenM)};signal={signal};moat=1;moatlen={CastleKit.F(2f * (X + CastleTower.OuterRM + 0.5f))}");
            foreach (var sx in new[] { -1f, 1f })
            {
                // Margem de pedra na frente de cada torre: sem ela daria para passar raspando entre a torre e a água.
                var bank = new Vector3(sx * (X + 0.75f), 0f, hinge - 0.2f);
                Site.Cube(bank + Vector3.up * 0.4f, new Vector3(CastleTower.OuterRM * 2f + 1.5f, 0.8f, 0.6f), Style.Trim, 0f, Site.Art);
                Site.Solid(bank + Vector3.up * (CastleKit.GuardM * 0.5f), new Vector3(CastleTower.OuterRM * 2f + 1.5f, CastleKit.GuardM, 0.6f));
            }
            var outsideZ = hinge - BridgeLenM - 1.6f;
            Child<CastleLever>("GateLever", new Vector3(2.8f, 0f, outsideZ - 0.4f), 180f, "signal=" + signal);
            Outside = transform.TransformPoint(new Vector3(0f, 0f, outsideZ));
            Site.Link(new Vector3(0f, 0f, outsideZ), new Vector3(0f, 0f, hinge - BridgeLenM - 0.6f), true, "approach");
            Site.Walk(new Vector3(0f, 0f, outsideZ - 1f));

            // Pátio: inteiro no pequeno; no médio e no grande, os enfeites ficam na metade sul e o norte é dos prédios.
            var iw = 2f * (X - CastleWall.ThickM * 0.5f);
            var idp = 2f * (Z - CastleWall.ThickM * 0.5f);
            if (!medium && !large) Child<Courtyard>("Courtyard", Vector3.zero, 0f, $"w={CastleKit.F(iw)};d={CastleKit.F(idp)};look={_look}");
            else
            {
                Child<Courtyard>("Courtyard", new Vector3(0f, 0f, -idp * 0.25f), 0f, $"w={CastleKit.F(iw)};d={CastleKit.F(idp * 0.5f)};look={_look}");
                Site.Cube(new Vector3(0f, 0.01f, idp * 0.25f), new Vector3(iw, 0.03f, idp * 0.5f), Style.Floor, 0f, Site.Art);
                Site.Pad(new Vector3(0f, 0.02f, idp * 0.25f), iw, idp * 0.5f, "north");
                Site.Link(new Vector3(0f, 0f, -1f), new Vector3(0f, 0f, 1f), true, "courtyard");
            }

            if (medium)
            {
                Child<Hall>("Hall", new Vector3(0f, 0f, Z - CastleWall.ThickM * 0.5f - 6.5f), 0f, $"balcony=1;secret=1;look={_look}");
                Child<Lift>("Lift", new Vector3(X - CastleWall.ThickM * 0.5f - 1.25f, 0f, liftZ), 270f, $"h={CastleKit.F(WallHeightM)}");
            }
            if (large)
            {
                var hallAt = new Vector3(6f, 0f, Z - CastleWall.ThickM * 0.5f - 6.5f);
                Child<Dungeon>("Dungeon", hallAt, 0f, "roof=0;look=dark");
                Child<Hall>("Hall", hallAt + Vector3.up * CastleKit.StoreyM, 0f, $"base={CastleKit.F(CastleKit.StoreyM)};stairdown=1;secret=1;balcony=1;roof=walk;look={_look}");
                Towers.Add(Child<CastleTower>("Keep", new Vector3(-11f, 0f, 10f), 0f, $"floors=5;shape=square;door=s;roof=cone;look={_look}"));
                Child<Lift>("Lift", new Vector3(X - CastleWall.ThickM * 0.5f - 1.25f, 0f, liftZ), 270f, $"h={CastleKit.F(WallHeightM)}");
            }
        }

        // Muralha de a até b (pontas já recuadas para dentro das torres). O lado de dentro fica à esquerda de a→b.
        private void Wall(Vector3 a, Vector3 b, string extra)
        {
            var d = b - a;
            var yaw = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;
            var args = $"length={CastleKit.F(d.magnitude)};h={CastleKit.F(WallHeightM)};look={_look}";
            if (extra.Length > 0) args += ";" + extra;
            Child<CastleWall>("Wall", (a + b) * 0.5f, yaw, args);
        }
    }
}
