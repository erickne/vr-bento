using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// A abertura da jornada em 3D, dentro da primeira fase: a nave do Bipe voa no espaço, a mão de fumaça a agarra,
    /// as engrenagens caem pelo mundo, a nave tomba na clareira, o herói chega e o Bipe mostra o caminho. A voz do Bipe
    /// conta cada tomada. Pula só com um aperto novo do A ou um toque no botão do canto, depois de 2 s.
    /// </summary>
    [DefaultExecutionOrder(1001)]
    public sealed class OpeningFilm : MonoBehaviour
    {
        // ---------- tempo ----------
        /// <summary>Segundos antes de poder pular.</summary>
        public const float SkipAfterSeconds = 2f;
        private const float VoiceLeadS = 0.35f;            // a fala entra um pouco depois do corte
        private const float VoiceTailS = 0.6f;             // respiro depois da fala antes do próximo corte
        private static readonly float[] MinShotS = { 5.6f, 5.2f, 5.4f, 5.2f, 6.4f, 5.6f };
        private const float ReturnS = 1.2f;                // mistura de volta para a câmera do jogo
        private const float BarsInS = 0.5f;

        // ---------- lugares (m) ----------
        private const float SpaceUpM = 420f;               // o espaço fica bem acima da fase (fora do plano de corte dela)
        private const float MapDownM = 150f;               // o mapa do mundo fica abaixo do espaço
        private const float MapScale = 1.6f;               // o disco do mundo (60 m) cresce para encher a tela de cima
        private const float CruiseSpeed = 4.5f;            // m/s da nave no espaço
        private const float StarShellM = 86f;
        private const int StarTotal = 150;
        private const float FovDeg = 48f;
        private const float CamPadM = 0.5f;                // a câmera fica este tanto antes de uma parede
        private const float ShipCenterM = 2.25f;           // meio da nave (altura 4,5 m)

        // ---------- ritmo de efeitos ----------
        private const float FlameEveryS = 0.05f;
        private const float SparkEveryS = 0.22f;
        private const float SmokeEveryS = 0.09f;
        private const float AlarmHz = 3f;
        private const float AlarmIntensity = 5f;
        private const float ShakeM = 0.18f;
        private const float GrabAtS = 1.5f, LetGoAtS = 3.1f;
        private const float ImpactAtS = 1.5f;              // tomada 4: a nave bate no chão
        private const float BipeOutAtS = 2.2f;
        private const float WalkS = 2.6f;                  // tomada 5: o herói chega
        private const float GlintEveryS = 0.55f;

        private static readonly Color Orange = new Color(1f, 0.55f, 0.12f);
        private static readonly Color Yellow = new Color(1f, 0.9f, 0.35f);
        private static readonly Color SmokeGrey = new Color(0.32f, 0.3f, 0.34f);
        private static readonly Color Dirt = new Color(0.55f, 0.42f, 0.28f);
        private static readonly Color GearColor = new Color(1f, 0.55f, 0.1f);
        private static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
        private static readonly Color SpaceColor = new Color(0.03f, 0.025f, 0.11f);   // fundo do espaço (a câmera limpa com ele)
        private static readonly Vector4 NoFog = new Vector4(100000f, 200000f, 0f, 0f);
        private static readonly int FogRangeId = Shader.PropertyToID("_VrFogRange");

        private GameContext _game;
        private Bipe _bipe;
        private AudioSource _voice;
        private readonly IntroClock _clock = new IntroClock();
        private Action _done;
        private NarrationLine[] _lines = Array.Empty<NarrationLine>();
        private AudioClip[] _clips = Array.Empty<AudioClip>();
        private float[] _starts = Array.Empty<float>();
        private float _duration;
        private int _shot = -1;
        private bool _voiced;
        private bool _returning;
        private float _returnT;
        private bool _wasDown;
        private bool _savedFrozen;
        private float _savedFov;
        private Pose _pose, _last;
        private float _shakeLeft;

        // cenário e atores
        private Transform _root;
        private Rocket _rocket;
        private Transform _ship;
        private Vector3 _rocketPos, _shipLocalPos;
        private Quaternion _rocketRot, _shipLocalRot;
        private Vector3 _restCenter, _port;
        private Vector3 _spawn, _toSpawn, _side, _gear, _toGear, _meet;
        private float _heroYaw;
        private Vector3 _spaceO, _mapO;
        private Transform _flame, _grabPoint, _dizzy, _rocketSlot;
        private Light _alarm;
        private SmokeHand _hand;
        private SkyDome _levelDome;
        private CameraClearFlags _savedClear;
        private Color _savedBack;
        private bool _clearKept;
        private Vector3 _crashDir, _meetDir;
        private Vector4 _keptFog;
        private bool _fogKept;
        private CutsceneFrame _frame;
        private CutsceneLights _lights;
        private readonly List<CutsceneEmote> _emotes = new List<CutsceneEmote>();
        private readonly List<Transform> _flyGears = new List<Transform>();
        private readonly List<Vector3> _gearFrom = new List<Vector3>(), _gearTo = new List<Vector3>();
        private Vector3 _fallFrom, _fallVel;
        private float _fxT, _sparkT, _smokeT, _glintT;
        private readonly HashSet<string> _fired = new HashSet<string>();
        private CutsceneSkipButton _skip;
        private Light _glintLamp;
        private GameObject _map;
        private Transform _beacon, _beaconGear;
        private const float BeaconHeightM = 7f, BeaconWidthM = 0.22f;

        /// <summary>A abertura está passando (inclui a volta para a câmera do jogo).</summary>
        public bool Playing { get; private set; }
        /// <summary>O Bipe está falando agora: a música abaixa.</summary>
        public bool Talking => Playing && _voice != null && _voice.isPlaying;
        /// <summary>Segundos de filme já vistos.</summary>
        public float Elapsed => _clock.Time;
        /// <summary>Tamanho do filme em segundos (sem a volta).</summary>
        public float Duration => _duration;
        /// <summary>Tomada atual (0 a 5), -1 parada.</summary>
        public int Shot => _shot;
        /// <summary>Quantas tomadas o filme tem.</summary>
        public int ShotCount => MinShotS.Length;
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
            return film;
        }

        /// <summary>Verdadeiro se a historinha tem falas de abertura (sem elas não há filme).</summary>
        public static bool Has(NarrationBook book) => book != null && book.opening != null && book.opening.Length > 0;

        /// <summary>Tamanho de cada tomada: o mínimo dela ou a fala com folga.</summary>
        public static float ShotSeconds(int shot, float voiceSeconds) =>
            Mathf.Max(MinShotS[Mathf.Clamp(shot, 0, MinShotS.Length - 1)], voiceSeconds + VoiceLeadS + VoiceTailS);

        /// <summary>Começa a abertura na fase já aberta; done roda quando a câmera voltou para o jogo.</summary>
        public bool Play(string story, NarrationLine[] lines, Action done)
        {
            if (Playing || _game?.Player?.Body == null || _game.LevelRoot == null) return false;
            _rocket = _game.LevelRoot.GetComponentInChildren<Rocket>();
            if (_rocket == null || _rocket.Ship == null) return false;
            _done = done;
            _lines = lines ?? Array.Empty<NarrationLine>();
            _clips = new AudioClip[MinShotS.Length];
            _starts = new float[MinShotS.Length + 1];
            for (var i = 0; i < MinShotS.Length; i++)
            {
                var line = i < _lines.Length ? _lines[i] : null;
                _clips[i] = line != null && !string.IsNullOrEmpty(line.clip) ? ClipLoader?.Invoke(Narration.ClipPath(story, line.clip)) : null;
                _starts[i + 1] = _starts[i] + ShotSeconds(i, _clips[i] != null ? _clips[i].length : 0f);
            }
            _duration = _starts[MinShotS.Length];
            Playing = true;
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
            _savedFrozen = player.Frozen;
            player.Frozen = true;
            _game.Pause.Hold(this);

            _root = new GameObject("OpeningSet").transform;
            _root.SetParent(_game.LevelRoot, false);

            _ship = _rocket.Ship;
            var rt = _rocket.transform;
            _rocketPos = rt.position; _rocketRot = rt.rotation;
            _shipLocalPos = _ship.localPosition; _shipLocalRot = _ship.localRotation;
            _restCenter = _ship.TransformPoint(new Vector3(0f, ShipCenterM, 0f));
            _port = _ship.TransformPoint(new Vector3(0f, ShipCenterM * 1.1f, 1.1f));

            _spawn = player.Body.position;
            _toSpawn = Flat(_spawn - _restCenter, rt.forward);
            _side = Vector3.Cross(Vector3.up, _toSpawn);
            _gear = NearestGear(_restCenter);
            _meet = Ground(_restCenter + _toSpawn * 3.4f);
            _toGear = Flat(_gear - _meet, -_toSpawn);
            _heroYaw = Quaternion.LookRotation(_toGear).eulerAngles.y;
            // A câmera da clareira fica do lado aberto (sem paredão na cara) e com fundo longe atrás da nave.
            // A fase põe a criança de frente para o campo aberto (spawnYaw): o paredão fica atrás dela. A câmera fica de
            // lado, um pouco para o lado do paredão, e olha para o campo; o fundo é a clareira, não a pedra.
            var facing = Flat(player.Body.forward, _toSpawn);
            var across = Vector3.Cross(Vector3.up, facing);
            var lift = _restCenter + Vector3.up * 1.2f;
            if (Reach(lift, -across, 14f) > Reach(lift, across, 14f)) across = -across;
            _crashDir = (across - facing * 0.55f).normalized;
            _meetDir = (across - facing * 0.7f).normalized;

            _grabPoint = Child("GrabPoint", _ship, new Vector3(0f, ShipCenterM, 0f));
            _rocketSlot = Child("Slot", _root, _restCenter + Vector3.up * 0.4f, true);

            _spaceO = _rocketPos + Vector3.up * SpaceUpM;
            _mapO = _spaceO + Vector3.down * MapDownM;
            BuildSpace();
            BuildMap();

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
            if (_bipe != null) _bipe.gameObject.SetActive(false);
            // O Bipe está dentro da nave; o herói ainda não chegou.
            Hero(false);
        }

        private void BuildSpace()
        {
            var space = Child("Space", _root, _spaceO, true);

            var stars = Child("Stars", space, _spaceO, true);
            var rng = new System.Random(121);
            for (var i = 0; i < StarTotal; i++)
            {
                var dir = new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 1.6f - 0.6f, (float)rng.NextDouble() * 2f - 0.6f);
                if (dir.sqrMagnitude < 0.05f) dir = Vector3.forward;
                var size = 0.5f + (float)rng.NextDouble() * 0.6f;
                var tint = i % 7 == 0 ? new Color(1f, 0.85f, 0.55f) : i % 5 == 0 ? new Color(0.75f, 0.85f, 1f) : new Color(1f, 1f, 0.96f);
                Art.Part(PrimitiveType.Sphere, stars, dir.normalized * (StarShellM - (float)rng.NextDouble() * 12f), Vector3.one * size, tint);
            }
            Art.Merge(stars, "openingStars");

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

        private static void Continent(Transform planet, Vector3 dir, float size, Color color)
        {
            var d = dir.normalized;
            var part = Art.Part(PrimitiveType.Sphere, planet, d * 54.8f, new Vector3(size, size * 0.6f, 3f), color);
            part.transform.localRotation = Quaternion.LookRotation(d);
        }

        private void BuildMap()
        {
            var map = StoryProps.Build("worldmap", _root);
            map.transform.position = _mapO;
            map.transform.localScale = Vector3.one * MapScale;
            map.SetActive(false);
            _map = map;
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
            var step = _clock.Tick(Time.deltaTime, IntroClock.ScreenReady && _game.Camera?.Camera != null && _game.Camera.Camera.isActiveAndEnabled);
            if (!_clock.Started) return;
            if (pressed) Skip();
            if (_returning) return;
            Tick(step);
        }

        private void Tick(float dt)
        {
            var t = _clock.Time;
            var shot = Array.FindLastIndex(_starts, s => s <= t);
            if (t >= _duration) { BeginReturn(); return; }
            shot = Mathf.Clamp(shot, 0, MinShotS.Length - 1);
            if (shot != _shot) Cut(shot);
            var u = t - _starts[shot];
            if (!_voiced && u >= VoiceLeadS && _clips[shot] != null)
            {
                _voiced = true;
                _voice.clip = _clips[shot];
                _voice.Play();
                var line = shot < _lines.Length ? _lines[shot] : null;
                if (shot != 4 && line?.icons != null && line.icons.Length > 0 && _bipe != null && _bipe.gameObject.activeSelf) _bipe.ShowIcon(line.icons[0]);
            }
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
                _dizzy.position = _bipe.transform.position + Vector3.up * 0.55f;
                _dizzy.Rotate(0f, 300f * dt, 0f, Space.World);
            }
            _lights?.Follow(Subject(shot), _pose, dt);
        }

        private void LateUpdate()
        {
            if (!Playing) return;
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
            var shaken = CutsceneCamera.Widen(_pose, Subject(_shot), cam.aspect);
            if (_shakeLeft > 0f)
            {
                var n = Time.time * 23f;
                var amount = ShakeM * Mathf.Clamp01(_shakeLeft / 0.4f);
                shaken.position += shaken.rotation * new Vector3(Mathf.PerlinNoise(n, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, n) - 0.5f, 0f) * (2f * amount);
            }
            _last = shaken;
            cam.fieldOfView = FovDeg;
            cam.transform.SetPositionAndRotation(shaken.position, shaken.rotation);
        }

        // ---------- cortes ----------

        private void Cut(int shot)
        {
            _shot = shot;
            _voiced = false;
            if (_voice.isPlaying) _voice.Stop();
            if (shot > 0) Sfx(Cue.Whoosh, 0.35f);
            var space = shot <= 1;
            var high = shot <= 2;
            SpaceSky(space);
            if (_levelDome != null) _levelDome.gameObject.SetActive(!space);
            if (high && !_fogKept) { _keptFog = Shader.GetGlobalVector(FogRangeId); _fogKept = true; Shader.SetGlobalVector(FogRangeId, NoFog); }
            if (!high && _fogKept) { Shader.SetGlobalVector(FogRangeId, _keptFog); _fogKept = false; }
            if (_map != null) _map.SetActive(shot == 2);
            switch (shot)
            {
                case 0: EnterCruise(); break;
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

        // Tomada 2: a mão de fumaça do Rei Magma sobe e agarra a nave; alarme, faíscas, a nave gira e cai.
        private void Grab(float u, float dt)
        {
            var rt = _rocket.transform;
            var start = CruiseAt(ShotLength(0));
            if (Once("hand"))
            {
                _hand = SmokeHand.Create(_root, Vector3.zero, 5.5f);
                _hand.transform.position = start + new Vector3(9f, -9f, 5f);
                _hand.Reach(_grabPoint, GrabAtS);
                _alarm = new GameObject("Alarm").AddComponent<Light>();
                _alarm.transform.SetParent(_ship, false);
                _alarm.transform.localPosition = new Vector3(0f, ShipCenterM * 1.2f, 1.4f);
                _alarm.type = LightType.Point; _alarm.color = new Color(1f, 0.15f, 0.1f); _alarm.range = 8f; _alarm.intensity = 0f;
                Sfx(Cue.VillainScreech, 0.4f);
            }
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
                    _shakeLeft = 1.4f;
                    Sfx(Cue.Clank, 0.7f);
                    if (_flame != null) { Destroy(_flame.gameObject); _flame = null; }
                    _fallFrom = rt.position;
                }
                var shake = Mathf.Sin(u * 55f) * 0.08f;
                rt.position = _fallFrom + new Vector3(shake, Mathf.Sin(u * 41f) * 0.06f, 0f);
                rt.rotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(u * 30f) * 1.5f);
                Sparks(dt);
            }
            else
            {
                if (Once("letgo"))
                {
                    _hand.Open();
                    _fallVel = new Vector3(1.5f, -4f, 1.5f);
                    Sfx(Cue.PartFall, 0.6f);
                }
                if (u > LetGoAtS + 0.3f && Once("dissolve")) _hand.Dissolve(1.6f);
                _fallVel += Vector3.down * 6f * dt;
                rt.position += _fallVel * dt;
                rt.rotation = Quaternion.AngleAxis(420f * dt, new Vector3(0.3f, 0.2f, 1f).normalized) * rt.rotation;
                Sparks(dt);
                Trail(dt);
            }
            if (_alarm != null) _alarm.intensity = u > GrabAtS * 0.7f && Mathf.Repeat(u * AlarmHz, 1f) < 0.5f ? AlarmIntensity : 0f;
            var center = start + Vector3.right * 2f;
            var k = Ease(u / ShotLength(1));
            var camAt = Vector3.Lerp(center + new Vector3(-7f, 2.2f, -10.5f), center + new Vector3(-5f, 0.2f, -9f), k);
            var look = Vector3.Lerp(center + new Vector3(2.5f, -1.5f, 1.5f), _ship.TransformPoint(new Vector3(0f, ShipCenterM, 0f)), Mathf.Clamp01((u - LetGoAtS) / 1.2f));
            _pose = CutsceneCamera.Aim(camAt, look);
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

        // Tomada 3: do alto do mundo, a nave cai rodando e as engrenagens voam cada uma para um lugar.
        private void EnterScatter()
        {
            if (_hand != null) { Destroy(_hand.gameObject); _hand = null; }
            _fallFrom = _mapO + new Vector3(6f, 38f, 4f);
            var targets = new[]
            {
                new Vector3(-12f, 0.8f, -10f), new Vector3(12f, 0.8f, -10f), new Vector3(-12f, 0.8f, 12f), new Vector3(13f, 0.8f, 12f),
            };
            _flyGears.Clear(); _gearFrom.Clear(); _gearTo.Clear();
            foreach (var p in targets)
            {
                var g = Art.Soft(PecaMesh.Gear(), _root, _fallFrom, GearColor).transform;
                g.localScale = Vector3.one * 3.2f;
                g.gameObject.SetActive(false);
                _flyGears.Add(g);
                _gearTo.Add(_mapO + p * MapScale);
            }
        }

        private void Scatter(float u, float dt)
        {
            var rt = _rocket.transform;
            var landAt = _mapO + new Vector3(-12f, 0.6f, -10f) * MapScale;
            const float FallS = 2.6f, OutS = 0.5f, FlyS = 2.2f;
            var f = Mathf.Clamp01(u / FallS);
            rt.position = Vector3.Lerp(_fallFrom, landAt + Vector3.up * 2f, f * f);
            rt.rotation = Quaternion.AngleAxis(500f * dt, new Vector3(0.2f, 0.4f, 1f).normalized) * rt.rotation;
            rt.localScale = Vector3.one * 1.6f;
            if (u < FallS) Trail(dt);
            if (u >= FallS && Once("mapland"))
            {
                Burst.Play(_root, landAt + Vector3.up, SmokeGrey, 20, 5f, 1.2f, 0.9f, 2f);
                Sfx(Cue.Boom, 0.45f);
                rt.gameObject.SetActive(false);
            }
            for (var i = 0; i < _flyGears.Count; i++)
            {
                var g = _flyGears[i];
                var t0 = OutS + i * 0.25f;
                if (u < t0) continue;
                if (!g.gameObject.activeSelf)
                {
                    _gearFrom.Add(rt.position);
                    g.gameObject.SetActive(true);
                    Sfx(Cue.Whoosh, 0.3f);
                }
                var from = i < _gearFrom.Count ? _gearFrom[i] : rt.position;
                var k = Mathf.Clamp01((u - t0) / FlyS);
                var arc = Vector3.Lerp(from, _gearTo[i], Ease(k)) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 9f);
                g.position = arc;
                g.Rotate(200f * dt, 340f * dt, 0f, Space.Self);
                if (k < 1f && Mathf.Repeat(u * 12f + i, 1f) < 0.35f) Burst.Play(_root, arc, Gold, 2, 0.6f, 0.6f, 0.35f, 0f);
                if (k >= 1f && Once("landed" + i))
                {
                    var glint = StoryProps.Build("glint", _root);
                    glint.transform.position = _gearTo[i];
                    glint.transform.localScale = Vector3.one * 2.6f;
                    g.gameObject.SetActive(false);
                    Sparkle.Play(_root, _gearTo[i] + Vector3.up * 2f, 14);
                    Sfx(Cue.Chime, 0.35f);
                }
            }
            var c = Ease(u / ShotLength(2));
            var camAt = Vector3.Lerp(_mapO + new Vector3(4f, 50f, -44f), _mapO + new Vector3(-2f, 40f, -34f), c);
            _pose = CutsceneCamera.Aim(camAt, _mapO + new Vector3(0f, 0f, 4f));
        }

        // Tomada 4: na clareira, a nave chega do céu, bate de lado, levanta poeira e solta fumaça; o Bipe sai tonto.
        private void EnterCrash()
        {
            foreach (var g in _flyGears) if (g != null) Destroy(g.gameObject);
            _flyGears.Clear();
            var rt = _rocket.transform;
            rt.gameObject.SetActive(true);
            rt.localScale = Vector3.one;
            _fallFrom = _restCenter + _side * -16f - _toSpawn * 4f + Vector3.up * 24f;
            _ship.localPosition = Vector3.zero;
            _ship.localRotation = Quaternion.identity;
            if (_alarm != null) { Destroy(_alarm.gameObject); _alarm = null; }
        }

        private void Crash(float u, float dt)
        {
            var rt = _rocket.transform;
            if (u < ImpactAtS)
            {
                var k = u / ImpactAtS;
                var pos = Vector3.Lerp(_fallFrom, _rocketPos, k * k);
                var vel = (_rocketPos - _fallFrom).normalized;
                rt.position = pos;
                rt.rotation = Quaternion.FromToRotation(Vector3.up, vel) * Quaternion.Euler(0f, u * 360f, 0f);
                Trail(dt);
            }
            else
            {
                if (Once("impact"))
                {
                    rt.SetPositionAndRotation(_rocketPos, _rocketRot);
                    _ship.localRotation = _shipLocalRot;
                    _shakeLeft = 0.8f;
                    Burst.Play(_root, _restCenter, Dirt, 24, 6f, 1.1f, 0.4f, 9f);
                    Burst.Play(_root, _restCenter, SmokeGrey, 18, 3f, 1.6f, 0.9f, -0.5f);
                    Dust.Ring(_root, Ground(_restCenter), 2f, 20);
                    var smoke = StoryProps.Build("smoke", _root);
                    smoke.transform.position = _ship.TransformPoint(new Vector3(0f, 0.3f, 0f)) + Vector3.up * 0.4f;
                    smoke.transform.localScale = Vector3.one * 0.6f;
                    Sfx(Cue.Boom, 0.7f);
                    Sfx(Cue.LandHard, 0.6f);
                }
                // Quica uma vez no chão.
                var b = u - ImpactAtS;
                _ship.localPosition = _shipLocalPos + Vector3.up * (Mathf.Abs(Mathf.Sin(b * 9f)) * Mathf.Exp(-b * 6f) * 0.5f);
            }
            if (u >= BipeOutAtS && Once("bipeout") && _bipe != null)
            {
                _bipe.gameObject.SetActive(true);
                _bipe.transform.position = _port;
                _bipe.Stage(_restCenter + _toSpawn * 2.2f + _side * 0.6f + Vector3.up * 0.5f, _pose.position);
                _dizzy = DizzyStars(_root);
                _bipe.ShowIcon("ship");
                Burst.Play(_root, _port, Color.white, 10, 3f, 0.5f, 0.15f, 2f);
                Sfx(Cue.BipeChirp, 0.6f);
                Sfx(Cue.VillainDizzy, 0.35f);
            }
            var c = Ease(u / ShotLength(3));
            var want = _restCenter + _crashDir * 9.5f + Vector3.Cross(Vector3.up, _crashDir) * 2.5f + Vector3.up * 1.6f;
            var camAt = Clear(_restCenter + Vector3.up * 0.5f, Vector3.Lerp(want + Vector3.up * 1.2f, want - _crashDir * 2f + Vector3.up * 0.4f, c));
            var look = u < ImpactAtS ? Vector3.Lerp(rt.position, _restCenter, Mathf.Clamp01(u / ImpactAtS) * 0.7f + 0.3f) : _restCenter + Vector3.up * 0.2f;
            _pose = CutsceneCamera.Aim(camAt, look);
        }

        // Tomada 5: o herói chega correndo, o Bipe mostra o buraco na nave e o balão com a engrenagem.
        private Vector3 _walkFrom;

        private void EnterMeet()
        {
            _walkFrom = Ground(_meet + _toSpawn * 5.5f - _side * 1.5f);
            Hero(true);
            _game.Player.Teleport(_walkFrom, Quaternion.LookRotation(Flat(_meet - _walkFrom, -_toSpawn)).eulerAngles.y);
            if (_bipe != null) _bipe.Stage(_restCenter + _toSpawn * 2.2f + _side * 0.6f + Vector3.up * 0.5f, _walkFrom + Vector3.up);
        }

        private void Meet(float u, float dt)
        {
            var k = Mathf.Clamp01(u / WalkS);
            var at = Ground(Vector3.Lerp(_walkFrom, _meet, Mathf.SmoothStep(0f, 1f, k)));
            var yaw = Quaternion.LookRotation(k < 1f ? Flat(_meet - _walkFrom, -_toSpawn) : Flat(_restCenter - _meet, -_toSpawn)).eulerAngles.y;
            _game.Player.Teleport(at, yaw);
            var avatar = _game.Player.Body.GetComponentInChildren<PlayerAvatar>();
            if (u >= WalkS && Once("arrive"))
            {
                if (_dizzy != null) { Destroy(_dizzy.gameObject); _dizzy = null; }
                if (_bipe != null)
                {
                    _bipe.Stage(_restCenter + _toSpawn * 1.3f + _side * 1.2f + Vector3.up * 0.6f, _restCenter);
                }
                Sfx(Cue.BipeHappy, 0.5f);
            }
            GearBalloon(dt);
            if (avatar != null && u >= WalkS) avatar.Glance(_restCenter, 1f);
            var mid = Vector3.Lerp(at, _restCenter, 0.45f);
            var want = mid + _meetDir * 7.2f + Vector3.up * 1.4f;
            var c = Ease(u / ShotLength(4));
            var camAt = Clear(mid + Vector3.up, Vector3.Lerp(want + _meetDir * 1.5f + Vector3.up * 0.4f, want, c));
            _pose = CutsceneCamera.Aim(camAt, Vector3.Lerp(at + Vector3.up * 0.9f, mid + Vector3.up * 0.9f, c));
        }

        // Tomada 6: o Bipe aponta o caminho; a câmera sobe e mostra a primeira engrenagem brilhando lá longe.
        private void EnterPath()
        {
            _game.Player.Teleport(_meet, _heroYaw);
            if (_bipe != null) _bipe.Stage(_meet + _toGear * 1.1f + Vector3.Cross(Vector3.up, _toGear) * 0.9f + Vector3.up * 1.5f, _gear + Vector3.up);
            _glintLamp = new GameObject("GearGlint").AddComponent<Light>();
            _glintLamp.transform.SetParent(_root, false);
            _glintLamp.transform.position = _gear + Vector3.up * 1.2f;
            _glintLamp.type = LightType.Point; _glintLamp.color = Gold; _glintLamp.range = 6f; _glintLamp.intensity = 3f;
            // Farol dourado em cima da engrenagem: de longe a criança vê onde ela está.
            _beacon = Art.Part(PrimitiveType.Cylinder, _root, Vector3.zero, new Vector3(BeaconWidthM, BeaconHeightM * 0.5f, BeaconWidthM), Gold).transform;
            _beacon.position = _gear + Vector3.up * (BeaconHeightM * 0.5f + 0.6f);
            var big = Art.Soft(PecaMesh.Gear(), _root, _gear + Vector3.up * 1.6f, GearColor).transform;
            big.localScale = Vector3.one * 2.2f;
            _beaconGear = big;
        }

        private void Path(float u, float dt)
        {
            GearBalloon(dt);
            _game.Player.Teleport(_meet, _heroYaw);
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
            var c = Ease(u / ShotLength(5));
            var side = Vector3.Cross(Vector3.up, _toGear);
            if (Vector3.Dot(side, _restCenter - _meet) > 0f) side = -side;   // a câmera fica do lado sem a nave
            var from = _meet - _toGear * 3.6f + side * 1.8f + Vector3.up * 1.5f;
            var to = _meet - _toGear * 6f + side * 2.6f + Vector3.up * 3.8f;
            var camAt = Clear(_meet + Vector3.up * 1.2f, Vector3.Lerp(from, to, c));
            // Termina com o herói embaixo e a engrenagem com o farol lá na frente, os dois no quadro.
            var look = Vector3.Lerp(_meet + Vector3.up * 1.2f + _toGear * 2.5f, Vector3.Lerp(_meet, _gear, 0.4f) + Vector3.up * 1f, c);
            _pose = CutsceneCamera.Aim(camAt, look);
        }

        // ---------- fim ----------

        private void BeginReturn()
        {
            if (_returning) return;
            _returning = true;
            _returnT = 0f;
            _voice.Stop();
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
            _grabPoint = null; _flame = null; _alarm = null;
            foreach (var e in _emotes) e.Destroy();
            _emotes.Clear();
            _lights?.Destroy();
            _lights = null;
            if (_fogKept) { Shader.SetGlobalVector(FogRangeId, _keptFog); _fogKept = false; }
            if (_levelDome != null) _levelDome.gameObject.SetActive(true);
            if (_root != null) Destroy(_root.gameObject);
            _root = null;
            SpaceSky(false);
            _dizzy = null;
            if (_game.Player?.Body != null)
            {
                Hero(true);
                _game.Player.Teleport(_meet, _heroYaw);
            }
            if (_bipe != null)
            {
                _bipe.gameObject.SetActive(true);
                _bipe.Stage(null, null);
            }
            _skip?.Show(false);
        }

        private void Finish()
        {
            Playing = false;
            _returning = false;
            _shot = -1;
            _frame?.Destroy();
            _frame = null;
            _skip?.Destroy();
            _skip = null;
            var cam = _game.Camera?.Camera;
            if (cam != null && _savedFov > 0f) cam.fieldOfView = _savedFov;
            if (_game.Player != null) _game.Player.Frozen = _savedFrozen;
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

        private void Sfx(string cue, float volume) => _game.Audio?.Play(cue, null, volume);

        private Vector3 Subject(int shot)
        {
            switch (shot)
            {
                case 0:
                case 1: return _ship != null ? _ship.TransformPoint(new Vector3(0f, ShipCenterM, 0f)) : _spaceO;
                case 2: return _mapO;
                case 3: return _restCenter;
                case 4: return Vector3.Lerp(_meet, _restCenter, 0.4f) + Vector3.up;
                default: return _meet + Vector3.up;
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
        private const float CamRadiusM = 0.7f;   // folga da lente contra o cenário (m)
        private Vector3 Clear(Vector3 subject, Vector3 want)
        {
            var dir = want - subject;
            var dist = dir.magnitude;
            if (dist < 0.01f) return want;
            // Esfera, não raio: pega também o barranco ao lado da lente, que o plano de corte próximo atravessaria.
            var hits = Physics.SphereCastAll(subject, CamRadiusM, dir / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            var near = dist;
            foreach (var h in hits)
            {
                if (Ignored(h.collider)) continue;
                near = Mathf.Min(near, h.distance - CamPadM);
            }
            return subject + dir / dist * Mathf.Max(2.5f, near);
        }

        private bool Ignored(Collider c)
        {
            var t = c.transform;
            var body = _game.Player?.Body;
            if (body != null && t.IsChildOf(body)) return true;
            return _rocket != null && t.IsChildOf(_rocket.transform);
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

        // O balão do Bipe fica na engrenagem (o que falta na nave) até o fim, sem voltar para o ícone da missão.
        private float _balloonT;
        private void GearBalloon(float dt)
        {
            _balloonT -= dt;
            if (_balloonT > 0f || _bipe == null) return;
            _balloonT = 2.5f;
            _bipe.ShowIcon("gear");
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

        // Para onde a câmera olha a partir do assunto: o lado com espaço livre na frente (até 10 m) e fundo longe atrás.
        private Vector3 OpenDir(Vector3 center, Vector3 prefer, float sideWeight)
        {
            const int Samples = 16;
            var from = center + Vector3.up * 1.2f;
            var best = prefer;
            var bestScore = float.MinValue;
            for (var i = 0; i < Samples; i++)
            {
                var d = Quaternion.Euler(0f, i * 360f / Samples, 0f) * Vector3.forward;
                var front = Mathf.Min(Reach(from, d, 12f), 10f);
                var back = Mathf.Min(Reach(from, -d, 40f), 40f);
                var lean = sideWeight > 0f ? Mathf.Abs(Vector3.Dot(d, prefer)) * 3f * sideWeight : Vector3.Dot(d, prefer) * 2f;
                var score = front + back * 0.25f + lean;
                if (score > bestScore) { bestScore = score; best = d; }
            }
            return best;
        }

        // Com um paredão perto, a câmera olha ao longo dele (um pouco afastada), não para ele: o paredão não enche a tela.
        private Vector3 AlongWall(Vector3 center, Vector3 fallback, float away)
        {
            const int Samples = 24;
            const float WallNearM = 9f;
            var from = center + Vector3.up * 1.2f;
            var wall = Vector3.zero;
            var nearest = WallNearM;
            for (var i = 0; i < Samples; i++)
            {
                var d = Quaternion.Euler(0f, i * 360f / Samples, 0f) * Vector3.forward;
                var r = Reach(from, d, WallNearM);
                if (r < nearest) { nearest = r; wall = d; }
            }
            if (wall == Vector3.zero) return fallback;
            var along = Vector3.Cross(Vector3.up, wall);
            Vector3 a = (along - wall * away).normalized, b = (-along - wall * away).normalized;
            // O lado da câmera precisa de espaço; o fundo (do outro lado do assunto) quanto mais longe, melhor.
            float Score(Vector3 d) => Mathf.Min(Reach(from, d, 12f), 10f) + Mathf.Min(Reach(from, -d, 40f), 40f) * 0.25f;
            return Score(a) >= Score(b) ? a : b;
        }

        private float Reach(Vector3 from, Vector3 dir, float max)
        {
            var near = max;
            foreach (var h in Physics.RaycastAll(from, dir, max, ~0, QueryTriggerInteraction.Ignore))
                if (!Ignored(h.collider)) near = Mathf.Min(near, h.distance);
            return near;
        }

        // Esconde ou mostra o desenho do herói (o corpo e a câmera continuam no lugar).
        private void Hero(bool visible)
        {
            var avatar = _game.Player?.Body != null ? _game.Player.Body.GetComponentInChildren<PlayerAvatar>(true) : null;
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
