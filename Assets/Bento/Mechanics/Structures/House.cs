using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Casinha para entrar: paredes com porta, telhado firme (dá para subir nele) e piso de cima.
    /// Com a criança dentro, na terceira pessoa, o telhado e a parede entre a câmera e ela ficam transparentes;
    /// na primeira pessoa nada muda. A câmera atravessa o que está transparente.
    /// </summary>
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
        private const float DressOut = 0.35f;        // m da parede até a lanterna e o barril, por fora
        private const float LanternSize = 1.3f;      // m
        private const float BarrelSize = 0.9f;       // m
        private const float FadeSeconds = 0.25f;     // s para ficar transparente ou voltar
        private const float SeeThroughAlpha = 0.25f; // opacidade do que está transparente
        private const float SeeThroughShade = 0.9f;  // o material transparente não tem luz: escurece um pouco para casar
        private const float CameraReach = 8f;        // m da criança até onde a parede pode estar entre ela e a câmera
        private const int SeeThroughLayer = 2;       // "Ignore Raycast": a câmera não bate no que está transparente
        private const float GableGapM = 0.1f;        // m da ponta da empena até a cumeeira (fica debaixo das lajes)
        private const float ChimneyM = 0.55f;        // m de lado da chaminé
        private const float ChimneySinkM = 0.2f;     // m que o pé da chaminé entra na água do telhado
        private const float ChimneyOverM = 0.5f;     // m que a chaminé passa da cumeeira
        private const float ChimneyAcross = 0.55f;   // fração da meia largura do telhado, da cumeeira até a chaminé
        private const float ChimneyFromEndM = 0.75f; // m da ponta do telhado até o meio da chaminé (fica num canto)
        private const float ChimneyClearM = 0.9f;    // m livres em volta da chaminé: nada da fase mais perto, nem caminho passando
        private const float RoofNearM = 3f;          // m em volta do telhado onde uma peça da fase conta como vizinha dele
        private const float RoofBelowM = 1f;         // m abaixo do pé do telhado até onde a vizinha ainda conta (topo de escada, deque)
        private const float WholeAlpha = 0.999f;     // opacidade a partir da qual a peça conta como inteira
        private static Shader _clearShader;

        /// <summary>Uma peça que pode ficar transparente: o desenho, o colisor e os dois materiais.</summary>
        private sealed class Piece
        {
            public Renderer Renderer;
            public Collider Collider;
            public Material Opaque;
            public Material Clear;
            public Color Color;
            public int Layer;
            public float Alpha = 1f;
        }

        private readonly List<Piece> _roofPieces = new List<Piece>();
        private readonly List<Piece> _wallPieces = new List<Piece>();
        // Enfeite só de desenho (telhas, portas, janelas, placa): some enquanto alguma peça do grupo está transparente.
        private GameObject _roofTrim;
        private GameObject _wallTrim;
        private TrimFade _roofFade;
        private TrimFade _wallFade;
        private string _door = "s";
        private bool _cabin;

        /// <summary>Verdadeiro se a casa ganhou a chaminé firme no telhado (falso: sem lugar livre, ou não é cabana).</summary>
        public bool SolidChimney { get; private set; }
        private Collider _upperFloor;

        private Transform _roof;
        private Transform _floorVisual;
        private float _floorAmount = 1f;
        private float _w = 6f;
        private float _d = 6f;
        private float _h = 3f;
        private float _wallHeight = 3f;
        private bool _hasRoof = true;

        /// <summary>Opacidade do enfeite do telhado (telhas, cumeeira): 1 inteiro, 0 sumido; some junto com o telhado.</summary>
        public float RoofTrimAmount => _roofFade != null ? _roofFade.Amount : 1f;
        /// <summary>Verdadeiro enquanto o enfeite do telhado está no meio do sumiço (material transparente).</summary>
        public bool RoofTrimFading => _roofFade != null && _roofFade.Fading;
        /// <summary>O enfeite do telhado (null na casa de antes, sem enfeite).</summary>
        public GameObject RoofTrim => _roofTrim;
        /// <summary>Verdadeiro enquanto a criança está dentro da casa.</summary>
        public bool Inside { get; private set; }
        /// <summary>Verdadeiro se o telhado está à vista (inteiro ou transparente; ele nunca some).</summary>
        public bool RoofVisible => _hasRoof && _roof != null && _roof.gameObject.activeInHierarchy;
        /// <summary>Opacidade do telhado: 1 inteiro, SeeThroughAlpha transparente.</summary>
        public float RoofAlpha => _roofPieces.Count > 0 ? _roofPieces[0].Alpha : 1f;
        /// <summary>Opacidade da parede mais transparente (1 = nenhuma está transparente).</summary>
        public float LowestWallAlpha
        {
            get
            {
                var low = 1f;
                foreach (var piece in _wallPieces) low = Mathf.Min(low, piece.Alpha);
                return low;
            }
        }
        /// <summary>Quantas paredes estão transparentes agora (ou indo).</summary>
        public int ClearWalls
        {
            get
            {
                var n = 0;
                foreach (var piece in _wallPieces) if (piece.Alpha < WholeAlpha) n++;
                return n;
            }
        }

        protected override void OnInit(Params args)
        {
            _w = Mathf.Max(3f, args.GetFloat("w", 6f));
            _d = Mathf.Max(3f, args.GetFloat("d", 6f));
            _h = Mathf.Max(2.5f, args.GetFloat("h", 3f));
            var floors = Mathf.Clamp(args.GetInt("floors", 1), 1, 2);
            var look = args.GetString("look", "cabin");
            var door = args.GetString("door", "s").ToLowerInvariant();
            _wallHeight = _h * floors;
            _door = door;
            _cabin = look != "ruin" && look != "tent";
            _hasRoof = look != "ruin";

            var wallColor = look == "tent" ? new Color(0.9f, 0.55f, 0.3f) : look == "ruin" ? new Color(0.6f, 0.6f, 0.58f) : new Color(0.85f, 0.7f, 0.5f);
            BuildWalls(door, look == "ruin", wallColor);
            if (_hasRoof) BuildRoof(look, door, wallColor);
            if (floors == 2) BuildUpperFloor(door);
            if (look != "ruin") Dress(door);
            // Cartão 98: com o gráfico ligado a casa ganha o enfeite; sem ele fica a casa de antes.
            if (look != "ruin" && Vida.On)
                _wallTrim = HouseTrim.Walls(transform, _w, _d, _wallHeight, _h, floors, door, look == "tent", WallThickness, DoorWidth, DoorHeight);
        }

        // Cartão 69: lanterna ao lado da porta e um barril num canto, por fora e sem colisor (não mudam onde se pisa).
        private void Dress(string door)
        {
            var facing = door == "n" ? Vector3.forward : door == "l" ? Vector3.right : door == "o" ? Vector3.left : Vector3.back;
            var across = new Vector3(facing.z, 0f, -facing.x);
            var depth = Mathf.Abs(facing.z) > 0.5f ? _d : _w;
            var width = Mathf.Abs(facing.z) > 0.5f ? _w : _d;
            var front = facing * (depth * 0.5f + DressOut);
            var yaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
            Art.Model("Town/lantern", transform, front + across * (DoorWidth * 0.5f + 0.35f), LanternSize, yaw);
            Art.Model("Pirate/barrel", transform, front + across * -(width * 0.5f - 0.5f), BarrelSize, yaw, solid: true);   // barril se esbarra, não se atravessa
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
            var collider = wall.AddComponent<BoxCollider>();
            _wallPieces.Add(MakePiece(wall, collider, color));
        }

        private void BuildRoof(string look, string door, Color wallColor)
        {
            _roof = StructureMechanics.Group(transform, "Roof", new Vector3(0f, _wallHeight, 0f));
            if (look == "tent")
            {
                var yellow = new Color(0.95f, 0.8f, 0.25f);
                var cone = Art.Cone(_roof, Vector3.zero, new Vector3(_w * 1.2f, _h * 0.8f, _d * 1.2f), yellow);
                var hull = cone.AddComponent<MeshCollider>();
                hull.convex = true;
                _roofPieces.Add(MakePiece(cone, hull, yellow));
                if (Vida.On) _roofTrim = HouseTrim.Tent(_roof, _h * 0.8f);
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
                // Telhado firme: antes não tinha colisor e o robô ficava em cima da parede, dentro do telhado, sumido.
                _roofPieces.Add(MakePiece(slab, slab.AddComponent<BoxCollider>(), red));
            }
            if (Objetos.Off) return;   // BENTO_OBJETOS=0 é a casa de antes, sem empena nem chaminé
            Gables(wallColor);
            if (Vida.On) _roofTrim = HouseTrim.Roof(_roof, half, RoofRise, _d + 2f * RoofOverhang, RoofThickness, red);
        }

        private static readonly Color Stone = new Color(0.62f, 0.6f, 0.58f);

        // Cartão 98: empenas (o telhado era aberto nas pontas). São firmes como parecem e são peças do telhado:
        // ficam transparentes com ele e a câmera passa. Valem em todo nível de gráfico, para a colisão não
        // depender do desenho.
        private void Gables(Color wallColor)
        {
            var gable = RoundMesh.Roof(_w, RoofRise - GableGapM, WallThickness, 0.05f);
            for (var end = -1; end <= 1; end += 2)
            {
                var wall = Art.Soft(gable, _roof, new Vector3(0f, 0f, end * (_d - WallThickness) * 0.5f), wallColor);
                wall.name = "Gable";
                var hull = wall.AddComponent<MeshCollider>();
                hull.sharedMesh = gable;
                hull.convex = true;
                _roofPieces.Add(MakePiece(wall, hull, wallColor));
            }
        }

        // A chaminé é firme e fica em cima de onde se anda, então só entra depois que a fase inteira está montada
        // (no primeiro quadro) e só num canto do telhado que não atrapalha ninguém.
        private void Start()
        {
            if (!_cabin || Objetos.Off || _roof == null) return;
            if (FreeChimneySpot(out var spot)) Chimney(spot);
            else if (_wallTrim != null)
            {
                HouseTrim.Flue(_wallTrim.transform, _w, _d, _wallHeight, _door, WallThickness, Stone);
                _wallFade?.Refresh();
            }
        }

        // Os quatro cantos do telhado, primeiro os de trás (longe da porta). Um canto serve se nenhuma peça da fase
        // que está no telhado ou encostada nele (coletável, item, bandeira, mola, ponta de tirolesa, topo de
        // escada, beira de deque) fica a menos de ChimneyClearM, e se a chaminé não fica na linha entre duas delas
        // (o caminho de quem sobe até o que está lá em cima).
        private bool FreeChimneySpot(out Vector3 spot)
        {
            spot = Vector3.zero;
            var half = _w * 0.5f + RoofOverhang;
            var x = half * ChimneyAcross;
            var z = _d * 0.5f + RoofOverhang - ChimneyFromEndM;
            var backX = _door == "l" ? -1f : 1f;
            var backZ = _door == "n" ? -1f : 1f;
            var near = Neighbours(half);
            foreach (var side in new[] { new Vector2(backX, backZ), new Vector2(-backX, backZ), new Vector2(backX, -backZ), new Vector2(-backX, -backZ) })
            {
                var local = new Vector3(side.x * x, 0f, side.y * z);
                if (!Clear(_roof.TransformPoint(local), near)) continue;
                spot = local;
                return true;
            }
            return false;
        }

        // Caixas (no mundo) das outras peças da fase perto do telhado, da altura dele para cima.
        private List<Bounds> Neighbours(float half)
        {
            var near = new List<Bounds>();
            if (Game == null || Game.LevelRoot == null) return near;
            Physics.SyncTransforms();
            var center = _roof.position;
            var reach = Mathf.Max(half, _d * 0.5f + RoofOverhang);
            foreach (var other in Game.LevelRoot.GetComponentsInChildren<MechanicBehaviour>())
            {
                if (other == this || other.transform.IsChildOf(transform)) continue;
                var box = new Bounds(other.transform.position, Vector3.zero);
                foreach (var collider in other.GetComponentsInChildren<Collider>()) box.Encapsulate(collider.bounds);
                if (box.max.y < center.y - RoofBelowM) continue;
                // Zona, clima e arena cobrem a casa inteira: são lugar, não coisa no telhado.
                if (box.extents.x > reach + RoofNearM && box.extents.z > reach + RoofNearM) continue;
                if (Flat(box.ClosestPoint(new Vector3(center.x, Mathf.Clamp(center.y, box.min.y, box.max.y), center.z)) - center) > reach + RoofNearM) continue;
                near.Add(box);
            }
            return near;
        }

        private static bool Clear(Vector3 at, List<Bounds> near)
        {
            var keep = ChimneyClearM + ChimneyM * 0.5f;
            for (var i = 0; i < near.Count; i++)
            {
                var a = Touch(near[i], at);
                if (Flat(a - at) < keep) return false;
                for (var j = i + 1; j < near.Count; j++)
                {
                    // Distância da chaminé ao segmento entre as duas peças, vista de cima.
                    var b = Touch(near[j], at);
                    Vector2 from = new Vector2(a.x, a.z), along = new Vector2(b.x - a.x, b.z - a.z), to = new Vector2(at.x, at.z);
                    var t = along.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(to - from, along) / along.sqrMagnitude);
                    if ((from + along * t - to).magnitude < keep) return false;
                }
            }
            return true;
        }

        // Ponto da caixa mais perto de at (na altura da caixa).
        private static Vector3 Touch(Bounds box, Vector3 at) => box.ClosestPoint(new Vector3(at.x, Mathf.Clamp(at.y, box.min.y, box.max.y), at.z));

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // Chaminé num canto do telhado: o pé entra na água e o topo passa da cumeeira. Firme, e peça do telhado.
        private void Chimney(Vector3 spot)
        {
            var half = _w * 0.5f + RoofOverhang;
            var foot = RoofRise * (1f - Mathf.Abs(spot.x) / half) - ChimneySinkM;
            var top = RoofRise + ChimneyOverM;
            var size = new Vector3(ChimneyM, top - foot, ChimneyM);
            var chimney = Art.Soft(RoundMesh.SoftBox(size, 0.04f, 1), _roof, new Vector3(spot.x, (foot + top) * 0.5f, spot.z), Stone);
            chimney.name = "Chimney";
            var box = chimney.AddComponent<BoxCollider>();
            box.size = size;
            _roofPieces.Add(MakePiece(chimney, box, Stone));
            SolidChimney = true;
            if (_roofTrim != null) HouseTrim.ChimneyTop(_roofTrim.transform, new Vector3(spot.x, top, spot.z), ChimneyM, Stone);
            _roofFade?.Refresh();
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
            _upperFloor = box;

            _floorVisual = StructureMechanics.Group(transform, "UpperFloorVisual", new Vector3((lo + hi) * 0.5f, _h - FloorThickness * 0.5f + 0.02f, 0f));   // sobe 2 cm: o topo não cai no das paredes de baixo
            Art.Part(PrimitiveType.Cube, _floorVisual, Vector3.zero, new Vector3(hi - lo + 0.04f, FloorThickness, _d + 0.04f), new Color(0.7f, 0.5f, 0.3f));   // cartão 114: 2 cm a mais por lado, dentro da parede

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
            var camera = Game.Camera;
            var seeThrough = Inside && camera != null && !camera.FirstPerson && Player != null;
            var dt = Time.deltaTime;
            foreach (var piece in _roofPieces) FadeTo(piece, seeThrough, dt);
            var toCamera = seeThrough && camera.Camera != null ? camera.Camera.transform.position - Player.Center : Vector3.zero;
            foreach (var piece in _wallPieces) FadeTo(piece, seeThrough && Between(piece, toCamera), dt);
            ShowTrim(ref _roofFade, _roofTrim, _roofPieces);
            ShowTrim(ref _wallFade, _wallTrim, _wallPieces);

            if (_floorVisual == null) return;
            // O colisor do piso fica sempre: só o desenho some, e só para quem está embaixo.
            var below = Inside && transform.InverseTransformPoint(Player.Center).y < _h;
            _floorAmount = StructureMechanics.Fade(_floorVisual, _floorAmount, !below, Time.deltaTime);
            // Para quem está embaixo, a câmera também passa pelo piso de cima, como pelo telhado.
            if (_upperFloor != null) _upperFloor.gameObject.layer = below && seeThrough ? SeeThroughLayer : 0;
        }

        // A parede está na linha que sai da criança na direção da câmera (a câmera pode estar encostada nela).
        private bool Between(Piece piece, Vector3 toCamera)
        {
            if (toCamera.sqrMagnitude < 0.0001f) return false;
            var ray = new Ray(Player.Center, toCamera.normalized);
            return piece.Collider.Raycast(ray, out _, Mathf.Max(CameraReach, toCamera.magnitude));
        }

        // O enfeite some junto com a peça firme mais transparente do grupo: vai de inteiro a nada no mesmo tempo
        // em que ela vai de inteira a SeeThroughAlpha (antes ele apagava de uma vez no primeiro quadro).
        private static void ShowTrim(ref TrimFade fade, GameObject trim, List<Piece> pieces)
        {
            if (trim == null) return;
            if (fade == null) fade = new TrimFade(trim);
            var alpha = 1f;
            foreach (var piece in pieces) alpha = Mathf.Min(alpha, piece.Alpha);
            fade.Set(alpha >= WholeAlpha ? 1f : Mathf.InverseLerp(SeeThroughAlpha, 1f, alpha));
        }

        private static Piece MakePiece(GameObject go, Collider collider, Color color)
        {
            var renderer = go.GetComponent<Renderer>();
            return new Piece { Renderer = renderer, Collider = collider, Opaque = renderer.sharedMaterial, Color = color, Layer = go.layer };
        }

        // Vai até transparente ou inteiro em FadeSeconds. Inteiro usa o material de sempre; no meio, um transparente.
        private static void FadeTo(Piece piece, bool clear, float dt)
        {
            // A câmera já pode atravessar enquanto some, para não ficar presa do lado de dentro.
            piece.Collider.gameObject.layer = clear ? SeeThroughLayer : piece.Layer;
            var target = clear ? SeeThroughAlpha : 1f;
            if (Mathf.Approximately(piece.Alpha, target) && (clear || piece.Renderer.sharedMaterial == piece.Opaque)) return;
            piece.Alpha = Mathf.MoveTowards(piece.Alpha, target, (1f - SeeThroughAlpha) * dt / FadeSeconds);
            if (piece.Alpha >= WholeAlpha)
            {
                piece.Renderer.sharedMaterial = piece.Opaque;
                return;
            }
            if (piece.Clear == null)
            {
                if (_clearShader == null) _clearShader = Shader.Find("Sprites/Default");
                piece.Clear = new Material(_clearShader) { name = "HouseSeeThrough" };
            }
            var color = piece.Color * SeeThroughShade;
            color.a = piece.Alpha;
            piece.Clear.color = color;
            piece.Renderer.sharedMaterial = piece.Clear;
        }

        private void OnDestroy()
        {
            foreach (var piece in _roofPieces) if (piece.Clear != null) Destroy(piece.Clear);
            foreach (var piece in _wallPieces) if (piece.Clear != null) Destroy(piece.Clear);
            _roofFade?.Dispose();
            _wallFade?.Dispose();
        }
    }
}
