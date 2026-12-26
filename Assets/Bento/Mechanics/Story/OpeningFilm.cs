using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// A abertura da jornada em 3D, dentro da primeira fase: a nave do Bipe voa no espaço, a mão de fumaça a agarra,
    /// as engrenagens caem num planetinha de verdade (vulcão, neve, deserto, pântano, floresta), a nave tomba na
    /// clareira, o herói chega e o Bipe mostra o caminho. A voz do Bipe conta cada tomada. Pula só com um aperto novo
    /// do A ou um toque no botão do canto, depois de 2 s.
    /// </summary>
    [DefaultExecutionOrder(1001)]
    public sealed class OpeningFilm : MonoBehaviour
    {
        // ---------- tempo ----------
        /// <summary>Segundos antes de poder pular.</summary>
        public const float SkipAfterSeconds = 2f;
        // A fala entra este tanto depois do corte (na queda, só quando o Bipe já saiu tonto da nave).
        // Na tomada 5 o herói fala quando chega (fim da caminhada).
        private static readonly float[] VoiceLeadS = { 0.35f, 0.35f, 0.35f, 2.4f, 2.2f, 0.35f };
        private const float VoiceTailS = 0.6f;             // respiro depois da fala antes do próximo corte
        private static readonly float[] MinShotS = { 5.6f, 5.6f, 5.6f, 6.0f, 6.6f, 6.0f };
        private const float ReturnS = 1.2f;                // mistura de volta para a câmera do jogo
        private const float OverrunS = 5f;                 // passou disto do planejado: encerra sozinho
        private const float StuckS = 15f;                  // a tela nunca ficou pronta: desiste depois disto
        private const float BarsInS = 0.5f;

        // ---------- lugares (m) ----------
        private const float SpaceUpM = 420f;               // o espaço fica bem acima da fase (fora do plano de corte dela)
        private const float PlanetDownM = 150f;            // o planetinha fica abaixo do espaço
        private const float PlanetR = 9f;                  // raio do planetinha (a sombra do sol alcança 32 m da câmera)
        private const float PlanetCamM = 21f;              // distância da câmera ao planetinha
        private const float CruiseSpeed = 4.5f;            // m/s da nave no espaço
        private const float StarShellM = 80f;              // as estrelas ficam nesta distância da câmera (corte em 120 m)
        private const int StarTotal = 170;
        private const float FovDeg = 48f;
        private const float CamPadM = 0.5f;                // a câmera fica este tanto antes de uma parede
        private const float CamRadiusM = 0.7f;             // folga da lente contra o cenário (m)
        private const float ShipCenterM = 2.25f;           // meio da nave (altura 4,5 m)
        private const float HandSizeM = 11f;                // mão de fumaça: da palma à ponta do dedo do meio
        private const float CloseBipeM = 1.9f;             // close do Bipe: o rosto enche um terço da tela
        private const float CloseHeroM = 1.7f;             // close do herói
        private const float BipeFaceUpM = 0.3f;            // do pivô do Bipe ao rosto

        // ---------- ritmo de efeitos ----------
        private const float FlameEveryS = 0.05f;
        private const float SparkEveryS = 0.2f;
        private const float SmokeEveryS = 0.09f;
        private const float HandSmokeEveryS = 0.12f;
        private const float AlarmHz = 3f;
        private const float AlarmIntensity = 5f;
        private const float ShakeM = 0.18f;
        private const float GrabAtS = 1.3f, LetGoAtS = 3.9f;   // tomada 2
        private const float ImpactAtS = 1.1f;              // tomada 4: a nave bate de ponta no chão
        private const float WobbleEndS = 1.7f;             // fica torta, balançando, e começa a tombar
        private const float TipOverS = 2.4f;               // tomba de lado e bate (a pose é a mesma da nave parada na fase)
        private const float BipeOutAtS = 2.7f;             // o Bipe só sai depois que ela assentou
        private const float BipeCloseAtS = 3.0f;           // tomada 4: corta para o close do Bipe tonto
        private const float CrashLeanDeg = 20f;            // quanto a nave fica torta em pé, de ponta
        private const float NoseBuryM = 0.35f;             // a ponta afunda no chão ao bater
        private const float CrashSpinTurns = 2f;           // voltas dela ao cair
        private const float WalkS = 2.2f;                  // tomada 5: o herói chega
        private const float HeroCloseEndS = 3.7f;          // tomada 5: close do herói até aqui, depois o Bipe pede ajuda
        private const float FrontEndS = 2.6f;              // tomada 6: os dois de frente (no mínimo; o diálogo estica), depois a câmera sobe
        private const float PathRiseS = 2.6f;              // tomada 6: a câmera sobe depois do diálogo
        private const float GlintEveryS = 0.55f;
        private const float TwinkleHz = 1.3f;

        private static readonly Color Orange = new Color(1f, 0.55f, 0.12f);
        private static readonly Color Yellow = new Color(1f, 0.9f, 0.35f);
        private static readonly Color SmokeGrey = new Color(0.32f, 0.3f, 0.34f);
        private static readonly Color HandSmoke = new Color(0.16f, 0.1f, 0.18f);
        private static readonly Color Dirt = new Color(0.55f, 0.42f, 0.28f);
        private static readonly Color GearColor = new Color(1f, 0.55f, 0.1f);
        private static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
        private static readonly Color SpaceColor = new Color(0.03f, 0.025f, 0.11f);   // fundo do espaço (a câmera limpa com ele)
        private static readonly Color Ocean = new Color(0.18f, 0.55f, 0.95f);
        private static readonly Color Grass = new Color(0.36f, 0.75f, 0.3f);
        private static readonly Color Sand = new Color(0.96f, 0.82f, 0.5f);
        private static readonly Color Snow = new Color(0.95f, 0.97f, 1f);
        private static readonly Color Rock = new Color(0.55f, 0.56f, 0.62f);
        private static readonly Color Ash = new Color(0.4f, 0.28f, 0.24f);
        private static readonly Color Swamp = new Color(0.32f, 0.48f, 0.26f);
        private static readonly Color Pond = new Color(0.25f, 0.62f, 0.6f);
        private static readonly Color TreeTint = new Color(0.22f, 0.62f, 0.22f, 0.75f);   // a luz azul do mar deixava as árvores turquesa
        private static readonly Vector4 NoFog = new Vector4(100000f, 200000f, 0f, 0f);
        private static readonly int FogRangeId = Shader.PropertyToID("_VrFogRange");

        private GameContext _game;
        private Bipe _bipe;
        private AudioSource _voice;
        private readonly IntroClock _clock = new IntroClock();
        private Action _done;
        private NarrationLine[] _lines = Array.Empty<NarrationLine>();
        private FilmVoice _talk;
        private float[] _starts = Array.Empty<float>();
        private float _duration;
        private int _shot = -1;
        private bool _returning;
        private float _returnT;
        private bool _wasDown;
        private float _savedFov;
        private Pose _pose, _last;
        private Vector3 _subject;
        private float _shakeLeft;
        private bool _heroHidden;

        // cenário e atores
        private Transform _root;
        private Rocket _rocket;
        private Transform _ship;
        private Vector3 _rocketPos, _shipLocalPos;
        private Quaternion _rocketRot, _shipLocalRot;
        private Vector3 _restCenter, _port;
        private Vector3 _spawn, _toSpawn, _side, _gear, _toGear, _meet, _bipeSpot, _dizzySpot;
        private float _heroYaw;
        private Vector3 _spaceO, _planetC;
        private Transform _flame, _grabPoint, _dizzy;
        private Light _alarm, _handRim, _handRed;
        private SmokeHand _hand;
        private SkyDome _levelDome;
        private CameraClearFlags _savedClear;
        private Color _savedBack;
        private bool _clearKept;
        private Vector3 _crashDir, _meetDir, _closeDir;
        private Vector4 _keptFog;
        private bool _fogKept;
        private CutsceneFrame _frame;
        private CutsceneLights _lights;
        private readonly List<CutsceneEmote> _emotes = new List<CutsceneEmote>();
        private readonly List<Tie> _ties = new List<Tie>();
        private readonly List<Transform> _flyGears = new List<Transform>();
        private readonly List<Vector3> _gearFrom = new List<Vector3>(), _gearTo = new List<Vector3>();
        private readonly List<Vector3> _gearUp = new List<Vector3>();
        private Vector3 _fallFrom, _fallVel, _forestTop, _forestUp;
        // Tomada 4: a nave gira em volta da ponta, que fica no chão; a pose final é a da fase (guardada no Setup).
        private Vector3 _restShipPos, _noseLocal, _tipRest, _tipStart, _pivotA, _tipDir, _noseWorld;
        private Quaternion _restShipRot, _qA;
        private float _fxT, _sparkT, _smokeT, _glintT, _handSmokeT;
        private readonly HashSet<string> _fired = new HashSet<string>();
        private CutsceneSkipButton _skip;
        private Light _glintLamp;
        private GameObject _planet;
        private Transform _beacon, _beaconGear;
        private const float BeaconHeightM = 7f, BeaconWidthM = 0.22f;
        private Transform _starRoot;
        private ParticleSystem _stars;
        private ParticleSystem.Particle[] _starP;
        private float[] _starSize, _starPhase;

        // Balão de ícone preso ao lado de um ator (nunca em cima do rosto).
        private struct Tie
        {
            public Transform Anchor, Who;
            public float Up, Side;
        }

        /// <summary>A abertura está passando (inclui a volta para a câmera do jogo).</summary>
        public bool Playing { get; private set; }
        /// <summary>Algum personagem está falando agora: a música abaixa.</summary>
        public bool Talking => Playing && _talk != null && _talk.Talking;
        /// <summary>É o Bipe quem fala agora (a antena dele pisca).</summary>
        public bool BipeTalking => Playing && _talk != null && _talk.BipeTalking;
        /// <summary>Quem fala agora (Narration.Bipe, Narration.Hero...), ou null.</summary>
        public string Speaker => Playing ? _talk?.Speaker : null;
        /// <summary>O áudio da fala de agora (nome do clip), ou null (para quem monta o vídeo do filme).</summary>
        public string SpeakingClip => Playing ? _talk?.Current?.Line?.clip : null;
        /// <summary>Segundos de filme já vistos.</summary>
        public float Elapsed => _clock.Time;
        /// <summary>Tamanho do filme em segundos (sem a volta).</summary>
        public float Duration => _duration;
        /// <summary>Tomada atual (0 a 5), -1 parada.</summary>
        public int Shot => _shot;
        /// <summary>Quantas tomadas o filme tem.</summary>
        public int ShotCount => MinShotS.Length;
        /// <summary>Começo de cada tomada (s); o último é o fim.</summary>
        public IReadOnlyList<float> Starts => _starts;
        /// <summary>O filme foi pulado.</summary>
        public bool Skipped { get; private set; }
        /// <summary>O botão de pular está na tela.</summary>
        public bool SkipShown => _skip != null && _skip.Shown;
        /// <summary>Carrega o áudio de uma fala (o App passa o mesmo carregador das cenas).</summary>
        public Func<string, AudioClip> ClipLoader { get; set; }
        /// <summary>Volume da voz.</summary>
        public float Volume { get => _voice.volume; set => _voice.volume = Mathf.Clamp01(value); }

        /// <summary>Cria o diretor da abertura (parado).</summary>
        public static OpeningFilm Create(GameContext game, Transform parent, Bipe bipe)
        {
            var go = new GameObject("OpeningFilm");
            go.transform.SetParent(parent, false);
            var film = go.AddComponent<OpeningFilm>();
            film._game = game;
            film._bipe = bipe;
            film._voice = go.AddComponent<AudioSource>();
            film._voice.playOnAwake = false;
            film._voice.spatialBlend = 0f;
            film._talk = new FilmVoice(film._voice);
            return film;
        }

        /// <summary>Verdadeiro se a historinha tem falas de abertura (sem elas não há filme).</summary>
        public static bool Has(NarrationBook book) => book != null && book.opening != null && book.opening.Length > 0;

        /// <summary>Tamanho de cada tomada: o mínimo dela ou a fala (com a entrada e o respiro).</summary>
        public static float ShotSeconds(int shot, float voiceSeconds)
        {
            var i = Mathf.Clamp(shot, 0, MinShotS.Length - 1);
            return Mathf.Max(MinShotS[i], voiceSeconds + VoiceLeadS[i] + VoiceTailS);
        }

        /// <summary>Começa a abertura na fase já aberta; done roda quando a câmera voltou para o jogo.</summary>
        public bool Play(string story, NarrationLine[] lines, Action done)
        {
            if (Playing || _game?.Player?.Body == null || _game.LevelRoot == null) return false;
            _rocket = _game.LevelRoot.GetComponentInChildren<Rocket>();
            if (_rocket == null || _rocket.Ship == null) return false;
            _done = done;
            _lines = lines ?? Array.Empty<NarrationLine>();
            // Cada fala diz a tomada dela (shot); várias na mesma tomada viram um diálogo, cada uma pelo tamanho do áudio.
            _talk.Load(story, _lines, MinShotS.Length, ClipLoader);
            _starts = new float[MinShotS.Length + 1];
            for (var i = 0; i < MinShotS.Length; i++)
                _starts[i + 1] = _starts[i] + ShotSeconds(i, _talk.ShotSeconds(i) + (i == 5 ? PathRiseS : 0f));
            _duration = _starts[MinShotS.Length];
            Playing = true;
            _wall = 0f;
            _burstOne = _burstTwo = false;
            _frames = new FilmFrameLog(FramesFile);
            Skipped = false;
            _returning = false;
            _shot = -1;
            _wasDown = true;   // quem apertou para entrar não pula
            _fired.Clear();
            _clock.Restart();
            Setup();
            return true;
        }

        /// <summary>Pula o resto (só depois de SkipAfterSeconds); volta para o jogo.</summary>
        public void Skip()
        {
            if (!Playing || _returning || _clock.Time < SkipAfterSeconds) return;
            Skipped = true;
            BeginReturn();
        }

        /// <summary>Para tudo na hora, sem chamar done (o App saiu da fase).</summary>
        public void Stop()
        {
            if (!Playing) return;
            _done = null;
            Teardown();
            Finish();
        }

        /// <summary>Anda o filme seconds de uma vez (testes); passando do fim, devolve o jogo na hora.</summary>
        public void Advance(float seconds)
        {
            var left = seconds;
            while (left > 0f && Playing && !_returning)
            {
                var step = Mathf.Min(0.05f, left);
                _clock.Tick(step);
                Tick(step);
                left -= step;
            }
            if (Playing && _returning && left >= ReturnS) Finish();
        }

        // ---------- montagem ----------

        private void Setup()
        {
            var player = _game.Player;
            player.Frozen = true;
            _game.Pause.Hold(this);

            _root = new GameObject("OpeningSet").transform;
            _root.SetParent(_game.LevelRoot, false);

            _ship = _rocket.Ship;
            var rt = _rocket.transform;
            _rocketPos = rt.position; _rocketRot = rt.rotation;
            _shipLocalPos = _ship.localPosition; _shipLocalRot = _ship.localRotation;
            _restShipPos = _ship.position; _restShipRot = _ship.rotation;
            _restCenter = _ship.TransformPoint(new Vector3(0f, ShipCenterM, 0f));
            _port = _ship.TransformPoint(new Vector3(0f, ShipCenterM * 1.1f, 1.1f));

            _spawn = player.Body.position;
            _toSpawn = Flat(_spawn - _restCenter, rt.forward);
            _side = Vector3.Cross(Vector3.up, _toSpawn);
            _gear = NearestGear(_restCenter);
            _meet = Ground(_restCenter + _toSpawn * 3.4f);
            _bipeSpot = Ground(_restCenter + _toSpawn * 1.6f) + Vector3.up * 0.75f;
            _toGear = Flat(_gear - _meet, -_toSpawn);
            _heroYaw = Quaternion.LookRotation(_toGear).eulerAngles.y;
            // A câmera da clareira fica do lado em que, atrás do assunto, o fundo é longe (céu, árvores), não o paredão.
            _crashDir = SkyDir(_restCenter, Vector3.zero, 9f);
            _meetDir = SkyDir(Vector3.Lerp(_meet, _bipeSpot, 0.5f), _toSpawn, 5f, default, true);
            // Tonto, o Bipe fica do lado da câmera da queda: no close, atrás dele está a nave e o céu.
            // O close só pede 3 m de folga: pode olhar mais para o fundo longo (o corredor da clareira) que o plano aberto.
            _closeDir = SkyDir(_restCenter, Vector3.zero, 3f);
            _dizzySpot = Ground(_restCenter + _closeDir * 2f) + Vector3.up * 0.9f;

            _grabPoint = Child("GrabPoint", _ship, new Vector3(0f, ShipCenterM, 0f));

            _spaceO = _rocketPos + Vector3.up * SpaceUpM;
            _planetC = _spaceO + Vector3.down * PlanetDownM;
            BuildSpace();
            BuildPlanet();

            _levelDome = _game.LevelRoot.GetComponentInChildren<SkyDome>(true);
            var cam = _game.Camera?.Camera;
            if (cam != null)
            {
                _savedFov = cam.fieldOfView;
                _pose = _last = new Pose(cam.transform.position, cam.transform.rotation);
            }
            _frame = new CutsceneFrame(transform);
            _frame.Show(0f);
            _lights = CutsceneLights.Create(_root, Grafico.Effective(_game));
            _skip = new CutsceneSkipButton(transform, Skip);
            if (_bipe != null)
            {
                _bipe.BalloonHeld = true;
                _bipe.gameObject.SetActive(false);
            }
            // O Bipe está dentro da nave; o herói ainda não chegou.
            _heroHidden = true;
            Hero(false);
        }

        private void BuildSpace()
        {
            var space = Child("Space", _root, _spaceO, true);
            BuildStars();

            // Planeta de anel (laranja), lua roxa e o planeta da história (azul e verde) embaixo.
            var ringed = Child("Ringed", space, _spaceO + new Vector3(30f, 9f, 66f), true);
            Art.Part(PrimitiveType.Sphere, ringed, Vector3.zero, Vector3.one * 24f, new Color(0.98f, 0.6f, 0.3f));
            Art.Part(PrimitiveType.Sphere, ringed, new Vector3(-3f, 5f, -9.5f), new Vector3(9f, 3f, 4f), new Color(1f, 0.75f, 0.45f));
            var ring = Art.Soft(RoundMesh.Torus(19f, 1.1f, 48, 6), ringed, Vector3.zero, new Color(0.95f, 0.85f, 0.6f));
            ring.transform.localRotation = Quaternion.Euler(72f, 0f, 18f);
            ring.transform.localScale = new Vector3(1f, 1f, 0.35f);
            Art.Part(PrimitiveType.Sphere, space, new Vector3(-34f, 17f, 58f), Vector3.one * 8f, new Color(0.7f, 0.45f, 0.9f));
            Art.Part(PrimitiveType.Sphere, space, new Vector3(-31.5f, 18.5f, 54.6f), new Vector3(2f, 1.4f, 1f), new Color(0.55f, 0.3f, 0.75f));
            var home = Child("Home", space, _spaceO + new Vector3(14f, -78f, 48f), true);
            Art.Part(PrimitiveType.Sphere, home, Vector3.zero, Vector3.one * 112f, new Color(0.25f, 0.55f, 0.95f));
            var land = new Color(0.35f, 0.72f, 0.3f);
            Continent(home, new Vector3(-0.35f, 0.9f, -0.25f), 24f, land);
            Continent(home, new Vector3(0.3f, 0.85f, -0.4f), 18f, new Color(0.9f, 0.78f, 0.45f));
            Continent(home, new Vector3(-0.1f, 0.75f, -0.65f), 20f, land);
            Continent(home, new Vector3(0.05f, 0.99f, 0.1f), 22f, Color.white);
        }

        // Estrelas são pontinhos de luz (partícula que brilha), numa casca que anda com a câmera, e piscam devagar.
        private void BuildStars()
        {
            _starRoot = Child("Stars", _root, _spaceO, true);
            _stars = Fx.NewSystem("StarPoints", _starRoot, Vector3.zero, StarTotal);
            var main = _stars.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = 100000f;
            Fx.Style(_stars, Fx.Look.Dot, false, true, Fx.NoGround, 1f, 1.6f);
            _stars.GetComponent<ParticleSystemRenderer>().maxParticleSize = 0.1f;
            _stars.Play();
            var rng = new System.Random(121);
            _starSize = new float[StarTotal];
            _starPhase = new float[StarTotal];
            for (var i = 0; i < StarTotal; i++)
            {
                var dir = new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f);
                if (dir.sqrMagnitude < 0.05f) dir = Vector3.forward;
                var big = i % 9 == 0;
                _starSize[i] = big ? 4.5f + (float)rng.NextDouble() * 2f : 1.4f + (float)rng.NextDouble() * 1.8f;
                _starPhase[i] = (float)rng.NextDouble() * Mathf.PI * 2f;
                var tint = i % 7 == 0 ? new Color(1f, 0.85f, 0.55f) : i % 5 == 0 ? new Color(0.7f, 0.82f, 1f) : new Color(1f, 1f, 0.95f);
                _stars.Emit(new ParticleSystem.EmitParams
                {
                    position = dir.normalized * (StarShellM - (float)rng.NextDouble() * 10f),
                    startSize = _starSize[i], startColor = tint, startLifetime = 100000f, velocity = Vector3.zero,
                    applyShapeToPosition = false,
                }, 1);
            }
            _starP = new ParticleSystem.Particle[StarTotal];
        }

        private void Twinkle(float t)
        {
            if (_stars == null || _starP == null) return;
            var n = _stars.GetParticles(_starP);
            for (var i = 0; i < n && i < _starSize.Length; i++)
                _starP[i].startSize = _starSize[i] * (0.7f + 0.3f * Mathf.Sin(t * TwinkleHz * Mathf.PI * 2f * (0.6f + (i % 5) * 0.2f) + _starPhase[i]));
            _stars.SetParticles(_starP, n);
        }

        private static void Continent(Transform planet, Vector3 dir, float size, Color color)
        {
            var d = dir.normalized;
            var part = Art.Part(PrimitiveType.Sphere, planet, d * 54.8f, new Vector3(size, size * 0.6f, 3f), color);
            part.transform.localRotation = Quaternion.LookRotation(d);
        }

        // ---------- o planetinha ----------

        private static readonly Vector3 ForestN = new Vector3(-0.5f, 0.85f, -0.3f);
        private static readonly Vector3[] GearBiomeN =
        {
            new Vector3(0.15f, 0.8f, -0.6f),    // deserto
            new Vector3(0.6f, 0.8f, -0.05f),    // neve
            new Vector3(0.05f, 1f, 0.35f),      // vulcão
            new Vector3(-0.45f, 0.85f, 0.35f),  // pântano
        };

        // Um mundo pequeno com relevo de verdade, iluminado pelo sol da fase: oceano, e em cima cinco lugares da jornada.
        private void BuildPlanet()
        {
            var p = Child("Planet", _root, _planetC, true);
            _planet = p.gameObject;
            Art.Part(PrimitiveType.Sphere, p, Vector3.zero, Vector3.one * PlanetR * 2f, Ocean);

            var forest = Patch(p, ForestN, Grass, 5.4f);
            var trees = new[] { "tree_pineTallA_detailed", "tree_detailed", "tree_oak_dark", "tree_pineRoundC", "tree_tall" };
            var rng = new System.Random(7);
            for (var i = 0; i < 10; i++)
            {
                var a = i * 2.4f;
                var r = 0.6f + (i % 4) * 0.6f;
                if (i == 0) continue;   // o meio fica livre: é onde a nave cai
                Art.Model(trees[i % trees.Length], forest, new Vector3(Mathf.Cos(a) * r, 0.55f, Mathf.Sin(a) * r), 1.4f + (float)rng.NextDouble() * 0.8f, (float)rng.NextDouble() * 360f, TreeTint);
            }
            _forestUp = forest.up;
            _forestTop = forest.TransformPoint(new Vector3(0f, 0.7f, 0f));

            // Deserto: dunas e pedra vermelha.
            var desert = Patch(p, GearBiomeN[0], Sand, 5f);
            for (var i = 0; i < 4; i++)
            {
                var a = i * 1.7f + 0.4f;
                Art.Part(PrimitiveType.Sphere, desert, new Vector3(Mathf.Cos(a) * 1.4f, 0.45f, Mathf.Sin(a) * 1.4f), new Vector3(2.1f, 0.9f, 1.3f), new Color(0.93f, 0.74f, 0.42f))
                    .transform.localRotation = Quaternion.Euler(0f, a * 57f, 0f);
            }
            Art.Rock(desert, new Vector3(1.6f, 0.9f, -1f), new Vector3(0.9f, 1.4f, 0.8f), new Color(0.8f, 0.42f, 0.25f));

            // Neve: montanhas de pedra com o pico branco.
            var snow = Patch(p, GearBiomeN[1], Snow, 5f);
            Peak(snow, new Vector3(-0.6f, 0.4f, 0.4f), 3.4f);
            Peak(snow, new Vector3(0.9f, 0.4f, -0.5f), 2.6f);
            Peak(snow, new Vector3(0.6f, 0.4f, 1.3f), 2.1f);

            // Vulcão: cone escuro com a boca acesa e fumaça.
            var volcano = Patch(p, GearBiomeN[2], Ash, 5f);
            Art.Cone(volcano, new Vector3(0f, 0.4f, 0f), new Vector3(3.8f, 3.6f, 3.8f), new Color(0.36f, 0.24f, 0.2f));
            var crater = Art.Part(PrimitiveType.Cylinder, volcano, new Vector3(0f, 3.75f, 0f), new Vector3(1.1f, 0.12f, 1.1f), new Color(1f, 0.45f, 0.1f));
            Glow(crater, new Color(1f, 0.45f, 0.1f));
            var lava = new GameObject("Lava").AddComponent<Light>();
            lava.transform.SetParent(volcano, false);
            lava.transform.localPosition = new Vector3(0f, 4.4f, 0f);
            lava.type = LightType.Point; lava.color = new Color(1f, 0.45f, 0.15f); lava.range = 6f; lava.intensity = 3f;
            Fx.Smoke(volcano, new Vector3(0f, 4f, 0f), new Color(0.35f, 0.3f, 0.3f), 4f, 1.5f, 0.6f);

            // Pântano: verde-escuro com laguinhos e cogumelos.
            var swamp = Patch(p, GearBiomeN[3], Swamp, 5f);
            Art.Part(PrimitiveType.Cylinder, swamp, new Vector3(-0.8f, 0.62f, 0.3f), new Vector3(1.8f, 0.05f, 1.3f), Pond);
            Art.Part(PrimitiveType.Cylinder, swamp, new Vector3(1f, 0.6f, -0.6f), new Vector3(1.2f, 0.05f, 1f), Pond);
            Art.Model("mushroom_tanGroup", swamp, new Vector3(0.7f, 0.55f, 0.9f), 0.9f);
            Art.Model("tree_thin", swamp, new Vector3(-1.4f, 0.55f, -1f), 1.6f, 0f, TreeTint);
            Art.Model("plant_bushLargeTriangle", swamp, new Vector3(1.6f, 0.55f, 0.6f), 0.9f);

            // Nuvenzinhas em volta.
            for (var i = 0; i < 6; i++)
            {
                var a = i * 1.05f + 0.3f;
                var d = new Vector3(Mathf.Cos(a), 0.35f + (i % 3) * 0.2f, Mathf.Sin(a)).normalized;
                var cloud = Child("Cloud", p, _planetC + d * (PlanetR + 2.2f), true);
                Art.Part(PrimitiveType.Sphere, cloud, Vector3.zero, new Vector3(2.2f, 0.8f, 1.4f), Color.white);
                Art.Part(PrimitiveType.Sphere, cloud, new Vector3(0.8f, 0.2f, 0f), new Vector3(1.3f, 0.7f, 1f), Color.white);
            }
            _planet.SetActive(false);
        }

        // Um "terreno" sobre o oceano, virado para fora do planeta (o eixo y do objeto aponta para cima do lugar).
        private Transform Patch(Transform planet, Vector3 normal, Color color, float size)
        {
            var n = normal.normalized;
            var t = Child("Patch", planet, _planetC + n * (PlanetR - 0.25f), true);
            t.rotation = Quaternion.FromToRotation(Vector3.up, n);
            Art.Part(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(size, 1.4f, size), color);
            return t;
        }

        private static void Peak(Transform at, Vector3 pos, float height)
        {
            Art.Cone(at, pos, new Vector3(height * 0.75f, height, height * 0.75f), Rock);
            Art.Cone(at, pos + Vector3.up * height * 0.58f, new Vector3(height * 0.33f, height * 0.43f, height * 0.33f), Snow);
        }

        // Peça que brilha sozinha (a boca do vulcão): sem sombra, cor cheia.
        private static void Glow(GameObject part, Color color)
        {
            var r = part.GetComponent<Renderer>();
            if (r == null) return;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = r.material;
            if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", color * 1.5f); }
            m.color = Color.Lerp(color, Color.white, 0.25f);
        }

        // ---------- quadro a quadro ----------

        private void Update()
        {
            if (!Playing) return;
            var frame = _game.Input != null ? _game.Input.Frame : default;
            var pressed = frame.JumpPressed && !_wasDown;
            _wasDown = frame.JumpPressed;
            if (_returning)
            {
                _returnT += Time.unscaledDeltaTime;
                _frame?.Show(1f - Mathf.Clamp01(_returnT / ReturnS));
                if (_returnT >= ReturnS) Finish();
                return;
            }
            _wall += Time.unscaledDeltaTime;
            if (_wall > _duration + StuckS) { Broke("tela nunca ficou pronta", null); BeginReturn(); return; }
            var step = _clock.Tick(Time.deltaTime, IntroClock.ScreenReady && _game.Camera?.Camera != null && _game.Camera.Camera.isActiveAndEnabled);
            if (!_clock.Started) return;
            if (pressed) Skip();
            BurstShots();
            if (_returning) return;
            if (_clock.Time > _duration + OverrunS) { Broke("passou do tempo", null); BeginReturn(); return; }
            // Uma tomada quebrada não prende a criança: sai pelo mesmo caminho do pulo.
            try { Tick(step); }
            catch (Exception e) { Broke("tomada", e); BeginReturn(); }
        }

 
        private const float BurstAtS = 3f, BurstLaterAtS = 9f;   // s de filme: duas rajadas de 10 quadros seguidos (só com o diagnóstico do aparelho ligado)
        private const int BurstFrames = 10;
        private bool _burstOne, _burstTwo;

        private void BurstShots()
        {
            if (!DebugCapture.On) return;
            if (!_burstOne && _clock.Time >= BurstAtS) { _burstOne = true; DebugCapture.Burst("abertura " + BurstAtS.ToString("0") + " s", BurstFrames); }
            if (!_burstTwo && _clock.Time >= BurstLaterAtS) { _burstTwo = true; DebugCapture.Burst("abertura " + BurstLaterAtS.ToString("0") + " s", BurstFrames); }
        }

        private float _wall;
        private FilmFrameLog _frames;
        private const string FramesFile = "abertura-quadros.txt";   // diagnóstico no aparelho (DebugCapture ligado)

        private void Broke(string where, Exception e)
        {
            var line = $"abertura quebrou ({where}): {e?.GetType().Name} {e?.Message}";
            DebugCapture.Info(line);
            Debug.LogWarning(e != null ? line + "\n" + e.StackTrace : line);
        }

        private void Tick(float dt)
        {
            var t = _clock.Time;
            var shot = Array.FindLastIndex(_starts, s => s <= t);
            if (t >= _duration) { BeginReturn(); return; }
            shot = Mathf.Clamp(shot, 0, MinShotS.Length - 1);
            if (shot != _shot) Cut(shot);
            var u = t - _starts[shot];
            _talk.Step(shot, u - VoiceLeadS[shot]);
            _frame?.Show(Mathf.Clamp01(t / BarsInS));
            if (t >= SkipAfterSeconds) _skip?.Show(true);
            _shakeLeft = Mathf.Max(0f, _shakeLeft - dt);
            switch (shot)
            {
                case 0: Cruise(u, dt); break;
                case 1: Grab(u, dt); break;
                case 2: Scatter(u, dt); break;
                case 3: Crash(u, dt); break;
                case 4: Meet(u, dt); break;
                default: Path(u, dt); break;
            }
            for (var i = _emotes.Count - 1; i >= 0; i--)
            {
                var e = _emotes[i];
                e.Step(dt, _game.Camera?.Camera);
                if (e.Finished) { e.Destroy(); _emotes.RemoveAt(i); }
            }
            if (_dizzy != null && _bipe != null)
            {
                _dizzy.position = _bipe.transform.position + Vector3.up * 0.62f;
                _dizzy.Rotate(0f, 300f * dt, 0f, Space.World);
            }
            if (shot <= 2) Twinkle(t);
            _lights?.Follow(_subject, _pose, dt);
        }

        private void LateUpdate()
        {
            if (!Playing) return;
            // O motor do herói mostra o boneco a cada quadro; até a tomada 5 ele não pode aparecer.
            if (_heroHidden) Hero(false);
            var cam = _game.Camera?.Camera;
            if (cam == null) return;
            if (_returning)
            {
                // A câmera do jogo já se pôs atrás da criança neste quadro: só misturamos até lá.
                var rig = new Pose(cam.transform.position, cam.transform.rotation);
                var k = Mathf.Clamp01(_returnT / ReturnS);
                var p = CutsceneCamera.Blend(_last, rig, k);
                cam.transform.SetPositionAndRotation(p.position, p.rotation);
                cam.fieldOfView = Mathf.Lerp(FovDeg, _savedFov, Mathf.SmoothStep(0f, 1f, k));
                return;
            }
            if (!_clock.Started || _shot < 0) return;
            var shaken = CutsceneCamera.Widen(_pose, _subject, cam.aspect);
            if (_shakeLeft > 0f)
            {
                var n = Time.time * 23f;
                var amount = ShakeM * Mathf.Clamp01(_shakeLeft / 0.4f);
                shaken.position += shaken.rotation * new Vector3(Mathf.PerlinNoise(n, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, n) - 0.5f, 0f) * (2f * amount);
            }
            _last = shaken;
            cam.fieldOfView = FovDeg;
            cam.transform.SetPositionAndRotation(shaken.position, shaken.rotation);
            if (_starRoot != null) _starRoot.position = shaken.position;
            try
            {
                if (_talk.Speaker == Narration.Hero) FilmKit.Nod(Avatar(), _clock.Time);
                var fala = _talk.Current;
                if (fala != null)
                    Boca.Fala(fala.Speaker == Narration.Hero ? Avatar()?.transform : fala.Speaker == Narration.Bipe && _bipe != null ? _bipe.transform : null, fala.Clip, _talk.LineTime);
                Ties(cam);
            }
            catch (Exception e) { Broke("câmera", e); BeginReturn(); }
            _frames?.Frame(_clock.Time, _shot, cam, _game.Player?.Body, _bipe != null ? _bipe.transform : null);
        }

        // ---------- cortes ----------

        private void Cut(int shot)
        {
            _shot = shot;
            _talk.Stop();
            var space = shot <= 2;
            SpaceSky(space);
            if (_levelDome != null) _levelDome.gameObject.SetActive(!space);
            if (_starRoot != null) _starRoot.gameObject.SetActive(space);
            if (space && !_fogKept) { _keptFog = Shader.GetGlobalVector(FogRangeId); _fogKept = true; Shader.SetGlobalVector(FogRangeId, NoFog); }
            if (!space && _fogKept) { Shader.SetGlobalVector(FogRangeId, _keptFog); _fogKept = false; }
            if (_planet != null) _planet.SetActive(shot == 2);
            switch (shot)
            {
                case 0: EnterCruise(); break;
                case 1: EnterGrab(); break;
                case 2: EnterScatter(); break;
                case 3: EnterCrash(); break;
                case 4: EnterMeet(); break;
                case 5: EnterPath(); break;
            }
        }

        // Tomada 1: a nave cruza o espaço entre planetas, com fogo e rastro.
        private void EnterCruise()
        {
            _ship.localPosition = Vector3.zero;
            _ship.localRotation = Quaternion.identity;
            _flame = new GameObject("Flame").transform;
            _flame.SetParent(_ship, false);
            var outer = Art.Cone(_flame, new Vector3(0f, -0.15f, 0f), new Vector3(1.1f, 1.5f, 1.1f), Orange);
            outer.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            var inner = Art.Cone(_flame, new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.9f, 0.6f), Yellow);
            inner.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            var lamp = new GameObject("FlameLight").AddComponent<Light>();
            lamp.transform.SetParent(_flame, false);
            lamp.transform.localPosition = new Vector3(0f, -0.8f, 0f);
            lamp.type = LightType.Point; lamp.color = Orange; lamp.range = 7f; lamp.intensity = 2.5f;
            Sfx(Cue.RocketLaunch, 0.4f);
        }

        private Vector3 CruiseAt(float u) => _spaceO + Vector3.right * (-12f + CruiseSpeed * u) + Vector3.up * (Mathf.Sin(u * 1.3f) * 0.25f);

        private void Cruise(float u, float dt)
        {
            var rt = _rocket.transform;
            rt.position = CruiseAt(u);
            rt.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.right) * Quaternion.Euler(0f, u * 25f, 0f) * Quaternion.Euler(Mathf.Sin(u * 1.1f) * 4f, 0f, 0f);
            Engine(dt);
            var center = rt.position + Vector3.right * ShipCenterM;
            var k = Ease(u / ShotLength(0));
            var from = center + new Vector3(-6.5f, 1.6f, -8.5f);
            var to = center + new Vector3(2.5f, 0.4f, -8f);
            _subject = center;
            _pose = CutsceneCamera.Aim(Vector3.Lerp(from, to, k), center + Vector3.right * Mathf.Lerp(1.5f, 0.2f, k) + Vector3.up * 0.4f);
        }

        private void Engine(float dt)
        {
            if (_flame == null) return;
            var flick = 1f + Mathf.Sin(Time.time * 37f) * 0.08f + Mathf.Sin(Time.time * 23f) * 0.06f;
            _flame.localScale = new Vector3(1f, flick, 1f);
            _fxT -= dt;
            if (_fxT > 0f) return;
            _fxT = FlameEveryS;
            var nozzle = _ship.TransformPoint(new Vector3(0f, -0.6f, 0f));
            Burst.Play(_root, nozzle, Orange, 5, 1.8f, 0.7f, 0.28f, 0f);
            Burst.Play(_root, nozzle, Yellow, 2, 1.2f, 0.4f, 0.2f, 0f);
        }

        // Tomada 2: a mão de fumaça do Rei Magma sobe por baixo, enorme, e fecha os dedos em volta da nave; a nave
        // se debate (fogo falhando, faíscas, alarme), a mão a puxa para baixo e solta: a nave cai rodando.
        private Vector3 _grabStart;

        private void EnterGrab()
        {
            _grabStart = CruiseAt(ShotLength(0));
            _hand = SmokeHand.Create(_root, Vector3.zero, HandSizeM);
            _hand.transform.position = _grabStart + new Vector3(5f, -15f, 6.5f);
            _hand.Reach(_grabPoint, GrabAtS);
            _alarm = Lamp("Alarm", _ship, new Vector3(0f, ShipCenterM * 1.2f, 1.4f), new Color(1f, 0.15f, 0.1f), 8f, 0f);
            // Contorno roxo atrás da mão e brasa vermelha embaixo: ela parece perigosa contra o céu escuro.
            _handRim = Lamp("HandRim", _root, _grabStart + new Vector3(3f, 2f, 7f), new Color(0.65f, 0.25f, 1f), 16f, 4f);
            _handRed = Lamp("HandRed", _root, _grabStart + new Vector3(1f, -5f, 2f), new Color(1f, 0.25f, 0.1f), 12f, 3f);
            Sfx(Cue.VillainScreech, 0.5f);
        }

        private void Grab(float u, float dt)
        {
            var rt = _rocket.transform;
            var start = _grabStart;
            if (u < GrabAtS)
            {
                // Ainda voa, cada vez mais devagar: a mão chega por baixo.
                var slow = CruiseSpeed * (u - 0.5f * u * u / GrabAtS);
                rt.position = start + Vector3.right * slow;
                Engine(dt);
            }
            else if (u < LetGoAtS)
            {
                if (Once("grab"))
                {
                    _hand.Grab();
                    _shakeLeft = 1.6f;
                    Sfx(Cue.Clank, 0.8f);
                    _fallFrom = rt.position;
                }
                // A nave se debate: sacode, torce e o fogo falha. A mão a puxa um pouco para baixo.
                var w = u - GrabAtS;
                var pull = Mathf.SmoothStep(0f, 1.6f, w / (LetGoAtS - GrabAtS));
                rt.position = _fallFrom + new Vector3(Mathf.Sin(u * 47f) * 0.14f, Mathf.Sin(u * 39f) * 0.1f - pull, 0f);
                rt.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.right)
                    * Quaternion.Euler(Mathf.Sin(u * 13f) * 9f, 0f, Mathf.Sin(u * 17f) * 7f);
                if (_flame != null)
                {
                    var sputter = Mathf.Repeat(u * 5f, 1f) < 0.55f;
                    _flame.gameObject.SetActive(sputter);
                    if (sputter) Engine(dt);
                }
                if (w > 1.4f && _flame != null && Once("flameout")) { Destroy(_flame.gameObject); _flame = null; Sfx(Cue.PartFall, 0.4f); }
                Sparks(dt);
                HandSmokeVolume(dt);
            }
            else
            {
                if (Once("letgo"))
                {
                    _hand.Open();
                    _fallVel = new Vector3(1.5f, -4f, 1.5f);
                    Sfx(Cue.PartFall, 0.6f);
                }
                if (u > LetGoAtS + 0.3f && Once("dissolve")) _hand.Dissolve(1.4f);
                _fallVel += Vector3.down * 6f * dt;
                rt.position += _fallVel * dt;
                rt.rotation = Quaternion.AngleAxis(420f * dt, new Vector3(0.3f, 0.2f, 1f).normalized) * rt.rotation;
                Sparks(dt);
                Trail(dt);
            }
            if (_alarm != null) _alarm.intensity = u > GrabAtS * 0.7f && Mathf.Repeat(u * AlarmHz, 1f) < 0.5f ? AlarmIntensity : 0f;
            if (_handRed != null) _handRed.intensity = 2.5f + Mathf.Sin(u * 9f) * 1f;
            var shipC = _ship.TransformPoint(new Vector3(0f, ShipCenterM, 0f));
            var center = start + Vector3.right * 3f;
            var k = Ease(u / ShotLength(1));
            // A nave grande desde o primeiro quadro (a 6 m), a mão entra por baixo e enche o lado direito.
            var camAt = Vector3.Lerp(center + new Vector3(-2.6f, 1f, -5.4f), center + new Vector3(-1.8f, -0.6f, -5.6f), k);
            // Depois de solta, a câmera desce junto com a nave: o fundo continua o espaço, não o planeta de perto.
            if (u >= LetGoAtS) camAt += (shipC - (_fallFrom + Vector3.right * ShipCenterM)) * 0.75f;
            var look = u < LetGoAtS ? Vector3.Lerp(center + new Vector3(0.4f, -0.4f, 0f), center + new Vector3(0.8f, -1.6f, 0.5f), k)
                : Vector3.Lerp(center + new Vector3(0.8f, -1.6f, 0.5f), shipC, Mathf.Clamp01((u - LetGoAtS) / 0.8f));
            _subject = shipC;
            _pose = CutsceneCamera.Aim(camAt, look);
        }

        private void HandSmokeVolume(float dt)
        {
            _handSmokeT -= dt;
            if (_handSmokeT > 0f || _hand == null) return;
            _handSmokeT = HandSmokeEveryS;
            var palm = _hand.Palm;
            var at = palm + new Vector3(UnityEngine.Random.Range(-2f, 2f), UnityEngine.Random.Range(-1f, 2.5f), UnityEngine.Random.Range(-1f, 2f));
            Burst.Play(_root, at, HandSmoke, 3, 0.8f, 1.5f, 1.1f, -0.6f);
        }

        private void Sparks(float dt)
        {
            _sparkT -= dt;
            if (_sparkT > 0f) return;
            _sparkT = SparkEveryS;
            var at = _ship.TransformPoint(new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.Range(0.8f, 3.6f), 0.7f));
            Burst.Play(_root, at, Yellow, 10, 5f, 0.45f, 0.09f, 6f);
            Sfx(Cue.Zap, 0.25f);
        }

        private void Trail(float dt)
        {
            _smokeT -= dt;
            if (_smokeT > 0f) return;
            _smokeT = SmokeEveryS;
            Burst.Play(_root, _ship.TransformPoint(new Vector3(0f, 0.4f, 0f)), SmokeGrey, 4, 0.8f, 1.3f, 0.55f, -0.5f);
        }

        // Tomada 3: no planetinha, a nave cai rodando na floresta e as engrenagens voam cada uma para um lugar.
        private const float PlanetRocketScale = 0.6f;

        private void EnterScatter()
        {
            if (_hand != null) { Destroy(_hand.gameObject); _hand = null; }
            if (_handRim != null) Destroy(_handRim.gameObject);
            if (_handRed != null) Destroy(_handRed.gameObject);
            if (_flame != null) { Destroy(_flame.gameObject); _flame = null; }
            _handRim = _handRed = null;
            _fallFrom = _planetC + new Vector3(-10f, PlanetR + 9f, -5f);
            _flyGears.Clear(); _gearFrom.Clear(); _gearTo.Clear(); _gearUp.Clear();
            foreach (var n in GearBiomeN)
            {
                var g = Art.Soft(PecaMesh.Gear(), _root, _fallFrom, GearColor).transform;
                g.localScale = Vector3.one * 1.6f;
                g.gameObject.SetActive(false);
                _flyGears.Add(g);
                var up = n.normalized;
                _gearUp.Add(up);
                _gearTo.Add(_planetC + up * (PlanetR + 0.8f));
            }
            _rocket.transform.localScale = Vector3.one * PlanetRocketScale;
        }

        private void Scatter(float u, float dt)
        {
            var rt = _rocket.transform;
            var landAt = _forestTop;
            const float FallS = 2.4f, OutS = 0.9f, FlyS = 2.0f;
            var f = Mathf.Clamp01(u / FallS);
            if (rt.gameObject.activeSelf)
            {
                rt.position = Vector3.Lerp(_fallFrom, landAt + _forestUp * 0.6f, f * f);
                rt.rotation = Quaternion.AngleAxis(480f * dt, new Vector3(0.2f, 0.4f, 1f).normalized) * rt.rotation;
                if (u < FallS) Trail(dt);
            }
            if (u >= FallS && Once("planetland"))
            {
                Burst.Play(_root, landAt + _forestUp * 0.5f, SmokeGrey, 20, 3f, 1.2f, 0.6f, 1f);
                Sfx(Cue.Boom, 0.45f);
                rt.gameObject.SetActive(false);
                var smoke = Fx.Smoke(_root, landAt, new Color(0.35f, 0.33f, 0.35f), 2.5f, 1.5f, 0.6f);
                smoke.transform.rotation = Quaternion.FromToRotation(Vector3.up, _forestUp);
            }
            for (var i = 0; i < _flyGears.Count; i++)
            {
                var g = _flyGears[i];
                var t0 = OutS + i * 0.22f;
                if (u < t0) continue;
                if (!g.gameObject.activeSelf && Once("gearout" + i))
                {
                    _gearFrom.Add(rt.position);
                    g.gameObject.SetActive(true);
                    Sfx(Cue.Whoosh, 0.3f);
                }
                if (Fired("landed" + i)) continue;
                var from = i < _gearFrom.Count ? _gearFrom[i] : rt.position;
                var k = Mathf.Clamp01((u - t0) / FlyS);
                var lift = (_planetC - from).normalized * -1f;
                var arc = Vector3.Lerp(from, _gearTo[i], Ease(k)) + (lift + _gearUp[i]).normalized * (Mathf.Sin(k * Mathf.PI) * 4f);
                g.position = arc;
                g.Rotate(200f * dt, 340f * dt, 0f, Space.Self);
                if (k < 1f && Mathf.Repeat(u * 12f + i, 1f) < 0.35f) Burst.Play(_root, arc, Gold, 2, 0.5f, 0.6f, 0.25f, 0f);
                if (k >= 1f && Once("landed" + i))
                {
                    var glint = StoryProps.Build("glint", _root);
                    glint.transform.position = _gearTo[i] - _gearUp[i] * 0.6f;
                    glint.transform.rotation = Quaternion.FromToRotation(Vector3.up, _gearUp[i]);
                    glint.transform.localScale = Vector3.one * 1.1f;
                    g.gameObject.SetActive(false);
                    Sparkle.Play(_root, _gearTo[i] + _gearUp[i] * 0.8f, 14);
                    Sfx(Cue.Chime, 0.35f);
                }
            }
            // A câmera gira devagar em volta do planetinha, um pouco de cima.
            var c = Ease(u / ShotLength(2));
            var az = Mathf.Lerp(-24f, 10f, c) * Mathf.Deg2Rad;
            var el = Mathf.Lerp(62f, 52f, c) * Mathf.Deg2Rad;
            var dist = Mathf.Lerp(PlanetCamM, PlanetCamM - 4f, c);
            var dir = new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), -Mathf.Cos(az) * Mathf.Cos(el));
            var look = _planetC + Vector3.up * PlanetR * 0.72f;
            _subject = look;
            _pose = CutsceneCamera.Aim(look + dir * dist, look);
        }

        // Tomada 4: na clareira, a nave risca o céu, bate de lado, levanta poeira e solta fumaça; o Bipe sai tonto
        // e a câmera corta para o rosto dele, de perto.
        private void EnterCrash()
        {
            foreach (var g in _flyGears) if (g != null) Destroy(g.gameObject);
            _flyGears.Clear();
            var rt = _rocket.transform;
            rt.gameObject.SetActive(true);
            rt.localScale = Vector3.one;
            rt.SetPositionAndRotation(_rocketPos, _rocketRot);
            var right = Vector3.Cross(Vector3.up, -_crashDir);
            _ship.localPosition = Vector3.zero;
            _ship.localRotation = Quaternion.identity;
            if (_alarm != null) { Destroy(_alarm.gameObject); _alarm = null; }

            // A ponta da nave, medida na própria nave em pé (a altura do desenho mais alto).
            var top = _ship.position.y;
            foreach (var r in _ship.GetComponentsInChildren<MeshRenderer>()) top = Mathf.Max(top, r.bounds.max.y);
            _noseLocal = new Vector3(0f, top - _ship.position.y, 0f);
            _tipRest = _restShipPos + _restShipRot * _noseLocal;
            // Na pose da fase a ponta aponta para tipDir; em pé de ponta, o corpo se inclina para o lado contrário e tomba para lá.
            _tipDir = Flat(_restShipRot * Vector3.up, rt.forward);
            var body = Vector3.up * Mathf.Cos(CrashLeanDeg * Mathf.Deg2Rad) - _tipDir * Mathf.Sin(CrashLeanDeg * Mathf.Deg2Rad);
            _qA = Quaternion.FromToRotation(Vector3.up, -body.normalized);
            _pivotA = _tipRest + Vector3.down * NoseBuryM;
            _tipStart = _pivotA + (_restCenter - right * 16f - _crashDir * 6f + Vector3.up * 22f - _restCenter);
            PoseShip(_tipStart, Quaternion.FromToRotation(Vector3.up, (_pivotA - _tipStart).normalized));
        }

        // Põe a nave com a ponta em tip e a orientação q (a nave gira em volta da ponta).
        private void PoseShip(Vector3 tip, Quaternion q)
        {
            _ship.SetPositionAndRotation(tip - q * _noseLocal, q);
            _noseWorld = tip;
        }

        private void Crash(float u, float dt)
        {
            if (u < ImpactAtS)
            {
                // Cai de ponta, rodando, e a ponta vai se alinhando com a inclinação em que vai ficar presa.
                var k = u / ImpactAtS;
                var dir = Vector3.Slerp((_pivotA - _tipStart).normalized, _qA * Vector3.up, k * k);
                var q = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.AngleAxis(360f * CrashSpinTurns * k, Vector3.up);
                PoseShip(Vector3.Lerp(_tipStart, _pivotA, k * k), q);
                Trail(dt);
            }
            else if (u < WobbleEndS)
            {
                if (Once("impact"))
                {
                    _shakeLeft = 0.5f;
                    Burst.Play(_root, _tipRest, Dirt, 16, 5f, 1f, 0.35f, 9f);
                    Burst.Play(_root, _tipRest, SmokeGrey, 8, 2.5f, 1.4f, 0.7f, -0.5f);
                    Dust.Ring(_root, Ground(_tipRest), 1.4f, 14);
                    Sfx(Cue.Boom, 0.7f);
                }
                // Presa pela ponta, balança para os lados e vai amortecendo.
                var b = u - ImpactAtS;
                var wobble = 9f * Mathf.Sin(b * 21f) * Mathf.Exp(-b * 3f);
                var axis = Vector3.Cross(Vector3.up, _tipDir).normalized;
                PoseShip(_pivotA, Quaternion.AngleAxis(wobble, axis) * Quaternion.AngleAxis(wobble * 0.4f, _tipDir) * _qA);
            }
            else if (u < TipOverS)
            {
                // Tomba com a ponta no chão: devagar no começo e cada vez mais depressa, até bater de lado.
                var s = (u - WobbleEndS) / (TipOverS - WobbleEndS);
                var f = s * s;
                PoseShip(Vector3.Lerp(_pivotA, _tipRest, Mathf.SmoothStep(0f, 1f, f)), Quaternion.Slerp(_qA, _restShipRot, f));
            }
            else
            {
                if (Once("thud"))
                {
                    _shakeLeft = 0.8f;
                    Burst.Play(_root, _restCenter, Dirt, 24, 6f, 1.1f, 0.4f, 9f);
                    Burst.Play(_root, _restCenter, SmokeGrey, 18, 3f, 1.6f, 0.9f, -0.5f);
                    Dust.Ring(_root, Ground(_restCenter), 2.4f, 20);
                    // A coluna de fumaça sai da traseira da nave deitada, onde ela fica pelo resto da fase.
                    var smoke = StoryProps.Build("smoke", _root);
                    smoke.transform.position = _restShipPos + _restShipRot * new Vector3(0f, 0.3f, 0f) + Vector3.up * 0.4f;
                    smoke.transform.localScale = Vector3.one * 0.6f;
                    Sfx(Cue.LandHard, 0.6f);
                }
                // Quica uma vez e assenta exatamente na pose da fase.
                var b = u - TipOverS;
                _ship.SetPositionAndRotation(_restShipPos + Vector3.up * (Mathf.Abs(Mathf.Sin(b * 9f)) * Mathf.Exp(-b * 6f) * 0.4f), _restShipRot);
                _noseWorld = _tipRest;
            }
            if (u >= BipeOutAtS && Once("bipeout") && _bipe != null)
            {
                _bipe.gameObject.SetActive(true);
                _bipe.transform.position = _port;
                _bipe.Stage(_dizzySpot, _dizzySpot + _closeDir);
                _dizzy = DizzyStars(_root);
                Burst.Play(_root, _port, Color.white, 10, 3f, 0.5f, 0.15f, 2f);
                Sfx(Cue.BipeChirp, 0.6f);
                Sfx(Cue.VillainDizzy, 0.35f);
            }
            if (u < BipeCloseAtS)
            {
                // Plano aberto, baixo, olhando um pouco para cima: a nave contra o céu.
                var c = Ease(u / BipeCloseAtS);
                var right = Vector3.Cross(Vector3.up, -_crashDir);
                var want = Ground(_restCenter + _crashDir * 10f + right * 1.5f) + Vector3.up * 1.3f;
                var camAt = Clear(_restCenter + Vector3.up * 0.5f, Vector3.Lerp(want + Vector3.up * 0.8f, want - _crashDir * 1.5f, c));
                var look = Vector3.Lerp(_noseWorld, _restCenter + Vector3.up * 0.8f, Mathf.SmoothStep(0f, 1f, u / TipOverS));
                _subject = _restCenter;
                _pose = CutsceneCamera.Aim(camAt, look);
                return;
            }
            // Close do Bipe tonto: o rosto enche um terço da tela; ele balança e as estrelinhas giram.
            if (_bipe != null && Fired("bipeout"))
            {
                var sway = u - BipeCloseAtS;
                var toCam = _closeDir;
                var right = Vector3.Cross(Vector3.up, toCam);
                _bipe.Stage(_dizzySpot + right * (Mathf.Sin(sway * 3.2f) * 0.12f) + Vector3.up * (Mathf.Sin(sway * 6.4f) * 0.04f),
                    _dizzySpot + toCam * 3f + right * Mathf.Sin(sway * 2.1f) * 1.5f);
                var face = _bipe.transform.position + Vector3.up * BipeFaceUpM;
                // Um pouco de baixo: atrás do rosto ficam a nave e o céu.
                var camAt = Clear(face, face + toCam * CloseBipeM + right * 0.35f - Vector3.up * 0.35f);
                _subject = face;
                _pose = CutsceneCamera.Aim(camAt, face + right * 0.12f);
            }
        }

        // Tomada 5: o herói chega; close dele reagindo; o Bipe, na frente da nave, pede ajuda com o balão da engrenagem.
        private Vector3 _walkFrom;

        private void EnterMeet()
        {
            if (_dizzy != null) { Destroy(_dizzy.gameObject); _dizzy = null; }
            _walkFrom = Ground(_meet + _toSpawn * 4.5f + _meetDir * 1.2f);
            _heroHidden = false;
            Hero(true);
            Stand(_walkFrom, Quaternion.LookRotation(Flat(_meet - _walkFrom, -_toSpawn)).eulerAngles.y);
            if (_bipe != null)
            {
                _bipe.transform.position = _bipeSpot;
                _bipe.Stage(_bipeSpot, _walkFrom + Vector3.up);
            }
        }

        // O close do herói dura a fala dele ("Ei! Você está bem?"); depois corta para o Bipe, que responde.
        private float HeroCloseEnd()
        {
            var hero = _talk.First(4, Narration.Hero);
            return hero != null ? Mathf.Max(WalkS + 0.8f, VoiceLeadS[4] + hero.End + 0.1f) : HeroCloseEndS;
        }

        private void Meet(float u, float dt)
        {
            var closeEnd = HeroCloseEnd();
            var k = Mathf.Clamp01(u / WalkS);
            var at = Ground(Vector3.Lerp(_walkFrom, _meet, Mathf.SmoothStep(0f, 1f, k)));
            var toBipe = Flat(_bipeSpot - _meet, -_toSpawn);
            var yaw = Quaternion.LookRotation(k < 1f ? Flat(_meet - _walkFrom, -_toSpawn) : toBipe).eulerAngles.y;
            Stand(at, yaw);
            var avatar = Avatar();
            if (_bipe != null) _bipe.Stage(_bipeSpot, at + Vector3.up * 0.9f);
            if (u >= WalkS && Once("arrive"))
            {
                Sfx(Cue.BipeHappy, 0.5f);
                var e = CutsceneEmote.Create(_root, TieTo(_game.Player.Body, 1.15f, 0.45f), "heart", closeEnd - WalkS + 0.4f);
                if (e != null) _emotes.Add(e);
            }
            if (u >= closeEnd && Once("ask") && _bipe != null)
            {
                var e = CutsceneEmote.Create(_root, TieTo(_bipe.transform, 0.55f, 0.55f), "gear", ShotLength(4) - u + 6f);
                if (e != null) _emotes.Add(e);
                Sfx(Cue.Bloop, 0.5f);
            }
            if (avatar != null && u >= WalkS) avatar.Glance(_bipe != null ? _bipe.transform.position : _restCenter, 1f);
            var head = avatar != null && avatar.HeadAnchor != null ? avatar.HeadAnchor.position : at + Vector3.up * 0.95f;
            var bipeFace = (_bipe != null ? _bipe.transform.position : _bipeSpot) + Vector3.up * BipeFaceUpM;
            var side = Vector3.Cross(Vector3.up, toBipe);
            if (Vector3.Dot(side, _meetDir) < 0f) side = -side;
            if (u < WalkS)
            {
                // Plano médio dos dois: o herói chega, o Bipe espera na frente da nave.
                var mid = Vector3.Lerp(at, _bipeSpot, 0.5f) + Vector3.up * 0.55f;
                var c = Ease(u / WalkS);
                var want = mid + _meetDir * Mathf.Lerp(5.2f, 4.2f, c) + Vector3.up * 0.6f;
                _subject = mid;
                _pose = CutsceneCamera.Aim(Clear(mid, want, true), mid);
            }
            else if (u < closeEnd)
            {
                // Close do herói, olhando para o Bipe (a câmera fica do lado do Bipe).
                var c = Ease((u - WalkS) / (closeEnd - WalkS));
                var want = head + toBipe * CloseHeroM + side * Mathf.Lerp(0.75f, 0.6f, c) + Vector3.up * 0.05f;
                _subject = head;
                _pose = CutsceneCamera.Aim(Clear(head, want, true), head - Vector3.up * 0.12f);
            }
            else
            {
                // Por cima do ombro do herói: o Bipe grande, na frente da nave, com o balão ao lado.
                var c = Ease((u - closeEnd) / (ShotLength(4) - closeEnd));
                var want = head - toBipe * 1.1f + side * 0.75f + Vector3.up * 0.25f;
                var look = Vector3.Lerp(bipeFace, head, 0.25f) + Vector3.up * 0.1f;
                _subject = bipeFace;
                _pose = CutsceneCamera.Aim(Clear(look, Vector3.Lerp(want, want + toBipe * 0.5f, c), true), look);
            }
        }

        // Tomada 6: os dois de frente, o Bipe olha para o caminho; a câmera sobe por trás e mostra a engrenagem lá longe.
        private void EnterPath()
        {
            // De que lado a câmera fica na conversa: o que tiver céu e campo atrás dos dois (menos muro de pedra).
            _frontDir = SkyDir(_meet, Vector3.zero, 3.5f, _toGear, true, FrontFacingWeight);
            Stand(_meet, Quaternion.LookRotation(_frontDir).eulerAngles.y);
            var across = Vector3.Cross(Vector3.up, _frontDir);
            if (_bipe != null)
            {
                // Ao lado do herói, visto de frente pela câmera (nunca escondido atrás dele).
                var at = _meet + across * 0.95f + _frontDir * 0.3f + Vector3.up * 0.75f;
                _bipe.transform.position = at;
                _bipe.Stage(at, at + _frontDir * 3f);
            }
            _glintLamp = Lamp("GearGlint", _root, _gear + Vector3.up * 1.2f, Gold, 6f, 3f);
            // Farol dourado em cima da engrenagem: de longe a criança vê onde ela está.
            _beacon = Art.Part(PrimitiveType.Cylinder, _root, Vector3.zero, new Vector3(BeaconWidthM, BeaconHeightM * 0.5f, BeaconWidthM), Gold).transform;
            _beacon.position = _gear + Vector3.up * (BeaconHeightM * 0.5f + 0.6f);
            var big = Art.Soft(PecaMesh.Gear(), _root, _gear + Vector3.up * 1.6f, GearColor).transform;
            big.localScale = Vector3.one * 2.2f;
            _beaconGear = big;
        }

        private Vector3 _frontDir;
        private const float FrontFacingWeight = 30f;
        private const float TurnS = 0.5f;               // tomada 6: o giro dos dois para o caminho   // tomada 6: o caminho pesa pouco; o fundo aberto manda

        private void Path(float u, float dt)
        {
            _glintT -= dt;
            if (_glintT <= 0f)
            {
                _glintT = GlintEveryS;
                Sparkle.Play(_root, _gear + Vector3.up * 0.8f, 8);
            }
            if (_glintLamp != null) _glintLamp.intensity = 2f + Mathf.Sin(u * 6f) * 1.5f;
            if (_beaconGear != null) _beaconGear.Rotate(0f, 120f * dt, 0f, Space.World);
            if (_beacon != null) _beacon.localScale = new Vector3(BeaconWidthM, BeaconHeightM * 0.5f, BeaconWidthM) * (1f + Mathf.Sin(u * 6f) * 0.12f);
            if (u > 0.8f && Once("point")) Sfx(Cue.Chime, 0.35f);
            var avatar = Avatar();
            var side = Vector3.Cross(Vector3.up, _toGear);
            var mid = _meet + side * 0.45f + Vector3.up * 0.7f;
            // De frente enquanto os dois conversam (o Bipe pede, o herói responde "Ajudo, sim!"); depois a câmera sobe.
            var frontEnd = Mathf.Max(FrontEndS, VoiceLeadS[5] + _talk.ShotSeconds(5) + 0.3f);
            if (u < frontEnd)
            {
                // De frente: os dois grandes, olhando para o caminho (para além da câmera).
                var bipeLine = _talk.First(5, Narration.Bipe);
                if (Once("pathbubble") && _bipe != null)
                {
                    var until = bipeLine != null ? VoiceLeadS[5] + bipeLine.End + 0.2f : frontEnd;
                    var e = CutsceneEmote.Create(_root, TieTo(_bipe.transform, 0.55f, -0.55f), "star", until - u);
                    if (e != null) _emotes.Add(e);
                }
                if (_talk.Started && _talk.Speaker == Narration.Hero && Once("pathhero"))
                {
                    var e = CutsceneEmote.Create(_root, TieTo(_game.Player.Body, 1.15f, 0.5f), "check", frontEnd - u + 0.3f);
                    if (e != null) _emotes.Add(e);
                    Sfx(Cue.Bloop, 0.4f);
                }
                // Os dois de frente para a câmera enquanto conversam (o herói olha para a lente, não para o caminho).
                if (avatar != null) avatar.Glance(_meet + _frontDir * 3f + Vector3.up * 1f, 1f);
                Stand(_meet, Quaternion.LookRotation(_frontDir).eulerAngles.y);
                var c = Ease(u / frontEnd);
                var across = Vector3.Cross(Vector3.up, _frontDir);
                if (_talk.Speaker == Narration.Hero && avatar != null && avatar.HeadAnchor != null)
                {
                    // O herói fala: close do rosto dele, de frente para a câmera.
                    var face = avatar.HeadAnchor.position;
                    avatar.Glance(face + _frontDir * 3f, 1f);
                    _subject = face;
                    _pose = CutsceneCamera.Aim(Clear(face, face + _frontDir * CloseHeroM - across * 0.35f + Vector3.up * 0.05f, true), face - Vector3.up * 0.12f);
                    return;
                }
                // Lente baixa olhando um pouco para cima: mais céu no alto do quadro, menos muro atrás.
                var want = mid + _frontDir * Mathf.Lerp(3.3f, 2.9f, c) - across * 0.3f - Vector3.up * 0.15f;
                _subject = mid;
                _pose = CutsceneCamera.Aim(Clear(mid, want, true), mid + Vector3.up * 0.3f);
                return;
            }
            // Depois da conversa os dois viram para o caminho (giro curto) e a câmera sobe por trás.
            {
                var turn = Ease(Mathf.Clamp01((u - frontEnd) / TurnS));
                var yaw = Mathf.LerpAngle(Quaternion.LookRotation(_frontDir).eulerAngles.y, _heroYaw, turn);
                Stand(_meet, yaw);
                if (avatar != null) avatar.Glance(_gear, turn);
                if (_bipe != null) _bipe.Stage(_bipe.transform.position, Vector3.Lerp(_bipe.transform.position + _frontDir * 3f, _gear + Vector3.up, turn));
            }
            // Por trás e de cima: a câmera sobe e mostra o caminho até a engrenagem com o farol.
            var k = Ease((u - frontEnd) / (ShotLength(5) - frontEnd));
            var awaySide = Vector3.Dot(side, _restCenter - _meet) > 0f ? -side : side;   // a câmera fica do lado sem a nave
            var from = _meet - _toGear * 2.6f + awaySide * 1.2f + Vector3.up * 1.5f;
            var to = _meet - _toGear * 5.5f + awaySide * 2.2f + Vector3.up * 3.8f;
            var camAt = Clear(_meet + Vector3.up * 1.2f, Vector3.Lerp(from, to, k), true);
            var look = Vector3.Lerp(_meet + Vector3.up * 1f + _toGear * 2.5f, Vector3.Lerp(_meet, _gear, 0.4f) + Vector3.up * 1f, k);
            _subject = _meet + Vector3.up;
            _pose = CutsceneCamera.Aim(camAt, look);
        }

        // ---------- fim ----------

        private void BeginReturn()
        {
            if (_returning) return;
            _returning = true;
            _returnT = 0f;
            _talk.Stop();
            Sfx(Cue.SceneClose, 0.35f);
            Teardown();
            _game.Camera?.Follow(_game.Player);
            _game.Camera?.Snap();
        }

        // Devolve a fase como estava: a nave no lugar, o herói no encontro olhando o caminho, o céu e a neblina da fase.
        private void Teardown()
        {
            if (_rocket != null)
            {
                var rt = _rocket.transform;
                rt.gameObject.SetActive(true);
                rt.SetPositionAndRotation(_rocketPos, _rocketRot);
                rt.localScale = Vector3.one;
                if (_ship != null) { _ship.localPosition = _shipLocalPos; _ship.localRotation = _shipLocalRot; }
            }
            if (_grabPoint != null) Destroy(_grabPoint.gameObject);
            if (_flame != null) Destroy(_flame.gameObject);
            if (_alarm != null) Destroy(_alarm.gameObject);
            _grabPoint = null; _flame = null; _alarm = null; _handRim = null; _handRed = null; _hand = null;
            foreach (var e in _emotes) e.Destroy();
            _emotes.Clear();
            _ties.Clear();
            _lights?.Destroy();
            _lights = null;
            if (_fogKept) { Shader.SetGlobalVector(FogRangeId, _keptFog); _fogKept = false; }
            if (_levelDome != null) _levelDome.gameObject.SetActive(true);
            if (_root != null) Destroy(_root.gameObject);
            _root = null;
            _stars = null; _starRoot = null; _planet = null;
            SpaceSky(false);
            _dizzy = null;
            _heroHidden = false;
            if (_game.Player?.Body != null)
            {
                Hero(true);
                Stand(_meet, _heroYaw);
            }
            if (_bipe != null)
            {
                _bipe.gameObject.SetActive(true);
                _bipe.BalloonHeld = false;
                _bipe.Stage(null, null);
            }
            _skip?.Show(false);
        }

        private void Finish()
        {
            _frames?.Flush();
            _frames = null;
            Playing = false;
            _returning = false;
            _shot = -1;
            _frame?.Destroy();
            _frame = null;
            _skip?.Destroy();
            _skip = null;
            var cam = _game.Camera?.Camera;
            if (cam != null && _savedFov > 0f) cam.fieldOfView = _savedFov;
            // A criança anda logo que a câmera volta (quem precisar segurar de novo, segura).
            if (_game.Player != null) _game.Player.Frozen = false;
            _game.Pause.Release(this);
            var done = _done;
            _done = null;
            done?.Invoke();
        }

        private void OnDestroy()
        {
            if (_fogKept) Shader.SetGlobalVector(FogRangeId, _keptFog);
        }

        // ---------- ajudas ----------

        private float ShotLength(int shot) => _starts[shot + 1] - _starts[shot];

        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

        private bool Once(string key) => _fired.Add(key);

        private bool Fired(string key) => _fired.Contains(key);

        private void Sfx(string cue, float volume) => _game.Audio?.Play(cue, null, volume);

        // Em pé no chão como no jogo (corpo a pele do CharacterController acima): colado, as botas afundam e tremem.
        private void Stand(Vector3 ground, float yaw) => _game.Player.Teleport(ground + Vector3.up * FilmKit.FootLift(_game.Player.Body), yaw);

        private PlayerAvatar Avatar() => _game.Player?.Body != null ? _game.Player.Body.GetComponentInChildren<PlayerAvatar>(true) : null;

        // Luz de ponto: at é local de parent, ou do mundo quando parent é o cenário do filme.
        private Light Lamp(string name, Transform parent, Vector3 at, Color color, float range, float intensity)
        {
            var lamp = new GameObject(name).AddComponent<Light>();
            lamp.transform.SetParent(parent, false);
            if (parent == _root) lamp.transform.position = at; else lamp.transform.localPosition = at;
            lamp.type = LightType.Point; lamp.color = color; lamp.range = range; lamp.intensity = intensity;
            return lamp;
        }

        // Âncora de balão ao lado de quem fala, do lado da tela que side pede (positivo = direita da câmera).
        private Transform TieTo(Transform who, float up, float side)
        {
            var anchor = Child("BubbleTie", _root, who.position, true);
            _ties.Add(new Tie { Anchor = anchor, Who = who, Up = up, Side = side });
            return anchor;
        }

        // O balão da cena fica 1,35 m acima da âncora vazia (altura padrão do ator mais a folga): a âncora desconta isso.
        private const float EmoteLiftM = 1.35f;

        private void Ties(Camera cam)
        {
            var right = cam.transform.right;
            for (var i = _ties.Count - 1; i >= 0; i--)
            {
                var tie = _ties[i];
                if (tie.Anchor == null || tie.Who == null) { _ties.RemoveAt(i); continue; }
                tie.Anchor.position = tie.Who.position + Vector3.up * (tie.Up - EmoteLiftM) + right * tie.Side;
            }
        }

        private static Vector3 Flat(Vector3 v, Vector3 fallback)
        {
            v.y = 0f;
            if (v.sqrMagnitude < 1e-4f) { v = fallback; v.y = 0f; }
            return v.sqrMagnitude < 1e-4f ? Vector3.forward : v.normalized;
        }

        private static Transform Child(string name, Transform parent, Vector3 at, bool world = false)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            if (world) t.position = at; else t.localPosition = at;
            return t;
        }

        // Chão embaixo do ponto (fora a criança e a nave); sem chão, o próprio ponto.
        private Vector3 Ground(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 20f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            var y = p.y;
            foreach (var h in hits)
            {
                if (Ignored(h.collider)) continue;
                if (h.distance < best) { best = h.distance; y = h.point.y; }
            }
            return new Vector3(p.x, y, p.z);
        }

        // A câmera não entra em árvore nem parede: para antes do primeiro obstáculo entre o assunto e ela.
        // solid: a nave também barra a câmera (para quem está fora dela; de dentro, o raio sairia batendo nela).
        private Vector3 Clear(Vector3 subject, Vector3 want, bool solid = false)
        {
            var dir = want - subject;
            var dist = dir.magnitude;
            if (dist < 0.01f) return want;
            // Esfera, não raio: pega também o barranco ao lado da lente, que o plano de corte próximo atravessaria.
            var hits = Physics.SphereCastAll(subject, CamRadiusM, dir / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            var near = dist;
            foreach (var h in hits)
            {
                // Distância zero é a esfera já encostada no começo (o chão sob o assunto): não é obstáculo no caminho.
                if (h.distance <= 0.001f || Ignored(h.collider, solid)) continue;
                near = Mathf.Min(near, h.distance - CamPadM);
            }
            return subject + dir / dist * Mathf.Max(Mathf.Min(1.2f, dist), near);
        }

        private bool Ignored(Collider c, bool solidRocket = false)
        {
            var t = c.transform;
            var body = _game.Player?.Body;
            if (body != null && t.IsChildOf(body)) return true;
            if (_bipe != null && t.IsChildOf(_bipe.transform)) return true;
            return !solidRocket && _rocket != null && t.IsChildOf(_rocket.transform);
        }

        private Vector3 NearestGear(Vector3 from)
        {
            var best = from - _toSpawn * 18f;
            var bestD = float.MaxValue;
            foreach (var g in _game.LevelRoot.GetComponentsInChildren<Gear>())
            {
                var d = (g.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = g.transform.position; }
            }
            return best;
        }

        // Céu do espaço: a câmera limpa com azul quase preto e o domo de dia da fase some.
        private void SpaceSky(bool on)
        {
            var cam = _game.Camera?.Camera;
            if (cam == null) return;
            if (on && !_clearKept)
            {
                _savedClear = cam.clearFlags; _savedBack = cam.backgroundColor; _clearKept = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = SpaceColor;
            }
            else if (!on && _clearKept)
            {
                cam.clearFlags = _savedClear; cam.backgroundColor = _savedBack; _clearKept = false;
            }
        }

        // De que lado do assunto a câmera fica (direção do assunto para ela): espaço livre na frente da lente e,
        // atrás do assunto, o fundo mais longe (céu e árvores, não o paredão). across: o eixo dos atores, que a
        // câmera deve olhar de lado (zero = qualquer direção).
        private Vector3 SkyDir(Vector3 center, Vector3 across, float needM, Vector3 facing = default, bool solid = false, float facingWeight = 80f)
        {
            const int Samples = 24;
            const float BackMaxM = 90f;
            var from = center + Vector3.up * 1.2f;
            var best = _toSpawn;
            var bestScore = float.MinValue;
            for (var i = 0; i < Samples; i++)
            {
                var d = Quaternion.Euler(0f, i * 360f / Samples, 0f) * Vector3.forward;
                var room = Reach(from, d, needM + 1f, solid);
                var behind = (-d + Vector3.up * 0.14f).normalized;   // um pouco para cima: paredão alto conta, chão não
                var back = Reach(from, behind, BackMaxM);
                var score = back + (room >= needM ? 60f : room * 4f);
                if (across.sqrMagnitude > 0f) score -= Mathf.Abs(Vector3.Dot(d, across.normalized)) * 25f;
                if (facing.sqrMagnitude > 0f) score += Mathf.Min(0.5f, Vector3.Dot(d, facing.normalized)) * facingWeight;   // vê o rosto de quem olha para lá
                if (score > bestScore) { bestScore = score; best = d; }
            }
            return best;
        }

        private float Reach(Vector3 from, Vector3 dir, float max, bool solid = false)
        {
            var near = max;
            foreach (var h in Physics.RaycastAll(from, dir, max, ~0, QueryTriggerInteraction.Ignore))
                if (!Ignored(h.collider, solid)) near = Mathf.Min(near, h.distance);
            return near;
        }

        // Esconde ou mostra o desenho do herói (o corpo e a câmera continuam no lugar).
        private void Hero(bool visible)
        {
            var avatar = Avatar();
            if (avatar != null) avatar.SetVisible(visible);
        }

        private static Transform DizzyStars(Transform parent)
        {
            var t = new GameObject("Dizzy").transform;
            t.SetParent(parent, false);
            for (var i = 0; i < 3; i++)
            {
                var a = i * 120f * Mathf.Deg2Rad;
                Art.Part(PrimitiveType.Sphere, t, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.38f, Vector3.one * 0.13f, Yellow);
            }
            return t;
        }
    }
}
