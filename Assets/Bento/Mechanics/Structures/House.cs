using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Casinha para entrar: paredes com porta, telhado e piso de cima que somem quando a criança está dentro.</summary>
    public sealed class House : MechanicBehaviour
    {
        private const float WallThickness = 0.25f;   // m
        private const float DoorWidth = 1.6f;        // m
        private const float DoorHeight = 2.2f;       // m
        private const float FloorThickness = 0.2f;   // m do piso de cima
        private const float LadderHole = 1.3f;       // m do beiral até onde começa o piso de cima (vão da escada)
        private const float LadderFoot = 0.9f;       // m do beiral até o pé da escada
        private const float RoofRise = 1.2f;         // m de altura do telhado de duas águas
        private const float RoofOverhang = 0.3f;     // m que o telhado passa das paredes
        private const float RoofThickness = 0.15f;   // m

        private Transform _roof;
        private Transform _floorVisual;
        private float _roofAmount = 1f;
        private float _floorAmount = 1f;
        private float _w = 6f;
        private float _d = 6f;
        private float _h = 3f;
        private float _wallHeight = 3f;
        private bool _hasRoof = true;

        /// <summary>Verdadeiro enquanto a criança está dentro da casa.</summary>
        public bool Inside { get; private set; }
        /// <summary>Verdadeiro se o telhado está à vista (ou voltando).</summary>
        public bool RoofVisible => _hasRoof && _roofAmount > 0.001f;

        protected override void OnInit(Params args)
        {
            _w = Mathf.Max(3f, args.GetFloat("w", 6f));
            _d = Mathf.Max(3f, args.GetFloat("d", 6f));
            _h = Mathf.Max(2.5f, args.GetFloat("h", 3f));
            var floors = Mathf.Clamp(args.GetInt("floors", 1), 1, 2);
            var look = args.GetString("look", "cabin");
            var door = args.GetString("door", "s").ToLowerInvariant();
            _wallHeight = _h * floors;
            _hasRoof = look != "ruin";

            var wallColor = look == "tent" ? new Color(0.9f, 0.55f, 0.3f) : look == "ruin" ? new Color(0.6f, 0.6f, 0.58f) : new Color(0.85f, 0.7f, 0.5f);
            BuildWalls(door, look == "ruin", wallColor);
            if (_hasRoof) BuildRoof(look);
            if (floors == 2) BuildUpperFloor(door);
        }

        private void BuildWalls(string door, bool ruin, Color color)
        {
            var innerD = _d - 2f * WallThickness;
            Side("Wall_s", true, new Vector3(0f, 0f, -_d * 0.5f + WallThickness * 0.5f), _w, door == "s", ruin, color);
            Side("Wall_n", true, new Vector3(0f, 0f, _d * 0.5f - WallThickness * 0.5f), _w, door == "n", ruin, color);
            Side("Wall_l", false, new Vector3(_w * 0.5f - WallThickness * 0.5f, 0f, 0f), innerD, door == "l", ruin, color);
            Side("Wall_o", false, new Vector3(-_w * 0.5f + WallThickness * 0.5f, 0f, 0f), innerD, door == "o", ruin, color);
        }

        /// <summary>Um lado da casa: inteiro, ou aberto para a porta; na ruína, cada pedaço tem uma altura.</summary>
        private void Side(string name, bool alongX, Vector3 center, float length, bool hasDoor, bool ruin, Color color)
        {
            var gap = hasDoor ? DoorWidth : 0f;
            if (gap <= 0f && !ruin) { Segment(name, alongX, center, 0f, length, _wallHeight, 0f, color); return; }
            var piece = (length - gap) * 0.5f;
            var shift = gap * 0.5f + piece * 0.5f;
            Segment(name + "_a", alongX, center, -shift, piece, _wallHeight * (ruin ? 0.9f : 1f), 0f, color);
            Segment(name + "_b", alongX, center, shift, piece, _wallHeight * (ruin ? 0.5f : 1f), 0f, color);
            if (hasDoor && !ruin && _wallHeight > DoorHeight + 0.1f)
                Segment(name + "_top", alongX, center, 0f, gap, _wallHeight - DoorHeight, DoorHeight, color); // verga sobre a porta
        }

        private void Segment(string name, bool alongX, Vector3 center, float shift, float length, float height, float baseY, Color color)
        {
            var size = alongX ? new Vector3(length, height, WallThickness) : new Vector3(WallThickness, height, length);
            var pos = center + (alongX ? new Vector3(shift, 0f, 0f) : new Vector3(0f, 0f, shift)) + Vector3.up * (baseY + height * 0.5f);
            var wall = Art.Part(PrimitiveType.Cube, transform, pos, size, color);
            wall.name = name;
            wall.AddComponent<BoxCollider>();
        }

        private void BuildRoof(string look)
        {
            _roof = StructureMechanics.Group(transform, "Roof", new Vector3(0f, _wallHeight, 0f));
            if (look == "tent")
            {
                Art.Cone(_roof, Vector3.zero, new Vector3(_w * 1.2f, _h * 0.8f, _d * 1.2f), new Color(0.95f, 0.8f, 0.25f));
                return;
            }
            var red = new Color(0.7f, 0.25f, 0.2f);
            var half = _w * 0.5f + RoofOverhang;
            var slope = Mathf.Atan2(RoofRise, half) * Mathf.Rad2Deg;
            var length = Mathf.Sqrt(half * half + RoofRise * RoofRise);
            for (var side = -1; side <= 1; side += 2)
            {
                var slab = Art.Part(PrimitiveType.Cube, _roof, new Vector3(side * half * 0.5f, RoofRise * 0.5f, 0f),
                    new Vector3(length, RoofThickness, _d + 2f * RoofOverhang), red);
                slab.transform.localRotation = Quaternion.Euler(0f, 0f, -side * slope);
            }
        }

        /// <summary>Piso a altura h com um vão junto a uma parede, onde mora a escada que sobe por dentro.</summary>
        private void BuildUpperFloor(string door)
        {
            var side = door == "o" ? 1f : -1f;       // lado da escada: longe da porta
            var lo = -_w * 0.5f;
            var hi = _w * 0.5f;
            if (side < 0f) lo += LadderHole; else hi -= LadderHole;

            var floor = new GameObject("UpperFloor");
            floor.transform.SetParent(transform, false);
            floor.transform.localPosition = new Vector3((lo + hi) * 0.5f, _h - FloorThickness * 0.5f, 0f);
            var box = floor.AddComponent<BoxCollider>();
            box.size = new Vector3(hi - lo, FloorThickness, _d);

            _floorVisual = StructureMechanics.Group(transform, "UpperFloorVisual", new Vector3((lo + hi) * 0.5f, _h - FloorThickness * 0.5f, 0f));
            Art.Part(PrimitiveType.Cube, _floorVisual, Vector3.zero, new Vector3(hi - lo, FloorThickness, _d), new Color(0.7f, 0.5f, 0.3f));

            var footX = side * (_w * 0.5f - LadderFoot);
            var context = new SpawnContext
            {
                Game = Game,
                Parent = transform,
                Position = transform.TransformPoint(new Vector3(footX, 0f, 0f)),
                Yaw = transform.eulerAngles.y,
                Args = new Params($"h={_h.ToString(System.Globalization.CultureInfo.InvariantCulture)};yaw={(-side * 90f).ToString(System.Globalization.CultureInfo.InvariantCulture)}"),
            };
            MechanicBehaviour.Create<Ladder>(context, "Ladder");
        }

        private void Update()
        {
            Inside = PlayerInsideBox(new Vector3(0f, _wallHeight * 0.5f, 0f),
                new Vector3(_w - 2f * WallThickness, _wallHeight, _d - 2f * WallThickness));
            _roofAmount = StructureMechanics.Fade(_roof, _roofAmount, !Inside, Time.deltaTime);
            if (_floorVisual == null) return;
            // O colisor do piso fica sempre: só o desenho some, e só para quem está embaixo.
            var below = Inside && transform.InverseTransformPoint(Player.Center).y < _h;
            _floorAmount = StructureMechanics.Fade(_floorVisual, _floorAmount, !below, Time.deltaTime);
        }
    }
}
