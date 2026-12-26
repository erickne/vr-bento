using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Toca as cenas de história de uma fase (cutscenes.json): espera o gatilho, pausa o mundo, tranca a criança,
    /// move a câmera pelas tomadas, faz as ações dos atores, toca a fala do Bipe e devolve tudo como estava.
    /// Cada cena toca uma vez por perfil (IsSeen/MarkSeen ligam no save) e só conta como vista quando acaba ou é pulada:
    /// a que a fase interrompeu toca de novo. Um botão apertado de novo pula depois de 2 s de cena vista.
    /// O relógio da cena só anda com a tela no ar e nunca pula mais que IntroClock.MaxStepSeconds num quadro travado
    /// (o primeiro quadro da cena monta adereços e carrega a fala); a fala começa junto com ele.
    /// Roda depois da câmera de terceira pessoa (ordem 1000) para a pose da cena valer naquele quadro.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class CutsceneDirector : MonoBehaviour
    {
        /// <summary>Segundos de cena antes de um botão poder pular.</summary>
        public const float SkipAfterSeconds = 2f;
        // Depois do gatilho: a vitória da missão soa primeiro; começo de missão quase na hora.
        private const float StingerVolume = 0.4f;         // 0 a 1: vinheta de abrir e fechar a cena
        private const float ActionVolume = 0.45f;         // 0 a 1: som de cada ação (fica por baixo da narração)
        private const float ShakeVolume = 0.6f;           // 0 a 1: o tremor (grave, mas sem susto)
        private const float AfterEndDelaySeconds = 1.2f;
        private const float AfterStartDelaySeconds = 0.3f;
        private const float WaitVoiceMaxSeconds = 8f;     // a fala que já tocava acaba; mais que isso, a cena entra
        private const float EstablishSeconds = 2.5f;     // cena com falantes: a primeira tomada do autor abre a cena antes da primeira fala
        private const float ClosingSeconds = 1.8f;        // e a última fecha depois da última fala
        private const float SpeakMinM = 2.4f, SpeakMaxM = 7f, SpeakPerHeight = 3f;   // close de quem fala: distância pela altura dele
        private const float SpeakBackOkM = 14f, SpeakBackLookM = 40f, SpeakTurnMaxDeg = 48f, SpeakTurnStepDeg = 12f, SpeakTurnCostM = 0.12f;   // fundo livre atrás do falante; quanto a lente pode girar
        private const float StageStepDeg = 30f, StageGroundUpM = 2f, StageGroundDownM = 6f, StageGroundTolM = 2f, StageBackM = 10f;   // palco livre: passo do giro, sonda do chão e fundo livre atrás dos atores
        private const float SpeakYawDeg = 18f, SpeakUpPerHeight = 0.85f;               // um pouco de lado e de cima, de frente: o chão aparece e o paredão sai do fundo
        private const float LineGapSeconds = 0.6f;        // pausa entre uma fala e a próxima (fala devagar, sem atropelar)
        private const float VoiceTailSeconds = 0.8f;      // respiro depois da fala antes de acabar
        private const float EnterBlendSeconds = 0.9f;     // a câmera sai da criança
        private const float WallMarginM = 0.4f;           // a câmera para isto antes de uma parede entre ela e o alvo
        private const float WallMinDistM = 1.2f;          // nem a parede traz a câmera mais perto do alvo que isto
        private const float FrameMaxTargetM = 9f;         // alvo mais alto que isto (fábrica, arena) enquadra como se tivesse isto
        private const float PanAnchorUpM = 0.5f;          // de onde, acima do meio da criança, a panorâmica mede a parede
        private const float HeadFraction = 0.8f;          // o "alto do alvo": esta fração da meia altura acima do meio dele
        private const float CrowdUpM = 0.6f;              // meio do corpo de um ator, acima do pé dele
        private const float CornerFraction = 0.7f;        // os cantos de cima do alvo: esta fração da meia largura para cada lado
        // Câmera "autor" (como antes do cartão 108): giro que foge de tampa e de ator na lente.
        private const float CrowdClearM = 0.7f;           // a criança, o Bipe ou outro ator mais perto que isto da linha da câmera tampa
        private const float CrowdLensM = 2.4f;            // ...mas só perto da lente; perto do alvo ele faz parte da cena
        private const float CrowdMaxBodyM = 1.5f;         // meia largura máxima contada de um ator grande
        private static readonly float[] ClassicYawDeg = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };   // graus em volta do alvo
        private static readonly float[] ClassicMidSample = { 0.5f };
        private static readonly float[] ClassicOrbitSamples = { 0f, 0.5f, 1f };
        private const float DefaultFovDeg = 60f;          // sem câmera (teste): campo de visão vertical padrão
        private const float TerrainSizeM = 6f;            // peça maior que isto com a câmera dentro é chão/morro, não tampa
        private const float HideMaxM = 14f;               // só some na cena o que é menor que isto (casa, viga, árvore; nunca o chão)
        private const int WallHits = 16;                  // quantos toques o raio da câmera lê de uma vez
        private const float ShotBlendSeconds = 0.6f;      // de uma tomada para a outra
        private const float SolveEaseSeconds = 0.8f;      // a re-escolha no meio da tomada (o grupo apareceu) chega nisto
        private const float CenterFollowPerSecond = 4f;   // quão depressa a câmera segue o meio do alvo que anda
        private const float ResolveSizeFactor = 1.35f;    // o alvo cresceu ou encolheu mais que isto: escolhe de novo
        private const float MemberWaitSeconds = 0.3f;     // o grupo que muda junto (três somem em fila) espera um tico
        private const float CameraBodyM = 0.3f;           // raio da câmera no teste de "dentro de coisa"
        private const float GroundProbeM = 200f;          // sem chão até aqui embaixo da câmera = embaixo do chão
        private const float SolverReachM = 35f;           // peças além disto do alvo não entram na conta
        private const float SolverMinTargetM = 0.15f;     // alvo menor que isto (sem desenho ainda) fica com o enquadramento de antes
        private const float MinCameraElevationDeg = -4f;  // a câmera escolhida nunca olha de baixo
        private const float MaxCameraElevationDeg = 50f;
        /// <summary>Segundos que a câmera leva para voltar para trás da criança no fim.</summary>
        public const float ReturnSeconds = 1.2f;
        private const float FirstPersonReturnSeconds = 0.3f;
        private const float FrameInSeconds = 0.5f;        // faixas de cinema entrando e saindo
        /// <summary>Segundos de espera parada (cena com hold) antes de um aperto poder valer: ninguém pula sem querer.</summary>
        public const float ReadyIgnoreSeconds = 0.5f;
        // Bipe na primeira pessoa: entre a criança e o alvo, na altura dos olhos.
        private const float BipePointAheadM = 1.6f;
        private const float BipePointUpM = 1.1f;
        // Ações
        private const float WaveHopM = 0.22f;
        private const float WaveHz = 2.2f;
        private const float WaveRollDegrees = 12f;
        private const float RunAwayDefaultM = 9f;
        private const float ShakeDefaultM = 0.12f;
        private const float ShakeHz = 9f;
        private const float GlowRangeM = 5f;
        private const float GlowIntensity = 3f;
        private const float MoveGroundUpM = 1f, MoveGroundTolM = 0.4f, MoveGroundDownM = 4f;   // move: sonda do chão (acima, tolerância no começo, abaixo)
        private const float GroundProbeUpM = 4f;
        private const float GroundProbeDownM = 12f;
        private static readonly Color GlowColor = new Color(1f, 0.85f, 0.4f);
        // Acabamento de cinema
        private const float DriftPosM = 0.05f;            // a câmera flutua um tico, como na mão
        private const float DriftTurnDeg = 0.35f;
        private const float LandVolume = 0.25f;
        private const float EmoteVolume = 0.35f;
        private const float DustEverySeconds = 0.22f;     // poeirinha atrás de quem anda no chão
        private const float EmoteLiftM = 0.2f;

        private GameContext _game;
        private CutsceneBook _book = new CutsceneBook();
        private string _story = "";
        private string _levelId = "";
        private LevelInstance _level;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly HashSet<string> _seenHere = new HashSet<string>();
        private readonly List<CutsceneDef> _queue = new List<CutsceneDef>();
        private readonly List<float> _queueDelay = new List<float>();
        private AudioSource _source;
        private float _waitedVoice;

        // A cena que toca
        private CutsceneDef _def;
        private float _t;
        private float _duration;
        private float[] _shotStart = Array.Empty<float>();
        private float[] _shotLength = Array.Empty<float>();
        private int _shot = -1;
        private bool _shotFallback;
        private Transform _shotTarget;
        private readonly List<Renderer> _shotParts = new List<Renderer>();
        private readonly List<Renderer> _scenery = new List<Renderer>();
        // O lugar da câmera que o solver escolheu (no meio da tomada), de onde ele veio (re-escolha mistura) e quando.
        private readonly CutsceneShotSolver _solver = new CutsceneShotSolver();
        private readonly CutsceneShotSolver.Request _ask = new CutsceneShotSolver.Request();
        private bool _solvedOk;
        private CutsceneShotSolver.Spot _solved;
        private CutsceneShotSolver.Spot _solvedFrom;
        private CutsceneShotSolver.Spot _rawMid;      // a tomada do autor, sem enquadrar, no meio (em volta do alvo de então)
        private float _solveAt;
        private float _solveAspect;
        private int _solveMembers;
        private float _solveSize;
        private Vector3 _center;                      // meio do alvo, seguido devagar (nada de pulo a cada quadro)
        private bool _groundCheck;
        private bool _classic;                        // tomada com cam "autor": a câmera de antes do cartão 108
        private float _classicYaw;                    // giro em volta do alvo escolhido no começo da tomada "autor"
        private bool _solveSkip;                      // o alvo desta tomada não serve ao solver: enquadra como antes
        private bool _cut, _cutKnown;                 // esta tomada entra cortando seco (a passagem atravessaria algo)
        private readonly Collider[] _overlap = new Collider[8];
        private readonly List<Transform> _members = new List<Transform>();
        private bool _dying;          // o diretor está sendo destruído: nada de mexer em objetos que também estão
        private readonly List<Renderer> _hidden = new List<Renderer>();
        private readonly List<Renderer> _covering = new List<Renderer>();
        private Vector3 _shotPoint;
        private Pose _shotFrom;
        private Pose _pose;
        private Pose _enterFrom;
        private Vector3 _hero;
        private Vector3 _heroForward;
        private Vector3 _sceneForward;
        private bool _firstPerson;
        private bool _returning;
        private float _returnT;
        private float _returnLength;
        private bool _savedFrozen;
        private bool _savedHeld;
        private bool _wasDown;
        // Relógio da cena (cartão 117): espera a tela, corta quadro travado; a fala espera ele começar.
        private readonly IntroClock _clock = new IntroClock();
        private readonly List<(AudioClip clip, string who, string name)> _voice = new List<(AudioClip, string, string)>();
        private int _voiceNext;           // a próxima fala a tocar
        private float _voiceWait;         // espera antes dela (s de cena)
        private string _speaker = "";     // quem fala agora
        private CutsceneShot[] _shots = Array.Empty<CutsceneShot>();   // as tomadas desta cena: as do autor, ou com um close por falante
        private float _voiceLeft;        // quanto falta da fala que toca (s de cena)
        private string _speaking = "";    // o áudio que toca agora
        private bool _completed;          // acabou ou foi pulada (só então vai para o save como vista)
        private string _endWhy = "";
        private string _skipBy = "";
        private float _beganReal, _beganScaled;
        private int _beganFrame;
        private bool _shotOne;
        private Transform _props;
        private readonly RaycastHit[] _wallHits = new RaycastHit[WallHits];
        private readonly Dictionary<string, Transform> _named = new Dictionary<string, Transform>();
        private readonly Dictionary<Transform, Saved> _touched = new Dictionary<Transform, Saved>();
        private Act[] _acts = Array.Empty<Act>();
        private float _shake;
        private float _shakeLeft;
        private CutsceneFrame _frame;
        private CutsceneSpotlight _spot;
        private CutsceneLights _lights;
        private readonly List<CutsceneEmote> _emotes = new List<CutsceneEmote>();
        private bool _moodOn;
        private float _dustAt;
        // Cena montada no código (cartão 113, entrada do chefão): sem save, sem fala, atores dados de fora, e pode ficar parada no fim.
        private bool _custom, _holding;
        // Cartão 122: a cena entra e sai por uma troca de tela. _token invalida a troca que ficou para trás (Clear, Abort).
        private bool _entering, _leaving;
        private CutsceneDef _enteringDef;
        private int _token;
        private float _holdT, _holdAge;
        private readonly Dictionary<string, Transform> _extra = new Dictionary<string, Transform>();
        private readonly HashSet<string> _bossSeen = new HashSet<string>();

        private struct Saved { public Vector3 Position; public Quaternion Rotation; public Vector3 Scale; public bool Active; }

        private struct Act
        {
            public bool Started, Done;
            public Transform Actor;
            public Vector3 From, To;
            public Quaternion Rotation, RotationTo;
            public Vector3 Scale;
            public Light Light;
            public Rig Rig;
            public bool ModeSet;
            public bool OnGround;   // move: o ator começa no chão e continua nele (o chão sobe e desce, ele não flutua nem afunda)
        }

        /// <summary>Lê o texto de Resources (os testes trocam). Devolve null se não há.</summary>
        public Func<string, string> TextLoader { get; set; } = path => Resources.Load<TextAsset>(path)?.text;
        /// <summary>Carrega o áudio da fala (os testes trocam por um gerado no código).</summary>
        public Func<string, AudioClip> ClipLoader { get; set; } = path => Resources.Load<AudioClip>(path);
        /// <summary>A historinha de onde saem as falas (pasta narration).</summary>
        public string Story => _story;
        /// <summary>O save já tem esta cena como vista?</summary>
        public Func<string, bool> IsSeen { get; set; }
        /// <summary>Marca a cena como vista no save (chamado quando ela acaba ou é pulada; interrompida não conta).</summary>
        public Action<string> MarkSeen { get; set; }
        /// <summary>Outra voz falando agora: a cena espera ela acabar (até WaitVoiceMaxSeconds).</summary>
        public Func<bool> VoiceBusy { get; set; }
        /// <summary>Outro filme (abertura, capítulo) passando: a fila espera inteira, sem limite de tempo.</summary>
        public Func<bool> Held { get; set; }
        /// <summary>Onde o Bipe está (alvo "bipe").</summary>
        public Func<Transform> Bipe { get; set; }
        /// <summary>Manda o Bipe para um lugar olhando para outro; (null, null) devolve ele à criança.</summary>
        public Action<Vector3?, Vector3?> StageBipe { get; set; }
        /// <summary>Mostra um ícone no balão do Bipe (sem texto).</summary>
        public Action<string> BipeIcon { get; set; }
        /// <summary>Monta um adereço pelo tipo, com o pé na origem de parent olhando para +Z; null = um enfeite simples.</summary>
        public Func<string, Transform, GameObject> BuildProp { get; set; }
        /// <summary>Uma cena começou (já marcada como vista).</summary>
        public event Action<CutsceneDef> Started;
        /// <summary>Uma cena acabou e tudo voltou (câmera atrás da criança, mundo andando).</summary>
        public event Action<CutsceneDef> Ended;

        /// <summary>Só para testes: quantas vezes o relógio da cena anda mais rápido que o do jogo (não mexe no tempo do jogo).</summary>
        public float ClockSpeed { get; set; } = 1f;
        /// <summary>Só para fotos e testes: largura/altura da tela para a conta do enquadramento (0 = a da câmera).</summary>
        public float AspectOverride { get; set; }
        /// <summary>As luzes de cinema da cena (null no visual antigo ou fora da cena).</summary>
        public CutsceneLights Lights => _lights;
        /// <summary>Quantos balões de ícone existem agora.</summary>
        public int EmoteCount => _emotes.Count;
        /// <summary>A música de tensão está ligada pela cena.</summary>
        public bool MoodOn => _moodOn;
        /// <summary>Quantas tomadas a cena que toca tem (já esticadas para a duração dela).</summary>
        public int ShotCount => _def != null ? _shotStart.Length : 0;
        /// <summary>Quando a tomada i começa, em segundos de cena.</summary>
        public float ShotStart(int i) => i >= 0 && i < _shotStart.Length ? _shotStart[i] : 0f;
        /// <summary>Quanto a tomada i dura, em segundos de cena.</summary>
        public float ShotLength(int i) => i >= 0 && i < _shotLength.Length ? _shotLength[i] : 0f;
        /// <summary>O livro de cenas da historinha atual.</summary>
        public CutsceneBook Book => _book;
        /// <summary>A cena que toca agora (null se nenhuma).</summary>
        public CutsceneDef Current => _def;
        /// <summary>Uma cena toca (inclui a volta da câmera).</summary>
        public bool Playing => _def != null;
        /// <summary>Tocando ou com cena esperando a vez: as outras falas esperam.</summary>
        public bool Busy => _def != null || _queue.Count > 0 || _entering;
        /// <summary>A fala da cena está tocando (a música abaixa e o Bipe mexe a boca).</summary>
        public bool Talking => _def != null && !_returning && _speaker != "";
        /// <summary>Quem está falando agora (bipe, heroi, ...); vazio se ninguém.</summary>
        public string Speaker => Talking ? _speaker : "";
        /// <summary>O nome do áudio que toca agora (null se nenhum).</summary>
        public string SpeakingClip => Talking ? _speaking : null;
        /// <summary>O áudio da fala de agora (null se ninguém) e o segundo em que está.</summary>
        public AudioClip SpeakingAudio => Talking ? _source.clip : null;
        public float SpeakingTime => Talking ? _source.clip.length - _voiceLeft : 0f;
        /// <summary>É o Bipe quem fala agora (ele mexe a boca só nas falas dele).</summary>
        public bool BipeTalking => Talking && (string.IsNullOrEmpty(_speaker) || _speaker == Narration.Bipe);
        /// <summary>Segundos de cena desde o começo (relógio da cena).</summary>
        public float Elapsed => _t;
        /// <summary>Quanto a cena dura (o maior entre seconds e a fala mais o respiro).</summary>
        public float Duration => _duration;
        /// <summary>A câmera está voltando para trás da criança.</summary>
        public bool Returning => _returning;
        /// <summary>A pose que a cena deu à câmera neste quadro (terceira pessoa).</summary>
        public Pose CameraPose => _pose;
        /// <summary>A cena está mexendo na câmera (terceira pessoa; na primeira pessoa nunca).</summary>
        public bool DrivesCamera => _def != null && !_firstPerson;
        /// <summary>A luz de destaque da primeira pessoa (null fora dela).</summary>
        public CutsceneSpotlight Spotlight => _spot;
        /// <summary>As faixas de cinema (null fora da cena ou na primeira pessoa).</summary>
        public CutsceneFrame Frame => _frame;
        /// <summary>Quantos alvos não foram achados e viraram "a criança e o Bipe".</summary>
        public int Fallbacks { get; private set; }
        /// <summary>Quantas cenas tocaram desde que foi criado.</summary>
        public int PlayedCount { get; private set; }
        /// <summary>A cena de hold chegou ao fim e espera ReleaseHold.</summary>
        public bool Holding => _holding;
        /// <summary>Segundos de espera parada em que ninguém mexeu no menu (zera se o menu abre): o aperto só vale depois de ReadyIgnoreSeconds.</summary>
        public float HoldSeconds => _holdT;
        /// <summary>Passou o tempo de ignorar e o menu de pausa não está na frente: um aperto vale como "pronto".</summary>
        public bool HoldReady => _holding && _holdT >= ReadyIgnoreSeconds;
        /// <summary>Verdadeiro quando outra tela (o menu de pausa) está na frente: a espera não conta e o aperto é dela.</summary>
        public Func<bool> HoldBlocked { get; set; }
        /// <summary>A cena que toca foi montada no código (PlayCustom).</summary>
        public bool CustomPlaying => (_def != null || _entering) && _custom;

        /// <summary>Cria o diretor sob parent.</summary>
        public static CutsceneDirector Create(GameContext game, Transform parent)
        {
            var go = new GameObject("CutsceneDirector");
            go.transform.SetParent(parent, false);
            var director = go.AddComponent<CutsceneDirector>();
            director._game = game;
            director._source = go.AddComponent<AudioSource>();
            director._source.playOnAwake = false;
            director._source.spatialBlend = 0f;
            return director;
        }

        /// <summary>Volume da fala (0..1).</summary>
        public float Volume { get => _source.volume; set => _source.volume = Mathf.Clamp01(value); }

        /// <summary>Troca de historinha: lê o cutscenes.json dela.</summary>
        public void UseStory(string story)
        {
            _story = story ?? "";
            UseBook(CutsceneBook.FromJson(TextLoader?.Invoke(Cutscene.Path(_story))), _story);
        }

        /// <summary>Usa este livro (testes e UseStory).</summary>
        public void UseBook(CutsceneBook book, string story = null)
        {
            _book = book ?? new CutsceneBook();
            if (story != null) _story = story;
        }

        /// <summary>A fase começou: escuta os gatilhos dela (para tudo da fase anterior).</summary>
        public void UseLevel(string levelId, LevelInstance level)
        {
            Clear();
            _levelId = levelId ?? "";
            _level = level;
            if (_game?.Events == null) return;
            _subs.Add(_game.Events.Subscribe<MissionStepStarted>(e => { if (e.Step == 0) Trigger(Cutscene.MissionStart, e.Mission, null); }));
            _subs.Add(_game.Events.Subscribe<MissionCompleted>(e => Trigger(Cutscene.MissionEnd, e.Mission, null)));
            _subs.Add(_game.Events.Subscribe<LevelCompleted>(e => { if (e.Level == _levelId) Trigger(Cutscene.LevelEnd, null, null); }));
            _subs.Add(_game.Events.Subscribe<Collected>(e => Trigger(Cutscene.Event, null, "collect:" + e.Kind)));
            _subs.Add(_game.Events.Subscribe<Signal>(e => Trigger(Cutscene.Event, null, "signal:" + e.Name)));
            _subs.Add(_game.Events.Subscribe<ZoneEntered>(e => Trigger(Cutscene.Event, null, "zone:" + e.Zone)));
            _subs.Add(_game.Events.Subscribe<CheckpointReached>(e => Trigger(Cutscene.Event, null, "checkpoint:" + e.Id)));
            _subs.Add(_game.Events.Subscribe<VillainCaptured>(e => Trigger(Cutscene.Event, null, "capture:" + e.Look)));
            Trigger(Cutscene.LevelStart, null, null);
        }

        /// <summary>Saiu da fase: para a cena na hora (sem volta suave) e esquece a fila.</summary>
        public void Clear()
        {
            foreach (var s in _subs) s.Dispose();
            _subs.Clear();
            _queue.Clear();
            _queueDelay.Clear();
            _token++; _entering = false; _enteringDef = null; _leaving = false;   // a troca que esperava não roda mais
            if (_def != null) { if (!_completed) _endWhy = "a fase saiu (Clear)"; Finish(); }
            _level = null;
        }

        /// <summary>Toca a cena id (depois da que toca), se ainda não foi vista. Devolve se entrou na fila.</summary>
        public bool Play(string id)
        {
            var def = _book.Find(id);
            if (def == null || Seen(def.id) || _queue.Contains(def) || _def == def || _enteringDef == def) return false;
            _queue.Add(def);
            _queueDelay.Add(0f);
            return true;
        }

        /// <summary>
        /// Toca já uma cena montada no código (a entrada de um chefão): não passa pela fila, não vai para o save e não tem fala.
        /// actors dá nomes a peças da fase (viram "prop:nome"). Devolve falso, sem mexer em nada, se outra cena toca ou espera.
        /// </summary>
        public bool PlayCustom(CutsceneDef def, IDictionary<string, Transform> actors, Action whenBegun = null)
        {
            if (def == null || _def != null || _entering || _queue.Count > 0 || _game?.Player?.Body == null) return false;
            _custom = true;
            _extra.Clear();
            if (actors != null) foreach (var pair in actors) if (pair.Value != null) _extra[pair.Key] = pair.Value;
            // O chefão chega por um recorte torto (cartão 122); whenBegun roda quando a cena de fato começa, com a tela coberta.
            if (EnterScene(def, TransitionKind.Boss, whenBegun)) return true;
            _custom = false;
            _extra.Clear();
            return false;
        }

        // Começa a cena dentro de uma troca de tela. Devolve falso (nada mudou) se outra troca está andando.
        private bool EnterScene(CutsceneDef def, TransitionKind kind, Action whenBegun = null)
        {
            var token = ++_token;
            _entering = true;
            _enteringDef = def;
            var accepted = _game.Transit(kind, () =>
            {
                if (token != _token) return;
                _entering = false;
                _enteringDef = null;
                Begin(def);
                whenBegun?.Invoke();
            });
            if (!accepted) { _entering = false; _enteringDef = null; }
            return accepted;
        }

        // A cena sai por um fade: com a tela coberta a câmera já volta ao jogo (sem a volta suave). A cena do chefão mantém a dela.
        private void LeaveScene()
        {
            var t = _game?.Transition;
            if (_custom || _leaving || t == null || !t.Enabled) { BeginReturn(); return; }
            var token = _token;
            _leaving = true;
            if (t.Run(TransitionKind.Cut, () =>
                {
                    if (token != _token) return;
                    _leaving = false;
                    BeginReturn();
                    Finish();
                })) return;
            _leaving = false;
            BeginReturn();
        }

        /// <summary>Uma cena com hold que chegou ao fim acaba: bordas saem e a câmera volta para trás da criança.</summary>
        public void ReleaseHold()
        {
            if (_def == null || _returning || !_def.hold) return;
            _holding = false;
            End("liberada (ReleaseHold)");
            BeginReturn();
        }

        /// <summary>Para uma cena montada no código na hora, sem volta suave (a fase saiu do ar com ela tocando). Devolve tudo como estava.</summary>
        public void Abort()
        {
            _token++; _entering = false; _enteringDef = null; _leaving = false;
            if (_def != null && _custom) { _endWhy = "Abort"; Finish(); }
        }

        /// <summary>Esta fase e esta arena já tiveram a entrada do chefão tocada nesta sessão? (não vai para o save)</summary>
        public bool BossIntroduced(string key) => _bossSeen.Contains(_levelId + "/" + key);

        /// <summary>Marca a entrada do chefão desta arena como já tocada nesta sessão.</summary>
        public void MarkBossIntroduced(string key) => _bossSeen.Add(_levelId + "/" + key);

        /// <summary>Pula a cena (só depois de SkipAfterSeconds). Devolve se pulou.</summary>
        public bool Skip()
        {
            if (_def == null || _returning || _t < SkipAfterSeconds || _def.hold) return false;
            End("pulada (Skip)");
            LeaveScene();
            return true;
        }

        /// <summary>A cena já foi vista neste perfil?</summary>
        public bool Seen(string id) => _seenHere.Contains(id) || (IsSeen != null && IsSeen(id));

        private void Trigger(string trigger, string mission, string key)
        {
            foreach (var def in _book.scenes)
            {
                if (def == null || def.level != _levelId || def.trigger != trigger) continue;
                if ((trigger == Cutscene.MissionStart || trigger == Cutscene.MissionEnd) && def.mission != mission) continue;
                if (trigger == Cutscene.Event && !GoalKey.Matches(def.@event, key)) continue;
                if (Seen(def.id) || _queue.Contains(def) || _def == def) continue;
                _queue.Add(def);
                _queueDelay.Add(trigger == Cutscene.MissionStart || trigger == Cutscene.LevelStart ? AfterStartDelaySeconds : AfterEndDelaySeconds);
            }
        }

        private void Update()
        {
            if (_def == null)
            {
                if (_queue.Count == 0 || _entering) return;
                if (Held != null && Held()) return;
                var dt = Time.deltaTime * Mathf.Max(0f, ClockSpeed);
                _queueDelay[0] -= dt;
                if (_queueDelay[0] > 0f) return;
                // A fala que já tocava acaba primeiro (as da fila esperam a cena).
                if (VoiceBusy != null && VoiceBusy() && _waitedVoice < WaitVoiceMaxSeconds) { _waitedVoice += dt; return; }
                _waitedVoice = 0f;
                var next = _queue[0];
                _queue.RemoveAt(0);
                _queueDelay.RemoveAt(0);
                if (_game?.Player?.Body == null) return;
                _custom = false;
                // Troca de tela andando (entrada de fase): a cena espera na fila a vez dela.
                if (!EnterScene(next, TransitionKind.Cut)) { _queue.Insert(0, next); _queueDelay.Insert(0, 0f); }
                return;
            }

            var step = _clock.Tick(Time.deltaTime, IntroClock.ScreenReady) * Mathf.Max(0f, ClockSpeed);
            if (_clock.Started && !_returning && !_leaving) PlayVoice(step);
            if (DebugCapture.On && !_shotOne && _t >= 1f) { _shotOne = true; DebugCapture.SceneShot(_def.id + " +1 s"); }
            // O menu de pausa libera a criança ao fechar: numa cena montada ela continua parada até o fim.
            if (_custom && _game?.Player != null) _game.Player.Frozen = true;
            if (_leaving) return;
            if (_returning)
            {
                _returnT += step;
                _frame?.Show(1f - _returnT / FrameInSeconds);
                if (_returnT >= _returnLength) Finish();
                return;
            }

            _t += step;
            // Cartão 126: cena que trava (tela que nunca fica pronta, relógio parado) ou quebra sai pelo caminho do pulo.
            _wallT += Time.unscaledDeltaTime;
            if (!_def.hold && _wallT > _duration + StuckSeconds) { Broke("passou do tempo", null); End("passou do tempo"); LeaveScene(); return; }
            _frame?.Show(_t / FrameInSeconds);
            if (_shakeLeft > 0f) _shakeLeft -= step;
            if (!_def.hold && SkipPressed() && _t >= SkipAfterSeconds) { End("pulada pelo botão " + _skipBy); LeaveScene(); return; }
            try
            {
                RunActions();
                RunMood();
                StepEmotes(step);
            }
            catch (System.Exception e) { Broke("tomada", e); End("quebrou"); LeaveScene(); return; }
            if (_t < _duration) return;
            if (!_def.hold) { End("acabou"); LeaveScene(); return; }
            // Hold: o relógio da cena para no fim (a última tomada fica como está) e a espera conta à parte.
            _t = _duration;
            _holding = true;
            _holdAge += step;
            _holdT = HoldBlocked != null && HoldBlocked() ? 0f : _holdT + step;
        }

        private float _wallT;
        private const float PropLiftM = 0.012f;
        /// <summary>Tempo além do planejado (s, relógio de verdade) em que uma cena sem hold se encerra sozinha.</summary>
        private const float StuckSeconds = 15f;

        private void Broke(string where, System.Exception e)
        {
            var line = $"cena {_def?.id} quebrou ({where}): {e?.GetType().Name} {e?.Message}";
            DebugCapture.Info(line);
            Debug.LogWarning(e != null ? line + "\n" + e.StackTrace : line);
        }

        private void LateUpdate()
        {
            if (_def == null || _game?.Player?.Body == null) return;
            if (_firstPerson) { FirstPersonLook(); return; }
            var cam = _game.Camera?.Camera;
            if (_returning)
            {
                // A câmera de terceira pessoa já se pôs atrás da criança neste quadro: só misturamos até lá.
                var rig = cam != null ? new Pose(cam.transform.position, cam.transform.rotation) : _pose;
                Apply(cam, CutsceneCamera.Blend(_pose, rig, _returnT / _returnLength));
                return;
            }
            _pose = ShotPose();
            if (_shot == 0 && _t < EnterBlendSeconds) _pose = CutsceneCamera.Blend(_enterFrom, _pose, _t / EnterBlendSeconds);
            var shaken = Drift(_pose);
            _lights?.Follow(LightSubject(), shaken, Time.deltaTime * Mathf.Max(0f, ClockSpeed));
            if (_shakeLeft > 0f)
            {
                var k = _t * ShakeHz;
                shaken.position += new Vector3(Mathf.PerlinNoise(k, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, k) - 0.5f, 0f) * (2f * _shake);
            }
            Apply(cam, shaken);
        }

        private static void Apply(Camera cam, Pose pose)
        {
            if (cam != null) cam.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        // ---------- começo e fim ----------

        private void Begin(CutsceneDef def)
        {
            _def = def;
            // Nesta sessão não repete; no save, só quando acabar (Finish).
            if (!_custom) _seenHere.Add(def.id);
            _clock.Restart();
            _completed = false;
            _endWhy = "";
            _shotOne = false;
            _beganReal = Time.realtimeSinceStartup;
            _beganScaled = Time.time;
            _beganFrame = Time.frameCount;
            PlayedCount++;
            _t = 0f;
            _wallT = 0f;
            _holding = false;
            _holdT = 0f;
            _holdAge = 0f;
            _returning = false;
            _wasDown = true;   // o botão que disparou o gatilho não pula
            _named.Clear(); _scenery.Clear();
            foreach (var pair in _extra) _named[pair.Key] = pair.Value;
            _touched.Clear();
            _shake = 0f;
            _shakeLeft = 0f;

            var player = _game.Player;
            _hero = player.Center;
            _heroForward = player.Body.forward;
            _firstPerson = _game.Camera != null && _game.Camera.FirstPerson;
            _savedFrozen = player.Frozen;
            _savedHeld = player.Held;
            player.Frozen = true;
            // No ar não cai durante a cena (nada de queda nem de "pega" enquanto a câmera passeia).
            if (!player.Grounded) player.Held = true;

            _game.Pause.Hold(this, KeepAlive(def));

            var root = _game.LevelRoot != null ? _game.LevelRoot : transform;
            _props = new GameObject("CutsceneProps").transform;
            _props.SetParent(root, false);

            // Cena montada no código só tem voz se trouxer falas (apresentação das missões); as tomadas dela ficam como foram escritas.
            var voice = _custom && def.lines.Length == 0 ? 0f : LoadVoice(def);
            var plan = voice > 0f && !_custom ? PlanSpeakers(def) : null;
            _duration = Mathf.Max(def.seconds, voice > 0f ? (plan != null ? EstablishSeconds + voice + ClosingSeconds : voice + VoiceTailSeconds) : 0f, SkipAfterSeconds + 0.5f);
            if (plan != null) { _voiceWait = EstablishSeconds; LayoutSpeakers(def, plan); }
            else { _shots = def.shots; Schedule(def); }
            _sceneForward = def.shots.Length > 0 && Resolve(def.shots[0].target, out var p, out _)
                ? CutsceneCamera.SceneForward(_hero, _heroForward, p)
                : CutsceneCamera.SceneForward(_hero, _heroForward, _hero);
            if (def.stageFree) _sceneForward = FreeStage(def, _sceneForward);
            _acts = new Act[def.actions.Length];

            var cam = _game.Camera?.Camera;
            _enterFrom = cam != null ? new Pose(cam.transform.position, cam.transform.rotation) : CutsceneCamera.Hero(0f, _hero, _heroForward, BipePoint());
            _pose = _enterFrom;
            _shot = -1;
            if (_firstPerson) _spot = new CutsceneSpotlight(_props);
            else
            {
                _frame = new CutsceneFrame(transform);
                _lights = CutsceneLights.Create(_props, Grafico.Effective(_game));
            }
            _moodOn = false;
            _dustAt = 0f;
            // Os adereços do instante zero já existem quando a primeira tomada procura o alvo.
            RunActions();
            NextShot();
            Sfx(Cue.SceneOpen, StingerVolume);
            if (DebugCapture.On)
            {
                DebugCapture.Scene("cena começou id=" + def.id + (_custom ? " (montada no código)" : "") + " fase=" + _levelId
                                   + " duracao=" + _duration.ToString("0.00") + " s fala=" + (voice > 0f ? voice.ToString("0.00") + " s em " + _voice.Count + " falas" : "nenhuma")
                                   + " hold=" + def.hold);
                DebugCapture.SceneShot(def.id + " começo", 0.1f);
            }
            Started?.Invoke(def);
        }

        // Carrega as falas da cena (uma por personagem, ou o áudio único) e devolve o tempo que elas pedem, com as pausas.
        // Fala sem áudio é pulada: a cena nunca fica presa esperando um arquivo que não existe.
        private float LoadVoice(CutsceneDef def)
        {
            _voice.Clear();
            _voiceNext = 0;
            _voiceWait = 0f;
            _speaker = "";
            if (def.lines.Length == 0)
            {
                var one = ClipLoader?.Invoke(Narration.ClipPath(_story, def.Clip));
                if (one != null) _voice.Add((one, Narration.Bipe, def.Clip));
            }
            else
                foreach (var line in def.lines)
                {
                    var clip = line != null && !string.IsNullOrEmpty(line.clip) ? ClipLoader?.Invoke(Narration.ClipPath(_story, line.clip)) : null;
                    if (clip != null) _voice.Add((clip, string.IsNullOrEmpty(line.speaker) ? Narration.Bipe : line.speaker, line.clip));
                }
            var total = 0f;
            foreach (var v in _voice) total += v.clip.length;
            return _voice.Count == 0 ? 0f : total + LineGapSeconds * (_voice.Count - 1);
        }

        // Toca as falas em fila, com uma pausa entre elas. A primeira começa no mesmo quadro que o relógio da cena:
        // um quadro travado não deixa a voz na frente da imagem.
        // O Bipe é do App; aqui mexem a boca a criança e os atores da cena. Quem não está em cena é só voz.
        private Transform SpeakerActor(string who)
        {
            if (who == Narration.Hero) return _game.Player?.Body;
            if (who == Narration.Bipe) return null;
            var prop = PropOf(_def, who == Narration.Capuz ? CapuzNames : who == Narration.Magma ? MagmaNames : new[] { who });
            if (prop == null)
                foreach (var a in _def.actions)
                    if (a != null && a.act == Cutscene.ActSpawn && a.prop == (who == Narration.Capuz ? "hooded" : who)) { prop = a.name; break; }
            return prop != null && _named.TryGetValue(prop, out var actor) ? actor : null;
        }

        private void PlayVoice(float step)
        {
            if (_speaker != "") Boca.Fala(SpeakerActor(_speaker), _source.clip, _source.clip.length - _voiceLeft);
            // O fim da fala conta no relógio da cena (não no do áudio): a pausa e a próxima fala andam com a imagem.
            if (_speaker != "")
            {
                _voiceLeft -= step;
                if (_voiceLeft > 0f) return;
                _speaker = ""; _speaking = ""; _voiceWait = LineGapSeconds;
            }
            if (_voiceNext >= _voice.Count) return;
            _voiceWait -= step;
            if (_voiceWait > 0f) return;
            var next = _voice[_voiceNext++];
            _source.clip = next.clip;
            _speaker = next.who;
            _speaking = next.name;
            _voiceLeft = next.clip.length;
            _source.Play();
        }

        // Som de cena: sem posição (a câmera está longe da criança) e baixo, para a narração ficar por cima.
        private void Sfx(string cue, float volume) => _game.Audio?.Play(cue, null, volume);

        private void BeginReturn()
        {
            if (_returning) return;
            _returning = true;
            _returnT = 0f;
            _returnLength = _firstPerson ? FirstPersonReturnSeconds : ReturnSeconds;
            _source.Stop();
            _speaker = ""; _speaking = "";
            Sfx(Cue.SceneClose, StingerVolume);
            if (_moodOn) { _moodOn = false; _game.Audio?.Battle(false); }
            ClearEmotes();
            _lights?.Destroy();
            _lights = null;
            StageBipe?.Invoke(null, null);
            // Os atores voltam para onde estavam e os adereços somem antes da câmera chegar de volta.
            Unhide();
            Restore();
            if (_props != null) Destroy(_props.gameObject);
            _props = null;
            _spot = null;
            // A câmera de terceira pessoa se põe atrás da criança; o LateUpdate mistura até ela.
            _game.Camera?.Follow(_game.Player);
            _game.Camera?.Snap();
        }

        // Por que a cena acaba: só "acabou" e "pulada" contam como vista.
        private void End(string why)
        {
            _completed = true;
            _endWhy = why;
        }

        private void Finish()
        {
            if (!_returning) BeginReturn();
            var def = _def;
            if (def != null && !_custom && _completed) MarkSeen?.Invoke(def.id);
            if (DebugCapture.On && def != null)
            {
                DebugCapture.Scene("cena acabou id=" + def.id + " motivo=" + (_completed ? _endWhy : "interrompida (" + (_endWhy.Length > 0 ? _endWhy : "?") + ")")
                                   + " relogioCena=" + _t.ToString("0.00") + " s de " + _duration.ToString("0.00")
                                   + " tempoJogo=" + (Time.time - _beganScaled).ToString("0.00") + " s tempoReal=" + (Time.realtimeSinceStartup - _beganReal).ToString("0.00")
                                   + " s quadros=" + (Time.frameCount - _beganFrame) + " vista=" + (!_custom && _completed));
                DebugCapture.SceneShot(def.id + " fim");
            }
            _def = null;
            _returning = false;
            _holding = false;
            _holdT = 0f;
            _custom = false;
            _extra.Clear();
            _frame?.Destroy();
            _frame = null;
            _acts = Array.Empty<Act>();
            var player = _game.Player;
            if (player != null)
            {
                player.Frozen = _savedFrozen;
                player.Held = _savedHeld;
            }
            _game.Pause.Release(this);
            Ended?.Invoke(def);
        }

        private List<Transform> KeepAlive(CutsceneDef def)
        {
            if (def.keepAlive.Length == 0) return null;
            var keep = new List<Transform>();
            foreach (var spec in def.keepAlive)
                if (Resolve(spec, out _, out var t) && t != null) keep.Add(t);
            return keep;
        }

        private void Restore()
        {
            foreach (var a in _acts) if (a.Light != null) Destroy(a.Light.gameObject);
            foreach (var pair in _touched)
            {
                var t = pair.Key;
                if (t == null) continue;
                t.localPosition = pair.Value.Position;
                t.localRotation = pair.Value.Rotation;
                t.localScale = pair.Value.Scale;
                if (!_dying) t.gameObject.SetActive(pair.Value.Active);   // na saída do jogo o objeto também está sendo destruído
            }
            _touched.Clear();
        }

        private bool SkipPressed()
        {
            var f = _game.Input != null ? _game.Input.Frame : default;
            var down = f.JumpPressed || f.UsePressed || f.InteractPressed || f.ActionPressed || f.SwitchToolPressed || f.PausePressed;
            var pressed = down && !_wasDown;
            if (pressed && DebugCapture.On)
                _skipBy = (f.JumpPressed ? "pulo " : "") + (f.UsePressed ? "usar " : "") + (f.InteractPressed ? "interagir " : "") + (f.ActionPressed ? "acao " : "")
                          + (f.SwitchToolPressed ? "ferramenta " : "") + (f.PausePressed ? "pausa " : "") + "(" + (_game.Input?.Device.ToString() ?? "?") + ")";
            _wasDown = down;
            return pressed;
        }

        // ---------- tomadas ----------

        // As tomadas se esticam (ou encolhem) para encher a cena inteira.
        private void Schedule(CutsceneDef def)
        {
            var n = Mathf.Max(1, _shots.Length);
            _shotStart = new float[n];
            _shotLength = new float[n];
            var total = 0f;
            foreach (var s in _shots) total += Mathf.Max(0.1f, s.seconds);
            var scale = _shots.Length > 0 && total > 0f ? _duration / total : 1f;
            var at = 0f;
            for (var i = 0; i < n; i++)
            {
                var len = _shots.Length > 0 ? Mathf.Max(0.1f, _shots[i].seconds) * scale : _duration;
                _shotStart[i] = at;
                _shotLength[i] = len;
                at += len;
            }
        }

        private void NextShot()
        {
            _shotFrom = _pose;
            _shot++;
            // a troca de tomada fica muda (cartão 124): o sopro de ar que tocava aqui era o chiado da cena
            var shot = CurrentShot();
            _shotFallback = shot == null || !Resolve(shot.target, out _shotPoint, out _shotTarget);
            if (_shotFallback)
            {
                if (shot != null) Fallbacks++;
                _shotPoint = _hero;
                _shotTarget = null;
            }
            _classic = shot != null && (shot.cam == Cutscene.CamAuthor || _def.cam == Cutscene.CamAuthor);
            Parts(_shotFallback ? null : _shotTarget, _classic ? null : shot?.also);
            _solvedOk = false;
            _solveSkip = false;
            _cutKnown = false;
            // Entre quem fala o corte é seco (como no cinema): a câmera não atravessa a cena de um falante para o outro.
            if (shot != null && shot.type == Cutscene.ShotSpeak) { _cutKnown = true; _cut = true; }
            _classicYaw = 0f;
            if (_firstPerson) PointAt(_shotPoint, true);
            else if (_classic) { if (!_shotFallback) _classicYaw = ClassicYaw(shot); }
            else if (!_shotFallback && shot != null) Solve(shot, true);
        }

        // ---------- onde a câmera fica (look, closeup, orbit) ----------

        private static bool Solvable(CutsceneShot shot) =>
            shot.type == Cutscene.ShotLook || shot.type == Cutscene.ShotCloseup || shot.type == Cutscene.ShotOrbit;

        // Alvo que o solver sabe enquadrar: nem um ponto (sem desenho) nem um mundo inteiro (o mapa, a arena).
        private static bool SolverSized(Bounds box)
        {
            var big = Mathf.Max(box.size.x, Mathf.Max(box.size.y, box.size.z));
            return big > SolverMinTargetM && Mathf.Max(box.size.x, box.size.z) <= HideMaxM;
        }

        // Escolhe o lugar da câmera da tomada (uma vez no começo; de novo quando o grupo muda, o alvo muda de tamanho
        // ou a tela muda de formato). snap: vai direto; senão mistura do lugar de agora em SolveEaseSeconds.
        private void Solve(CutsceneShot shot, bool snap)
        {
            if (!Solvable(shot) || !TargetBox(out var box)) { _solvedOk = false; return; }
            // Um mundo inteiro (o mapa, a arena): enquadra como antes. Um ponto (ainda nascendo): tenta no quadro seguinte.
            if (Mathf.Max(box.size.x, box.size.z) > HideMaxM) { _solvedOk = false; _solveSkip = true; return; }
            if (!SolverSized(box)) { _solvedOk = false; return; }
            var fov = _game.Camera?.Camera != null ? _game.Camera.Camera.fieldOfView : DefaultFovDeg;
            var aspect = Aspect();
            var height = Mathf.Min(FrameMaxTargetM, Mathf.Max(box.size.y, Mathf.Max(box.size.x, box.size.z) * 0.6f));
            var width = Mathf.Min(FrameMaxTargetM, Mathf.Max(box.size.x, box.size.z));
            var rawMid = CutsceneCamera.Shot(shot.type, 0.5f, _hero, _heroForward, BipePoint(), _shotPoint, shot.dist, shot.lift);
            var authored = CutsceneCamera.Frame(rawMid, shot.type, box.center, height, fov, shot.fill, aspect, width);

            var q = _ask;
            q.Subject = box;
            q.Members.Clear();
            foreach (var m in _members) { var mb = ActorBox(m); if (mb.size.sqrMagnitude > 1e-4f) q.Members.Add(mb); }
            if (q.Members.Count == 0) q.Members.Add(box);
            q.Group = shot.also.Length > 0 && q.Members.Count > 1;
            q.Fill = shot.fill;
            q.Travel = Travel(_shotTarget);
            // Re-escolha no meio da tomada: o "autor" passa a ser onde a câmera está (nada de dar a volta no alvo).
            q.Authored = snap || !_solvedOk ? authored : CutsceneShotSolver.PoseOf(CurrentSpot(), box.center);
            q.Look = shot.type == Cutscene.ShotLook;
            q.LineFrom = _hero;
            q.LineTo = box.center;
            q.FovDeg = fov;
            q.Aspect = aspect;
            q.Bar = _firstPerson ? 0f : CutsceneFrame.BarFraction;
            // De que lado da linha estava a câmera: a tomada anterior (ou, re-escolhendo, a de agora).
            q.PreviousSide = _shot > 0 || !snap ? CutsceneShotSolver.Side(q, (snap ? _shotFrom : _pose).position) : 0;
            // A tomada anda (a volta gira, o closeup chega perto): confere a tampa no começo, no meio e no fim.
            var mid = CutsceneShotSolver.SpotOf(rawMid.position, box.center);
            q.Motion.Clear();
            foreach (var at in MotionSamples)
            {
                var s = CutsceneShotSolver.SpotOf(CutsceneCamera.Shot(shot.type, at, _hero, _heroForward, BipePoint(), _shotPoint, shot.dist, shot.lift).position, box.center);
                q.Motion.Add(new CutsceneShotSolver.Spot
                {
                    Yaw = Mathf.DeltaAngle(mid.Yaw, s.Yaw),
                    Elevation = s.Elevation - mid.Elevation,
                    Distance = s.Distance / Mathf.Max(0.1f, mid.Distance),
                });
            }

            GatherPieces(box);
            _groundCheck = Physics.Raycast(authored.position, Vector3.down, GroundProbeM, ~0, QueryTriggerInteraction.Ignore);
            _solver.SolidBetween = SolidBetween;
            _solver.BadCamera = BadCamera;
            var result = _solver.Solve(q);
#if BENTO_CAMERA_LOG
            if (BadCamera(authored.position))
            {
                var hits = Physics.OverlapSphereNonAlloc(authored.position, CameraBodyM, _overlap, ~0, QueryTriggerInteraction.Ignore);
                var names = "";
                for (var i = 0; i < hits; i++) if (!Cast(_overlap[i].transform)) names += _overlap[i].name + " ";
                Debug.Log($"CAMERA-RUIM {_def?.id} s{_shot} em {authored.position}: {names}chao={_groundCheck}");
            }
            {
                var chosen = CutsceneShotSolver.PoseOf(result.Spot, box.center).position;
                var hitNames = "";
                foreach (var from in new[] { box.center, box.center + Vector3.up * box.extents.y * 0.7f })
                {
                    var d = chosen - from;
                    var n = Physics.RaycastNonAlloc(from, d.normalized, _wallHits, d.magnitude, ~0, QueryTriggerInteraction.Ignore);
                    for (var i = 0; i < n; i++) if (!Cast(_wallHits[i].transform)) hitNames += _wallHits[i].transform.name + "@" + _wallHits[i].distance.ToString("0.0") + " ";
                }
                if (hitNames.Length > 0) Debug.Log($"CAMERA-PAREDE {_def?.id} s{_shot}: {hitNames}");
            }
            Debug.Log($"CAMERA {_def?.id} s{_shot} {shot.type} autor={result.AuthoredCost:0.00} escolha={result.Cost:0.00} {(result.KeptAuthored ? "autor" : "nova")} giro={Mathf.DeltaAngle(CutsceneShotSolver.SpotOf(authored.position, box.center).Yaw, result.Spot.Yaw):0} formato={aspect:0.00} caixa={box.size} membros={q.Members.Count} pecas={_solver.Pieces.Count}\n  autor: {_solver.Explain(q, CutsceneCamera.Aim(authored.position, box.center), CutsceneShotSolver.SpotOf(authored.position, box.center))}\n  nova: {_solver.Explain(q, CutsceneShotSolver.PoseOf(result.Spot, box.center), CutsceneShotSolver.SpotOf(authored.position, box.center))}");
#endif
            var now = _solvedOk ? CurrentSpot() : result.Spot;
            _solvedFrom = snap ? result.Spot : now;
            _solved = result.Spot;
            _solveAt = _t;
            _rawMid = mid;
            _solveAspect = aspect;
            _solveMembers = MemberSet();
            _solveSize = box.size.magnitude;
            if (snap || !_solvedOk) _center = box.center;
            _solvedOk = true;
        }

        private static readonly float[] MotionSamples = { 0f, 0.5f, 1f };

        private CutsceneShotSolver.Spot CurrentSpot() =>
            CutsceneShotSolver.Blend(_solvedFrom, _solved, (_t - _solveAt) / SolveEaseSeconds);

        // As peças em volta do alvo: enfeites do cenário (cada desenho), os atores, a criança e o Bipe (uma caixa cada).
        private void GatherPieces(Bounds box)
        {
            var pieces = _solver.Pieces;
            pieces.Clear();
            if (_scenery.Count == 0 && _game.LevelRoot != null)
                foreach (var r in _game.LevelRoot.GetComponentsInChildren<MeshRenderer>()) _scenery.Add(r);
            var reach = new Bounds(box.center, Vector3.one * (2f * SolverReachM));
            var player = _game.Player?.Body;
            var bipe = Bipe?.Invoke();
            foreach (var r in _scenery)
            {
                if (r == null || (!r.enabled && !_hidden.Contains(r)) || !r.gameObject.activeInHierarchy || _shotParts.Contains(r)) continue;
                var t = r.transform;
                if ((player != null && t.IsChildOf(player)) || (bipe != null && t.IsChildOf(bipe)) || (_props != null && t.IsChildOf(_props))) continue;
                var b = r.bounds;
                if (!reach.Intersects(b)) continue;
                // Peça enorme (chão, morro, muralha) fica com a física: a caixa dela é larga demais para dizer que tampa.
                var huge = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) > HideMaxM;
                pieces.Add(new CutsceneShotSolver.Piece { Box = b, Kind = huge ? CutsceneShotSolver.Kind.Solid : CutsceneShotSolver.Kind.Decor });
            }
            foreach (var actor in _named.Values)
            {
                if (actor == null || actor == _shotTarget || _members.Contains(actor) || !actor.gameObject.activeInHierarchy) continue;
                if (actor == player || actor == bipe) continue;
                var b = ActorBox(actor);
                if (b.size.sqrMagnitude < 1e-4f || !reach.Intersects(b)) continue;
                pieces.Add(new CutsceneShotSolver.Piece { Box = b, Kind = CutsceneShotSolver.Kind.Actor });
                // Quem anda nesta tomada (o fogo indo para a toca) também conta onde vai parar.
                var go = Travel(actor);
                if (go.sqrMagnitude > 0.01f)
                    pieces.Add(new CutsceneShotSolver.Piece { Box = new Bounds(b.center + go, b.size), Kind = CutsceneShotSolver.Kind.Actor });
            }
            foreach (var lens in new[] { player, bipe })
            {
                if (lens == null || lens == _shotTarget || _members.Contains(lens)) continue;
                var b = ActorBox(lens);
                if (b.size.sqrMagnitude < 1e-4f) continue;
                // O Bipe que voa nesta tomada passa rápido pela lente: conta onde ele vai ficar.
                var go = Travel(lens);
                if (go.sqrMagnitude > 0.01f) b.center += go;
                pieces.Add(new CutsceneShotSolver.Piece { Box = b, Kind = CutsceneShotSolver.Kind.Lens });
            }
        }

        // A criança, o Bipe, os adereços e o próprio alvo não são parede.
        private bool Cast(Transform t)
        {
            var player = _game.Player?.Body;
            var bipe = Bipe?.Invoke();
            if ((player != null && t.IsChildOf(player)) || (bipe != null && t.IsChildOf(bipe)) || (_props != null && t.IsChildOf(_props))) return true;
            if (_shotTarget != null && t.IsChildOf(_shotTarget)) return true;
            foreach (var m in _members) if (m != null && t.IsChildOf(m)) return true;
            return false;
        }

        // Colisor (parede, morro, telhado) entre os dois pontos.
        private bool SolidBetween(Vector3 from, Vector3 to)
        {
            var away = to - from;
            var dist = away.magnitude;
            if (dist < 0.1f) return false;
            var n = Physics.RaycastNonAlloc(from, away / dist, _wallHits, dist, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++) if (!Cast(_wallHits[i].transform)) return true;
            return false;
        }

        // Colisor de um enfeite pequeno (cacto, árvore): com a câmera dentro, ele some (Reveal), então pode.
        private static bool Hideable(Collider c)
        {
            var r = c.GetComponent<Renderer>();
            if (r == null) r = c.GetComponentInParent<Renderer>();
            if (r == null) r = c.GetComponentInChildren<Renderer>();
            if (r == null) return false;
            var size = r.bounds.size;
            return size.x < TerrainSizeM && size.z < TerrainSizeM && Mathf.Max(size.x, Mathf.Max(size.y, size.z)) <= HideMaxM;
        }

        // O caminho da câmera de um lugar a outro passa por dentro de um ator, da criança, do Bipe ou de uma parede.
        private bool PathBlocked(Vector3 from, Vector3 to)
        {
            var away = to - from;
            var dist = away.magnitude;
            if (dist < 0.1f) return false;
            if (SolidBetween(from, to)) return true;
            var ray = new Ray(from, away / dist);
            foreach (var actor in _named.Values)
                if (actor != null && actor.gameObject.activeInHierarchy && Crosses(actor, ray, dist)) return true;
            var player = _game.Player?.Body;
            var bipe = Bipe?.Invoke();
            return (player != null && Crosses(player, ray, dist)) || (bipe != null && Crosses(bipe, ray, dist));
        }

        private static bool Crosses(Transform actor, Ray ray, float dist)
        {
            var box = ActorBox(actor);
            if (box.size.sqrMagnitude < 1e-4f) return false;
            box.Expand(2f * CameraBodyM);
            return box.IntersectRay(ray, out var at) && at < dist && !box.Contains(ray.origin);
        }

        // A câmera dentro de um colisor, ou sem chão embaixo (embaixo do morro) quando o lugar do autor tinha chão.
        private bool BadCamera(Vector3 cam)
        {
            var n = Physics.OverlapSphereNonAlloc(cam, CameraBodyM, _overlap, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++) if (!Cast(_overlap[i].transform) && !Hideable(_overlap[i])) return true;
            return _groundCheck && !Physics.Raycast(cam, Vector3.down, GroundProbeM, ~0, QueryTriggerInteraction.Ignore);
        }

        // Escolhe de novo se o grupo mudou (alguém apareceu), o alvo mudou muito de tamanho ou a tela mudou de formato.
        private void Rechoose(CutsceneShot shot, Bounds box)
        {
            if (Mathf.Abs(Aspect() - _solveAspect) > 0.01f) { Solve(shot, true); return; }
            var members = MemberSet();
            var size = box.size.magnitude;
            // Só crescer pede outra escolha: encolher é quem foge ou some (a câmera fica e assiste).
            var grew = _solveSize > 0.01f && _t - _solveAt > SolveEaseSeconds && size > _solveSize * ResolveSizeFactor;
            if ((members != _solveMembers && _t - _solveAt > MemberWaitSeconds) || grew) Solve(shot, false);
        }

        // Quem do grupo está à vista (um número que muda quando alguém some ou aparece, mesmo trocando um por outro).
        private int MemberSet()
        {
            var set = 17;
            foreach (var m in _members)
                if (m != null && ActorBox(m).size.sqrMagnitude > 1e-4f) set = set * 31 + m.GetInstanceID();
            return set;
        }

        // A pose do solver neste instante: o lugar escolhido mais o movimento que o autor pôs na tomada
        // (a volta gira, o closeup chega perto), em volta do meio do alvo seguido devagar.
        private Pose SolvedPose(CutsceneShot shot, float u, Bounds box)
        {
            var dt = Time.deltaTime * Mathf.Max(0f, ClockSpeed);
            _center = Vector3.Lerp(_center, box.center, 1f - Mathf.Exp(-CenterFollowPerSecond * dt));
            var raw = CutsceneShotSolver.SpotOf(
                CutsceneCamera.Shot(shot.type, u, _hero, _heroForward, BipePoint(), _shotPoint, shot.dist, shot.lift).position, _center);
            var spot = CurrentSpot();
            spot.Yaw += Mathf.DeltaAngle(_rawMid.Yaw, raw.Yaw);
            spot.Elevation = Mathf.Clamp(spot.Elevation + raw.Elevation - _rawMid.Elevation, MinCameraElevationDeg, MaxCameraElevationDeg);
            spot.Distance *= raw.Distance / Mathf.Max(0.1f, _rawMid.Distance);
            return CutsceneShotSolver.PoseOf(spot, _center);
        }
        // Quanto um ator ainda anda até a tomada acabar ("move" ou "runaway" que já começou ou começa durante ela).
        private Vector3 Travel(Transform who)
        {
            if (who == null || _def?.actions == null || _shot < 0 || _shot >= _shotStart.Length) return Vector3.zero;
            var ends = _shotStart[_shot] + _shotLength[_shot];
            for (var i = 0; i < _def.actions.Length; i++)
            {
                var a = _def.actions[i];
                if (a == null || (a.act != Cutscene.ActMove && a.act != Cutscene.ActRunAway) || a.at >= ends) continue;
                if (i < _acts.Length && _acts[i].Started)
                {
                    if (!_acts[i].Done && _acts[i].Actor == who) return _acts[i].To - who.position;
                    continue;
                }
                if (!Resolve(a.actor, out _, out var actor) || actor != who) continue;
                if (a.act == Cutscene.ActRunAway)
                {
                    var away = who.position - _hero;
                    away.y = 0f;
                    away = away.sqrMagnitude > 0.01f ? away.normalized : _sceneForward;
                    return away * (a.amount > 0f ? a.amount : RunAwayDefaultM);
                }
                if (Resolve(a.target, out var dest, out _)) return dest + Offset(a.offset, _sceneForward) - who.position;
            }
            return Vector3.zero;
        }

        // O alto do alvo: o que tampa a cabeça dele (viga, ponte, galho) também tampa a cena.
        private static Vector3 Head(Bounds box) => box.center + Vector3.up * (box.extents.y * HeadFraction);

        // Caixa do desenho de um ator da cena (sem desenho, um ponto no meio do corpo).
        private static Bounds ActorBox(Transform actor)
        {
            var box = new Bounds(actor.position + Vector3.up * CrowdUpM, Vector3.zero);
            var any = false;
            foreach (var r in actor.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
            return box;
        }

        // O que ainda tampa o alvo nesta pose (telhado, viga, parede de casa, árvore) some só enquanto tampa.
        private void Reveal(Vector3 focus, Vector3 cam, Vector3 head, float halfWidth = 0f, bool classic = false)
        {
            _covering.Clear();
            Covers(focus, cam, _covering);
            if (head != focus) Covers(head, cam, _covering);
            if (halfWidth > 0f)
            {
                // Viga ou ponte atravessada na frente do alto do alvo: tampa os cantos de cima sem tampar o meio.
                var across = Vector3.Cross(Vector3.up, focus - cam);
                across.y = 0f;
                if (across.sqrMagnitude > 1e-4f)
                {
                    across = across.normalized * (halfWidth * CornerFraction);
                    Covers(head + across, cam, _covering);
                    Covers(head - across, cam, _covering);
                    // E o cacto ou a árvore que corta o alvo ao meio, de lado (a câmera "autor" não olhava isto).
                    if (!classic)
                    {
                        Covers(focus + across, cam, _covering);
                        Covers(focus - across, cam, _covering);
                    }
                }
            }
            for (var i = _hidden.Count - 1; i >= 0; i--)
            {
                var r = _hidden[i];
                if (r != null && _covering.Contains(r)) continue;
                if (r != null) r.enabled = true;
                _hidden.RemoveAt(i);
            }
            foreach (var r in _covering)
            {
                var size = r.bounds.size;
                if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) > HideMaxM || _hidden.Contains(r)) continue;
                if (_props != null && r.transform.IsChildOf(_props)) continue;   // atores da cena nunca somem
                r.enabled = false;
                _hidden.Add(r);
            }
        }

        // Tudo que a cena escondeu volta.
        private void Unhide()
        {
            foreach (var r in _hidden) if (r != null) r.enabled = true;
            _hidden.Clear();
        }

        // Quantas peças do cenário tampam a linha do alvo até a câmera.
        private int Covers(Vector3 focus, Vector3 cam, List<Renderer> found = null)
        {
            var away = cam - focus;
            var dist = away.magnitude;
            if (dist < 0.1f) return 0;
            if (_scenery.Count == 0 && _game.LevelRoot != null)
                foreach (var r in _game.LevelRoot.GetComponentsInChildren<MeshRenderer>()) _scenery.Add(r);
            var ray = new Ray(focus, away / dist);
            var player = _game.Player?.Body;
            var bipe = Bipe?.Invoke();
            var n = 0;
            foreach (var r in _scenery)
            {
                if (r == null || (!r.enabled && !_hidden.Contains(r)) || !r.gameObject.activeInHierarchy || _shotParts.Contains(r)) continue;
                var t = r.transform;
                if ((player != null && t.IsChildOf(player)) || (bipe != null && t.IsChildOf(bipe))) continue;
                var b = r.bounds;
                if (b.Contains(focus)) continue;   // o alvo está dentro (chão, sala): não é tampa
                if (found != null && found.Contains(r)) continue;   // já contada pela outra linha (meio e alto do alvo)
                if (b.Contains(cam)) { if (b.size.x < TerrainSizeM && b.size.z < TerrainSizeM) { n++; found?.Add(r); } continue; }
                if (b.IntersectRay(ray, out var at) && at < dist) { n++; found?.Add(r); }
            }
            return n;
        }

        // As peças que desenham o alvo (sem fumaça nem brilho) e o grupo que entra no quadro junto: delas sai o tamanho
        // para o enquadramento. Quem do grupo ainda não apareceu na cena fica de fora.
        private void Parts(Transform target, string[] also = null)
        {
            _shotParts.Clear();
            _members.Clear();
            AddParts(target);
            if (target != null && target != _game?.Player?.Body) _members.Add(target);
            if (also == null) return;
            foreach (var spec in also)
                if (Resolve(spec, out _, out var member) && member != null)
                {
                    AddParts(member);
                    if (!_members.Contains(member)) _members.Add(member);
                }
        }

        private void AddParts(Transform target)
        {
            if (target == null || target == _game?.Player?.Body) return;
            foreach (var r in target.GetComponentsInChildren<Renderer>())
                if ((r is MeshRenderer || r is SkinnedMeshRenderer) && !_shotParts.Contains(r)) _shotParts.Add(r);
        }

        // Caixa do alvo agora (as peças andam e crescem durante a tomada). Falso sem peça visível.
        private bool TargetBox(out Bounds box)
        {
            box = default;
            var any = false;
            foreach (var r in _shotParts)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
            if (any && box.size.y > FrameMaxTargetM) box.size = new Vector3(box.size.x, FrameMaxTargetM, box.size.z);
            return any;
        }

        private CutsceneShot CurrentShot() => _shot >= 0 && _shot < _shots.Length ? _shots[_shot] : null;

        private void AdvanceShots()
        {
            while (_shot + 1 < _shotStart.Length && _t >= _shotStart[_shot + 1]) NextShot();
            if (_shotTarget != null) _shotPoint = _shotTarget.position;
        }

        private Pose ShotPose()
        {
            AdvanceShots();
            if (_classic) return ClassicShotPose();
            var shot = CurrentShot();
            var u = (_t - _shotStart[_shot]) / Mathf.Max(0.01f, _shotLength[_shot]);
            var pose = _shotFallback
                ? CutsceneCamera.Hero(u, _hero, _heroForward, BipePoint())
                : CutsceneCamera.Shot(shot.type, u, _hero, _heroForward, BipePoint(), _shotPoint, shot.dist, shot.lift);
            var focus = (_shotFallback ? _hero : _shotPoint) + Vector3.up * CutsceneCamera.TargetLookUpM;
            var head = focus;
            var halfWidth = 0f;
            if (!_shotFallback && shot != null && shot.also.Length > 0) Parts(_shotTarget, shot.also);   // o grupo anda e aparece durante a tomada
            if (!_shotFallback && shot != null && TargetBox(out var box))
            {
                var fov = _game.Camera?.Camera != null ? _game.Camera.Camera.fieldOfView : DefaultFovDeg;
                var height = Mathf.Min(FrameMaxTargetM, Mathf.Max(box.size.y, Mathf.Max(box.size.x, box.size.z) * 0.6f));
                var width = Mathf.Min(FrameMaxTargetM, Mathf.Max(box.size.x, box.size.z));
                if (!_solvedOk && !_solveSkip && Solvable(shot) && !_firstPerson) Solve(shot, true);   // o alvo só apareceu agora
                if (_solvedOk && Solvable(shot))
                {
                    Rechoose(shot, box);
                    pose = SolvedPose(shot, u, box);
                }
                else pose = CutsceneCamera.Frame(pose, shot.type, box.center, height, fov, shot.fill, Aspect(), width);
                focus = box.center;
                head = Head(box);
                halfWidth = Mathf.Max(box.extents.x, box.extents.z);
            }
            if (!_shotFallback && shot != null && shot.type == Cutscene.ShotSpeak) pose = SpeakPose(out focus, out head, out halfWidth);
            else if (_shotFallback || shot == null || shot.type == Cutscene.ShotHero) pose = CutsceneCamera.Widen(pose, _hero, Aspect());
            // A panorâmica fica parada ao lado da criança e só gira: a parede que conta é a que está entre as duas.
            // (Do alvo, que pode estar longe e atrás de um morro, a câmera ia parar encostada no morro.)
            var pan = !_shotFallback && shot != null && shot.type == Cutscene.ShotPan;
            pose = Unblock(pose, pan ? _hero + Vector3.up * PanAnchorUpM : focus);
            Reveal(focus, pose.position, head, halfWidth);
            if (shot != null && shot.lower > 0f)
            {
                var vfov = _game.Camera?.Camera != null ? _game.Camera.Camera.fieldOfView : DefaultFovDeg;
                pose.rotation = pose.rotation * Quaternion.Euler(shot.lower * vfov, 0f, 0f);
            }
            var blend = Mathf.Min(ShotBlendSeconds, _shotLength[_shot] * 0.4f);
            // A passagem de uma tomada para a outra atravessaria alguém ou uma parede: corta seco (como no cinema).
            if (_shot > 0 && !_cutKnown) { _cutKnown = true; _cut = PathBlocked(_shotFrom.position, pose.position); }
            if (_shot > 0 && !_cut && _t - _shotStart[_shot] < blend) pose = CutsceneCamera.Blend(_shotFrom, pose, (_t - _shotStart[_shot]) / blend);
            return pose;
        }

        // ---------- câmera de quem fala ----------

        // Quem fala numa cena com mais de um falante tem um close de frente: a criança e o Bipe de frente para onde eles
        // olham; o bicho, de frente para a criança (é onde ele olha). Quem não está na cena fica de fora (a câmera do autor segue).
        private static readonly string[] CapuzNames = { "capuz", "coelho" }, MagmaNames = { "rei", "quente" };

        private static string PropOf(CutsceneDef def, string[] names)
        {
            foreach (var n in names)
                foreach (var a in def.actions)
                    if (a != null && a.act == Cutscene.ActSpawn && a.name == n) return n;
            return null;
        }

        private static string SpeakerTarget(CutsceneDef def, CutsceneLine line)
        {
            if (!string.IsNullOrEmpty(line.look)) return line.look;
            var who = string.IsNullOrEmpty(line.speaker) ? Narration.Bipe : line.speaker;
            if (who == Narration.Bipe) return "bipe";
            if (who == Narration.Hero) return "hero";
            var prop = PropOf(def, who == Narration.Capuz ? CapuzNames : who == Narration.Magma ? MagmaNames : new[] { who });
            return prop == null ? null : "prop:" + prop;
        }

        // O plano dos closes: (alvo, início, duração) por falante, sem repetir o mesmo alvo em seguida. null se ninguém além
        // do Bipe e da criança tem rosto na cena (aí valem as tomadas do autor, que mostram o que a cena conta).
        private List<(string target, float start, float length)> PlanSpeakers(CutsceneDef def)
        {
            if (def.lines.Length == 0) return null;
            var plan = new List<(string target, float start, float length)>();
            var at = EstablishSeconds;
            var named = false;
            for (var i = 0; i < _voice.Count; i++)
            {
                var line = i < def.lines.Length ? def.lines[i] : null;
                var length = _voice[i].clip.length + (i + 1 < _voice.Count ? LineGapSeconds : 0f);
                var target = line == null ? null : SpeakerTarget(def, line);
                if (target != null && target != "bipe" && target != "hero") named = true;
                // Sem rosto na cena (o Rei Magma é só a voz): o close anterior continua.
                if (plan.Count > 0 && (target == null || plan[plan.Count - 1].target == target))
                    plan[plan.Count - 1] = (plan[plan.Count - 1].target, plan[plan.Count - 1].start, plan[plan.Count - 1].length + length);
                else plan.Add((target, at, length));
                at += length;
            }
            return named ? plan : null;
        }

        // As tomadas: a primeira do autor abre, um close por falante, a última do autor fecha.
        private void LayoutSpeakers(CutsceneDef def, List<(string target, float start, float length)> plan)
        {
            var shots = new List<CutsceneShot> { def.shots.Length > 0 ? def.shots[0] : new CutsceneShot() };
            var starts = new List<float> { 0f };
            var lengths = new List<float> { EstablishSeconds };
            foreach (var p in plan)
            {
                // O alvo de um falante sem rosto (null) só chega aqui na primeira fala: fica na tomada de abertura.
                if (p.target == null) { lengths[lengths.Count - 1] += p.length; continue; }
                shots.Add(new CutsceneShot { type = Cutscene.ShotSpeak, target = p.target, seconds = p.length });
                starts.Add(p.start);
                lengths.Add(p.length);
            }
            var end = starts[starts.Count - 1] + lengths[lengths.Count - 1];
            var rest = _duration - end;
            if (def.shots.Length > 1 && rest > 0.2f)
            {
                shots.Add(def.shots[def.shots.Length - 1]);
                starts.Add(end);
                lengths.Add(rest);
            }
            else lengths[lengths.Count - 1] += Mathf.Max(0f, rest);
            _shots = shots.ToArray();
            _shotStart = starts.ToArray();
            _shotLength = lengths.ToArray();
        }

        private Pose SpeakPose(out Vector3 focus, out Vector3 head, out float halfWidth)
        {
            var isHero = _shotTarget == _game?.Player?.Body;
            Vector3 center, forward;
            var height = 1.2f;
            halfWidth = 0.5f;
            if (!isHero && TargetBox(out var box))
            {
                center = box.center;
                head = Head(box);
                height = box.size.y;
                halfWidth = Mathf.Max(box.extents.x, box.extents.z);
                var toward = _hero - box.center; toward.y = 0f;
                forward = _shotTarget == Bipe?.Invoke() ? _heroForward : toward;
            }
            else
            {
                center = _shotPoint + Vector3.up * (isHero ? 0.1f : 0f);
                head = center + Vector3.up * 0.5f;
                forward = _heroForward;
            }
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
            // O corpo inteiro e um pouco de chão: a câmera sobe e olha para o meio dele, de frente.
            var dist = Mathf.Clamp(Mathf.Max(height, halfWidth * 2f) * SpeakPerHeight, SpeakMinM, SpeakMaxM);
            var pos = center + SpeakTurn(center, forward, dist, halfWidth) * dist + Vector3.up * (height * SpeakUpPerHeight);
            focus = center;
            return CutsceneCamera.Aim(pos, center - Vector3.up * (height * 0.1f));
        }

        // De frente para o falante, a lente gira pouco (o rosto segue à vista) até o fundo atrás dele ser longe: sem paredão.
        private static Vector3 SpeakTurn(Vector3 center, Vector3 forward, float dist, float halfWidth)
        {
            var best = Quaternion.Euler(0f, SpeakYawDeg, 0f) * forward;
            var bestScore = float.MinValue;
            var from = center + Vector3.up * 1.2f;
            var steps = Mathf.RoundToInt(SpeakTurnMaxDeg / SpeakTurnStepDeg);
            for (var i = 0; i <= steps; i++)
            {
                for (var k = 0; k < (i == 0 ? 1 : 2); k++)
                {
                    var yaw = SpeakYawDeg + i * SpeakTurnStepDeg * (k == 0 ? 1f : -1f);
                    var dir = Quaternion.Euler(0f, yaw, 0f) * forward;
                    var start = from + dir * (halfWidth + 0.2f);
                    // A lente tem de caber: sem obstáculo entre o falante e ela.
                    if (Physics.Raycast(start, dir, dist - halfWidth, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var back = SpeakBackLookM;
                    if (Physics.Raycast(from - dir * (halfWidth + 0.2f), -dir, out var hit, SpeakBackLookM, ~0, QueryTriggerInteraction.Ignore)) back = hit.distance;
                    if (back >= SpeakBackOkM) return dir;
                    var score = back - i * SpeakTurnStepDeg * SpeakTurnCostM;
                    if (score > bestScore) { bestScore = score; best = dir; }
                }
            }
            return best;
        }

        // ---------- câmera "autor": exatamente como antes do cartão 108 ----------

        // A pose da tomada com cam "autor": a do tipo, enquadrada só pela altura (sem formato nem grupo), girada
        // pelo ClassicYaw, encostada na parede e passando de uma tomada para a outra sempre misturando.
        private Pose ClassicShotPose()
        {
            var shot = CurrentShot();
            var u = (_t - _shotStart[_shot]) / Mathf.Max(0.01f, _shotLength[_shot]);
            var pose = _shotFallback
                ? CutsceneCamera.Hero(u, _hero, _heroForward, BipePoint(), 0f, 0f, true)
                : CutsceneCamera.Shot(shot.type, u, _hero, _heroForward, BipePoint(), _shotPoint, shot.dist, shot.lift, true);
            var focus = (_shotFallback ? _hero : _shotPoint) + Vector3.up * CutsceneCamera.TargetLookUpM;
            var head = focus;
            var halfWidth = 0f;
            if (!_shotFallback && shot != null && TargetBox(out var box))
            {
                var fov = _game.Camera?.Camera != null ? _game.Camera.Camera.fieldOfView : DefaultFovDeg;
                var height = Mathf.Min(FrameMaxTargetM, Mathf.Max(box.size.y, Mathf.Max(box.size.x, box.size.z) * 0.6f));
                pose = CutsceneCamera.Frame(pose, shot.type, box.center, height, fov, shot.fill);
                focus = box.center;
                head = Head(box);
                halfWidth = Mathf.Max(box.extents.x, box.extents.z);
                if (_classicYaw != 0f) pose = CutsceneCamera.Aim(focus + Quaternion.Euler(0f, _classicYaw, 0f) * (pose.position - focus), focus);
            }
            var pan = !_shotFallback && shot != null && shot.type == Cutscene.ShotPan;
            pose = Unblock(pose, pan ? _hero + Vector3.up * PanAnchorUpM : focus);
            Reveal(focus, pose.position, head, halfWidth, true);
            var blend = Mathf.Min(ShotBlendSeconds, _shotLength[_shot] * 0.4f);
            if (_shot > 0 && _t - _shotStart[_shot] < blend) pose = CutsceneCamera.Blend(_shotFrom, pose, (_t - _shotStart[_shot]) / blend);
            return pose;
        }

        // Árvores, cactos, vigas e casas não têm colisor: antes da tomada "autor", gira a câmera em volta do alvo até
        // achar um lado sem caixa desenhada entre os dois e sem a criança, o Bipe ou outro ator colado na lente.
        private float ClassicYaw(CutsceneShot shot)
        {
            if (!Solvable(shot) || !TargetBox(out var box)) return 0f;
            var fov = _game.Camera?.Camera != null ? _game.Camera.Camera.fieldOfView : DefaultFovDeg;
            var height = Mathf.Min(FrameMaxTargetM, Mathf.Max(box.size.y, Mathf.Max(box.size.x, box.size.z) * 0.6f));
            var mid = CutsceneCamera.Shot(shot.type, 0.5f, _hero, _heroForward, BipePoint(), _shotPoint, shot.dist, shot.lift, true);
            mid = CutsceneCamera.Frame(mid, shot.type, box.center, height, fov, shot.fill);
            var sweep = shot.type == Cutscene.ShotOrbit ? ClassicOrbitSamples : ClassicMidSample;
            var head = Head(box);
            var travel = ClassicTravel();
            var best = 0f;
            var bestHits = int.MaxValue;
            foreach (var yaw in ClassicYawDeg)
            {
                var turn = Quaternion.Euler(0f, yaw, 0f);
                var cam = box.center + turn * (mid.position - box.center);
                var hits = Covers(box.center, cam) + Covers(head, cam);
                if (travel != Vector3.zero) hits += Covers(box.center + travel, cam + travel) + Covers(head + travel, cam + travel);
                // Só perto do alvo (closeup e volta): no look a câmera fica no ombro da criança de propósito.
                if (shot.type != Cutscene.ShotLook) foreach (var u in sweep)
                {
                    var at = u == 0.5f ? mid : CutsceneCamera.Frame(
                        CutsceneCamera.Shot(shot.type, u, _hero, _heroForward, BipePoint(), _shotPoint, shot.dist, shot.lift, true),
                        shot.type, box.center, height, fov, shot.fill);
                    var eye = box.center + turn * (at.position - box.center);
                    hits += Crowd(box.center, eye);
                    if (travel != Vector3.zero) hits += Crowd(box.center + travel, eye + travel);
                }
                if (hits < bestHits) { bestHits = hits; best = yaw; }
                if (hits == 0) break;
            }
            return best;
        }

        // Quanto o alvo da tomada ainda anda ("move", sem contar o Bipe), como a câmera de antes media.
        private Vector3 ClassicTravel()
        {
            if (_shotTarget == null || _def?.actions == null || _shot < 0 || _shot >= _shotStart.Length) return Vector3.zero;
            var ends = _shotStart[_shot] + _shotLength[_shot];
            for (var i = 0; i < _def.actions.Length; i++)
            {
                var a = _def.actions[i];
                if (a == null || a.act != Cutscene.ActMove || a.at >= ends) continue;
                if (i < _acts.Length && _acts[i].Started)
                {
                    if (!_acts[i].Done && _acts[i].Actor == _shotTarget) return _acts[i].To - _shotTarget.position;
                    continue;
                }
                if (a.actor == "bipe" || !Resolve(a.actor, out _, out var actor) || actor != _shotTarget) continue;
                if (Resolve(a.target, out var dest, out _)) return dest + Offset(a.offset, _sceneForward) - _shotTarget.position;
            }
            return Vector3.zero;
        }

        // Quantos atores (a criança, o Bipe, outro adereço da cena) ficam colados na lente, na linha até o alvo.
        private int Crowd(Vector3 focus, Vector3 cam)
        {
            var n = 0;
            var player = _game.Player?.Body;
            if (player != null && _shotTarget != player && InFront(_hero, 0f, focus, cam)) n++;
            var bipe = Bipe?.Invoke();
            if (bipe != null && _shotTarget != bipe && InFront(bipe.position, 0f, focus, cam)) n++;
            foreach (var actor in _named.Values)
            {
                if (actor == null || actor == _shotTarget || !actor.gameObject.activeInHierarchy) continue;
                var body = ActorBox(actor);
                if (InFront(body.center, Mathf.Min(CrowdMaxBodyM, Mathf.Max(body.extents.x, body.extents.z)), focus, cam)) n++;
            }
            return n;
        }

        // O ponto (com a folga do corpo dele) está perto da linha do alvo até a câmera, do lado da câmera.
        private static bool InFront(Vector3 point, float body, Vector3 focus, Vector3 cam)
        {
            var line = focus - cam;
            var length = line.magnitude;
            if (length < 0.1f) return false;
            var along = Vector3.Dot(point - cam, line / length);
            if (along < -body || along > Mathf.Min(length, CrowdLensM + body)) return false;
            return (point - (cam + line / length * along)).magnitude < CrowdClearM + body;
        }

        // Parede, morro ou telhado entre o alvo e a câmera: a câmera chega para a frente na mesma linha
        // (a mesma rotação, então o alvo fica no mesmo lugar da tela). A criança, o Bipe e os adereços não contam.
        private Pose Unblock(Pose pose, Vector3 focus)
        {
            var away = pose.position - focus;
            var dist = away.magnitude;
            if (dist <= WallMinDistM) return pose;
            var dir = away / dist;
            var n = Physics.RaycastNonAlloc(focus, dir, _wallHits, dist, ~0, QueryTriggerInteraction.Ignore);
            var near = dist;
            var player = _game.Player?.Body;
            var bipe = Bipe?.Invoke();
            for (var i = 0; i < n; i++)
            {
                var t = _wallHits[i].transform;
                if (_wallHits[i].distance >= near) continue;
                if ((player != null && t.IsChildOf(player)) || (bipe != null && t.IsChildOf(bipe)) || (_props != null && t.IsChildOf(_props))) continue;
                near = _wallHits[i].distance;
            }
            // Bateu logo no alvo (ele está em cima de um telhado, encostado no morro): melhor a vista como era.
            if (near >= dist || near < WallMinDistM + WallMarginM) return pose;
            pose.position = focus + dir * Mathf.Max(WallMinDistM, near - WallMarginM);
            return pose;
        }

        // Largura/altura da tela para a conta do enquadramento (a câmera, ou o valor das fotos).
        private float Aspect()
        {
            if (AspectOverride > 0.1f) return AspectOverride;
            var cam = _game.Camera?.Camera;
            return cam != null && cam.aspect > 0.1f ? cam.aspect : 16f / 9f;
        }

        // Câmera "na mão": deriva devagar, nunca parada de tudo (fica por cima da pose da tomada).
        private Pose Drift(Pose pose)
        {
            var t = _t + _holdAge;   // esperando parado, a câmera continua respirando
            pose.position += pose.rotation * new Vector3(Mathf.Sin(t * 0.37f), Mathf.Sin(t * 0.53f + 1f), 0f) * DriftPosM;
            pose.rotation *= Quaternion.Euler(Mathf.Sin(t * 0.41f + 2f) * DriftTurnDeg, Mathf.Sin(t * 0.29f) * DriftTurnDeg, 0f);
            return pose;
        }

        // Em quem as luzes de cinema miram: o alvo da tomada (ou a criança) na altura do peito.
        private Vector3 LightSubject()
        {
            var at = _shotFallback ? _hero : _shotPoint;
            if (!_shotFallback && TargetBox(out var box)) return box.center;
            return at + Vector3.up * CutsceneCamera.TargetLookUpM;
        }

        // A música vira onde a história vira (ligada de moodAt a moodEnd) e um toque marca a virada.
        private void RunMood()
        {
            if (string.IsNullOrEmpty(_def.mood)) return;
            var end = _def.moodEnd > 0f ? _def.moodEnd : _duration;
            var want = _t >= _def.moodAt && _t < end;
            if (want == _moodOn) return;
            _moodOn = want;
            _game.Audio?.Battle(want);
            Sfx(want ? Cue.Gong : Cue.Chime, StingerVolume);
        }

        private void StepEmotes(float dt)
        {
            var cam = _game.Camera?.Camera;
            for (var i = _emotes.Count - 1; i >= 0; i--)
            {
                _emotes[i].Step(dt, cam);
                if (!_emotes[i].Finished) continue;
                _emotes[i].Destroy();
                _emotes.RemoveAt(i);
            }
        }

        private void ClearEmotes()
        {
            foreach (var e in _emotes) e.Destroy();
            _emotes.Clear();
        }

        // O balão do ícone sobre o ator (o do Bipe é o balão dele mesmo).
        private void Emote(Transform actor, string icon, float seconds)
        {
            if (actor == null || string.IsNullOrEmpty(icon)) return;
            var bipe = Bipe?.Invoke();
            if (bipe != null && actor == bipe && BipeIcon != null) BipeIcon(icon);
            else
            {
                var emote = CutsceneEmote.Create(_props, actor, icon, seconds);
                if (emote == null) return;
                _emotes.Add(emote);
                if (icon == "star" || icon == "heart" || icon == "gear" || icon == "nut")
                    Sparkle.Play(_props, emote.Position + Vector3.up * EmoteLiftM);
            }
            Sfx(Cue.Bloop, EmoteVolume);
        }

        // Primeira pessoa: a cabeça é da criança. Luz no alvo e o Bipe entre os dois, apontando.
        private void FirstPersonLook()
        {
            if (_returning || _spot == null) return;
            AdvanceShots();
            PointAt(_shotPoint, false);
            _spot.Pulse(_t);
        }

        private void PointAt(Vector3 at, bool snap)
        {
            if (_spot == null) return;
            _spot.Point(at, snap);
            var way = at - _hero;
            way.y = 0f;
            var dir = way.sqrMagnitude > 0.25f ? way.normalized : _heroForward;
            StageBipe?.Invoke(_hero + dir * BipePointAheadM + Vector3.up * BipePointUpM, at + Vector3.up * CutsceneCamera.TargetLookUpM);
        }

        private Vector3 BipePoint()
        {
            var b = Bipe?.Invoke();
            return b != null ? b.position : _hero + Vector3.up * 1.2f + _heroForward * 0.6f;
        }

        // ---------- alvos ----------

        /// <summary>
        /// Acha um alvo: "hero", "bipe", "hero:dir,cima,frente" (perto da criança, no quadro dela), "kind:tipo" ou
        /// "kind:tipo@palavra" (a peça desse tipo mais perto da criança, com a palavra nos argumentos), "prop:nome"
        /// (adereço da cena). Devolve falso se não achou (quem chama cai em "a criança e o Bipe").
        /// </summary>
        public bool Resolve(string spec, out Vector3 point, out Transform target)
        {
            target = null;
            point = _hero;
            if (string.IsNullOrEmpty(spec) || spec == "hero")
            {
                target = _game?.Player?.Body;
                if (_game?.Player != null) point = _def != null ? _hero : _game.Player.Center;
                return true;
            }
            var colon = spec.IndexOf(':');
            var head = colon < 0 ? spec : spec.Substring(0, colon);
            var tail = colon < 0 ? "" : spec.Substring(colon + 1);
            switch (head)
            {
                case "bipe":
                    target = Bipe?.Invoke();
                    point = target != null ? target.position : BipePoint();
                    return true;
                case "hero":
                    point = _hero + Offset(ParseVector(tail), _heroForward);
                    return true;
                case "prop":
                    if (!_named.TryGetValue(tail, out target) || target == null) return false;
                    point = target.position;
                    return true;
                case "kind":
                    target = Nearest(tail);
                    if (target == null) return false;
                    point = target.position;
                    return true;
            }
            return false;
        }

        private Transform Nearest(string kind)
        {
            if (_level == null) return null;
            var at = kind.IndexOf('@');
            var word = at < 0 ? null : kind.Substring(at + 1);
            if (at >= 0) kind = kind.Substring(0, at);
            Transform best = null;
            var bestD = float.MaxValue;
            var from = _game?.Player != null ? _game.Player.Center : Vector3.zero;
            for (var i = 0; i < _level.Spawned.Count && i < _level.SpawnedTypes.Count; i++)
            {
                var go = _level.Spawned[i];
                if (go == null || !go.activeInHierarchy || _level.SpawnedTypes[i] != kind) continue;
                if (word != null && (i >= _level.SpawnedArgs.Count || _level.SpawnedArgs[i].IndexOf(word, StringComparison.Ordinal) < 0)) continue;
                var d = (go.transform.position - from).sqrMagnitude;
                if (d >= bestD) continue;
                best = go.transform;
                bestD = d;
            }
            return best;
        }

        // Gira o quadro dos deslocamentos até todos os pontos onde os atores nascem terem chão firme, caminho livre até a
        // criança e fundo longe atrás deles (a câmera vê o fundo por cima deles); o menor giro que servir.
        private Vector3 FreeStage(CutsceneDef def, Vector3 forward)
        {
            var spots = new List<Vector3>();
            foreach (var a in def.actions)
                if (a != null && a.act == Cutscene.ActSpawn && (string.IsNullOrEmpty(a.target) || a.target == "hero")) spots.Add(a.offset);
            if (spots.Count == 0) return forward;
            var best = forward;
            var bestScore = -1;
            var steps = Mathf.RoundToInt(180f / StageStepDeg);
            for (var i = 0; i <= steps; i++)
            {
                for (var k = 0; k < (i == 0 || i == steps ? 1 : 2); k++)
                {
                    var dir = Quaternion.Euler(0f, i * StageStepDeg * (k == 0 ? 1f : -1f), 0f) * forward;
                    var ok = 0;
                    foreach (var o in spots)
                    {
                        var p = _hero + Offset(o, dir);
                        var away = p - _hero; away.y = 0f;
                        if (away.sqrMagnitude < 0.01f) { ok++; continue; }
                        away.Normalize();
                        var eye = _hero + Vector3.up;
                        var floorOk = Physics.Raycast(p + Vector3.up * StageGroundUpM, Vector3.down, out var floor, StageGroundUpM + StageGroundDownM, ~0, QueryTriggerInteraction.Ignore)
                            && Mathf.Abs(floor.point.y - _hero.y) <= StageGroundTolM;
                        var pathOk = !Physics.Linecast(eye, p + Vector3.up, ~0, QueryTriggerInteraction.Ignore);
                        var backOk = !Physics.Raycast(p + Vector3.up, away, StageBackM, ~0, QueryTriggerInteraction.Ignore);
                        if (floorOk && pathOk && backOk) ok++;
                    }
                    if (ok == spots.Count) return dir;
                    if (ok > bestScore) { bestScore = ok; best = dir; }
                }
            }
            return best;
        }

        private static Vector3 Offset(Vector3 local, Vector3 forward)
        {
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, forward);
            return right * local.x + Vector3.up * local.y + forward * local.z;
        }

        private static Vector3 ParseVector(string text)
        {
            var v = Vector3.zero;
            if (string.IsNullOrEmpty(text)) return v;
            var parts = text.Split(',');
            for (var i = 0; i < parts.Length && i < 3; i++)
                if (float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var f)) v[i] = f;
            return v;
        }

        // ---------- ações ----------

        private void RunActions()
        {
            for (var i = 0; i < _acts.Length; i++)
            {
                var a = _def.actions[i];
                if (a == null || _acts[i].Done || _t < a.at) continue;
                if (!_acts[i].Started) { _acts[i].Started = true; StartAction(a, ref _acts[i]); }
                if (_acts[i].Done) continue;
                var u = Mathf.Clamp01((_t - a.at) / Mathf.Max(0.05f, a.seconds));
                StepAction(a, ref _acts[i], u);
                if (u >= 1f) EndAction(a, ref _acts[i]);
            }
        }

        private void StartAction(CutsceneAction a, ref Act s)
        {
            if (a.act == Cutscene.ActSpawn)
            {
                s.Actor = Spawn(a);
                LookAtHero(s.Actor);
                // O cenário do instante zero é montado calado; quem chega depois faz "pop".
                if (a.at > 0.05f && s.Actor != null) Sfx(Cue.ScenePop, ActionVolume);
                s.Done = true;
                return;
            }
            if (a.act == Cutscene.ActShake)
            {
                _shake = a.amount > 0f ? a.amount : ShakeDefaultM;
                _shakeLeft = a.seconds;
                Sfx(Cue.Rumble, ShakeVolume);
                s.Done = true;
                return;
            }
            if (a.actor == "bipe" && a.act == Cutscene.ActMove)
            {
                // O Bipe não é ator comum: ele mesmo voa macio até o lugar pedido, olhando para a criança.
                if (Resolve(a.target, out var to, out _)) StageBipe?.Invoke(to + Offset(a.offset, _sceneForward), _hero + Vector3.up);
                Sfx(Cue.BipeChirp, ActionVolume);
                s.Done = true;
                return;
            }
            if (a.act == Cutscene.ActEmote || a.act == Cutscene.ActGesture) { StartExpressive(a, ref s); return; }
            if (!Resolve(a.actor, out _, out s.Actor) || s.Actor == null || s.Actor == _game.Player?.Body) { Fallbacks++; s.Done = true; return; }
            Touch(s.Actor);
            var t = s.Actor;
            s.From = t.position;
            s.Rotation = t.rotation;
            s.Scale = t.localScale;
            switch (a.act)
            {
                case Cutscene.ActAppear:
                    t.gameObject.SetActive(true);
                    t.localScale = Vector3.zero;
                    Sfx(Cue.ScenePop, ActionVolume);
                    break;
                case Cutscene.ActWave:
                    Sfx(Cue.SceneWave, ActionVolume);
                    s.Rig = t.GetComponentInChildren<Rig>();
                    if (s.Rig != null) { s.Rig.Play(RigShot.Hop); s.Rig.FaceOverride = RigFace.Happy; s.Rig.SetMode(RigMode.Cheer); s.ModeSet = true; }
                    break;
                case Cutscene.ActHide:
                    Sfx(Cue.ScenePuff, ActionVolume);
                    Burst.Play(_props, t.position + Vector3.up * 0.5f, ParseColor(a.color, Color.white), 14, 3f, 0.7f, 0.18f, 2f);
                    break;
                case Cutscene.ActLookAt:
                    Resolve(a.target, out var look, out _);
                    s.RotationTo = Facing(t.position, look, t.rotation);
                    break;
                case Cutscene.ActTilt:
                    s.RotationTo = t.rotation * Quaternion.Euler(a.amount, 0f, 0f);
                    Sfx(Cue.Creak, ActionVolume);
                    break;
                case Cutscene.ActMove:
                    Resolve(a.target, out var dest, out _);
                    s.To = dest + Offset(a.offset, _sceneForward);
                    s.Rig = t.GetComponentInChildren<Rig>();
                    s.OnGround = Physics.Raycast(t.position + Vector3.up * MoveGroundUpM, Vector3.down, MoveGroundUpM + MoveGroundTolM, ~0, QueryTriggerInteraction.Ignore);
                    Sfx(Cue.SceneMove, ActionVolume);
                    break;
                case Cutscene.ActRunAway:
                    var away = t.position - _hero;
                    away.y = 0f;
                    away = away.sqrMagnitude > 0.01f ? away.normalized : _sceneForward;
                    s.To = t.position + away * (a.amount > 0f ? a.amount : RunAwayDefaultM);
                    s.RotationTo = Quaternion.LookRotation(away);
                    Sfx(Cue.SceneScurry, ActionVolume);
                    s.Rig = t.GetComponentInChildren<Rig>();
                    if (s.Rig != null) { s.Rig.FaceOverride = RigFace.Scared; s.Rig.SetMode(RigMode.Flee); s.ModeSet = true; }
                    break;
                case Cutscene.ActGlow:
                    var lamp = new GameObject("Glow");
                    lamp.transform.SetParent(_props, false);
                    lamp.transform.position = t.position + Vector3.up;
                    s.Light = lamp.AddComponent<Light>();
                    s.Light.type = LightType.Point;
                    s.Light.range = GlowRangeM;
                    s.Light.color = ParseColor(a.color, GlowColor);
                    s.Light.shadows = LightShadows.None;
                    s.Light.intensity = 0f;
                    Sparkle.Play(_props, t.position + Vector3.up * 0.8f);
                    Sfx(Cue.Chime, ActionVolume);
                    break;
            }
        }

        private void StepAction(CutsceneAction a, ref Act s, float u)
        {
            var t = s.Actor;
            if (t == null) { s.Done = true; return; }
            var e = Mathf.SmoothStep(0f, 1f, u);
            switch (a.act)
            {
                case Cutscene.ActAppear:
                    // Cresce passando um pouco do tamanho e volta (estica de desenho animado).
                    var pop = u < 0.8f ? Mathf.Lerp(0f, 1.12f, u / 0.8f) : Mathf.Lerp(1.12f, 1f, (u - 0.8f) / 0.2f);
                    t.localScale = s.Scale * pop;
                    break;
                case Cutscene.ActHide:
                    t.localScale = s.Scale * (1f - e);
                    break;
                case Cutscene.ActLookAt:
                case Cutscene.ActTilt:
                    t.rotation = Quaternion.Slerp(s.Rotation, s.RotationTo, e);
                    break;
                case Cutscene.ActWave:
                    var phase = (_t - a.at) * Mathf.PI * 2f * WaveHz;
                    var fade = 1f - u;
                    t.position = s.From + Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * WaveHopM * (a.amount > 0f ? a.amount : 1f) * fade);
                    t.rotation = s.Rotation * Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * WaveRollDegrees * fade);
                    break;
                case Cutscene.ActMove:
                    var way = s.To - s.From;
                    way.y = 0f;
                    var along = Vector3.Lerp(s.From, s.To, e);
                    if (s.OnGround && Physics.Raycast(along + Vector3.up * MoveGroundUpM, Vector3.down, out var floor, MoveGroundUpM + MoveGroundDownM, ~0, QueryTriggerInteraction.Ignore))
                        along.y = floor.point.y;
                    t.position = along + Vector3.up * (Mathf.Sin(u * Mathf.PI) * a.amount);
                    if (a.spin != 0f) t.rotation = s.Rotation * Quaternion.Euler(0f, a.spin * (_t - a.at), 0f);
                    else if (way.sqrMagnitude > 0.01f) t.rotation = Quaternion.Slerp(s.Rotation, Quaternion.LookRotation(way), Mathf.Clamp01(u * 4f));
                    if (s.Rig != null && a.amount <= 0.01f && way.sqrMagnitude > 0.25f && u < 0.9f && _t >= _dustAt)
                    {
                        _dustAt = _t + DustEverySeconds;
                        Dust.Trail(_props, t.position, -way.normalized, 4);
                    }
                    break;
                case Cutscene.ActRunAway:
                    t.rotation = Quaternion.Slerp(s.Rotation, s.RotationTo, Mathf.Clamp01(u * 5f));
                    t.position = Vector3.Lerp(s.From, s.To, u) + Vector3.up * (Mathf.Abs(Mathf.Sin(u * Mathf.PI * 6f)) * WaveHopM);
                    if (u > 0.75f) t.localScale = s.Scale * Mathf.Lerp(1f, 0f, (u - 0.75f) / 0.25f);
                    break;
                case Cutscene.ActGesture:
                    StepGesture(a, ref s, u);
                    break;
                case Cutscene.ActGlow:
                    if (s.Light != null)
                    {
                        s.Light.transform.position = t.position + Vector3.up;
                        s.Light.intensity = GlowIntensity * Mathf.Sin(u * Mathf.PI) * (0.8f + 0.2f * Mathf.Sin((_t - a.at) * 9f));
                    }
                    break;
            }
        }

        private void EndAction(CutsceneAction a, ref Act s)
        {
            s.Done = true;
            if (s.Actor == null) return;
            if (s.ModeSet && s.Rig != null) { s.Rig.SetMode(RigMode.Normal); s.Rig.FaceOverride = null; }
            if (a.act == Cutscene.ActAppear || (a.act == Cutscene.ActMove && a.spin == 0f && s.Rig != null) || (a.act == Cutscene.ActGesture && a.prop == "jump"))
            {
                // Pousou: poeirinha e um baque macio (quem voa e gira não pousa).
                if (a.act == Cutscene.ActGesture && s.Rig != null) s.Rig.Play(RigShot.Land);
                Dust.Land(_props, s.Actor.position, 8);
                Sfx(Cue.Land, LandVolume);
            }
            if (a.act == Cutscene.ActHide || a.act == Cutscene.ActRunAway) s.Actor.gameObject.SetActive(false);
            if (a.act == Cutscene.ActWave) { s.Actor.position = s.From; s.Actor.rotation = s.Rotation; }
            if (a.act == Cutscene.ActGlow && s.Light != null) { Destroy(s.Light.gameObject); s.Light = null; }
        }

        // Os atores com esqueleto olham para a criança: a cena vira uma conversa, não um desfile.
        private void LookAtHero(Transform actor)
        {
            var rig = actor != null ? actor.GetComponentInChildren<Rig>() : null;
            var body = _game.Player?.Body;
            if (rig != null && body != null) rig.LookTarget = body;
        }

        // emote e gesture mexem em quem a criança é também (a criança só ganha balão; o corpo dela fica parado).
        private void StartExpressive(CutsceneAction a, ref Act s)
        {
            if (!Resolve(a.actor, out _, out s.Actor) || s.Actor == null) { Fallbacks++; s.Done = true; return; }
            if (a.act == Cutscene.ActEmote) { Emote(s.Actor, a.prop, a.seconds); s.Done = true; return; }
            var body = _game.Player?.Body;
            var bipe = Bipe?.Invoke();
            if (s.Actor != body && s.Actor != bipe) Touch(s.Actor);
            var t = s.Actor;
            s.From = t.position;
            s.Rotation = t.rotation;
            s.Scale = t.localScale;
            s.Rig = t.GetComponentInChildren<Rig>();
            var toward = t != body && Resolve(a.target, out var look, out _) ? Facing(t.position, look, t.rotation) : t.rotation;
            s.RotationTo = toward;
            var rig = s.Rig;
            switch (a.prop)
            {
                case "jump": rig?.Play(RigShot.Jump); Sfx(Cue.Whoosh, ActionVolume); break;
                case "cower": rig?.Play(RigShot.Hit); if (rig != null) rig.FaceOverride = RigFace.Scared; s.ModeSet = rig != null; Sfx(Cue.Creak, ActionVolume); break;
                case "dizzy": if (rig != null) { rig.SetMode(RigMode.Dizzy); rig.FaceOverride = RigFace.Dizzy; s.ModeSet = true; } Sfx(Cue.VillainDizzy, ActionVolume); break;
                case "laugh": if (rig != null) { rig.SetMode(RigMode.Cheer); rig.FaceOverride = RigFace.Happy; rig.Play(RigShot.Hop); s.ModeSet = true; } Sfx(Cue.ConfettiPop, ActionVolume); break;
                case "point": rig?.Play(RigShot.Look); Sfx(Cue.Tick, ActionVolume); break;
                case "cheer": if (rig != null) { rig.SetMode(RigMode.Cheer); rig.FaceOverride = RigFace.Happy; rig.Play(RigShot.Hop); s.ModeSet = true; } Sparkle.Play(_props, t.position + Vector3.up * 1f); Sfx(Cue.Chime, ActionVolume); break;
                default: rig?.Play(RigShot.Hop); Sfx(Cue.Bloop, ActionVolume); break;
            }
        }

        private void StepGesture(CutsceneAction a, ref Act s, float u)
        {
            var t = s.Actor;
            var body = _game.Player?.Body;
            if (t == null || t == body) return;
            if (t != Bipe?.Invoke()) t.rotation = Quaternion.Slerp(s.Rotation, s.RotationTo, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 5f)));
            var rig = s.Rig;
            if (rig != null)
            {
                // Mais um pulinho ou susto no meio do gesto: um gesto só parece pouco.
                if (u > 0.5f && !s.Done && (a.prop == "laugh" || a.prop == "cheer" || a.prop == "cower"))
                {
                    var again = a.prop == "cower" ? RigShot.Hit : RigShot.Hop;
                    if (!rig.Playing(again) && u < 0.56f) rig.Play(again);
                }
                return;
            }
            // Sem esqueleto (adereço de peça só): balança e pula como no aceno.
            if (t == Bipe?.Invoke()) return;
            var phase = (_t - a.at) * Mathf.PI * 2f * WaveHz;
            var fade = 1f - u;
            t.position = s.From + Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * WaveHopM * fade);
        }

        private void Touch(Transform t)
        {
            if ((_props != null && t.IsChildOf(_props)) || _touched.ContainsKey(t)) return;
            _touched[t] = new Saved { Position = t.localPosition, Rotation = t.localRotation, Scale = t.localScale, Active = t.gameObject.activeSelf };
        }

        private Transform Spawn(CutsceneAction a)
        {
            var holder = new GameObject("Prop-" + (string.IsNullOrEmpty(a.name) ? a.prop : a.name)).transform;
            holder.SetParent(_props, false);
            if (!Resolve(a.target, out var at, out _)) { Fallbacks++; at = _hero + _sceneForward * 3f; }
            var pos = at + Offset(a.offset, _sceneForward);
            if (a.ground && Physics.Raycast(pos + Vector3.up * GroundProbeUpM, Vector3.down, out var hit, GroundProbeDownM, ~0, QueryTriggerInteraction.Ignore))
                pos.y = hit.point.y + PropLiftM;   // um tico acima: a sola no plano do chão treme (z-fighting)
            holder.position = pos;
            var toHero = _hero - pos;
            toHero.y = 0f;
            var facing = a.face == "away" ? -toHero : a.face == "scene" ? _sceneForward : toHero;
            if (facing.sqrMagnitude > 0.01f) holder.rotation = Quaternion.LookRotation(facing.normalized);
            holder.localScale = Vector3.one * (a.scale > 0f ? a.scale : 1f);
            var built = BuildProp?.Invoke(a.prop, holder);
            if (built == null) Art.Part(PrimitiveType.Sphere, holder, new Vector3(0f, 0.4f, 0f), Vector3.one * 0.8f, ParseColor(a.color, new Color(1f, 0.85f, 0.3f)));
            if (!string.IsNullOrEmpty(a.name)) _named[a.name] = holder;
            return holder;
        }

        private static Quaternion Facing(Vector3 from, Vector3 to, Quaternion fallback)
        {
            var d = to - from;
            d.y = 0f;
            return d.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(d.normalized) : fallback;
        }

        private static Color ParseColor(string text, Color fallback) =>
            !string.IsNullOrEmpty(text) && ColorUtility.TryParseHtmlString(text, out var c) ? c : fallback;

        private void OnDestroy()
        {
            _dying = true;
            Unhide();
            Clear();
            _frame?.Destroy();
        }
    }
}
