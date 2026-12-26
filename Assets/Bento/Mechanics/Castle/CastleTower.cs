using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Torre de 2 a 5 andares, redonda ou quadrada: porta, seteiras, escada em caracol (ou de mão) por dentro,
    /// cada andar andável, topo com ameias e bandeira (ou telhado de cone). Args: floors, shape=round|square,
    /// door (rumo), exits (rumo+andar: "w2,e2"), roof=flat|cone, climb=stairs|ladder, flag=1, look.
    /// </summary>
    public class CastleTower : CastlePiece
    {
        /// <summary>Raio de dentro (ou meia largura, na quadrada), em metros.</summary>
        public const float InnerRM = 3.6f;
        /// <summary>Espessura da parede, em metros.</summary>
        public const float WallTM = 0.5f;
        /// <summary>Raio de fora, em metros.</summary>
        public const float OuterRM = InnerRM + WallTM;
        /// <summary>Meia largura do poço quadrado da escada, em metros.</summary>
        public const float ShaftM = 2f;
        /// <summary>Degraus por andar (um giro inteiro por andar).</summary>
        public const int StepsPerStorey = 14;
        /// <summary>Raio por onde se anda na escada em caracol, em metros.</summary>
        public const float StepPathRM = 1.15f;
        private const float CoreRM = 0.35f;     // coluna do meio da escada
        private const int Sectors = 16;         // pedaços da parede redonda
        private const float RingWalkRM = 2.8f;  // raio por onde se anda no andar
        private const float GapM = 1.7f;        // vão no corrimão do poço, onde a escada chega
        private const float PlinthHM = 0.8f;    // altura do embasamento por fora
        private const float PlinthDM = 0.7f;    // fundo do embasamento
        private const float PlinthDoorM = 1.9f; // vão do embasamento na porta da torre quadrada

        protected int Floors;
        protected bool Round;
        protected bool Cone;
        protected bool Ladders;
        protected float DoorYaw;
        protected float StairYaw;
        protected readonly List<(float yaw, int storey)> Openings = new List<(float, int)>();
        protected Transform[] Storeys;
        protected virtual int MaxFloors => 5;
        protected virtual Color WallColor(int storey) => Style.Wall;

        /// <summary>Altura do piso mais alto andável (teto plano ou último andar), no espaço da torre.</summary>
        public float TopY => (Cone ? Floors - 1 : Floors) * CastleKit.StoreyM;
        /// <summary>Quantos andares.</summary>
        public int FloorCount => Floors;

        protected override void Make(Params args)
        {
            Floors = Mathf.Clamp(args.GetInt("floors", 3), 2, MaxFloors);
            Round = args.GetString("shape", "round").ToLowerInvariant() != "square";
            Cone = args.GetString("roof", DefaultRoof).ToLowerInvariant() == "cone";
            Ladders = args.GetString("climb", "stairs").ToLowerInvariant() == "ladder";
            DoorYaw = CastleKit.Compass(args.GetString("door", "s"));
            if (float.IsNaN(DoorYaw)) DoorYaw = 180f;
            if (!Round) DoorYaw = Snap90(DoorYaw);
            StairYaw = Snap90(DoorYaw + 90f);
            Openings.Add((DoorYaw, 0));
            foreach (var e in CastleKit.Exits(args.GetString("exits", "")))
                if (e.storey > 0 && e.storey < Floors) Openings.Add((Round ? e.yaw : Snap90(e.yaw), e.storey));

            var see = Site.See();
            Storeys = new Transform[Floors + 1];
            for (var k = 0; k <= Floors; k++)
            {
                Storeys[k] = Site.Group("Storey" + k, Vector3.up * (k * CastleKit.StoreyM));
                see.Add(Storeys[k], k > 0);
            }
            BuildFloors();
            for (var k = 0; k < Floors; k++) BuildWalls(k);
            if (Ladders) BuildLadders(); else BuildSpiral();
            if (Cone) BuildCone(); else Top(args.GetBool("flag", true));
            foreach (var o in Openings) Door(o.yaw, o.storey);
            Extras(args);
            MakeRoute();
        }

        protected virtual string DefaultRoof => "flat";

        /// <summary>Põe braseiro aceso no alto da coluna da escada (a torre de vigia).</summary>
        protected virtual bool Brazier => true;

        /// <summary>O alto da torre de teto plano: ameias e bandeira. O farol troca por galeria e lanterna.</summary>
        protected virtual void Top(bool flag) => BuildBattlements(flag);

        /// <summary>Ponto no anel da torre: rumo, raio e altura.</summary>
        protected Vector3 Ring(float yaw, float r, float y) => At(yaw, r, y);

        /// <summary>Gancho para as variações (farol, moinho) acrescentarem coisas.</summary>
        protected virtual void Extras(Params args) { }

        protected static float Snap90(float yaw) => Mathf.Repeat(Mathf.Round(yaw / 90f) * 90f, 360f);

        private Vector3 At(float yaw, float r, float y) => CastleKit.Dir(yaw) * r + Vector3.up * y;

        private bool HasOpening(float yaw, int storey, float tolerance)
        {
            foreach (var o in Openings) if (o.storey == storey && CastleKit.YawGap(o.yaw, yaw) < tolerance) return true;
            return false;
        }

        // Piso de um andar para o alcance: redondo na torre redonda, para não engolir o chão de fora.
        private void FloorPad(Vector3 top, string name)
        {
            if (Round) Site.PadRound(top, InnerRM, name);
            else Site.Pad(top, InnerRM * 2f, InnerRM * 2f, name);
        }

        private void BuildFloors()
        {
            var h = CastleKit.StoreyM;
            // Chão de baixo: inteiro (o poço também tem chão).
            Site.Shape(PrimitiveType.Cylinder, Vector3.up * -0.075f, new Vector3(InnerRM * 2.1f, 0.12f, InnerRM * 2.1f), Style.Floor, 0f, Storeys[0]);   // cartão 114: 2,5 cm acima do colisor, para não brigar com o chão de fora
            Site.Solid(Vector3.up * -0.13f, new Vector3(InnerRM * 2f, 0.3f, InnerRM * 2f));
            FloorPad(Vector3.up * 0.02f, "tower0");
            // Embasamento por fora, mais largo e escuro: sólido (é um degrau de verdade) e aberto na porta do chão.
            // Antes era só desenho e cobria a porta: a criança atravessava um degrau de 0,8 m para entrar no farol.
            if (Round)
            {
                for (var i = 0; i < Sectors; i++)
                    if (!HasOpening(i * 22.5f, 0, 11.3f))
                        Site.Block(At(i * 22.5f, OuterRM + 0.05f, PlinthHM * 0.5f), new Vector3(1.75f, PlinthHM, PlinthDM), Style.Trim, i * 22.5f, Storeys[0]);
            }
            else
                for (var j = 0; j < 4; j++)
                {
                    var yaw = j * 90f;
                    var n = CastleKit.Dir(yaw);
                    var t = CastleKit.Dir(yaw + 90f);
                    var span = OuterRM * 2f + 0.8f;
                    var c = n * (OuterRM + 0.05f) + Vector3.up * (PlinthHM * 0.5f);
                    if (!HasOpening(yaw, 0, 1f))
                    {
                        Site.Block(c, new Vector3(span, PlinthHM, PlinthDM), Style.Trim, yaw, Storeys[0]);
                        continue;
                    }
                    var piece = (span - PlinthDoorM) * 0.5f;
                    var shift = (PlinthDoorM + piece) * 0.5f;
                    Site.Block(c + t * shift, new Vector3(piece, PlinthHM, PlinthDM), Style.Trim, yaw, Storeys[0]);
                    Site.Block(c - t * shift, new Vector3(piece, PlinthHM, PlinthDM), Style.Trim, yaw, Storeys[0]);
                }
            var top = Cone ? Floors - 1 : Floors;
            for (var k = 1; k <= Floors; k++)
            {
                if (k == Floors && Cone) break;
                var y = k * h;
                var g = Storeys[k];
                Ring(y, g, Style.Floor);
                if (Ladders) ShaftFill(k, g);
                else RailAround(y, g);
                FloorPad(Vector3.up * y, k == top ? "towertop" : "tower" + k);
            }
        }

        // Anel de piso em volta do poço: 4 faixas e (na redonda) 4 cantos a 45°, um tico mais baixos (sem briga de faces).
        private void Ring(float y, Transform g, Color color)
        {
            var depth = InnerRM - ShaftM;
            var mid = (InnerRM + ShaftM) * 0.5f;
            for (var j = 0; j < 4; j++)
            {
                var width = Round || j % 2 == 1 ? ShaftM * 2f : InnerRM * 2f;
                CastleParts.Floor(Site, At(j * 90f, mid, y), width, depth, color, g, "", j * 90f, false);
            }
            if (!Round) return;
            for (var j = 0; j < 4; j++)
                CastleParts.Floor(Site, At(45f + j * 90f, 3.2f, y - 0.01f), 1.45f, 0.8f, color, g, "", 45f + j * 90f, false);
        }

        // Corrimão na beira do poço, com vão onde a escada chega.
        private void RailAround(float y, Transform g)
        {
            var e = ShaftM + 0.08f;
            for (var j = 0; j < 4; j++)
            {
                var yaw = j * 90f;
                var n = CastleKit.Dir(yaw);
                var t = CastleKit.Dir(yaw + 90f);
                var a = n * e - t * e + Vector3.up * y;
                var c = n * e + t * e + Vector3.up * y;
                if (CastleKit.YawGap(yaw, StairYaw) < 1f)
                {
                    CastleParts.Rail(Site, a, n * e - t * (GapM * 0.5f) + Vector3.up * y, y, g, Style.Wood);
                    CastleParts.Rail(Site, n * e + t * (GapM * 0.5f) + Vector3.up * y, c, y, g, Style.Wood);
                }
                else CastleParts.Rail(Site, a, c, y, g, Style.Wood);
            }
        }

        private void BuildWalls(int k)
        {
            var h = CastleKit.StoreyM;
            var y = k * h;
            var g = Storeys[k];
            if (Round)
            {
                var mid = InnerRM + WallTM * 0.5f;
                for (var i = 0; i < Sectors; i++)
                {
                    var yaw = i * 22.5f;
                    var color = Style.Vary(WallColor(k), CastleKit.Hash(i, k) * 0.6f);
                    var size = new Vector3(1.62f, h, WallTM);
                    if (HasOpening(yaw, k, 11.3f))
                    {
                        var lintel = h - CastleKit.DoorHeightM;
                        var c = At(yaw, mid, y + CastleKit.DoorHeightM + lintel * 0.5f);
                        Site.Block(c, new Vector3(size.x, lintel, size.z), color, yaw, g);
                        continue;
                    }
                    Site.Block(At(yaw, mid, y + h * 0.5f), size, color, yaw, g);
                    if (i % 4 == 2) CastleParts.Slit(Site, At(yaw, mid, y + 1.75f), yaw, WallTM, g);
                    if (i % 8 == 6) Site.Torch(At(yaw, InnerRM - 0.15f, y + 1.9f), yaw);
                }
            }
            else
            {
                var mid = InnerRM + WallTM * 0.5f;
                for (var j = 0; j < 4; j++)
                {
                    var yaw = j * 90f;
                    var n = CastleKit.Dir(yaw);
                    var t = CastleKit.Dir(yaw + 90f);
                    var a = n * mid - t * OuterRM + Vector3.up * y;
                    var c = n * mid + t * OuterRM + Vector3.up * y;
                    var holes = HasOpening(yaw, k, 1f)
                        ? new[] { new CastleHole(OuterRM, 1.6f, 0f, CastleKit.DoorHeightM) }
                        : System.Array.Empty<CastleHole>();
                    CastleParts.Wall(Site, a, c, h, WallTM, WallColor(k), g, true, holes);
                    if (holes.Length == 0) CastleParts.Slit(Site, n * mid + Vector3.up * (y + 1.75f), yaw, WallTM, g);
                    CastleParts.Slit(Site, n * mid + t * 2.4f + Vector3.up * (y + 1.75f), yaw, WallTM, g);
                    CastleParts.Slit(Site, n * mid - t * 2.4f + Vector3.up * (y + 1.75f), yaw, WallTM, g);
                    if (j == 1) Site.Torch(n * (InnerRM - 0.15f) + t * 1.2f + Vector3.up * (y + 1.9f), yaw);
                }
            }
        }

        // Moldura e passagem de cada porta (a do chão e as saídas para as muralhas).
        private void Door(float yaw, int storey)
        {
            var y = storey * CastleKit.StoreyM;
            var g = Storeys[storey];
            var n = CastleKit.Dir(yaw);
            var t = CastleKit.Dir(yaw + 90f);
            var face = OuterRM + 0.06f;
            Site.Cube(n * face + t * 0.85f + Vector3.up * (y + 1.35f), new Vector3(0.25f, 2.7f, 0.2f), Style.Trim, yaw, g);
            Site.Cube(n * face - t * 0.85f + Vector3.up * (y + 1.35f), new Vector3(0.25f, 2.7f, 0.2f), Style.Trim, yaw, g);
            Site.Cube(n * face + Vector3.up * (y + CastleKit.DoorHeightM + 0.12f), new Vector3(1.95f, 0.3f, 0.2f), Style.Trim, yaw, g);
            // Soleira atravessando a parede, para o pé não achar fresta.
            {
                var at = n * (InnerRM + WallTM * 0.5f) + Vector3.up * (y - 0.15f + 0.02f);
                var size = new Vector3(1.5f, 0.3f, WallTM + 0.3f);
                Site.Solid(at, size, yaw);
                Site.Cube(at + Vector3.up * 0.02f, size, Style.Floor, yaw, g);   // cartão 114: o desenho do batente sobe 2 cm sobre o colisor
            }
            Site.Link(n * (InnerRM - 0.6f) + Vector3.up * y, n * (OuterRM + 0.6f) + Vector3.up * y, true, "door");
        }

        private float StepAngle => 360f / StepsPerStorey;

        private void BuildSpiral()
        {
            var h = CastleKit.StoreyM;
            var flights = Cone ? Floors - 1 : Floors;
            var rise = h / StepsPerStorey;
            var core = Site.Shape(PrimitiveType.Cylinder, Vector3.up * (flights * h * 0.5f + 0.3f),
                new Vector3(CoreRM * 2f, flights * h * 0.5f + 0.3f, CoreRM * 2f), Style.Trim, 0f, Live());
            Site.Solid(Vector3.up * (flights * h * 0.5f + 0.3f), new Vector3(CoreRM * 1.6f, flights * h + 0.6f, CoreRM * 1.6f));
            for (var k = 0; k < flights; k++)
            {
                for (var i = 0; i < StepsPerStorey; i++)
                {
                    var yaw = StairYaw + (i + 0.5f) * StepAngle;
                    var dir = CastleKit.Dir(yaw);
                    var edge = ShaftM / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.z));
                    var top = k * h + (i + 1) * rise;
                    var len = edge - CoreRM;
                    var width = edge * StepAngle * Mathf.Deg2Rad * 1.1f;
                    var center = dir * ((edge + CoreRM) * 0.5f) + Vector3.up * (top - 0.15f);
                    Site.Block(center, new Vector3(width, 0.3f, len), Style.Vary(Style.Floor, (i % 2) * 0.5f), yaw, Storeys[k]);
                }
                Site.Link(At(StairYaw - StepAngle, StepPathRM, k * h), At(StairYaw, StepPathRM + 0.6f, (k + 1) * h), true, "spiral");
            }
            if (!Cone && Brazier)
            {
                // Braseiro em cima da coluna: fogo de verdade no alto da torre.
                var top = flights * h + 0.6f;
                Site.Shape(PrimitiveType.Cylinder, Vector3.up * top, new Vector3(0.9f, 0.12f, 0.9f), Style.Metal, 0f, Live());
                var fire = new GameObject("Brazier").transform;
                fire.SetParent(Site.Live, false);
                fire.localPosition = Vector3.up * (top + 0.1f);
                fire.gameObject.AddComponent<CastleFire>().Build(0.7f);
                fire.gameObject.AddComponent<GlowSource>().As(GlowSource.FireTint, 1f).Radius = 7f;
            }
            core.name = "Core";
        }

        private Transform Live() => Site.Live;

        // Escada de mão: uma por andar, alternando o lado, com alçapão no piso de cima.
        private void BuildLadders()
        {
            var h = CastleKit.StoreyM;
            var flights = Cone ? Floors - 1 : Floors;
            for (var k = 0; k < flights; k++)
            {
                var side = k % 2 == 0 ? 1f : -1f;
                CastleParts.Ladder(Site, new Vector3(0f, k * h, side * 1.4f), side > 0f ? 0f : 180f, h);
            }
        }

        private void ShaftFill(int k, Transform g)
        {
            var y = k * CastleKit.StoreyM;
            var side = (k - 1) % 2 == 0 ? 1f : -1f;   // o alçapão fica em cima da escada do andar de baixo
            var c = Style.Floor;
            CastleParts.Floor(Site, new Vector3(0f, y, side * 1.75f), 4f, 0.5f, c, g, "", 0f, false);
            CastleParts.Floor(Site, new Vector3(0f, y, -side * 0.65f), 4f, 2.7f, c, g, "", 0f, false);
            CastleParts.Floor(Site, new Vector3(-1.35f, y, side * 1.1f), 1.3f, 0.8f, c, g, "", 0f, false);
            CastleParts.Floor(Site, new Vector3(1.35f, y, side * 1.1f), 1.3f, 0.8f, c, g, "", 0f, false);
        }

        protected void BuildBattlements(bool flag)
        {
            var y = Floors * CastleKit.StoreyM;
            var g = Storeys[Floors];
            if (Round)
            {
                for (var i = 0; i < Sectors; i++)
                {
                    var yaw = i * 22.5f;
                    var a = At(yaw - 11.4f, OuterRM - 0.2f, y);
                    var c = At(yaw + 11.4f, OuterRM - 0.2f, y);
                    CastleParts.Parapet(Site, a, c, y, g, i % 2 == 0, Style.Wall);
                    Site.Block(At(yaw, OuterRM + 0.1f, y - 0.2f), new Vector3(1.75f, 0.4f, 0.5f), Style.Trim, yaw, g);   // beiral firme
                }
            }
            else
            {
                for (var j = 0; j < 4; j++)
                {
                    var yaw = j * 90f;
                    var n = CastleKit.Dir(yaw);
                    var t = CastleKit.Dir(yaw + 90f);
                    var r = OuterRM - 0.2f;
                    CastleParts.Parapet(Site, n * r - t * OuterRM + Vector3.up * y, n * r + t * OuterRM + Vector3.up * y, y, g, true, Style.Wall);
                    Site.Block(n * (OuterRM + 0.1f) + Vector3.up * (y - 0.2f), new Vector3(OuterRM * 2f + 0.6f, 0.4f, 0.5f), Style.Trim, yaw, g);
                }
            }
            if (!flag) return;
            var pole = new GameObject("Flag").transform;
            pole.SetParent(Site.Live, false);
            pole.localPosition = At(StairYaw + 180f, OuterRM - 0.6f, y + CastleKit.ParapetM);
            pole.localRotation = Quaternion.Euler(0f, StairYaw + 90f, 0f);
            pole.gameObject.AddComponent<CastleFlag>().Build(3.2f, 1.6f, 1f, Style.Flag, Style.Wood);
        }

        private void BuildCone()
        {
            var y = Floors * CastleKit.StoreyM;
            var g = Storeys[Floors];
            var r = OuterRM + 0.5f;
            if (Round)
            {
                Site.Shape(PrimitiveType.Cylinder, Vector3.up * (y + 0.15f), new Vector3(r * 2f, 0.15f, r * 2f), Style.Trim, 0f, g);
                Site.SolidDisc(Vector3.up * (y + 0.15f), r, 0.3f);
            }
            else Site.Block(Vector3.up * (y + 0.15f), new Vector3(r * 2f, 0.3f, r * 2f), Style.Trim, 0f, g);
            var cone = Art.Cone(g, Vector3.up * 0.3f, new Vector3(r * 2f, 5f, r * 2f), Style.Roof);
            if (!Round) cone.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            // Telhado firme: quem chega pulando pousa no cone, não entra nele.
            Site.Hull(cone);
            var pole = new GameObject("Flag").transform;
            pole.SetParent(Site.Live, false);
            pole.localPosition = Vector3.up * (y + 5f);
            pole.gameObject.AddComponent<CastleFlag>().Build(2.2f, 1.4f, 0.9f, Style.Flag, Style.Wood);
        }

        /// <summary>Caminho de exemplo: de fora da porta até o alto, passando pela escada (para o piloto dos testes).</summary>
        protected virtual void MakeRoute()
        {
            Site.Walk(At(DoorYaw, OuterRM + 2.5f, 0f));
            Site.Walk(At(DoorYaw, OuterRM + 0.8f, 0f));
            Site.Walk(At(DoorYaw, RingWalkRM, 0f));
            if (Ladders) return;
            var from = DoorYaw;
            var to = StairYaw - StepAngle;
            var delta = Mathf.DeltaAngle(from, to);
            var parts = Mathf.CeilToInt(Mathf.Abs(delta) / 30f);
            for (var i = 1; i <= parts; i++) Site.Walk(At(from + delta * i / parts, RingWalkRM, 0f));
            Site.Walk(At(StairYaw - StepAngle * 0.5f, StepPathRM, 0f));
            var h = CastleKit.StoreyM;
            var flights = Cone ? Floors - 1 : Floors;
            for (var k = 0; k < flights; k++)
                for (var i = 0; i < StepsPerStorey; i++)
                    Site.Walk(At(StairYaw + (i + 0.5f) * StepAngle, StepPathRM, k * h + (i + 1) * h / StepsPerStorey));
            Site.Walk(At(StairYaw, RingWalkRM, flights * h));
        }
    }
}
