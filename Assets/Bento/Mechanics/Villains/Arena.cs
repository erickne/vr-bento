using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    public enum ArenaState { Waiting, Fighting, Won }

    /// <summary>
    /// "arena": anel murado para a luta com o chefão. A criança entra pelo portão (virado para a frente da peça),
    /// o portão fecha, o chefão aparece do outro lado e a vida dele fica grande no alto do anel. Dentro há um ponto
    /// seguro de volta, pilares para se esconder, molas e um coração. Vencido o chefão, o portão abre, sai festa e o
    /// sinal "signal:&lt;signal&gt;" (padrão "boss"). Sem corações ou saindo do anel, tudo volta ao começo.
    /// Na luta o lugar fica dramático (cartão 82): em volta escurece (clima de luta do MoodDirector, em um segundo),
    /// a roda de braseiros acende e uma luz clara segue o chefão; vencido, a luz volta com festa de fogo colorido.
    /// Argumentos: style=stone|log|crystal|ice|room (room: sala redonda de papel de parede até o teto, com carpete); fires=0 tira os braseiros; barscale encolhe a vida grande; radius; boss (nome registrado); theme; hp; signal; pillars; springs; heart;
    /// bar=altura em metros da vida grande (padrão 6,5; mais baixo em lugar com teto).
    /// </summary>
    public sealed class Arena : MechanicBehaviour
    {
        public const float DefaultRadiusM = 9f;
        public const float WallHeightM = 3.2f;     // mais alto que o pulo duplo
        public const float WallThickM = 0.7f;
        public const float SegmentM = 1.6f;
        public const float GateHalfDeg = 13f;
        public const float CloseInsideM = 2f;      // fecha quando a criança está tanto para dentro da borda
        public const float LeaveOutsideM = 1.5f;   // conta como saiu se passa tanto da borda
        public const float SafeFromWallM = 2.5f;   // ponto seguro: perto do portão, do lado de dentro
        public const float BarHeightM = 6.5f;
        public const float BarPipM = 0.6f;
        public const float BarGapM = 0.8f;
        public const float GateRiseS = 0.6f;
        /// <summary>Quanto o portão fica enterrado, em metros, antes de subir (esconde a ponta dele no chão).</summary>
        public const float GateSinkM = 0.2f;
        public const float PartyS = 3f;
        public const int PartyBits = 36;
        public const float SightFactor = 2.5f;     // o chefão enxerga o anel inteiro
        // Chão e tempo da arena (cartão 66), só com floor=, wind= e dark=; sem eles, nada muda.
        public const float IceGrip = 0.15f;        // floor=ice: aderência do gelo
        public static readonly float[] LavaSafeByPhase = { 0.85f, 0.7f, 0.55f };   // floor=lava: chão firme por fase
        public const float LavaSinkMps = 1.2f;     // quão rápido o chão afunda na troca de fase
        public const float LavaAboveM = 0.4f;      // pés abaixo disto (acima do chão da arena) estão na lava
        public const float WindEveryS = 5f;        // wind=1: uma rajada de lado de tempos em tempos
        public const float WindS = 2f;
        public const float WindMps = 2.8f;
        public const float WindPushEveryS = 0.3f;
        // style=room (cartão 104): a arena é uma sala redonda de papel de parede, do chão ao teto, com carpete.
        public const float RoomSkirtM = 0.28f;     // m de altura do rodapé
        public const float RoomWallGlow = 0.14f;   // quanto da cor da parede brilha sozinha (0 a 1)
        public const float RoomSkirtOutM = 0.08f;  // m que o rodapé sai da parede
        public static readonly Color RoomCarpet = new Color(0.58f, 0.50f, 0.33f);
        public const int DarkLamps = 8;            // dark=1: cogumelos que brilham na beira
        // Onde o chefão nasce (cartão 88): frações do raio, do fundo para o meio, e giros a partir do fundo.
        private static readonly float[] BossRadii = { 0.45f, 0.3f, 0.6f, 0.15f };
        private static readonly float[] BossTurnsDeg = { 0f, 25f, -25f, 50f, -50f, 75f, -75f };
        public const float BossClearM = 1f;        // raio livre em volta do meio do chefão (pilar não pode estar ali)
        public const float BossFloorSlackM = 0.5f; // chão até tanto acima ou abaixo do da arena ainda é o chão da arena
        // Área de trabalho dos raios (não é estado de jogo).
        private static readonly RaycastHit[] SpotHits = new RaycastHit[16];
        private static readonly Collider[] SpotOverlaps = new Collider[16];

        private float _radius;
        private string _bossName;
        private BossIntro _intro;
        private string _bossArgs;
        private string _signal;
        private Color _wallColor;
        private float _wallH = WallHeightM;
        private bool _room;
        private Transform _gate;
        private float _gateT;
        private Transform _bar;
        private int _sentLeft = -1, _sentMax;
        private readonly List<Transform> _pips = new List<Transform>();
        private GameObject _boss;
        private Vector3 _oldRespawn;
        private int _barMax;
        private IDisposable _livesSub;
        private readonly List<(Transform t, Vector3 v)> _party = new List<(Transform, Vector3)>();
        private float _partyClock;
        private bool _resetPending;
        private bool _needLeave;      // depois de recomeçar, só arma de novo quando a criança sair do anel
        private string _floor = "";
        private bool _wind, _dark;
        private Transform _safeDisc;
        private float _safeR, _lavaGoal;
        private float _windClock, _gust, _windPush;
        private Vector3 _windDir = Vector3.right;
        private ArenaStage _stage;
        private MoodDirector _director;

        public ArenaState State { get; private set; } = ArenaState.Waiting;
        /// <summary>O chefão desta luta (null fora da luta).</summary>
        public GameObject Boss => _boss;
        /// <summary>Portão fechado?</summary>
        public bool GateClosed => _gate.gameObject.activeSelf;
        /// <summary>Ponto seguro dentro do anel.</summary>
        public Vector3 SafePoint => transform.position + transform.forward * (_radius - SafeFromWallM);
        /// <summary>Bolinhas cheias na barra grande de vida do chefão.</summary>
        public int BarFull { get; private set; }
        /// <summary>A barra grande está à mostra?</summary>
        public bool BarShown => _bar.gameObject.activeSelf;
        public float Radius => _radius;
        /// <summary>floor=lava: raio do chão firme agora (fora dele é lava).</summary>
        public float SafeRadius => _safeR;
        /// <summary>wind=1: uma rajada está soprando.</summary>
        public bool Gusting => _gust > 0f;
        public string Floor => _floor;
        /// <summary>A roda de braseiros e a luz do chefão.</summary>
        public ArenaStage Stage => _stage;
        /// <summary>O maestro do clima do nível (escurece na luta).</summary>
        public MoodDirector Director => _director;

        public override bool Answers(string goal) => State != ArenaState.Won && GoalKey.Matches(goal, "signal:" + _signal);

        protected override void OnInit(Params args)
        {
            _radius = Mathf.Max(4f, args.GetFloat("radius", DefaultRadiusM));
            _bossName = args.GetString("boss", "boss");
            _signal = args.GetString("signal", "boss");
            var extra = "sight=" + (_radius * SightFactor).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (args.Has("theme")) extra += ";theme=" + args.GetString("theme");
            if (args.Has("hp")) extra += ";hp=" + args.GetInt("hp", 6);
            _floor = args.GetString("floor", "").ToLowerInvariant();
            _wind = args.GetBool("wind", false);
            _dark = args.GetBool("dark", false);
            if (_dark) extra += ";dark=1";
            _bossArgs = extra;
            var style = args.GetString("style", "stone").ToLowerInvariant();
            _room = style == "room";
            if (_room) _wallH = OcultaKit.CeilingM;
            _wallColor = WallColor(style);
            BuildWall(style);
            BuildGate();
            BuildPillars(args.GetInt("pillars", 3), style);
            BuildHelpers(args.GetInt("springs", 0), args.GetBool("heart", true));
            BuildBar();
            _bar.localPosition = Vector3.up * args.GetFloat("bar", BarHeightM);
            _bar.localScale = Vector3.one * args.GetFloat("barscale", 1f);
            BuildFloor();
            if (_dark) BuildLamps();
            _stage = new ArenaStage(transform, _radius, _wallColor, args.GetBool("fires", true));
            var root = Game.LevelRoot != null ? Game.LevelRoot : transform.root;
            _director = MoodDirector.For(Game, root.gameObject);
            _windClock = WindEveryS;
            _livesSub = Game.Events.Subscribe<OutOfLives>(_ => _resetPending = true);
        }

        private void OnDestroy()
        {
            _livesSub?.Dispose();
            if (State == ArenaState.Fighting) Game?.Audio.Battle(false);
            if (_director != null) _director.SetDrama(this, false);
        }

        private static Color WallColor(string style) => style switch
        {
            "log" => new Color(0.55f, 0.35f, 0.18f),
            "crystal" => new Color(0.65f, 0.45f, 0.95f),
            "ice" => new Color(0.75f, 0.9f, 1f),
            "room" => OcultaKit.Wall,
            _ => new Color(0.6f, 0.6f, 0.64f)
        };

        private static void Lit(Transform part, Color color)
        {
            if (!ToyLook.Off) part.GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(color * RoomWallGlow, ToyLook.Finish.Emissive);
        }

        // Peça com colisor (os muros seguram a criança e o chefão).
        private Transform Solid(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Color color, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = "ArenaWall";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Art.Paint(color);
            return go.transform;
        }

        private void BuildWall(string style)
        {
            var count = Mathf.CeilToInt(2f * Mathf.PI * _radius / SegmentM);
            for (var i = 0; i < count; i++)
            {
                var deg = i * 360f / count;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, 0f)) < GateHalfDeg) continue;
                var a = deg * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * _radius, 0f, Mathf.Cos(a) * _radius);
                var shade = Color.Lerp(_wallColor, Color.white, (i % 2) * 0.12f);
                // Cartão 114: os muros vizinhos se cruzam (1,05x) com o mesmo topo; cada um sobe 0, 1,2 ou 2,4 cm a mais.
                var stagger = (i % 3) * 0.012f;
                switch (style)
                {
                    case "room":
                        // Parede lisa até o teto, com rodapé: a mesma das salas amarelas, só que em roda.
                        // Brilha um pouquinho sozinha: no escuro da luta o amarelo continua amarelo.
                        Lit(Solid(PrimitiveType.Cube, transform, at + Vector3.up * (_wallH + stagger) * 0.5f,
                            new Vector3(SegmentM * 1.05f, _wallH + stagger, WallThickM), _wallColor, deg), _wallColor);
                        Lit(Solid(PrimitiveType.Cube, transform, at + Vector3.up * RoomSkirtM * 0.5f,
                            new Vector3(SegmentM * 1.05f, RoomSkirtM, WallThickM + RoomSkirtOutM * 2f), OcultaKit.Skirting, deg), OcultaKit.Skirting);
                        break;
                    case "log":
                        Solid(PrimitiveType.Cylinder, transform, at + Vector3.up * WallHeightM * 0.5f,
                            new Vector3(SegmentM * 0.75f, WallHeightM * 0.5f, SegmentM * 0.75f), shade);
                        Art.Cone(transform, at + Vector3.up * (WallHeightM + 0.25f), new Vector3(0.8f, 0.5f, 0.8f), Color.Lerp(shade, Color.black, 0.2f));
                        break;
                    case "crystal":
                        Solid(PrimitiveType.Cube, transform, at + Vector3.up * WallHeightM * 0.55f,
                            new Vector3(SegmentM * 1.05f, WallHeightM * (1f + (i % 3) * 0.12f), WallThickM), shade, deg);
                        break;
                    default:
                        Solid(PrimitiveType.Cube, transform, at + Vector3.up * (WallHeightM + stagger) * 0.5f,
                            new Vector3(SegmentM * 1.05f, WallHeightM + stagger, WallThickM), shade, deg);
                        if (i % 2 == 0)
                            Solid(PrimitiveType.Cube, transform, at + Vector3.up * (WallHeightM + 0.25f),
                                new Vector3(SegmentM * 0.5f, 0.5f, WallThickM), shade, deg);
                        break;
                }
            }
            if (_room) return;   // sala fechada não tem torre nem bandeira
            // Duas torres marcando o portão, com bandeirinhas: dá para achar a entrada de longe.
            foreach (var s in new[] { -1f, 1f })
            {
                var a = s * (GateHalfDeg + 2f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * _radius, 0f, Mathf.Cos(a) * _radius);
                Solid(PrimitiveType.Cylinder, transform, at + Vector3.up * (WallHeightM * 0.6f), new Vector3(1.1f, WallHeightM * 0.6f, 1.1f), _wallColor);
                Art.Part(PrimitiveType.Cylinder, transform, at + Vector3.up * (WallHeightM * 1.2f + 0.8f), new Vector3(0.06f, 0.8f, 0.06f), Color.white);
                Art.Part(PrimitiveType.Cube, transform, at + new Vector3(0.35f, WallHeightM * 1.2f + 1.35f, 0f), new Vector3(0.7f, 0.45f, 0.05f), new Color(1f, 0.3f, 0.3f));
            }
        }

        private void BuildGate()
        {
            var width = 2f * _radius * Mathf.Sin(GateHalfDeg * Mathf.Deg2Rad) + 0.6f;
            _gate = Solid(PrimitiveType.Cube, transform, new Vector3(0f, _wallH * 0.5f, _radius),
                new Vector3(width, _wallH, WallThickM * 0.8f), _room ? OcultaKit.Wood : Color.Lerp(_wallColor, new Color(0.9f, 0.6f, 0.2f), 0.5f));
            _gate.name = "ArenaGate";
            _gate.gameObject.SetActive(false);
        }

        private void BuildPillars(int count, string style)
        {
            for (var i = 0; i < count; i++)
            {
                var a = (i + 0.5f) * Mathf.PI * 2f / Mathf.Max(1, count) + Mathf.PI * 0.25f;
                var at = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (_radius * 0.5f);
                var type = style == "log" ? PrimitiveType.Cylinder : PrimitiveType.Cube;
                var p = Solid(type, transform, at + Vector3.up * 1.2f, new Vector3(1.1f, type == PrimitiveType.Cylinder ? 1.2f : 2.4f, 1.1f), _wallColor);
                p.name = "ArenaPillar";
            }
        }

        private void BuildHelpers(int springs, bool heart)
        {
            for (var i = 0; i < springs && Game.Mechanics.Has("spring"); i++)
            {
                var a = (i + 0.25f) * Mathf.PI * 2f / springs + Mathf.PI;
                Place("spring", new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (_radius * 0.72f), "");
            }
            if (heart && Game.Mechanics.Has("heart")) Place("heart", new Vector3(0f, 0.6f, -_radius * 0.75f), "");
        }

        private GameObject Place(string name, Vector3 local, string args, float yaw = 0f) =>
            Game.Mechanics.Spawn(name, new SpawnContext
            {
                Game = Game, Parent = transform.parent, Position = transform.TransformPoint(local),
                Yaw = transform.eulerAngles.y + yaw, Args = new Params(args)
            });

        private void BuildBar()
        {
            _bar = new GameObject("BossHealth").transform;
            _bar.SetParent(transform, false);
            _bar.localPosition = Vector3.up * BarHeightM;
            Art.Part(PrimitiveType.Sphere, _bar, Vector3.up * 0.9f, new Vector3(0.9f, 0.5f, 0.2f), new Color(1f, 0.82f, 0.15f));   // coroa: é do chefão
            _bar.gameObject.SetActive(false);
        }

        private void RebuildPips(int max)
        {
            foreach (var p in _pips) if (p != null) Destroy(p.gameObject);
            _pips.Clear();
            _barMax = max;
            var start = -(max - 1) * BarGapM * 0.5f;
            for (var i = 0; i < max; i++)
                _pips.Add(Art.Part(PrimitiveType.Sphere, _bar, new Vector3(start + i * BarGapM, 0f, 0f), Vector3.one * BarPipM, new Color(1f, 0.25f, 0.35f)).transform);
        }

        // ---------- Quadro a quadro ----------

        private void Update()
        {
            if (Player == null) return;
            var dt = Time.deltaTime;
            AnimateGate(dt);
            UpdateParty(dt);
            _stage.Tick(dt, State == ArenaState.Fighting ? _boss : null, Game.Audio);
            var d = VillainMotion.Planar(Player.Body.position - transform.position).magnitude;
            switch (State)
            {
                case ArenaState.Waiting:
                    if (_needLeave && d > _radius) _needLeave = false;
                    if (!_needLeave && d < _radius - CloseInsideM) Begin();
                    break;
                case ArenaState.Fighting:
                    if (_resetPending || d > _radius + LeaveOutsideM) { ResetFight(); break; }
                    UpdateBar();
                    UpdateFloor(dt, d);
                    UpdateWind(dt, d);
                    if (_boss == null) Win();
                    break;
            }
            _resetPending = false;
        }

        // ---------- Chão e tempo (cartão 66) ----------

        private void BuildFloor()
        {
            if (_room)
                Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.02f, 0f), new Vector3(_radius * 2f, 0.01f, _radius * 2f), RoomCarpet);
            if (_floor == "ice")
                Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.02f, 0f), new Vector3(_radius * 2f, 0.01f, _radius * 2f), new Color(0.75f, 0.92f, 1f));
            if (_floor != "lava") return;
            var lava = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.02f, 0f), new Vector3(_radius * 2f, 0.01f, _radius * 2f), new Color(1f, 0.4f, 0.08f));
            // Lava brilha sozinha: no escuro da luta o perigo continua bem à vista.
            if (!ToyLook.Off) lava.GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(new Color(1f, 0.4f, 0.08f), ToyLook.Finish.Emissive);
            _safeDisc = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.04f, 0f), Vector3.one, new Color(0.6f, 0.57f, 0.52f)).transform;
            SetSafe(_radius * LavaSafeByPhase[0]);
            _lavaGoal = _safeR;
        }

        private void SetSafe(float r)
        {
            _safeR = r;
            if (_safeDisc != null) _safeDisc.localScale = new Vector3(r * 2f, 0.01f, r * 2f);
        }

        private void BuildLamps()
        {
            for (var i = 0; i < DarkLamps; i++)
            {
                var a = (i + 0.5f) * Mathf.PI * 2f / DarkLamps;
                var at = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (_radius - 1.2f);
                Art.Part(PrimitiveType.Cylinder, transform, at + Vector3.up * 0.25f, new Vector3(0.12f, 0.25f, 0.12f), new Color(0.9f, 0.9f, 0.8f));
                Art.Part(PrimitiveType.Sphere, transform, at + Vector3.up * 0.6f, new Vector3(0.5f, 0.3f, 0.5f), new Color(0.5f, 1f, 0.9f));
            }
        }

        private void UpdateFloor(float dt, float d)
        {
            if (_floor == "ice" && d < _radius) Player.RequestTerrain(1f, 1f, IceGrip);
            if (_floor != "lava") return;
            var phase = _boss != null && _boss.GetComponent<Boss>() is Boss b ? b.Phase : 1;
            var goal = _radius * LavaSafeByPhase[Mathf.Clamp(phase - 1, 0, LavaSafeByPhase.Length - 1)];
            if (goal < _lavaGoal - 0.01f) Game.Audio.Play(Cue.Rumble, transform.position, 0.8f);   // o chão vai afundar
            _lavaGoal = goal;
            SetSafe(Mathf.MoveTowards(_safeR, goal, LavaSinkMps * dt));
            Player.RespawnPoint = transform.position + transform.forward * Mathf.Min(_radius - SafeFromWallM, _safeR - 1.5f);
            var feet = Player.Body.position;
            if (Player.Frozen || d <= _safeR || d >= _radius || feet.y > transform.position.y + LavaAboveM) return;
            Game.Events.Publish(new PlayerCaught { By = "lava", Position = feet });
            Player.Respawn();
            Game.Audio.Play(Cue.Respawn, transform.position);
        }

        private void UpdateWind(float dt, float d)
        {
            if (!_wind) return;
            if (_gust > 0f)
            {
                _gust -= dt;
                if ((_windPush -= dt) > 0f || d > _radius || Player.Frozen) return;
                _windPush = WindPushEveryS;
                var v = Player.Velocity;
                Player.Launch(new Vector3(_windDir.x * WindMps, Mathf.Max(v.y, 0.4f), _windDir.z * WindMps));
                return;
            }
            if ((_windClock -= dt) > 0f) return;
            _windClock = WindEveryS;
            _gust = WindS;
            _windDir = Quaternion.Euler(0f, 137f, 0f) * _windDir;
            Game.Audio.Play(Cue.VillainBlow, transform.position);
        }

        private void AnimateGate(float dt)
        {
            var closed = State == ArenaState.Fighting;
            _gateT = Mathf.MoveTowards(_gateT, closed ? 1f : 0f, dt / GateRiseS);
            _gate.gameObject.SetActive(_gateT > 0f);
            // Cartão 114: o topo do portão sobe de baixo da terra (e não de y=0): com o chão em relevo, a lasca de 3 cm
            // que sobrava na abertura enquanto a cena do chefe segura o tempo brigava com o terreno (cinza e verde piscando).
            var top = Mathf.Lerp(-GateSinkM, _wallH, _gateT);
            _gate.localPosition = new Vector3(0f, top - _wallH * 0.5f, _radius);
        }

        private void Begin()
        {
            State = ArenaState.Fighting;
            _gateT = Mathf.Max(_gateT, 0.01f);
            AnimateGate(0f);
            _oldRespawn = Player.RespawnPoint;
            Player.RespawnPoint = SafePoint;
            _boss = Place(_bossName, BossSpot(), _bossArgs, 0f);
            var max = BossHits(out var _);
            RebuildPips(Mathf.Max(1, max));
            _sentLeft = -1;
            _director.SetDrama(this, true);
            // Cartão 113: a entrada do chefão (cena, música no pouso, espera do aperto). Sem ela, a luta começa na hora, como antes.
            _intro = BossIntro.Play(Game, transform, name, _boss, _bossName, transform.position, _radius, StartMusic, ShowBar);
            if (_intro != null) return;
            Game.Audio.Play(Cue.VillainCharge, transform.position, 1f);
            Game.Audio.Play(Cue.ArenaStart, null, 0.8f);
            StartMusic();
            ShowBar();
        }

        // A música de luta (a família do tema) e as fogueiras: na hora da luta, ou no pouso do chefão.
        private void StartMusic()
        {
            Game.Audio.Battle(true, BossIntro.TrackFor(_bossName));
            _stage.Kindle();
        }

        // A vida do chefão aparece quando a luta começa de verdade.
        private void ShowBar()
        {
            var max = Mathf.Max(1, BossHits(out var _));
            _bar.gameObject.SetActive(true);
            _sentLeft = -1;
            Announce(max, max, true);
        }

        // Onde o chefão nasce (cartão 88): no chão da própria arena, longe dos pilares. Tenta o lugar de sempre (no fundo,
        // de frente para o portão) e, se ali tem pilar ou não tem o chão da arena, gira em volta e chega mais para o meio.
        // O raio desce de cima do muro: o primeiro chão que acha tem que ser o da arena (não o topo de um pilar).
        private Vector3 BossSpot()
        {
            Physics.SyncTransforms();
            foreach (var k in BossRadii)
                for (var i = 0; i < BossTurnsDeg.Length; i++)
                {
                    var a = (180f + BossTurnsDeg[i]) * Mathf.Deg2Rad;
                    var local = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (_radius * k);
                    if (OnArenaFloor(transform.TransformPoint(local), out var y))
                        return new Vector3(local.x, y - transform.position.y, local.z);
                }
            return Vector3.zero;   // nada livre: o meio da arena
        }

        private bool OnArenaFloor(Vector3 at, out float y)
        {
            var floor = transform.position.y;
            y = floor;
            var top = floor + WallHeightM + 1f;
            var count = Physics.RaycastNonAlloc(new Vector3(at.x, top, at.z), Vector3.down, SpotHits, top - floor + BossFloorSlackM,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = SpotHits[i];
                if (hit.distance >= best || IsPlayer(hit.collider)) continue;
                best = hit.distance;
                y = hit.point.y;
            }
            if (best == float.MaxValue || Mathf.Abs(y - floor) > BossFloorSlackM) return false;
            var feet = new Vector3(at.x, y, at.z);
            var n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (0.3f + BossClearM), feet + Vector3.up * (WallHeightM - BossClearM), BossClearM,
                SpotOverlaps, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++)
                if (!IsPlayer(SpotOverlaps[i])) return false;
            return true;
        }

        private bool IsPlayer(Collider c) => Player != null && c.transform.IsChildOf(Player.Body);

        private int BossHits(out int left)
        {
            left = 0;
            if (_boss == null) return 0;
            var b = _boss.GetComponent<Baddie>();
            if (b != null) { left = b.HitsLeft; return b.HitsMax; }
            var v = _boss.GetComponent<Villain>();
            if (v != null) { left = v.HitsLeft; return Mathf.Max(_barMax, v.HitsLeft); }
            return 0;
        }

        // Avisa o HUD da vida do chefão (a barra grande de cima).
        private void Announce(int left, int max, bool visible)
        {
            _sentLeft = left;
            Game.Events.Publish(new BossHealthChanged { Id = name, Current = left, Max = max, Visible = visible });
        }

        private void UpdateBar()
        {
            BossHits(out var left);
            if (_boss == null) left = 0;
            BarFull = left;
            if (left != _sentLeft) Announce(left, _barMax, true);
            for (var i = 0; i < _pips.Count; i++)
                _pips[i].localScale = Vector3.one * (BarPipM * (i < left ? 1f : 0.45f));
            if (Game.Camera != null && Game.Camera.PlanarForward.sqrMagnitude > 0.0001f)
                _bar.rotation = Quaternion.LookRotation(Game.Camera.PlanarForward, Vector3.up);
        }

        private void Win()
        {
            State = ArenaState.Won;
            BarFull = 0;
            _bar.gameObject.SetActive(false);
            Announce(0, _barMax, false);
            Game.Audio.Play(Cue.MissionDone, transform.position, 1f);
            Game.Events.Publish(new Signal { Name = _signal });
            StartParty();
            Game.Audio.Battle(false);
            _director.SetDrama(this, false);
            _stage.Party();
        }

        /// <summary>Volta tudo ao começo (sem corações ou saiu do anel): chefão novo na próxima entrada.</summary>
        public void ResetFight()
        {
            if (State != ArenaState.Fighting) return;
            State = ArenaState.Waiting;
            _needLeave = true;
            if (_intro != null) Destroy(_intro.gameObject);   // a entrada, se ainda estiver, acaba junto (o OnDestroy dela solta o congelamento)
            _intro = null;
            if (_boss != null) Destroy(_boss);
            _boss = null;
            _bar.gameObject.SetActive(false);
            Announce(0, _barMax, false);
            Player.RespawnPoint = _oldRespawn;
            Game.Audio.Battle(false);
            _director.SetDrama(this, false);
            _stage.Douse();
            if (_floor == "lava") { SetSafe(_radius * LavaSafeByPhase[0]); _lavaGoal = _safeR; }
            _gust = 0f;
            _windClock = WindEveryS;
        }

        private void StartParty()
        {
            var colors = new[] { new Color(1f, 0.3f, 0.3f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.8f, 1f), new Color(0.4f, 0.9f, 0.3f), new Color(0.9f, 0.4f, 0.9f) };
            for (var i = 0; i < PartyBits; i++)
            {
                var bit = Art.Part(PrimitiveType.Cube, transform, Vector3.up * 2f, Vector3.one * 0.25f, colors[i % colors.Length]).transform;
                var a = i * Mathf.PI * 2f / PartyBits;
                _party.Add((bit, new Vector3(Mathf.Sin(a) * 4f, 9f + (i % 4), Mathf.Cos(a) * 4f)));
            }
            _partyClock = PartyS;
        }

        private void UpdateParty(float dt)
        {
            if (_party.Count == 0) return;
            _partyClock -= dt;
            for (var i = 0; i < _party.Count; i++)
            {
                var (t, v) = _party[i];
                v += Vector3.down * 9f * dt;
                t.localPosition += v * dt;
                t.Rotate(200f * dt, 300f * dt, 0f);
                _party[i] = (t, v);
            }
            if (_partyClock > 0f) return;
            foreach (var (t, _) in _party) Destroy(t.gameObject);
            _party.Clear();
        }
    }
}
