using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Palco 3D atrás da tela de título: céu da floresta, morrinho com o robô grande acenando, a nave do Bipe,
    /// árvores, nuvens e três pedestais com o robô de cada perfil. Uma câmera própria desenha numa textura
    /// que a tela de título mostra de fundo; longe do nível, para a câmera do jogo nunca ver o palco.
    /// </summary>
    public sealed class TitleStage : MonoBehaviour
    {
        /// <summary>Onde o palco fica no mundo, bem além do plano de corte da câmera do jogo (120 m).</summary>
        private static readonly Vector3 Origin = new Vector3(4000f, 0f, 4000f);
        private const string Theme = "forest";

        // --- câmera ---
        private static readonly Vector3 CameraAt = new Vector3(0f, 2.2f, -9f);
        private static readonly Vector3 LookAt = new Vector3(0f, 2.3f, 0f);
        private const float FieldOfView = 40f;           // graus, vertical
        private const float FarClip = 130f;              // m: o domo do céu tem 100 m
        private const float SwayM = 0.45f;               // vai e vem para os lados
        private const float SwayLiftM = 0.12f;
        private const float SwaySeconds = 9f;            // um vai e volta
        /// <summary>Largura máxima da textura, em pixels (o iPad não precisa de mais para o fundo).</summary>
        private const int MaxTextureWidth = 1280;

        // --- pedestais ---
        private const float PedestalGapM = 2.5f;
        private const float PedestalRadiusM = 0.75f;
        private const float PedestalHeightM = 0.44f;
        private const float RobotScale = 1.3f;
        private const float DimScale = 0.85f;            // robô dos perfis não escolhidos
        private const float HopM = 0.7f;                 // altura do pulo ao ser escolhido
        private const float HopSeconds = 0.6f;
        private const float ScaleRate = 8f;              // por segundo, suavização do tamanho
        private const float SleepTiltDegrees = 28f;
        private const float BubbleSeconds = 1.6f;        // bolhinha do sono, do nariz até sumir
        private const float BubbleRiseM = 0.7f;

        // --- logo ---
        private static readonly Vector3 HillAt = new Vector3(-1.6f, 0f, 11f);
        private static readonly Vector3 HillSize = new Vector3(12f, 8f, 9f);
        private const float BigRobotScale = 3f;
        private const float WaveDegrees = 25f;
        private const float WaveHz = 1.4f;
        private const float WaveRaisedDegrees = 145f;
        private const int StarCount = 6;
        private const float StarOrbitM = 2.3f;
        private const float StarOrbitDegreesPerSecond = 40f;
        private const float StarSpinDegreesPerSecond = 120f;
        private const float ShipScale = 1.25f;

        // --- visual novo ---
        private static readonly Vector3 PondAt = new Vector3(-6.6f, 0f, 3.6f);
        private static readonly Vector2 PondSizeM = new Vector2(6.4f, 3.6f);
        private const float MoteBobM = 0.35f;            // vaga-lume: sobe e desce
        private const float MoteDriftM = 0.6f;           // e vai e vem de lado

        // --- nuvens ---
        private const int CloudCount = 6;
        private const float CloudSpeed = 0.7f;           // m/s
        private const float CloudHalfSpanM = 34f;        // anda de -span a +span e volta

        // --- entrada ---
        private const float PopSeconds = 0.5f;           // cada coisa quica em meio segundo
        /// <summary>Quanto dura a entrada inteira (a última coisa começa antes disso menos PopSeconds).</summary>
        public const float IntroSeconds = 1.7f;

        private static readonly Color White = new Color(0.93f, 0.94f, 0.97f);
        private static readonly Color Red = new Color(0.9f, 0.25f, 0.2f);
        private static readonly Color Glass = new Color(0.35f, 0.75f, 0.95f);
        private static readonly Color StarYellow = new Color(1f, 0.92f, 0.3f);
        private static readonly Color Stone = new Color(0.82f, 0.78f, 0.88f);
        private static readonly Color SleepGrey = new Color(0.62f, 0.64f, 0.7f);
        private static readonly Color SleepAccent = new Color(0.8f, 0.8f, 0.85f);
        private static readonly Color Bubble = new Color(0.75f, 0.9f, 1f);
        private static readonly Color Visor = new Color(0.1f, 0.12f, 0.2f);

        // Globais de luz e neblina dos shaders: o palco põe os da floresta só enquanto a câmera dele desenha
        // e devolve os do nível depois (antes de qualquer nível eles valem zero, e zero de neblina pinta tudo de preto).
        private static readonly int FogColorId = Shader.PropertyToID("_VrFogColor");
        private static readonly int FogRangeId = Shader.PropertyToID("_VrFogRange");
        private static readonly int SkyTintId = Shader.PropertyToID("_VrSkyTint");
        private static readonly int GroundTintId = Shader.PropertyToID("_VrGroundTint");
        private static readonly int DarkId = Shader.PropertyToID("_VrDark");
        private Color _fog, _skyTint, _groundTint;
        private Vector4 _fogRange;
        private Color _keptFog, _keptSky, _keptGround;
        private Vector4 _keptRange;
        private float _keptDark;

        private struct Pop { public Transform T; public Vector3 Scale; public float Delay; }

        private sealed class Pedestal
        {
            public Transform Root, Hop, Top, Glow, Bubble, Look;
            public bool LookRich;
            public PlayerAvatar Avatar;
            public Color Color;
            public bool Empty;
            public float HopLeft;
        }

        private readonly List<Pop> _pops = new List<Pop>();
        private readonly List<Transform> _clouds = new List<Transform>();
        private readonly List<Transform> _stars = new List<Transform>();
        private readonly List<(Transform T, Vector3 Home, float Phase)> _motes = new List<(Transform, Vector3, float)>();
        private Transform _scenery;
        private LevelTheme _theme;
        private Grafico.Level _sceneTier;
        private bool _sceneRich;
        private Pedestal[] _pedestals;
        private Camera _camera;
        private RenderTexture _texture;
        private Transform _starRing;
        private Transform _waveArm;
        private float _time;
        private float _introTime = IntroSeconds;
        // A entrada só anda com a tela aparecendo de verdade (logo do Unity e primeiros quadros pesados passaram).
        private readonly IntroClock _introClock = new IntroClock();
        private bool _introLogged;

        /// <summary>A foto do palco, para a tela de título mostrar de fundo.</summary>
        public RenderTexture Texture => _texture;
        /// <summary>Câmera do palco.</summary>
        public Camera Camera => _camera;
        /// <summary>Perfil iluminado agora.</summary>
        public int Selected { get; private set; }
        /// <summary>Verdadeiro enquanto as coisas ainda estão chegando.</summary>
        public bool Intro => _introTime < IntroSeconds;

        /// <summary>Cria o palco sob parent com um pedestal por cor dada (a cor do corpo de cada perfil).</summary>
        public static TitleStage Create(Transform parent, Color[] profileColors)
        {
            var go = new GameObject("TitleStage");
            go.transform.SetParent(parent, false);
            go.transform.position = Origin;
            var stage = go.AddComponent<TitleStage>();
            stage.Build(profileColors);
            return stage;
        }

        /// <summary>Viewport (0 a 1) do meio do robô do pedestal, para a tela pôr o botão por cima.</summary>
        public Vector2 PedestalViewport(int i)
        {
            if (_camera == null || i < 0 || i >= _pedestals.Length) return new Vector2(0.5f, 0.5f);
            var p = _camera.WorldToViewportPoint(_pedestals[i].Root.position + Vector3.up * 0.9f);
            return new Vector2(p.x, p.y);
        }

        /// <summary>Veste o robô do perfil com o que o save diz; null deixa o robô cinza dormindo.</summary>
        public void SetProfile(int i, SaveData data) => SetProfile(i, data, null);

        /// <summary>Como SetProfile, com o robô no jeito do personagem (null = o robô de sempre na cor do perfil).</summary>
        public void SetProfile(int i, SaveData data, CharacterDef character)
        {
            if (i < 0 || i >= _pedestals.Length) return;
            var p = _pedestals[i];
            if (p.Avatar != null)
            {
                p.Avatar.gameObject.SetActive(false);
                Destroy(p.Avatar.gameObject);
            }
            p.Empty = data == null;
            p.Avatar = PlayerAvatar.Create(p.Hop);
            p.Avatar.transform.localRotation = Quaternion.Euler(p.Empty ? SleepTiltDegrees : 0f, 180f, 0f);
            if (character != null) p.Avatar.SetCharacter(character);
            if (p.Empty)
            {
                p.Avatar.SetBodyColors(SleepGrey, SleepAccent);
                CloseEyes(p.Avatar.HeadAnchor);
            }
            else Dress(p.Avatar, data, character?.Main ?? p.Color, character?.Accent);
            p.Bubble.gameObject.SetActive(p.Empty);
        }

        /// <summary>Ilumina o pedestal i; animate faz o robô pular e girar.</summary>
        public void Select(int i, bool animate)
        {
            if (i < 0 || i >= _pedestals.Length) return;
            Selected = i;
            for (var k = 0; k < _pedestals.Length; k++)
            {
                var p = _pedestals[k];
                var on = k == i;
                p.Glow.gameObject.SetActive(on);
                p.Top.GetComponent<Renderer>().sharedMaterial =
                    Art.Paint(on ? Color.Lerp(p.Color, Color.white, 0.25f) : p.Color * 0.55f + Color.black * 0.45f);
                if (on && animate) p.HopLeft = HopSeconds;
            }
        }

        /// <summary>Recomeça a entrada: tudo chega quicando.</summary>
        public void PlayIntro()
        {
            _introTime = 0f;
            _introClock.Restart();
            foreach (var pop in _pops) if (pop.T != null) pop.T.localScale = Vector3.zero;
        }

        // Olhos fechados: uma tampa da cor do visor por cima dos olhos e dois risquinhos claros.
        private static void CloseEyes(Transform head)
        {
            Art.Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.02f, 0.18f), new Vector3(0.35f, 0.25f, 0.18f), Visor);
            Art.Part(PrimitiveType.Cube, head, new Vector3(-0.07f, 0.02f, 0.268f), new Vector3(0.09f, 0.018f, 0.01f), Bubble);
            Art.Part(PrimitiveType.Cube, head, new Vector3(0.07f, 0.02f, 0.268f), new Vector3(0.09f, 0.018f, 0.01f), Bubble);
        }

        // Os itens do slot mais os escondidos (cartão 104): quem veste o prêmio secreto aparece com ele no título.
        private static List<Cosmetic> Wearable(string slot)
        {
            var list = CosmeticCatalog.ForSlot(slot);
            foreach (var c in CosmeticCatalog.Secret) if (c.Slot == slot) list.Add(c);
            return list;
        }

        /// <summary>Peças vestidas do save (chaves "wear:slot:id" que o guarda-roupa grava no inventário).</summary>
        private static void Dress(PlayerAvatar avatar, SaveData data, Color fallback, Color? accent = null)
        {
            avatar.SetBodyColors(fallback, accent ?? Color.Lerp(fallback, Color.white, 0.55f));
            if (data.inventory == null) return;
            foreach (var slot in CosmeticSlot.All)
            foreach (var item in Wearable(slot))
            {
                if (!Wears(data, "wear:" + slot + ":" + item.Id)) continue;
                switch (slot)
                {
                    case CosmeticSlot.Head: item.Build?.Invoke(avatar.HeadAnchor); break;
                    case CosmeticSlot.Back: item.Build?.Invoke(avatar.BackAnchor); break;
                    case CosmeticSlot.Body: avatar.SetBodyColors(item.Main, item.Accent); break;
                    default: item.Build?.Invoke(avatar.FeetAnchor); break;
                }
                break;
            }
        }

        private static bool Wears(SaveData data, string key)
        {
            foreach (var c in data.inventory) if (c.kind == key && c.total > 0) return true;
            return false;
        }

        private void Build(Color[] colors)
        {
            var theme = LevelTheme.For(Theme);
            _fog = theme.Fog;
            _fogRange = new Vector4(theme.FogStart, theme.FogEnd, 0f, 0f);
            _skyTint = Color.Lerp(theme.Sky, Color.white, 0.7f) * theme.LightTint;
            _skyTint.a = 1f;
            _groundTint = Color.Lerp(theme.Top, Color.white, 0.35f) * 0.7f;
            _groundTint.a = 1f;
            BuildCamera(theme);
            Camera.onPreCull += BeforeRender;
            Camera.onPostRender += AfterRender;
            BuildSky(theme);

            _scenery = new GameObject("Scenery").transform;
            _scenery.SetParent(transform, false);
            _theme = theme;
            BuildScenery();

            _pedestals = new Pedestal[colors.Length];
            for (var i = 0; i < colors.Length; i++)
                _pedestals[i] = BuildPedestal(i, colors[i], new Vector3((i - (colors.Length - 1) * 0.5f) * PedestalGapM, 0f, 0f));
        }

        /// <summary>Verdadeiro com o visual novo: terreno e objetos arredondados dos níveis. O nível Off do gráfico fica com o palco de antes.</summary>
        private static bool Rich => Grafico.Tier != Grafico.Level.Off && Vida.On;

        // Tudo o que é cenário (chão, morro, nave, robô grande, árvores, nuvens, brilhos): refeito quando o nível do gráfico muda.
        private void BuildScenery()
        {
            _sceneTier = Grafico.Tier;
            _sceneRich = Rich;
            var theme = _theme;
            if (_sceneRich) BuildGround(theme);
            else Art.Part(PrimitiveType.Cylinder, _scenery, new Vector3(0f, -0.05f, 10f), new Vector3(160f, 0.05f, 160f), theme.Top);
            BuildHill(theme);
            BuildShip(new Vector3(HillAt.x - 4.6f, 2.0f, HillAt.z + 2.6f), 0.15f);
            BuildBigRobot(HillAt + new Vector3(0f, HillSize.y * 0.5f - 0.08f, -0.4f), 0.3f);
            BuildTrees();
            BuildClouds();
            if (_sceneRich) BuildExtras(theme);
        }

        // Troca o cenário pelo do nível do gráfico novo (o jogador mexeu no botão do visual com o palco ligado).
        private void Restyle()
        {
            _pops.RemoveAll(p => p.T == null || p.T.IsChildOf(_scenery));
            _clouds.Clear(); _stars.Clear(); _motes.Clear();
            _waveArm = null; _starRing = null;
            _scenery.gameObject.SetActive(false);
            Destroy(_scenery.gameObject);
            _scenery = new GameObject("Scenery").transform;
            _scenery.SetParent(transform, false);
            BuildScenery();
            if (_pedestals != null)
                foreach (var p in _pedestals) BuildPedestalLook(p);
            Select(Selected, false);
            foreach (var pop in _pops) if (pop.T != null && !Intro) pop.T.localScale = pop.Scale;
        }

        // ---- cenário novo (mesmas peças dos níveis: terreno arredondado, objetos macios, água do lago) ----

        private static readonly Dictionary<(Mesh, Color), Mesh> Painted = new Dictionary<(Mesh, Color), Mesh>();

        // Cópia da malha com a cor nos vértices: o material de chão dos níveis (Terrain) pinta pela cor dos vértices.
        private static Mesh Tinted(Mesh source, Color color)
        {
            if (Painted.TryGetValue((source, color), out var made) && made != null) return made;
            made = Instantiate(source);
            made.name = "palco_" + source.name;
            made.hideFlags = HideFlags.HideAndDontSave;
            var colors = new Color[made.vertexCount];
            for (var i = 0; i < colors.Length; i++) colors[i] = color;
            made.colors = colors;
            Painted[(source, color)] = made;
            return made;
        }

        private static GameObject Soft(string name, Mesh mesh, Material material, Transform parent, Vector3 at, Vector3 scale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // Chão largo (cobre até a tela mais comprida, 21:9) com a grama e a cor do bioma dos níveis.
        private void BuildGround(LevelTheme theme)
        {
            ObjetosEstilo.Theme(Theme);
            var mesh = new Mesh { name = "palco_chao" };
            const float half = 140f;
            mesh.vertices = new[] { new Vector3(-half, 0f, -40f), new Vector3(half, 0f, -40f), new Vector3(half, 0f, half * 1.4f), new Vector3(-half, 0f, half * 1.4f) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.colors = new[] { theme.Top, theme.Top, theme.Top, theme.Top };
            mesh.hideFlags = HideFlags.HideAndDontSave;
            var ground = Soft("Ground", mesh, Art.Ground(Theme), _scenery, Vector3.zero, Vector3.one);
            ground.GetComponent<MeshRenderer>().receiveShadows = false;
        }

        private void BuildHill(LevelTheme theme)
        {
            var color = Color.Lerp(theme.Top, Color.white, 0.08f);
            if (!_sceneRich)
            {
                var old = Art.Part(PrimitiveType.Sphere, _scenery, HillAt, HillSize, color).transform;
                AddPop(old, 0f);
                return;
            }
            // Morro: meia bola macia com o material do chão, achatada para trás.
            var dome = Soft("Hill", Tinted(RoundMesh.Dome(HillSize.x * 0.5f, HillSize.y * 0.5f), color), Art.Ground(Theme), _scenery,
                HillAt, new Vector3(1f, 1f, HillSize.z / HillSize.x));
            AddPop(dome.transform, 0f);
        }

        // Só no visual novo: lago com a água dos níveis, moitas macias, flores, pedras e vaga-lumes.
        private void BuildExtras(LevelTheme theme)
        {
            var shallow = ThemeRegistry.Get(Theme).Water ?? theme.Water;
            var mesh = WaterMesher.Rect(PondSizeM.x, PondSizeM.y, 0.04f, 1.4f, out var cell);
            var water = new Material(Art.Lake(Color.Lerp(shallow, Color.white, 0.2f), Color.Lerp(shallow, Color.black, 0.55f),
                Color.Lerp(shallow, Color.black, 0.78f), Color.Lerp(theme.Side, Color.black, 0.3f)));
            water.SetFloat("_Cell", cell);
            var pond = Soft("Pond", mesh, water, _scenery, PondAt, Vector3.one);
            AddPop(pond.transform, 0.35f);

            var bushes = new (Vector3 at, float size)[]
            {
                (new Vector3(-4.8f, 0f, 2.6f), 1.5f), (new Vector3(5.6f, 0f, 1.8f), 1.8f), (new Vector3(-13f, 0f, 6f), 2.4f),
                (new Vector3(14f, 0f, 5f), 2.2f), (new Vector3(9.5f, 0f, 9f), 2.8f), (new Vector3(-17f, 0f, 12f), 2.6f),
            };
            for (var i = 0; i < bushes.Length; i++)
            {
                var b = bushes[i];
                var mat = Art.Paint(Color.Lerp(theme.Top, Color.black, 0.18f + 0.05f * (i % 3)));
                var bush = Soft("Bush", RoundMesh.Dome(0.5f, 0.38f), mat, _scenery, b.at, Vector3.one * b.size);
                Vida.Mark(bush, Vida.Kind.Breathe, 0.03f, 0.7f + 0.1f * i);
                AddPop(bush.transform, 0.2f + i * 0.05f);
            }
            if (Grafico.Tier < Grafico.Level.Medio) return;

            var flowerColors = new[] { new Color(1f, 0.55f, 0.7f), new Color(1f, 0.92f, 0.35f), new Color(0.75f, 0.6f, 1f), Color.white };
            var rng = new System.Random(17);
            for (var i = 0; i < 16; i++)
            {
                var x = (float)(rng.NextDouble() * 2 - 1) * 15f;
                var z = 1.8f + (float)rng.NextDouble() * 7f;
                if (Mathf.Abs(x) < 3.8f && z < 3f) continue;               // não tapa os pedestais
                if (Mathf.Abs(x - PondAt.x) < 4f && Mathf.Abs(z - PondAt.z) < 3f) continue;   // nem entra no lago
                var color = flowerColors[i % flowerColors.Length];
                var stem = Soft("Flower", RoundMesh.Capsule(0.05f, 0.5f), Art.Paint(new Color(0.3f, 0.65f, 0.3f)), _scenery, new Vector3(x, 0f, z), Vector3.one);
                Vida.Mark(stem, Vida.Kind.Sway, 0.08f, 0.9f);
                var head = Soft("Head", RoundMesh.Dome(0.14f, 0.1f), Art.Paint(color), stem.transform, new Vector3(0f, 0.5f, 0f), Vector3.one);
                Vida.Mark(head, Vida.Kind.Sway, 0.08f, 0.9f);
            }
            // Vaga-lumes: bolinhas claras que sobem e descem (a conta é feita aqui, no Update).
            var motes = Grafico.Tier >= Grafico.Level.Completo ? 14 : 6;
            for (var i = 0; i < motes; i++)
            {
                var mote = Soft("Mote", RoundMesh.Dome(0.07f, 0.07f), Art.Paint(StarYellow), _scenery,
                    new Vector3((float)(rng.NextDouble() * 2 - 1) * 12f, 1f + (float)rng.NextDouble() * 2.5f, 2f + (float)rng.NextDouble() * 9f), Vector3.one);
                _motes.Add((mote.transform, mote.transform.localPosition, (float)rng.NextDouble() * 6.28f));
            }
        }

        private void BuildCamera(LevelTheme theme)
        {
            var go = new GameObject("StageCamera");
            go.transform.SetParent(transform, false);
            _camera = go.AddComponent<Camera>();
            _camera.fieldOfView = FieldOfView;
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = FarClip;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = theme.Fog;
            _camera.depth = -10f;
            EnsureTexture();
            PlaceCamera();
        }

        private void BuildSky(LevelTheme theme)
        {
            var dome = SkyDome.Create(transform, theme.Fog, theme.Zenith);
            var renderer = dome.GetComponent<MeshRenderer>();
            var flat = renderer.sharedMaterial;
            renderer.sharedMaterial = Sky.Apply(theme);
            if (flat != null) Destroy(flat);
            dome.Follow(_camera.transform);
        }

        // A nave do Bipe pousada atrás do morrinho (a mesma forma da nave das fases, com a janela para a câmera).
        private void BuildShip(Vector3 at, float delay)
        {
            const float height = 4.5f, radius = 0.9f;
            var ship = new GameObject("Ship").transform;
            ship.SetParent(_scenery, false);
            ship.localPosition = at;
            ship.localRotation = Quaternion.Euler(0f, 0f, -6f);
            Art.Part(PrimitiveType.Cylinder, ship, new Vector3(0f, height * 0.45f, 0f), new Vector3(radius * 2f, height * 0.32f, radius * 2f), White);
            Art.Cone(ship, new Vector3(0f, height * 0.77f, 0f), new Vector3(radius * 2f, height * 0.23f, radius * 2f), Red);
            Art.Part(PrimitiveType.Cylinder, ship, new Vector3(0f, height * 0.1f, 0f), new Vector3(radius * 1.3f, height * 0.04f, radius * 1.3f), new Color(0.3f, 0.3f, 0.36f));
            Art.Part(PrimitiveType.Sphere, ship, new Vector3(0f, height * 0.55f, -radius * 0.9f), new Vector3(0.7f, 0.7f, 0.25f), Glass);
            for (var i = 0; i < 3; i++)
            {
                var angle = (i * 120f + 60f) * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius * 1.15f + Vector3.up * height * 0.14f;
                var fin = Art.Part(PrimitiveType.Cube, ship, pos, new Vector3(0.18f, height * 0.28f, 0.9f), Red);
                fin.transform.localRotation = Quaternion.Euler(0f, i * 120f + 60f, 0f);
            }
            ship.localScale = Vector3.one * ShipScale;
            AddPop(ship, delay);
        }

        private void BuildBigRobot(Vector3 at, float delay)
        {
            var root = new GameObject("BigRobot").transform;
            root.SetParent(_scenery, false);
            root.localPosition = at;
            var avatar = PlayerAvatar.Create(root);
            avatar.transform.localRotation = Quaternion.Euler(0f, 165f, 0f);
            foreach (var t in avatar.GetComponentsInChildren<Transform>())
                if (t.name == "ArmR") _waveArm = t;
            root.localScale = Vector3.one * BigRobotScale;
            AddPop(root, delay);

            // Estrelas girando em volta do robô: o "logo" do jogo, sem letras.
            _starRing = new GameObject("Stars").transform;
            _starRing.SetParent(_scenery, false);
            _starRing.localPosition = at + Vector3.up * BigRobotScale * 0.6f;
            for (var i = 0; i < StarCount; i++)
            {
                var a = i * Mathf.PI * 2f / StarCount;
                var star = new GameObject("Star").transform;
                star.SetParent(_starRing, false);
                star.localPosition = new Vector3(Mathf.Cos(a), 0.35f * Mathf.Sin(a * 2f), Mathf.Sin(a)) * StarOrbitM;
                BuildStar(star);
                _stars.Add(star);
                AddPop(star, 1.0f + i * 0.05f);
            }
        }

        // Estrela de cinco pontas: cinco cones achatados saindo de um miolo, de frente para a câmera.
        private static void BuildStar(Transform star)
        {
            Art.Part(PrimitiveType.Sphere, star, Vector3.zero, new Vector3(0.3f, 0.3f, 0.12f), StarYellow);
            for (var k = 0; k < 5; k++)
            {
                var tip = new GameObject("Tip").transform;
                tip.SetParent(star, false);
                tip.localRotation = Quaternion.Euler(0f, 0f, k * 72f);
                Art.Cone(tip, new Vector3(0f, 0.08f, 0f), new Vector3(0.26f, 0.34f, 0.1f), StarYellow);
            }
        }

        private void BuildTrees()
        {
            var trees = new (string model, Vector3 at, float size)[]
            {
                ("tree_oak", new Vector3(5.5f, 0f, 4.5f), 4.2f),
                ("tree_default", new Vector3(-6.2f, 0f, 4f), 4f),
                ("tree_pineRoundA", new Vector3(7.5f, 0f, 13f), 6f),
                ("tree_oak", new Vector3(3.6f, 0f, 16f), 5.5f),
                ("tree_pineTallA", new Vector3(-11f, 0f, 15f), 7f),
                ("tree_fat", new Vector3(11f, 0f, 8f), 5f),
                ("tree_default", new Vector3(-9.5f, 0f, 8f), 4.5f),
            };
            // Tela comprida (iPhone 21:9, iPad largo): árvores também bem para os lados, para não aparecer chão vazio.
            if (_sceneRich)
                trees = new List<(string, Vector3, float)>(trees)
                {
                    ("tree_oak", new Vector3(16f, 0f, 6f), 5.2f), ("tree_pineRoundA", new Vector3(-16f, 0f, 9f), 6.4f),
                    ("tree_fat", new Vector3(21f, 0f, 14f), 6f), ("tree_pineTallA", new Vector3(-21f, 0f, 16f), 7.5f),
                    ("tree_default", new Vector3(14f, 0f, 20f), 5.5f), ("tree_oak", new Vector3(-12f, 0f, 21f), 6f),
                    ("tree_pineRoundA", new Vector3(26f, 0f, 22f), 7f), ("tree_fat", new Vector3(-27f, 0f, 24f), 6.5f),
                }.ToArray();
            for (var i = 0; i < trees.Length; i++)
            {
                var tree = Art.Model(trees[i].model, _scenery, trees[i].at, trees[i].size, i * 47f);
                if (tree == null) continue;
                AddPop(tree.transform, 0.1f + i * 0.06f);
                SwayTree(tree);
            }
            var flowers = new[] { new Vector3(-1.25f, 0f, -1.4f), new Vector3(1.25f, 0f, -1.2f), new Vector3(4.2f, 0f, -0.4f), new Vector3(-4.2f, 0f, 0.6f) };
            foreach (var at in flowers) Art.Model("flower_yellowA", _scenery, at, 0.5f);
            Art.Model("rock_smallA", _scenery, new Vector3(-3.6f, 0f, -0.8f), 0.6f);
            Art.Model("rock_smallB", _scenery, new Vector3(4.4f, 0f, 1.2f), 0.7f);
        }

        private void BuildClouds()
        {
            var rng = new System.Random(46);
            var clouds = _sceneRich ? CloudCount + 3 : CloudCount;
            for (var i = 0; i < clouds; i++)
            {
                var cloud = new GameObject("Cloud").transform;
                cloud.SetParent(_scenery, false);
                var x = -CloudHalfSpanM + i * CloudHalfSpanM * 2f / clouds;
                cloud.localPosition = new Vector3(x, 9f + (float)rng.NextDouble() * 4f, 26f + (float)rng.NextDouble() * 10f);
                for (var k = 0; k < 3; k++)
                {
                    var size = 2.4f + (float)rng.NextDouble() * 1.4f;
                    Art.Part(PrimitiveType.Sphere, cloud, new Vector3((k - 1) * 1.8f, k == 1 ? 0.6f : 0f, 0f), new Vector3(size * 1.3f, size, size), Color.white);
                }
                _clouds.Add(cloud);
            }
        }

        private Pedestal BuildPedestal(int index, Color color, Vector3 at)
        {
            var p = new Pedestal { Color = color };
            p.Root = new GameObject("Pedestal" + index).transform;
            p.Root.SetParent(transform, false);
            p.Root.localPosition = at;
            p.Glow = Art.Part(PrimitiveType.Cylinder, p.Root, new Vector3(0f, 0.015f, 0f),
                new Vector3(PedestalRadiusM * 2.7f, 0.015f, PedestalRadiusM * 2.7f), StarYellow).transform;
            p.Hop = new GameObject("Hop").transform;
            p.Hop.SetParent(p.Root, false);
            p.Hop.localPosition = new Vector3(0f, PedestalHeightM + 0.04f, 0f);
            p.Hop.localScale = Vector3.one * RobotScale;
            p.Bubble = Art.Part(PrimitiveType.Sphere, p.Root, Vector3.zero, Vector3.one * 0.2f, Bubble).transform;
            p.Bubble.gameObject.SetActive(false);
            BuildPedestalLook(p);
            AddPop(p.Root, 0.6f + index * 0.15f);
            p.Avatar = null;
            return p;
        }

        // O corpo e o tampo do pedestal: torno arredondado no visual novo, cilindros no de antes.
        private void BuildPedestalLook(Pedestal p)
        {
            if (p.Look != null)
            {
                p.Look.gameObject.SetActive(false);
                Destroy(p.Look.gameObject);
            }
            p.Look = new GameObject("Look").transform;
            p.Look.SetParent(p.Root, false);
            if (Rich)
            {
                var r = PedestalRadiusM; var h = PedestalHeightM;
                var body = RoundMesh.Lathe(new[]
                {
                    Vector2.zero, new Vector2(r * 1.08f, 0f), new Vector2(r * 1.08f, 0f), new Vector2(r * 1.1f, h * 0.18f),
                    new Vector2(r * 0.94f, h * 0.4f), new Vector2(r * 0.96f, h * 0.9f), new Vector2(r * 0.9f, h), Vector2.zero + new Vector2(0f, h),
                });
                Soft("Body", body, Art.Paint(Stone), p.Look, Vector3.zero, Vector3.one);
                var top = RoundMesh.Lathe(new[]
                {
                    Vector2.zero, new Vector2(r * 1.04f, 0f), new Vector2(r * 1.12f, 0.03f), new Vector2(r * 1.1f, 0.06f),
                    new Vector2(r * 0.9f, 0.075f), new Vector2(0f, 0.075f),
                });
                p.Top = Soft("Top", top, Art.Paint(p.Color), p.Look, new Vector3(0f, h - 0.01f, 0f), Vector3.one).transform;
            }
            else
            {
                Art.Part(PrimitiveType.Cylinder, p.Look, new Vector3(0f, PedestalHeightM * 0.5f, 0f),
                    new Vector3(PedestalRadiusM * 2f, PedestalHeightM * 0.5f, PedestalRadiusM * 2f), Stone);
                p.Top = Art.Part(PrimitiveType.Cylinder, p.Look, new Vector3(0f, PedestalHeightM, 0f),
                    new Vector3(PedestalRadiusM * 2.15f, 0.04f, PedestalRadiusM * 2.15f), p.Color).transform;
            }
            p.LookRich = Rich;
        }

        // Árvore balançando com o vento, como nos níveis (só no visual novo; a marca é um atributo da malha).
        private void SwayTree(GameObject tree)
        {
            if (!_sceneRich) return;
            foreach (var filter in tree.GetComponentsInChildren<MeshFilter>())
                Vida.Mark(filter.gameObject, Vida.Kind.Sway, 0.18f, 0.7f);
        }

        private void AddPop(Transform t, float delay) =>
            _pops.Add(new Pop { T = t, Scale = t.localScale, Delay = delay });

        private void EnsureTexture()
        {
            int sw = Mathf.Max(Screen.width, 16), sh = Mathf.Max(Screen.height, 16);
            var w = Mathf.Min(sw, MaxTextureWidth);
            var h = Mathf.Max(1, Mathf.RoundToInt(w * (float)sh / sw));
            if (_texture != null && _texture.width == w && _texture.height == h) return;
            if (_texture != null)
            {
                _camera.targetTexture = null;
                _texture.Release();
                Destroy(_texture);
            }
            _texture = new RenderTexture(w, h, 24) { name = "TitleStage", antiAliasing = 2 };
            _texture.Create();
            _camera.targetTexture = _texture;
            _camera.aspect = (float)w / h;
        }

        private void PlaceCamera()
        {
            var a = _time * Mathf.PI * 2f / SwaySeconds;
            var offset = new Vector3(Mathf.Sin(a) * SwayM, Mathf.Sin(a * 2f) * SwayLiftM, 0f);
            var eye = transform.TransformPoint(CameraAt + offset);
            _camera.transform.position = eye;
            _camera.transform.rotation = Quaternion.LookRotation(transform.TransformPoint(LookAt) - eye);
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            _time += dt;
            EnsureTexture();
            PlaceCamera();
            if (_sceneTier != Grafico.Tier || _sceneRich != Rich) Restyle();
            UpdateIntro(dt);
            foreach (var m in _motes)
            {
                if (m.T == null) continue;
                var a = _time * 0.8f + m.Phase;
                m.T.localPosition = m.Home + new Vector3(Mathf.Sin(a * 0.7f) * MoteDriftM, Mathf.Sin(a) * MoteBobM, Mathf.Cos(a * 0.5f) * MoteDriftM);
            }

            foreach (var cloud in _clouds)
            {
                var pos = cloud.localPosition;
                pos.x += CloudSpeed * dt;
                if (pos.x > CloudHalfSpanM) pos.x -= CloudHalfSpanM * 2f;
                cloud.localPosition = pos;
            }
            if (_starRing != null) _starRing.localRotation = Quaternion.Euler(0f, _time * StarOrbitDegreesPerSecond, 0f);
            foreach (var star in _stars) star.rotation = Quaternion.LookRotation(star.position - _camera.transform.position) * Quaternion.Euler(0f, 0f, _time * StarSpinDegreesPerSecond);

            for (var i = 0; i < _pedestals.Length; i++) UpdatePedestal(_pedestals[i], i == Selected, dt);
        }

        private void UpdateIntro(float dt)
        {
            if (!Intro) return;
            var step = _introClock.Tick(dt, IntroClock.ScreenReady);
            if (_introClock.Started && !_introLogged)
            {
                // Diagnóstico no aparelho: em que quadro e segundo a entrada passou a contar.
                _introLogged = true;
                Debug.Log("BentoAbertura: entrada do título começou no quadro " + Time.frameCount
                    + " aos " + Time.realtimeSinceStartup.ToString("0.00") + " s");
            }
            _introTime += step;
            foreach (var pop in _pops)
                if (pop.T != null) pop.T.localScale = pop.Scale * MenuKit.BackOut((_introTime - pop.Delay) / PopSeconds);
        }

        private void UpdatePedestal(Pedestal p, bool selected, float dt)
        {
            var size = RobotScale * (selected ? 1f : DimScale);
            p.Hop.localScale = Vector3.Lerp(p.Hop.localScale, Vector3.one * size, Mathf.Clamp01(ScaleRate * dt));
            var y = PedestalHeightM + 0.04f;
            var spin = 0f;
            if (p.HopLeft > 0f)
            {
                p.HopLeft = Mathf.Max(0f, p.HopLeft - dt);
                var t = 1f - p.HopLeft / HopSeconds;
                y += HopM * 4f * t * (1f - t);
                spin = 360f * Mathf.SmoothStep(0f, 1f, t);
            }
            p.Hop.localPosition = new Vector3(0f, y, 0f);
            p.Hop.localRotation = Quaternion.Euler(0f, spin, 0f);

            if (!p.Empty) return;
            // Bolhinha do sono: sai do capacete, sobe e some, e começa de novo.
            var b = (_time % BubbleSeconds) / BubbleSeconds;
            p.Bubble.localPosition = new Vector3(0.25f + 0.1f * Mathf.Sin(b * 6f), PedestalHeightM + 1.15f + b * BubbleRiseM, -0.3f);
            p.Bubble.localScale = Vector3.one * (0.08f + 0.22f * Mathf.Sin(b * Mathf.PI));
        }

        private void LateUpdate()
        {
            // O boneco refaz os braços no Update dele; aqui, depois, o braço do robô grande acena.
            if (_waveArm != null)
                _waveArm.localRotation = Quaternion.Euler(0f, 0f, WaveRaisedDegrees + WaveDegrees * Mathf.Sin(_time * WaveHz * Mathf.PI * 2f));
        }

        private void BeforeRender(Camera cam)
        {
            if (cam != _camera) return;
            _keptFog = Shader.GetGlobalColor(FogColorId);
            _keptRange = Shader.GetGlobalVector(FogRangeId);
            _keptSky = Shader.GetGlobalColor(SkyTintId);
            _keptGround = Shader.GetGlobalColor(GroundTintId);
            _keptDark = Shader.GetGlobalFloat(DarkId);
            Shader.SetGlobalColor(FogColorId, _fog);
            Shader.SetGlobalVector(FogRangeId, _fogRange);
            Shader.SetGlobalColor(SkyTintId, _skyTint);
            Shader.SetGlobalColor(GroundTintId, _groundTint);
            Shader.SetGlobalFloat(DarkId, 0f);
        }

        private void AfterRender(Camera cam)
        {
            if (cam != _camera) return;
            Shader.SetGlobalColor(FogColorId, _keptFog);
            Shader.SetGlobalVector(FogRangeId, _keptRange);
            Shader.SetGlobalColor(SkyTintId, _keptSky);
            Shader.SetGlobalColor(GroundTintId, _keptGround);
            Shader.SetGlobalFloat(DarkId, _keptDark);
        }

        private void OnDestroy()
        {
            Camera.onPreCull -= BeforeRender;
            Camera.onPostRender -= AfterRender;
            if (_camera != null) _camera.targetTexture = null;
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
            }
        }
    }
}
