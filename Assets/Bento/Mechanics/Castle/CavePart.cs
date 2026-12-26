using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Pedaço de caverna, de pedra irregular, com chão, paredes, teto (que some quando a criança está dentro) e vãos nos lados
    /// pedidos. Tipos: mouth (boca de entrada), chamber (salão com estalagmites e cogumelos que brilham), tunnel (corredor),
    /// lake (lago subterrâneo com pedras para pular e ilha), crystal (salão de cristais que brilham), chimney (chaminé
    /// para subir até o alto e sair), plain (só a casca, para outras peças mobiliarem). Cada um traz a própria zona de clima (escuro de caverna e música).
    /// Args: kind, w, d (m), h (m), open (lados com vão: "n,s"), mood (tema; none desliga), music, look (padrão rock).
    /// </summary>
    public sealed class CavePart : CastlePiece
    {
        /// <summary>Largura dos vãos entre pedaços, em metros.</summary>
        public const float OpeningM = 3.2f;
        /// <summary>Altura dos vãos, em metros.</summary>
        public const float OpeningHeightM = 3.4f;
        /// <summary>Espessura das paredes de pedra, em metros.</summary>
        public const float RockM = 1f;
        private const float LumpEveryM = 1.4f;
        private const float WaterFeetM = 0.12f;   // pé abaixo disto, dentro do lago, é água
        private const float LakeTopY = 0.07f;     // m da superfície do lago (o chão da gruta fica em 0,02)
        private const float LakeCellM = 2f;       // m de cada célula da malha do lago
        private const float LakeDeepM = 1.6f;     // m da margem até a cor funda
        private const float LakeAbyssM = 4f;      // m da margem até o lago sem fundo
        private const float LakeDeepDarken = 0.3f, LakeAbyssDarken = 0.62f;   // fração de escuro no fundo e no sem fundo
        private Material _lakeMaterial;
        private const float ChimneyM = 12f;      // altura da chaminé
        private const float RockFill = 0.9f;    // fração do tamanho da pedra que vira caixa firme
        private const float StrataM = 1.5f;      // altura de cada faixa de cor (estrato) da parede
        private const float StrataShade = 0.12f; // quanto um estrato escurece o outro

        private string _kind;
        private float _w, _d, _h;
        private readonly HashSet<string> _open = new HashSet<string>();
        private readonly List<GameObject> _rocks = new List<GameObject>();   // pedras e estalactites que ganham casco firme no fim da montagem
        private Rect _lake;
        private bool _hasLake;
        private int _seed;

        /// <summary>O tipo deste pedaço.</summary>
        public string Kind => _kind;
        /// <summary>Altura do topo da chaminé (só no tipo chimney), no espaço da peça.</summary>
        public float TopY => _kind == "chimney" ? ChimneyM : 0f;

        protected override string DefaultLook => "rock";

        protected override void Make(Params args)
        {
            _kind = args.GetString("kind", "chamber").Trim().ToLowerInvariant();
            var defW = _kind == "tunnel" ? 4.2f : _kind == "lake" ? 14f : _kind == "chimney" ? 7f : _kind == "mouth" ? 10f : 12f;
            var defD = _kind == "tunnel" ? 8f : _kind == "lake" ? 14f : _kind == "chimney" ? 7f : _kind == "mouth" ? 8f : 12f;
            _w = Mathf.Max(3f, args.GetFloat("w", defW));
            _d = Mathf.Max(3f, args.GetFloat("d", defD));
            _h = Mathf.Max(OpeningHeightM + 0.8f, args.GetFloat("h", _kind == "tunnel" ? 4.2f : 5.5f));
            _seed = Mathf.RoundToInt(transform.position.x * 7f + transform.position.z * 13f);
            foreach (var s in args.GetString("open", _kind == "tunnel" ? "n,s" : "s").Split(','))
                if (s.Trim().Length > 0) _open.Add(s.Trim().ToLowerInvariant());
            if (_kind == "mouth") _open.Add("s");

            var g = Site.Group("Walls", Vector3.zero);
            Site.See().Add(g, false);
            Site.Cube(new Vector3(0f, 0.035f, 0f), new Vector3(_w, 0.03f, _d), Style.Floor, 0f, Site.Art);   // cartão 114: topo a 5 cm do chão (o elevador da mina para a 3,5 cm)
            Site.Solid(new Vector3(0f, -0.1f, 0f), new Vector3(_w, 0.3f, _d));
            var wallH = _kind == "chimney" ? ChimneyM : _h;
            Side("s", new Vector3(-_w * 0.5f, 0f, -_d * 0.5f), new Vector3(_w * 0.5f, 0f, -_d * 0.5f), wallH, g);
            Side("e", new Vector3(_w * 0.5f, 0f, -_d * 0.5f), new Vector3(_w * 0.5f, 0f, _d * 0.5f), wallH, g);
            Side("n", new Vector3(_w * 0.5f, 0f, _d * 0.5f), new Vector3(-_w * 0.5f, 0f, _d * 0.5f), wallH, g);
            Side("w", new Vector3(-_w * 0.5f, 0f, _d * 0.5f), new Vector3(-_w * 0.5f, 0f, -_d * 0.5f), wallH, g);
            if (_kind != "chimney") Ceiling();

            switch (_kind)
            {
                case "mouth": Mouth(g); break;
                case "lake": Lake(); break;
                case "crystal": Crystals(); break;
                case "chimney": Chimney(); break;
                case "tunnel":
                case "plain": break;
                default: Chamber(); break;
            }
            if (!_hasLake) Site.Pad(new Vector3(0f, 0.02f, 0f), _w - RockM, _d - RockM, _kind);

            var mood = args.GetString("mood", "cave");
            if (mood != "none")
            {
                var dark = _kind == "mouth" ? 0.35f : _kind == "crystal" ? 0.7f : 0.82f;
                var music = args.GetString("music", _kind == "crystal" ? "ice" : _kind == "lake" ? "lake" : "cave");
                Child<MoodZone>("Mood", Vector3.zero, 0f,
                    $"theme={mood};dark={CastleKit.F(dark)};music={music};w={CastleKit.F(_w)};d={CastleKit.F(_d)};h={CastleKit.F(wallH)}");
            }
            // Caminho de exemplo: entra pelo primeiro lado aberto (o lago com open=n entra pelo norte, não pelo sul).
            var entry = _open.Contains("s") ? new Vector3(0f, 0f, -_d * 0.5f - 1.5f)
                : _open.Contains("n") ? new Vector3(0f, 0f, _d * 0.5f + 1.5f)
                : _open.Contains("e") ? new Vector3(_w * 0.5f + 1.5f, 0f, 0f)
                : _open.Contains("w") ? new Vector3(-_w * 0.5f - 1.5f, 0f, 0f) : Vector3.zero;
            if (entry != Vector3.zero) Site.Walk(entry);
            // No lago o meio é água: o caminho para na margem, logo depois da entrada.
            Site.Walk(_kind == "lake" && entry != Vector3.zero ? entry - entry.normalized * 3f : Vector3.zero);
            // Pedra (malha de caixa facetada) ganha caixa firme um tico menor que o desenho; estalactite (cone) ganha casco.
            // Casco convexo de pedra inclinada deixava a cabeça de quem pula afundar nela; caixa não deixa.
            foreach (var rock in _rocks)
                if (rock.name.StartsWith("Cone")) Site.Hull(rock);
                else Site.BoxLike(rock, RockFill);
            _rocks.Clear();
        }

        private float Rnd(int i) => CastleKit.Hash(_seed, i);

        // Pedra facetada, no lugar das bolas e caixas de antes.
        private GameObject Rock(Vector3 at, Vector3 size, Color color, int k, Transform g)
        {
            var rock = Site.Shape(PrimitiveType.Cube, at, size, color, 0f, g);
            rock.GetComponent<MeshFilter>().sharedMesh = Art.RockMesh(Mathf.FloorToInt(Rnd(k * 19) * Art.RockShapes));
            // Pedra firme (cópia convexa no grupo Solid): a parede de pedra segura onde se vê pedra, não 0,5 m depois.
            // O casco é feito depois da rotação de quem chama, por isso fica para o fim da montagem.
            _rocks.Add(rock);
            return rock;
        }

        // Cor da faixa da altura y: as paredes ganham estratos, como rocha de verdade.
        private static Color Stratum(Color c, float y) =>
            Mathf.FloorToInt(y / StrataM) % 2 == 0 ? c : Color.Lerp(c, new Color(0.62f, 0.50f, 0.40f) * c.grayscale * 1.6f, StrataShade * 2f) * (1f - StrataShade * 0.5f);

        // Um lado: colisor reto (com vão, se aberto) e pedras irregulares por cima para não parecer parede.
        private void Side(string name, Vector3 a, Vector3 c, float h, Transform g)
        {
            var open = _open.Contains(name);
            var length = (c - a).magnitude;
            var u = (c - a) / length;
            var inward = new Vector3(-u.z, 0f, u.x);
            var mid = a + u * (length * 0.5f) + inward * 0f;
            var holes = open ? new[] { new CastleHole(length * 0.5f, _kind == "mouth" && name == "s" ? 5f : OpeningM, 0f,
                _kind == "mouth" && name == "s" ? 4.2f : OpeningHeightM) } : System.Array.Empty<CastleHole>();
            CastleParts.Wall(Site, a, c, h, RockM, Style.Wall, null, true, holes);
            if (open) Site.Link(mid - inward * 1.2f, mid + inward * 1.2f, true, "opening");
            var hole = holes.Length > 0 ? holes[0] : new CastleHole(-100f, 0f, 0f, 0f);
            var k = 0;
            for (var y = 0.7f; y < h + 0.6f; y += 1.5f)
            {
                var row = Mathf.RoundToInt(y * 10f);
                for (var s = (row % 2) * LumpEveryM * 0.5f; s <= length; s += LumpEveryM)
                {
                    if (Mathf.Abs(s - hole.At) < hole.Width * 0.5f + 0.4f && y < hole.Top + 0.3f) continue;
                    k++;
                    var r = Rnd(k + row * 31);
                    var at = a + u * s + Vector3.up * y + inward * (-0.1f + r * 0.2f);
                    var size = new Vector3(1.3f + r * 0.9f, 1.4f + Rnd(k * 3) * 0.8f, 1.2f + Rnd(k * 5) * 0.5f);
                    // Pedra facetada, com a cor do estrato da altura dela: parede de rocha, não bolha.
                    var tone = Stratum(Style.Vary(Style.Wall, Rnd(k * 7)), y);
                    var lump = Rock(at, size, tone, k, g);
                    lump.transform.localRotation = Quaternion.Euler(Rnd(k * 13) * 14f, Rnd(k * 11) * 90f, Rnd(k * 17) * 14f);
                    // Pedra de cima com a barriga na altura da cabeça: coluna firme até o chão embaixo dela. Sem isso o
                    // corpo encostado embaixo da saliência pula e a cabeça entra na pedra (o controlador ignora o que já
                    // encosta no começo do passo).
                    // Em cima do vão a pedra que pende ganha só a barriga sólida (até o alto do vão): uma coluna até o
                    // chão fecharia a passagem (cartão 76).
                    var belly = y - size.y * 0.5f;
                    var over = y >= hole.Top + 0.3f && Mathf.Abs(s - hole.At) < hole.Width * 0.5f + size.x * 0.5f;
                    var y0 = over ? belly : 0f;
                    var y1 = over ? hole.Top : belly;
                    if (y1 - y0 > 0.1f && y1 > 0.1f)
                        Site.Solid(new Vector3(at.x, (y0 + y1) * 0.5f, at.z), new Vector3(size.x * RockFill, y1 - y0, size.z * RockFill), Rnd(k * 11) * 90f);
                }
            }
            if (open) // pedras do arco em cima do vão
                for (var i = -1; i <= 1; i++)
                    Rock(mid + u * (i * hole.Width * 0.33f) + Vector3.up * (hole.Top + 0.5f), new Vector3(1.8f, 1.1f, 1.4f),
                        Style.Trim, 40 + i, g);
        }

        private void Ceiling()
        {
            var g = Site.Group("Ceiling", Vector3.up * _h);
            Site.See().Add(g, true);
            Site.Block(new Vector3(0f, _h + 0.3f, 0f), new Vector3(_w, 0.6f, _d), Style.Trim, 0f, g);
            var k = 0;
            for (var x = -_w * 0.5f + 1.5f; x < _w * 0.5f; x += 3f)
                for (var z = -_d * 0.5f + 1.5f; z < _d * 0.5f; z += 3f)
                {
                    k++;
                    var r = Rnd(500 + k);
                    var rock = Rock(new Vector3(x, _h + 0.7f + r * 0.6f, z), new Vector3(3.4f, 1.2f + r, 3.4f), Style.Vary(Style.Trim, r), 500 + k, g);
                    rock.transform.localRotation = Quaternion.Euler(0f, r * 360f, 0f);
                    // Estalactites: uma grande e uma fina em quase todo pedaço de teto.
                    if (r > 0.2f)
                        _rocks.Add(Art.Cone(g, new Vector3(x + r, 0f, z - r), new Vector3(0.4f + r * 0.3f, -(0.8f + r * 1.2f), 0.4f + r * 0.3f), Style.Vary(Style.Trim, 1f - r)));
                    _rocks.Add(Art.Cone(g, new Vector3(x - 0.9f + r, 0f, z + 0.8f), new Vector3(0.22f, -(0.4f + Rnd(520 + k) * 0.7f), 0.22f), Style.Trim));
                }
        }

        private void Mouth(Transform g)
        {
            // Cara de morro em volta da boca: pedras grandes para os lados e para cima.
            for (var i = 0; i < 10; i++)
            {
                var side = i % 2 == 0 ? -1f : 1f;
                var r = Rnd(900 + i);
                var at = new Vector3(side * (_w * 0.5f + 0.8f + r * 2.5f), 0.8f + (i / 2) * 1.1f, -_d * 0.5f + r * 2f);
                Rock(at, new Vector3(2.6f + r, 2.2f + r, 2.4f), Stratum(Style.Vary(Style.Wall, r), at.y), 900 + i, g)
                    .transform.localRotation = Quaternion.Euler(0f, r * 360f, 0f);
                Site.Solid(at, new Vector3(1.8f, 1.6f, 1.8f));
            }
            for (var i = 0; i < 4; i++)
                _rocks.Add(Art.Cone(g, new Vector3(-1.8f + i * 1.2f, 4.2f + 0.2f, -_d * 0.5f), new Vector3(0.45f, -(0.6f + Rnd(i) * 0.6f), 0.45f), Style.Trim));
            // Lanterna pendurada na entrada, que balança.
            var lamp = new GameObject("Lantern").transform;
            lamp.SetParent(Site.Live, false);
            lamp.localPosition = new Vector3(1.8f, 4f, -_d * 0.5f + 0.9f);
            Art.Part(PrimitiveType.Cube, lamp, new Vector3(0f, -0.5f, 0f), new Vector3(0.03f, 1f, 0.03f), Style.Metal);
            Art.Part(PrimitiveType.Cube, lamp, new Vector3(0f, -1.1f, 0f), new Vector3(0.3f, 0.4f, 0.3f), new Color(1f, 0.85f, 0.4f));
            lamp.gameObject.AddComponent<GlowSource>().As(GlowSource.LampTint, 0.6f).Radius = 6f;
            var swing = lamp.gameObject.AddComponent<CastleMotion>();
            swing.Mode = CastleMotion.Kind.Swing; swing.Axis = Vector3.forward; swing.Speed = 0.4f; swing.Amount = 6f;
        }

        private void Chamber()
        {
            var g = Site.Art;
            for (var i = 0; i < 7; i++)
            {
                var r = Rnd(200 + i);
                var at = new Vector3((Rnd(210 + i) - 0.5f) * (_w - 4f), 0f, (Rnd(220 + i) - 0.5f) * (_d - 4f));
                if (Mathf.Abs(at.x) < 2f || Mathf.Abs(at.z) < 2f) continue;  // caminhos em cruz ficam livres
                _rocks.Add(Art.Cone(g, at, new Vector3(0.8f + r * 0.6f, 1.2f + r * 2f, 0.8f + r * 0.6f), Style.Vary(Style.Trim, r)));
                Site.Solid(at + Vector3.up * 0.6f, new Vector3(0.5f, 1.2f, 0.5f));
            }
            Mushrooms(5, new Color(0.5f, 1f, 0.8f));
        }

        private void Mushrooms(int count, Color glow)
        {
            for (var i = 0; i < count; i++)
            {
                var side = i % 4;
                var t = Rnd(300 + i) - 0.5f;
                var at = side switch
                {
                    0 => new Vector3(t * (_w - 3f), 0f, -_d * 0.5f + 1.1f),
                    1 => new Vector3(_w * 0.5f - 1.1f, 0f, t * (_d - 3f)),
                    2 => new Vector3(t * (_w - 3f), 0f, _d * 0.5f - 1.1f),
                    _ => new Vector3(-_w * 0.5f + 1.1f, 0f, t * (_d - 3f)),
                };
                var m = new GameObject("Mushroom").transform;
                m.SetParent(Site.Live, false);
                m.localPosition = at;
                Art.Part(PrimitiveType.Cylinder, m, new Vector3(0f, 0.25f, 0f), new Vector3(0.12f, 0.25f, 0.12f), new Color(0.9f, 0.9f, 0.85f));
                Art.Part(PrimitiveType.Sphere, m, new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 0.3f, 0.6f), glow);
                m.gameObject.AddComponent<GlowSource>().As(GlowSource.CrystalTint, 0f).Radius = 3.5f;
                var bob = m.gameObject.AddComponent<CastleMotion>();
                bob.Mode = CastleMotion.Kind.Swing; bob.Axis = Vector3.forward; bob.Speed = 0.3f + 0.1f * i; bob.Amount = 4f;
            }
        }

        private void Lake()
        {
            // Lago no meio; a margem dá a volta inteira (1,8 m) e as pedras levam à ilha com um tesouro brilhante.
            var shore = 1.8f + RockM * 0.5f;
            var lw = _w - 2f * shore; var ld = _d - 2f * shore;
            _lake = new Rect(-lw * 0.5f, -ld * 0.5f, lw, ld);
            _hasLake = true;
            var g = Site.Art;
            LakeWater(lw, ld, g);
            var inner = _w * 0.5f - RockM * 0.5f;
            var innerD = _d * 0.5f - RockM * 0.5f;
            var band = shore - RockM * 0.5f;
            Site.Pad(new Vector3(0f, 0.02f, -innerD + band * 0.5f), inner * 2f, band, "shoreS");
            Site.Pad(new Vector3(0f, 0.02f, innerD - band * 0.5f), inner * 2f, band, "shoreN");
            Site.Pad(new Vector3(inner - band * 0.5f, 0.02f, 0f), band, innerD * 2f - 2f * band, "shoreE");
            Site.Pad(new Vector3(-inner + band * 0.5f, 0.02f, 0f), band, innerD * 2f - 2f * band, "shoreW");
            // Os cantos são das faixas sul e norte; cada canto liga na faixa do lado.
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                {
                    var corner = new Vector3(sx * (inner - band * 0.5f), 0.02f, sz * (innerD - band * 0.5f));
                    Site.Link(corner, corner - new Vector3(0f, 0f, sz * (band * 0.5f + 0.6f)), true, "shore");
                }
            // Ilha e pedras (do sul até a ilha: pulos curtos de 1 m).
            var island = 2.4f;
            Site.Block(new Vector3(0f, 0.2f, 0f), new Vector3(island, 0.4f, island), Style.Trim, 0f, g);
            Site.Pad(new Vector3(0f, 0.4f, 0f), island, island, "island");
            var stones = new List<Vector3>();
            for (var z = -ld * 0.5f + 0.8f; z < -island * 0.5f - 0.4f; z += 1.6f) stones.Add(new Vector3(Mathf.Sin(z) * 0.4f, 0f, z));
            var prev = new Vector3(0f, 0f, -innerD + band * 0.5f);
            foreach (var s in stones)
            {
                Site.Block(s + Vector3.up * 0.15f, new Vector3(1f, 0.3f, 1f), Style.Vary(Style.Trim, 0.4f), 20f, g);
                Site.Pad(s + Vector3.up * 0.3f, 1f, 1f, "stone");
                Site.Link(prev, s + Vector3.up * 0.3f, true, "hop");
                prev = s + Vector3.up * 0.3f;
            }
            Site.Link(prev, new Vector3(0f, 0.4f, 0f), true, "hop");
            var treasure = new GameObject("Treasure").transform;
            treasure.SetParent(Site.Live, false);
            treasure.localPosition = new Vector3(0f, 0.7f, 0.3f);
            Art.Part(PrimitiveType.Cube, treasure, Vector3.zero, new Vector3(0.8f, 0.5f, 0.5f), new Color(0.7f, 0.45f, 0.2f));
            Art.Part(PrimitiveType.Cube, treasure, Vector3.up * 0.3f, new Vector3(0.85f, 0.12f, 0.55f), new Color(1f, 0.8f, 0.25f));
            treasure.gameObject.AddComponent<GlowSource>().As(GlowSource.LampTint, 0f).Radius = 5f;
            // Pingos que caem do teto e somem na água.
            for (var i = 0; i < 4; i++)
            {
                var drop = new GameObject("Drip").transform;
                drop.SetParent(Site.Live, false);
                drop.localPosition = new Vector3((Rnd(700 + i) - 0.5f) * lw * 0.8f, _h * 0.5f, (Rnd(710 + i) - 0.5f) * ld * 0.8f);
                Art.Part(PrimitiveType.Sphere, drop, Vector3.zero, Vector3.one * 0.12f, Color.Lerp(Style.Water, Color.white, 0.5f));
                var m = drop.gameObject.AddComponent<CastleMotion>();
                m.Mode = CastleMotion.Kind.Bob; m.Axis = Vector3.up; m.Speed = 0.5f + i * 0.1f; m.Amount = _h * 0.45f;
            }
            Mushrooms(4, new Color(0.6f, 0.8f, 1f));
        }

        // Água do lago com o shader de lago (cartão 95): beira clara, miolo sem fundo, espuma e reflexo das tochas.
        private void LakeWater(float lw, float ld, Transform parent)
        {
            var mesh = WaterMesher.Rect(lw, ld, LakeTopY, LakeCellM, out var cell);
            var go = new GameObject("LakeWater", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var deep = Color.Lerp(Style.Water, Color.black, LakeDeepDarken);
            var abyss = Color.Lerp(Style.Water, Color.black, LakeAbyssDarken);
            _lakeMaterial = new Material(Art.Lake(Style.Water, deep, abyss, Color.Lerp(Style.Trim, Color.black, 0.3f))) { name = "CaveLake" };
            _lakeMaterial.SetFloat("_Cell", cell);
            _lakeMaterial.SetFloat("_ShoreIn", 0f);       // a margem é o chão da gruta: a água não sobe nela
            _lakeMaterial.SetFloat("_DeepM", LakeDeepM);
            _lakeMaterial.SetFloat("_AbyssM", LakeAbyssM);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _lakeMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void OnDestroy()
        {
            if (_lakeMaterial != null) Destroy(_lakeMaterial);
        }

        private void Crystals()
        {
            Color[] tones = { new Color(0.5f, 0.85f, 1f), new Color(0.85f, 0.55f, 1f), new Color(0.55f, 1f, 0.8f) };
            for (var i = 0; i < 9; i++)
            {
                var side = i % 4;
                var t = Rnd(400 + i) - 0.5f;
                var at = side switch
                {
                    0 => new Vector3(t * (_w - 3f), 0f, -_d * 0.5f + 1.3f),
                    1 => new Vector3(_w * 0.5f - 1.3f, 0f, t * (_d - 3f)),
                    2 => new Vector3(t * (_w - 3f), 0f, _d * 0.5f - 1.3f),
                    _ => new Vector3(-_w * 0.5f + 1.3f, 0f, t * (_d - 3f)),
                };
                if (side == 0 && _open.Contains("s") && Mathf.Abs(at.x) < 2.4f) at.x += 3f;
                var cluster = new GameObject("Crystal").transform;
                cluster.SetParent(Site.Live, false);
                cluster.localPosition = at;
                var tone = tones[i % tones.Length];
                for (var k = 0; k < 3; k++)
                {
                    var h = 1.2f + Rnd(410 + i * 3 + k) * 1.6f;
                    var part = Art.Part(PrimitiveType.Cube, cluster, new Vector3((k - 1) * 0.35f, h * 0.45f, 0f), new Vector3(0.35f + k * 0.03f, h, 0.35f + k * 0.03f), tone);   // cartão 114: larguras diferentes, as faces dos três não coincidem
                    part.transform.localRotation = Quaternion.Euler((k - 1) * 18f, 45f, (k - 1) * -12f);
                }
                cluster.gameObject.AddComponent<GlowSource>().As(GlowSource.CrystalTint, 0f).Radius = 4.5f;
                Site.Solid(at + Vector3.up * 0.8f, new Vector3(0.9f, 1.6f, 0.9f));
            }
            // Um cristal grande no meio que gira devagar.
            var big = new GameObject("BigCrystal").transform;
            big.SetParent(Site.Live, false);
            big.localPosition = new Vector3(0f, 2.6f, 0f);
            Art.Part(PrimitiveType.Cube, big, Vector3.zero, new Vector3(0.9f, 1.8f, 0.9f), tones[0]).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            Art.Cone(big, Vector3.up * 0.9f, new Vector3(1.2f, 0.9f, 1.2f), tones[0]);
            Art.Cone(big, Vector3.up * -0.9f, new Vector3(1.2f, -0.9f, 1.2f), tones[0]);
            big.gameObject.AddComponent<GlowSource>().As(GlowSource.CrystalTint, 0f).Radius = 8f;
            var spin = big.gameObject.AddComponent<CastleMotion>();
            spin.Speed = 25f;
        }

        private void Chimney()
        {
            // Escada de mão até a saliência do norte, outra da saliência até o alto da parede norte; lá em cima, a borda
            // com corrimão e a escada de mão por fora para descer.
            var half = ChimneyM * 0.5f;
            var inner = _d * 0.5f - RockM * 0.5f;
            var ledgeD = 2.2f;
            CastleParts.Floor(Site, new Vector3(0f, half, inner - ledgeD * 0.5f), _w - RockM, ledgeD, Style.Trim, Site.Art, "ledge");
            CastleParts.Ladder(Site, new Vector3(-1f, 0f, inner - ledgeD - 0.05f), 0f, half);
            var edge = inner - ledgeD + 0.05f;
            CastleParts.Rail(Site, new Vector3(-_w * 0.5f + RockM * 0.5f, half, edge), new Vector3(-1.7f, half, edge), half, Site.Art, Style.Trim);
            CastleParts.Rail(Site, new Vector3(-0.3f, half, edge), new Vector3(_w * 0.5f - RockM * 0.5f, half, edge), half, Site.Art, Style.Trim);
            CastleParts.Ladder(Site, new Vector3(1.6f, half, inner - 0.35f), 0f, half);
            var rim = ChimneyM;
            var rimD = 2.5f;
            var rimZ = _d * 0.5f + rimD * 0.5f - RockM * 0.5f;
            CastleParts.Floor(Site, new Vector3(0f, rim, rimZ), _w, rimD, Style.Trim, Site.Art, "rim");
            Site.Block(new Vector3(0f, (rim - 0.3f) * 0.5f, rimZ + RockM * 0.5f), new Vector3(_w, rim - 0.3f, rimD - RockM), Style.Wall, 0f, Site.Art);
            var outer = rimZ + rimD * 0.5f;
            CastleParts.Rail(Site, new Vector3(-_w * 0.5f, rim, outer), new Vector3(-2.6f, rim, outer), rim, Site.Art, Style.Wood);
            CastleParts.Rail(Site, new Vector3(-1.4f, rim, outer), new Vector3(_w * 0.5f, rim, outer), rim, Site.Art, Style.Wood);
            CastleParts.Rail(Site, new Vector3(-_w * 0.5f, rim, _d * 0.5f - RockM * 0.5f), new Vector3(-_w * 0.5f, rim, outer), rim, Site.Art, Style.Wood);
            CastleParts.Rail(Site, new Vector3(_w * 0.5f, rim, outer), new Vector3(_w * 0.5f, rim, _d * 0.5f - RockM * 0.5f), rim, Site.Art, Style.Wood);
            CastleParts.Ladder(Site, new Vector3(-2f, 0f, outer + 0.05f), 180f, rim).name = "OutsideLadder";
            // Luz do dia lá em cima.
            var sun = new GameObject("Daylight").transform;
            sun.SetParent(Site.Live, false);
            sun.localPosition = new Vector3(0f, rim - 0.5f, 0f);
            sun.gameObject.AddComponent<GlowSource>().As(GlowSource.DayTint, 0f).Radius = 9f;
        }

        private void Update()
        {
            if (!_hasLake || Player == null) return;
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (local.y < WaterFeetM && _lake.Contains(new Vector2(local.x, local.z)) && !OnStone(local)) Player.Respawn();
        }

        private bool OnStone(Vector3 local) => local.y > 0.1f;
    }
}
