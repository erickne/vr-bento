using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Toca as cenas de história de uma fase (cutscenes.json): espera o gatilho, pausa o mundo, tranca a criança,
    /// move a câmera pelas tomadas, faz as ações dos atores, toca a fala do Bipe e devolve tudo como estava.
    /// Cada cena toca uma vez por perfil (IsSeen/MarkSeen ligam no save). Qualquer botão pula depois de 2 s.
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
        private const float VoiceTailSeconds = 0.8f;      // respiro depois da fala antes de acabar
        private const float EnterBlendSeconds = 0.9f;     // a câmera sai da criança
        private const float WallMarginM = 0.4f;           // a câmera para isto antes de uma parede entre ela e o alvo
        private const float WallMinDistM = 1.2f;          // nem a parede traz a câmera mais perto do alvo que isto
        private const float FrameMaxTargetM = 9f;         // alvo mais alto que isto (fábrica, arena) enquadra como se tivesse isto
        private const float PanAnchorUpM = 0.5f;          // de onde, acima do meio da criança, a panorâmica mede a parede
        private const float HeadFraction = 0.8f;          // o "alto do alvo": esta fração da meia altura acima do meio dele
        private const float CrowdClearM = 0.7f;           // a criança, o Bipe ou outro ator mais perto que isto da linha da câmera tampa
        private const float CrowdLensM = 2.4f;            // ...mas só perto da lente; perto do alvo ele faz parte da cena
        private const float CrowdUpM = 0.6f;              // meio do corpo de um ator, acima do pé dele
        private const float CrowdMaxBodyM = 1.5f;         // meia largura máxima contada de um ator grande
        private const float CornerFraction = 0.7f;        // os cantos de cima do alvo: esta fração da meia largura para cada lado
        private const float DefaultFovDeg = 60f;
        private static readonly float[] TryYawDeg = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };   // giros em volta do alvo
        private static readonly float[] TryRaiseM = { 0f, 1.2f, 2.4f };   // e alturas a mais, se nenhum giro basta
        private const float ForegroundFraction = 0.6f;    // ator no quadro mais perto da lente que esta fração da distância do alvo = primeiro plano
        private const float ForegroundBodyM = 0.5f;       // meia largura da criança e do Bipe no teste de primeiro plano
        private const float SideFraction = 0.6f;          // os lados do alvo, nos raios de tampa: esta fração da meia largura
        private const float TerrainSizeM = 6f;
        private const float HideMaxM = 14f;               // só some na cena o que é menor que isto (casa, viga, árvore; nunca o chão)            // peça maior que isto com a câmera dentro é chão/morro, não tampa          // sem câmera (teste): campo de visão vertical padrão
        private const int WallHits = 16;                  // quantos toques o raio da câmera lê de uma vez
        private const float ShotBlendSeconds = 0.6f;      // de uma tomada para a outra
        /// <summary>Segundos que a câmera leva para voltar para trás da criança no fim.</summary>
        public const float ReturnSeconds = 1.2f;
        private const float FirstPersonReturnSeconds = 0.3f;
        private const float FrameInSeconds = 0.5f;        // faixas de cinema entrando e saindo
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
        private const float GroundProbeUpM = 4f;
        private const float GroundProbeDownM = 12f;
        private static readonly Color GlowColor = new Color(1f, 0.85f, 0.4f);
        // Acabamento de cinema
        private const float DriftPosM = 0.05f;            // a câmera flutua um tico, como na mão
        private const float DriftTurnDeg = 0.35f;
        private const float CutWhooshVolume = 0.16f;      // a troca de tomada faz um sopro baixinho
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
        private float _shotYaw;
        private float _shotRaise;     // metros a mais de altura que o ClearYaw escolheu para a câmera
        private bool _dying;          // o diretor está sendo destruído: nada de mexer em objetos que também estão
        private readonly List<(Vector3 Point, float Body)> _front = new List<(Vector3, float)>();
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
        }

        /// <summary>Lê o texto de Resources (os testes trocam). Devolve null se não há.</summary>
        public Func<string, string> TextLoader { get; set; } = path => Resources.Load<TextAsset>(path)?.text;
        /// <summary>Carrega o áudio da fala (os testes trocam por um gerado no código).</summary>
        public Func<string, AudioClip> ClipLoader { get; set; } = path => Resources.Load<AudioClip>(path);
        /// <summary>O save já tem esta cena como vista?</summary>
        public Func<string, bool> IsSeen { get; set; }
        /// <summary>Marca a cena como vista no save (chamado quando ela começa).</summary>
        public Action<string> MarkSeen { get; set; }
        /// <summary>Outra voz falando agora: a cena espera ela acabar (até WaitVoiceMaxSeconds).</summary>
        public Func<bool> VoiceBusy { get; set; }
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
        public bool Busy => _def != null || _queue.Count > 0;
        /// <summary>A fala da cena está tocando (a música abaixa e o Bipe mexe a boca).</summary>
        public bool Talking => _def != null && !_returning && _source != null && _source.isPlaying;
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
            if (_def != null) Finish();
            _level = null;
        }

        /// <summary>Toca a cena id (depois da que toca), se ainda não foi vista. Devolve se entrou na fila.</summary>
        public bool Play(string id)
        {
            var def = _book.Find(id);
            if (def == null || Seen(def.id) || _queue.Contains(def) || _def == def) return false;
            _queue.Add(def);
            _queueDelay.Add(0f);
            return true;
        }

        /// <summary>Pula a cena (só depois de SkipAfterSeconds). Devolve se pulou.</summary>
        public bool Skip()
        {
            if (_def == null || _returning || _t < SkipAfterSeconds) return false;
            BeginReturn();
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
                if (_queue.Count == 0) return;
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
                Begin(next);
                return;
            }

            var step = Time.deltaTime * Mathf.Max(0f, ClockSpeed);
            if (_returning)
            {
                _returnT += step;
                _frame?.Show(1f - _returnT / FrameInSeconds);
                if (_returnT >= _returnLength) Finish();
                return;
            }

            _t += step;
            _frame?.Show(_t / FrameInSeconds);
            if (_shakeLeft > 0f) _shakeLeft -= step;
            if (SkipPressed() && _t >= SkipAfterSeconds) { BeginReturn(); return; }
            RunActions();
            RunMood();
            StepEmotes(step);
            if (_t >= _duration) BeginReturn();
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
            _seenHere.Add(def.id);
            MarkSeen?.Invoke(def.id);
            PlayedCount++;
            _t = 0f;
            _returning = false;
            _wasDown = true;   // o botão que disparou o gatilho não pula
            _named.Clear(); _scenery.Clear();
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

            var clip = ClipLoader?.Invoke(Narration.ClipPath(_story, def.Clip));
            _duration = Mathf.Max(def.seconds, clip != null ? clip.length + VoiceTailSeconds : 0f, SkipAfterSeconds + 0.5f);
            if (clip != null) { _source.clip = clip; _source.Play(); }

            Schedule(def);
            _sceneForward = def.shots.Length > 0 && Resolve(def.shots[0].target, out var p, out _)
                ? CutsceneCamera.SceneForward(_hero, _heroForward, p)
                : CutsceneCamera.SceneForward(_hero, _heroForward, _hero);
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
            Started?.Invoke(def);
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

        private void Finish()
        {
            if (!_returning) BeginReturn();
            var def = _def;
            _def = null;
            _returning = false;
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
            _wasDown = down;
            return pressed;
        }

        // ---------- tomadas ----------

        // As tomadas se esticam (ou encolhem) para encher a cena inteira.
        private void Schedule(CutsceneDef def)
        {
            var n = Mathf.Max(1, def.shots.Length);
            _shotStart = new float[n];
            _shotLength = new float[n];
            var total = 0f;
            foreach (var s in def.shots) total += Mathf.Max(0.1f, s.seconds);
            var scale = def.shots.Length > 0 && total > 0f ? _duration / total : 1f;
            var at = 0f;
            for (var i = 0; i < n; i++)
            {
                var len = def.shots.Length > 0 ? Mathf.Max(0.1f, def.shots[i].seconds) * scale : _duration;
                _shotStart[i] = at;
                _shotLength[i] = len;
                at += len;
            }
        }

        private void NextShot()
        {
            _shotFrom = _pose;
            _shot++;
            if (_shot > 0) Sfx(Cue.Whoosh, CutWhooshVolume);
            var shot = CurrentShot();
            _shotFallback = shot == null || !Resolve(shot.target, out _shotPoint, out _shotTarget);
            if (_shotFallback)
            {
                if (shot != null) Fallbacks++;
                _shotPoint = _hero;
                _shotTarget = null;
            }
            Parts(_shotFallback ? null : _shotTarget, shot?.also);
            _shotYaw = 0f;
            _shotRaise = 0f;
            if (_firstPerson) PointAt(_shotPoint, true);
            else if (!_shotFallback && shot != null) _shotYaw = ClearYaw(shot);
        }

        // Árvores, cactos, vigas e casas não têm colisor: o raio do Unblock passa por elas. Antes da tomada, procura em volta
        // do alvo (giros e, se nada basta, câmera mais alta) o primeiro ponto onde: nenhuma caixa desenhada fica entre a
        // câmera e o alvo (meio, alto e lados) e nenhum ator (a criança, o Bipe, outro da cena) fica no quadro bem mais
        // perto da lente que o alvo. Devolve o giro e deixa a altura a mais em _shotRaise.
        private float ClearYaw(CutsceneShot shot)
        {
            if (shot.type != Cutscene.ShotLook && shot.type != Cutscene.ShotCloseup && shot.type != Cutscene.ShotOrbit) return 0f;
            if (!TargetBox(out var box)) return 0f;
            var fov = _game.Camera?.Camera != null ? _game.Camera.Camera.fieldOfView : DefaultFovDeg;
            var height = Mathf.Min(FrameMaxTargetM, Mathf.Max(box.size.y, Mathf.Max(box.size.x, box.size.z) * 0.6f));
            var mid = CutsceneCamera.Shot(shot.type, 0.5f, _hero, _heroForward, BipePoint(), _shotPoint, shot.dist, shot.lift);
            var width = Mathf.Min(FrameMaxTargetM, Mathf.Max(box.size.x, box.size.z));
            mid = CutsceneCamera.Frame(mid, shot.type, box.center, height, fov, shot.fill, Aspect(), width);
            // A volta (orbit) passa por vários lados: a criança e o Bipe não podem ficar na frente em nenhum deles.
            var sweep = shot.type == Cutscene.ShotOrbit ? OrbitSamples : MidSample;
            var head = Head(box);
            var half = Mathf.Max(box.extents.x, box.extents.z);
            FrontActors();
            // O alvo que anda na tomada (o javali corre até o Ferrugem) é conferido também onde ele vai parar.
            var travel = Travel();
            var best = 0f;
            var bestRaise = 0f;
            var bestHits = int.MaxValue;
            foreach (var raise in TryRaiseM)
            {
                foreach (var yaw in TryYawDeg)
                {
                    var turn = Quaternion.Euler(0f, yaw, 0f);
                    var cam = box.center + turn * (mid.position - box.center) + Vector3.up * raise;
                    var hits = Blocked(box.center, head, half, cam) + Foreground(box.center, cam, fov);
                    if (travel != Vector3.zero) hits += Blocked(box.center + travel, head + travel, half, cam + travel);
                    foreach (var u in sweep)
                    {
                        var at = u == 0.5f ? mid : CutsceneCamera.Frame(
                            CutsceneCamera.Shot(shot.type, u, _hero, _heroForward, BipePoint(), _shotPoint, shot.dist, shot.lift), shot.type, box.center, height, fov, shot.fill, Aspect(), width);
                        var eye = box.center + turn * (at.position - box.center) + Vector3.up * raise;
                        // Perto do alvo (closeup e volta) a criança não pode tampar; no look ela só não pode aparecer na lente.
                        if (shot.type != Cutscene.ShotLook) hits += Crowd(box.center, eye);
                        if (travel != Vector3.zero) hits += Crowd(box.center + travel, eye + travel);
                        if (u != 0.5f) hits += Foreground(box.center, eye, fov);   // o meio já foi contado acima
                    }
                    if (hits < bestHits) { bestHits = hits; best = yaw; bestRaise = raise; }
                    if (hits == 0) break;
                }
                if (bestHits == 0) break;
            }
            _shotRaise = bestRaise;
            return best;
        }

        // Peças desenhadas entre a câmera e o alvo: no meio, no alto e nos dois lados dele.
        private int Blocked(Vector3 center, Vector3 head, float halfWidth, Vector3 cam)
        {
            var n = Covers(center, cam) + Covers(head, cam);
            var across = Vector3.Cross(Vector3.up, center - cam);
            across.y = 0f;
            if (halfWidth > 0f && across.sqrMagnitude > 1e-4f)
            {
                across = across.normalized * (halfWidth * SideFraction);
                n += Covers(center + across, cam) + Covers(center - across, cam);
            }
            return n;
        }

        // Quem pode aparecer na frente do alvo: a criança, o Bipe e os outros atores da cena (com a meia largura de cada um).
        private void FrontActors()
        {
            _front.Clear();
            var player = _game.Player?.Body;
            if (player != null && _shotTarget != player) _front.Add((_hero, ForegroundBodyM));
            var bipe = Bipe?.Invoke();
            if (bipe != null && _shotTarget != bipe) _front.Add((bipe.position, ForegroundBodyM));
            foreach (var actor in _named.Values)
            {
                if (actor == null || actor == _shotTarget || !actor.gameObject.activeInHierarchy) continue;
                var body = ActorBox(actor);
                _front.Add((body.center, Mathf.Min(CrowdMaxBodyM, Mathf.Max(body.extents.x, body.extents.z))));
            }
        }

        // Quantos atores ficam dentro do quadro (da câmera eye olhando para o alvo) a menos de 60% da distância do alvo.
        private int Foreground(Vector3 focus, Vector3 eye, float fov)
        {
            var depth = (focus - eye).magnitude;
            if (depth < 0.1f) return 0;
            var inverse = Quaternion.Inverse(CutsceneCamera.Aim(eye, focus).rotation);
            var halfH = Mathf.Tan(Mathf.Clamp(fov, 20f, 100f) * 0.5f * Mathf.Deg2Rad);
            var halfW = halfH * Aspect();
            var n = 0;
            foreach (var (point, body) in _front)
            {
                var local = inverse * (point - eye);
                if (local.z < 0.05f || local.z > depth * ForegroundFraction) continue;
                if (Mathf.Abs(local.x) < halfW * local.z + body && Mathf.Abs(local.y) < halfH * local.z + body) n++;
            }
            return n;
        }

        // Quanto o alvo da tomada ainda anda até ela acabar (ação "move" que já começou ou começa durante a tomada).
        private Vector3 Travel()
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

        private static readonly float[] MidSample = { 0.5f };
        private static readonly float[] OrbitSamples = { 0f, 0.5f, 1f };

        // O alto do alvo: o que tampa a cabeça dele (viga, ponte, galho) também tampa a cena.
        private static Vector3 Head(Bounds box) => box.center + Vector3.up * (box.extents.y * HeadFraction);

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
                // Ator grande (o Ferrugem) tampa de mais longe: conta a meia largura do desenho dele.
                var body = ActorBox(actor);
                if (InFront(body.center, Mathf.Min(CrowdMaxBodyM, Mathf.Max(body.extents.x, body.extents.z)), focus, cam)) n++;
            }
            return n;
        }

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

        // O que ainda tampa o alvo nesta pose (telhado, viga, parede de casa, árvore) some só enquanto tampa.
        private void Reveal(Vector3 focus, Vector3 cam, Vector3 head, float halfWidth = 0f)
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
                    // E o cacto ou a árvore que corta o alvo ao meio, de lado.
                    Covers(focus + across, cam, _covering);
                    Covers(focus - across, cam, _covering);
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
            AddParts(target);
            if (also == null) return;
            foreach (var spec in also)
                if (Resolve(spec, out _, out var member)) AddParts(member);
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

        private CutsceneShot CurrentShot() => _shot >= 0 && _shot < _def.shots.Length ? _def.shots[_shot] : null;

        private void AdvanceShots()
        {
            while (_shot + 1 < _shotStart.Length && _t >= _shotStart[_shot + 1]) NextShot();
            if (_shotTarget != null) _shotPoint = _shotTarget.position;
        }

        private Pose ShotPose()
        {
            AdvanceShots();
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
                pose = CutsceneCamera.Frame(pose, shot.type, box.center, height, fov, shot.fill, Aspect(), width);
                focus = box.center;
                head = Head(box);
                halfWidth = Mathf.Max(box.extents.x, box.extents.z);
                if (_shotYaw != 0f || _shotRaise != 0f)
                    pose = CutsceneCamera.Aim(focus + Quaternion.Euler(0f, _shotYaw, 0f) * (pose.position - focus) + Vector3.up * _shotRaise, focus);
            }
            if (_shotFallback || shot == null || shot.type == Cutscene.ShotHero) pose = CutsceneCamera.Widen(pose, _hero, Aspect());
            // A panorâmica fica parada ao lado da criança e só gira: a parede que conta é a que está entre as duas.
            // (Do alvo, que pode estar longe e atrás de um morro, a câmera ia parar encostada no morro.)
            var pan = !_shotFallback && shot != null && shot.type == Cutscene.ShotPan;
            pose = Unblock(pose, pan ? _hero + Vector3.up * PanAnchorUpM : focus);
            Reveal(focus, pose.position, head, halfWidth);
            var blend = Mathf.Min(ShotBlendSeconds, _shotLength[_shot] * 0.4f);
            if (_shot > 0 && _t - _shotStart[_shot] < blend) pose = CutsceneCamera.Blend(_shotFrom, pose, (_t - _shotStart[_shot]) / blend);
            return pose;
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
            var t = _t;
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
                    t.position = Vector3.Lerp(s.From, s.To, e) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * a.amount);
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
                pos.y = hit.point.y;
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
