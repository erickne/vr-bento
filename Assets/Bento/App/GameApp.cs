using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bento.App
{
    /// <summary>
    /// Liga o jogo: monta os serviços do motor, registra as mecânicas, mostra o título e abre
    /// os níveis de uma historinha. É o único lugar que conhece as três camadas ao mesmo tempo.
    /// </summary>
    public sealed class GameApp : MonoBehaviour
    {
        private const float SecondsAfterLevelDone = 5f;
        private const float PlayerShadowRadius = 0.45f;
        private const string AlbumPrefix = "album:";
        /// <summary>A nave pousada: base calma, fora da lista de fases.</summary>
        public const string HubLevel = "nave";
        private const float SecondsBeforeRetry = 1.2f;   // pausa entre perder o último coração e recomeçar a fase
        private const float SavedGroundProbeM = 30f;     // quanto abaixo do ponto de volta salvo ainda conta como chão
        private const float SavedGroundLiftM = 1f;       // o raio parte um pouco acima do ponto (pés no chão)
        private static readonly string[] VillainLooks = { "deer", "hooded", "alien", "rival" };
        /// <summary>As salas amarelas: fase escondida, fora da lista de fases, aberta por uma passagem secreta (cartão 104).</summary>
        public const string SecretLevel = "oculta";
        /// <summary>Contador do inventário que guarda a fase escondida no save: 1 achada, 2 terminada.</summary>
        public const string SecretKey = "secret:" + SecretLevel;
        /// <summary>O bicho que só mora na fase escondida; ganha página no álbum depois de entregue.</summary>
        public const string SecretSpecies = "sombra";
        /// <summary>As espécies do álbum, na ordem dos mundos.</summary>
        public static readonly string[] AlbumSpecies =
        {
            "bunny", "fox", "squirrel", "hedgehog", "frog", "bat", "mole", "bird", "duck", "turtle", "goat", "penguin"
        };

        private string _story = StoryCatalog.Default;
        // Historinha dada no Create (testes): a abertura não troca.
        private bool _storyForced;
        private string[] _levels;
        private int _slot;
        private ISaveStore _store;
        private LevelInstance _level;
        private MissionRunner _missions;
        private SaveService _save;
        private SynthAudio _audio;
        private TouchInput _touch;
        private CameraDirector _cameras;
        private PauseMenu _pause;
        private LevelBrief _brief;
        private TitleScreen _title;
        private Lives _lives;
        // Cartão 127: depois do perfil vêm a dificuldade (só na primeira vez) e a historinha (só com duas ou mais).
        private DifficultyScreen _difficultyScreen;
        private StoryScreen _storyScreen;
        private int _pendingSlot;
        private ViewMode _pendingMode;
        private System.IDisposable _outOfLives;
        private string _levelId;
        // Última fase da historinha em que a criança esteve: é para ela que o mapa volta (a nave não conta).
        private string _lastLevel;
        private string _musicKey;
        private Hud _hud;
        private WorldMap _map;
        private SaveData _saved;
        // Fase escondida: de onde a criança entrou (fase, ponto, giro e a foto do progresso dela) e o pedido pendente.
        private string _secretHost;
        private Vector3 _secretSpot;
        private float _secretYaw;
        private SaveData _secretSave;
        private MiniGame _mini;             // o mini game do Fácil, enquanto está na tela
        private int _secretMove;            // 0 nada, 1 entrar, 2 sair (feito no próximo Update, fora do evento)
        private bool _introSeen;
        private int _page;
        /// <summary>Fases por mundo no mapa quando a historinha não diz (story.json "levelsPerPage").</summary>
        public const int LevelsPerWorld = StoryInfo.DefaultLevelsPerPage;
        /// <summary>Fases por mundo no mapa da historinha da partida.</summary>
        /// <summary>As cenas de história da partida.</summary>
        public CutsceneDirector Cutscenes => _cutscene;
        public int LevelsPerPage => StoryCatalog.Find(_story)?.LevelsPerPage ?? LevelsPerWorld;
        private BipeVoice _voice;
        // Narração da história (começo e fim de cada fase, missões); o texto vem depois, em Resources/Stories/<historinha>/narration.
        private NarrationPlayer _narration;
        private CutsceneDirector _cutscene;
        private Bipe _bipe;
        private string _narrationIcon = "";
        private const float OutroSafetySeconds = 10f;   // fim da fase: espera a fala do fim, nunca mais que isto além dela
        private AlbumScreen _album;
        private PadCalibration _padCalibration;
        private StoryCard _storyCard;
        private OpeningFilm _opening;
        private StoryFilm _films;
        private Wardrobe _wardrobe;
        private FxDirector _fx;
        private TutorialCoach _coach;
        private const string TutorialDone = "tutorial:done";
        // Cartão 117: as cenas vistas antes desta versão (marcadas já no começo, mesmo cortadas, e mantidas pela jornada
        // nova) voltam a tocar uma vez. Mora no inventário, como o tutorial: o formato do save não muda.
        private const string ScenesAgainKey = "cenas:de-novo:";
        public TutorialCoach Coach => _coach;
        private SessionClock _clock;
        private ShopScreen _shop;
        private bool _shopFromTitle;
        private PlayerMotor _motor;
        private FriendsScreen _friends;
        private readonly System.Collections.Generic.List<string> _done = new System.Collections.Generic.List<string>();

        public GameContext Game { get; private set; }
        public TitleScreen Title => _title;
        /// <summary>Escolha da dificuldade depois do perfil (cartão 127).</summary>
        public DifficultyScreen DifficultyScreen => _difficultyScreen;
        /// <summary>Escolha da historinha depois do perfil (cartão 127).</summary>
        public StoryScreen StoryScreen => _storyScreen;
        public WorldMap Map => _map;
        public AlbumScreen Album => _album;
        public StoryCard Story => _storyCard;
        /// <summary>A abertura em 3D da jornada (cartão 121).</summary>
        public OpeningFilm Opening => _opening;
        /// <summary>Os filmes de capítulo e do final em 3D (para testes).</summary>
        public StoryFilm Films => _films;
        public Wardrobe Wardrobe => _wardrobe;
        /// <summary>A lojinha da tela inicial.</summary>
        public ShopScreen Shop => _shop;
        /// <summary>Tela de jogar a dois (e a sessão aberta, se houver).</summary>
        public FriendsScreen Friends => _friends;
        public string CurrentLevel => _level?.Def.id;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            // Os testes de PlayMode montam o que precisam; o jogo inteiro só atrapalharia.
            if (SceneManager.GetActiveScene().name.StartsWith("InitTestScene")) return;
            // O óculos nunca abre sozinho: se o XR subiu na abertura, cai antes do primeiro quadro.
            GogglesDisplay.ForceOff();
            // Save em arquivo; o que estava no PlayerPrefs é copiado uma vez e o antigo fica onde está.
            var files = new FileSaveStore(Application.persistentDataPath);
            FileSaveStore.Migrate(new PlayerPrefsSaveStore(), files);
            // Ordem nova das fases (história de 24/12/2026): save antigo recomeça a jornada, guardando o que ganhou.
            for (var slot = 0; slot < ParentsPanel.ProfileCount; slot++) JourneyRestart.Run(files, slot);
            // Só o jogo de verdade anima as trocas; os testes que montam o App seguem com a troca na hora.
            Create(files).Game.Transition.Enabled = true;
        }

        public static GameApp Create(ISaveStore store, string story = null, string[] levels = null)
        {
            var go = new GameObject("Bento");
            go.SetActive(false);
            var app = go.AddComponent<GameApp>();
            app._store = store;
            if (story != null) { app._story = story; app._levels = levels; app._storyForced = true; }
            go.SetActive(true);
            DontDestroyOnLoad(go);
            return app;
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            _levels ??= LevelLoader.Levels(_story);
            Game = new GameContext();
            // Todo pacote de mecânicas (IMechanicPack) do assembly das mecânicas se registra sozinho.
            MechanicPacks.RegisterAll(Game.Mechanics, typeof(BasicMechanics).Assembly);
            WarnMissingMechanics(_story);

            _audio = SynthAudio.Create(Game, transform);
            _audio.MusicVolume = ParentsPanel.SavedMusic;
            _audio.SfxVolume = ParentsPanel.SavedSfx;
            PlayMusicFor(null);

            InputRouter.CreateDefault(Game, transform);
            Game.Events.Subscribe<ToolUsed>(e =>
            {
                if (Game.Camera != null && Game.Camera.Goggles)
                    GogglesDisplay.Note("BentoXR tiro " + e.Tool + " de=" + e.Origin.ToString("0.00") + " para=" + e.Direction.ToString("0.00"));
            });
            _touch = GetComponentInChildren<TouchInput>(true);
            var player = PlayerMotor.Create(Game, transform);
            _motor = player;
            BlobShadow.Attach(player.transform, PlayerShadowRadius);
            _cameras = CameraDirector.Create(Game, transform, ViewMode.Screen);
            _hud = Hud.Create(Game, transform);
            ScreenTransition.Create(Game, transform);
            _pause = PauseMenu.Create(Game, transform);
            // Sair da fase: o círculo fecha na criança e a tela do título abre (cartão 122).
            _pause.HomeRequested += () => Cover(TransitionKind.Iris, ShowTitle, PlayerFocus());
            _pause.ViewRequested += ChangeView;
            _pause.RestartRequested += () => Cover(TransitionKind.Respawn, RestartFromCheckpoint, PlayerFocus(), null, PlayerFocus);
            _pause.SoundToggled += on => ApplySfx(on ? ParentsPanel.SavedSfx : 0f);
            _pause.MusicToggled += on => _audio.MusicVolume = on ? ParentsPanel.SavedMusic : 0f;
            BubblerTool.Attach(Game, transform);
            ToyBelt.Attach(Game, transform); // mochila a jato e armas de brinquedo do cinto de itens
            _bipe = Bipe.Attach(Game, transform);
            _voice = BipeVoice.Attach(Game, transform);
            _voice.Mouth = (clip, t) => Boca.Fala(_bipe != null ? _bipe.transform : null, clip, t);
            _voice.Volume = ParentsPanel.SavedSfx;
            // As falas curtas que ensinam ("vamos lá", "pegue as nozes") também são uma vez por perfil (cartão 124).
            _voice.IsHeard = key => _save != null && _save.HasHeard(key);
            _voice.MarkHeard = key => _save?.MarkHeard(key);
            // Na primeira fase a dica da coleta espera o tutorial dos controles acabar (ele ainda nem começou ao abrir a fase).
            _voice.HoldGuidance = () => TutorialPending(_levelId);
            _narration = NarrationPlayer.Create(Game, transform);
            _narration.Volume = ParentsPanel.SavedSfx;
            // "Já ouvida" mora no save do perfil: jogar a fase de novo não repete a fala.
            _narration.IsHeard = key => _save != null && _save.HasHeard(key);
            _narration.MarkHeard = key => _save?.MarkHeard(key);
            // Uma voz por vez: a narração espera a fala curta do Bipe acabar, e o Bipe espera a narração.
            // Cenas de história (cartão 94): uma vez por perfil, e as outras falas esperam por elas.
            _cutscene = CutsceneDirector.Create(Game, transform);
            _cutscene.Volume = ParentsPanel.SavedSfx;
            Game.Cutscenes = _cutscene;
            // Com o menu de pausa aberto, toque e botão são do menu: a entrada do chefão não conta eles como "pronto".
            _cutscene.HoldBlocked = () => _pause != null && _pause.IsOpen;
            _cutscene.IsSeen = id => _save != null && _save.HasSeen(id);
            _cutscene.MarkSeen = id => _save?.MarkSeen(id);
            _cutscene.VoiceBusy = () => _narration.Busy || _voice.Busy;
            _cutscene.Bipe = () => _bipe != null ? _bipe.transform : null;
            _cutscene.StageBipe = (at, look) => _bipe.Stage(at, look);
            _cutscene.BuildProp = StoryProps.Build;
            _cutscene.BipeIcon = icon => _bipe.ShowIcon(icon);
            _cutscene.Started += OnCutsceneStarted;
            // A abertura (cartão 121) conta a história com a voz dela: as outras falas esperam o filme acabar.
            _opening = OpeningFilm.Create(Game, transform, _bipe);
            _opening.ClipLoader = path => _cutscene.ClipLoader?.Invoke(path);
            _opening.Volume = ParentsPanel.SavedSfx;
            _films = StoryFilm.Create(Game, transform, _bipe);
            _films.ClipLoader = path => _cutscene.ClipLoader?.Invoke(path);
            _films.Volume = ParentsPanel.SavedSfx;
            _narration.OtherVoiceBusy = () => _voice.Busy || _cutscene.Busy || _opening.Playing || _films.Playing;
            _voice.Hush = () => _narration.Busy || _narration.HasQueued || _cutscene.Busy || _opening.Playing || _films.Playing || _mini != null && _mini.Running;
            // As cenas da fase esperam a abertura e os filmes de capítulo acabarem (a de começo de missão viria junto).
            _cutscene.Held = () => _opening.Playing || _films.Playing;
            _narration.UseStory(_story);
            _cutscene.UseStory(_story);
            _fx = FxDirector.Create(Game, transform);
            GoalGuide.Create(Game, transform);

            _title = TitleScreen.Create(Game, _store, transform);
            _title.ShowGoggles = GogglesDisplay.Supported;
            _title.PlayRequested += AskBeforePlay;
            _title.FilmRequested += () => Cover(TransitionKind.Cut, ReplayOpening);
            _title.FilmList = CinemaList;
            _title.FilmChosen += id => Cover(TransitionKind.Cut, () => ReplayCinema(id));
            _title.StoryChanged += story => _title.ShowFilm = HasOpening(story);
            _title.ShowFilm = HasOpening(_storyForced ? _story : _title.Story);
            if (!_storyForced) _title.SetStories(StoryCatalog.Listed());
            BuildChoices();
            // Guarda-roupa e lojinha são uma tela só. Pelo título ela abre por cima dele, que para de ouvir o joystick
            // e de desenhar o palco; pelo mapa ou pelo espelho, usa o inventário da partida.
            _shop = ShopScreen.Create(Game, _store, transform);
            _title.ShopRequested += () => Cover(TransitionKind.Menu, () =>
            {
                _title.SetCovered(true);
                _shopFromTitle = true;
                _shop.Show(_title.Slot, _storyForced ? _story : _title.Story);
            });
            _shop.Closed += () =>
            {
                if (_shopFromTitle) { _title.SetCovered(false); _title.Refresh(); return; }
                _wardrobe.Apply(_motor.Avatar);
                if (!_map.Visible) Game.Player.Frozen = false;
            };
            _title.Blocked = () => _difficultyScreen.Visible || _storyScreen.Visible || _shop.Visible;
            _outOfLives = Game.Events.Subscribe<OutOfLives>(_ => StartCoroutine(Retry()));
            // Criado aqui e não no campo: o relógio lê o PlayerPrefs, que o Unity não deixa usar em inicializador.
            _clock = new SessionClock();
            _title.Parents.Bind(_clock);
            // Joystick: pergunta qual botão é o A na primeira vez; o painel dos pais refaz a pergunta.
            _padCalibration = PadCalibration.Create(transform);
            _title.Parents.CalibrateRequested += _padCalibration.Open;
            _title.Parents.MusicChanged += v => _audio.MusicVolume = v;
            _title.Parents.SfxChanged += ApplySfx;

            _map = WorldMap.Create(Game, transform);
            // Entrar na fase: círculo na bolinha tocada; se a abertura da história toca antes, a troca é o fade das cenas.
            _map.LevelChosen += id => Cover(StartsWithIntro(id) ? TransitionKind.Cut : TransitionKind.Iris, () => Enter(id), _map.NodeViewport(id));
            _map.BackRequested += () => Cover(TransitionKind.MenuBack, ShowTitle);
            _map.AlbumRequested += () => Cover(TransitionKind.Menu, ShowAlbum);
            _map.Blocked = () => _album != null && _album.Visible || _shop.Visible;
            _map.PageRequested += delta => ShowPage(_page + delta, null);
            // Jogar a dois: a tela abre por cima do mapa; o convidado segue a fase do anfitrião.
            _friends = FriendsScreen.Create(Game, transform, () => _story, () => _slot, () => _level?.Def.id ?? "");
            _map.FriendsRequested += () => Cover(TransitionKind.Menu, () => { _map.Hide(); _friends.Show(); });
            _friends.Closed += () => Cover(TransitionKind.MenuBack, () => ShowPage(_page, null));
            _friends.FollowLevel += FollowFriend;

            _album = AlbumScreen.Create(transform, Game.Input);
            _album.BackRequested += () => Cover(TransitionKind.MenuBack, () => { Game.Audio?.Play(Cue.UiClose); _album.Hide(); });
            _storyCard = StoryCard.Create(transform, Game.Audio);
            // Guarda-roupa: o que a criança achou nas fases veste o boneco com que ela joga.
            // O tutorial mora no inventário, como o álbum: uma vez feito, não volta naquele save.
            _coach = TutorialCoach.Create(Game, transform);
            _coach.Completed += () => Game.Inventory.Add(TutorialDone, 1);
            _wardrobe = new Wardrobe(Game);
            _map.WardrobeRequested += () => Cover(TransitionKind.Menu, ShowWardrobe);
            _map.HubRequested += () => Cover(TransitionKind.Iris, () => { _map.Hide(); Begin(HubLevel); });
            // Fase escondida já achada: a porta do mapa leva direto (e a saída de lá volta para o mapa).
            _map.SecretRequested += () => Cover(TransitionKind.Iris, () => { _map.Hide(); _secretHost = null; _secretSave = null; Begin(SecretLevel); });
            Game.Events.Subscribe<Signal>(e =>
            {
                if (_level == null || _map.Visible || _title.Visible) return;
                if (e.Name == OcultaKit.EnterSignal && _levelId != SecretLevel && _levelId != HubLevel) _secretMove = 1;
                else if (e.Name == OcultaKit.ExitSignal && _levelId == SecretLevel) _secretMove = 2;
            });
            // Lá dentro o save não está ligado à fase (ela não é da historinha): grava nos marcos, apontando para a fase de fora.
            Game.Events.Subscribe<MissionCompleted>(_ => SaveSecret());
            Game.Events.Subscribe<SecretFound>(_ => SaveSecret());
            Game.Events.Subscribe<CreatureDelivered>(_ => SaveSecret());
            // O espelho da nave abre o mesmo guarda-roupa, com a criança parada enquanto escolhe.
            Game.Events.Subscribe<Signal>(e =>
            {
                if (e.Name != "wardrobe" || _shop.Visible) return;
                Game.Player.Frozen = true;
                Cover(TransitionKind.Menu, ShowWardrobe);
            });
            // O álbum mora no inventário: assim ele entra no save sem campo novo.
            Game.Events.Subscribe<CreatureDelivered>(e => Game.Inventory.Add(AlbumPrefix + e.Species, 1));

            Game.Events.Subscribe<LevelCompleted>(done =>
            {
                // Terminar a fase escondida não mexe na jornada: só marca e a porta de saída leva de volta.
                if (done.Level == SecretLevel) { Game.Inventory.Set(SecretKey, 2); SaveSecret(); return; }
                StartCoroutine(Next(done.Level));
            });
        }

        private void Start()
        {
            ShowTitle();
            // Diagnóstico do óculos pelo cabo: com o arquivo-marcador no aparelho o app entra sozinho no modo óculos.
            if (GogglesDisplay.AutoTest) StartCoroutine(AutoGoggles());
        }

        // Foto crua da tela do aparelho (RGB, de baixo para cima), para o diagnóstico pelo cabo.
        private static IEnumerator Shot(string file)
        {
            yield return new WaitForEndOfFrame();
            var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath, file), image.GetRawTextureData());
            Destroy(image);
        }

        // Diagnóstico: tudo que está desenhado a menos de 1,6 m da câmera (para achar o que aparece colado nos olhos).
        private void Near()
        {
            var cam = Game.Camera != null ? Game.Camera.Camera : null;
            if (cam == null) return;
            var eye = cam.transform;
            GogglesDisplay.Note("BentoXR perto: camera mundo=" + eye.position.ToString("0.00") + " local=" + eye.localPosition.ToString("0.00")
                + " frente=" + eye.forward.ToString("0.00") + " corpo=" + (Game.Player != null ? Game.Player.Body.position.ToString("0.00") : "-"));
            var pad = UnityEngine.InputSystem.Gamepad.current;
            var names = "";
            foreach (var d in UnityEngine.InputSystem.InputSystem.devices) names += d.name + "(" + d.layout + ") ";
            GogglesDisplay.Note("BentoXR comandos: joystick=" + (pad != null ? pad.name : "nenhum") + " fonte=" + Game.Input.Device
                + " mover=" + Game.Input.Frame.Move.ToString("0.00") + " aparelhos=" + names);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r.bounds.SqrDistance(eye.position) > 1.6f * 1.6f) continue;
                var path = r.name;
                for (var t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
                GogglesDisplay.Note("BentoXR perto: " + path + " centro=" + r.bounds.center.ToString("0.00") + " tamanho=" + r.bounds.size.ToString("0.00"));
            }
        }

        private IEnumerator AutoGoggles()
        {
            yield return new WaitForSecondsRealtime(4f);
            GogglesDisplay.Report("antes");
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type != LogType.Log && !text.StartsWith("BentoXR")) GogglesDisplay.Note(type + ": " + text);
            };
            Play(_title.Slot, ViewMode.Goggles);
            for (var i = 0; i < 2; i++)
            {
                yield return new WaitForSecondsRealtime(2f);
                GogglesDisplay.Report("mapa " + (i + 1));
            }
            yield return Shot("xr-mapa.rgb");
            Enter(_levels[0]);
            for (var i = 0; i < 4; i++)
            {
                yield return new WaitForSecondsRealtime(2f);
                GogglesDisplay.Report("fase " + (i + 1) + " vista=" + _cameras.Mode + " camera=" + (Game.Camera != null ? Game.Camera.GetType().Name : "nenhuma"));
                if (i == 1) yield return Shot("xr-fase.rgb");
            }
            Near();
            // Quadros por segundo de verdade, medidos em 3 s.
            var frames = Time.frameCount;
            yield return new WaitForSecondsRealtime(3f);
            GogglesDisplay.Note("BentoXR fps=" + ((Time.frameCount - frames) / 3f).ToString("0.0") + " alvo=" + Application.targetFrameRate
                + " qualidade=" + QualitySettings.GetQualityLevel() + " aa=" + QualitySettings.antiAliasing + " vsync=" + QualitySettings.vSyncCount
                + " escalaOlho=" + UnityEngine.XR.XRSettings.eyeTextureResolutionScale + " olho=" + UnityEngine.XR.XRSettings.eyeTextureWidth + "x" + UnityEngine.XR.XRSettings.eyeTextureHeight
                + " sombras=" + QualitySettings.shadows + "/" + QualitySettings.shadowResolution
                + (Game.LevelRoot != null ? " " + StyleMeter.Measure(Game.LevelRoot) : ""));
            Near();
            // Uma vez só: da próxima abertura em diante o jogo volta ao normal (e continua anotando no arquivo).
            GogglesDisplay.EndAutoTest();
        }

        // Diagnóstico no aparelho: no óculos, anota cada botão do joystick apertado e o que o jogo entendeu.
        private void LogPad()
        {
            if (Game?.Camera == null || !Game.Camera.Goggles || Game.Input == null) return;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad == null) return;
            foreach (var control in pad.allControls)
            {
                if (!(control is UnityEngine.InputSystem.Controls.ButtonControl button) || !button.wasPressedThisFrame) continue;
                var f = Game.Input.Frame;
                GogglesDisplay.Note("BentoXR botao " + control.name + " fonte=" + Game.Input.Device + " usar=" + f.UsePressed + " pulo=" + f.JumpPressed
                    + " acao=" + f.ActionPressed + " congelado=" + (Game.Player != null && Game.Player.Frozen));
            }
        }

        private void Update()
        {
            LogPad();
            // Passagem da fase escondida: troca de fase aqui, fora do evento que pediu.
            if (_secretMove != 0)
            {
                var move = _secretMove;
                _secretMove = 0;
                // A passagem é do jogo, não do toque: se outra troca anda, ela acaba na hora e esta começa.
                Game.TransitForce(TransitionKind.Iris, move == 1 ? (System.Action)EnterSecret : LeaveSecret, PlayerFocus(), PlayerFocus);
            }
            // Entrada de chefão: some o HUD e os botões do toque (fica só a pausa e o convite); volta no "vai" e se a cena abortar.
            var cinema = _cutscene.Playing && !_cutscene.Returning || _opening.Playing || _films.Playing && !_films.Returning;
            if (_hud != null) _hud.Cinema = cinema;
            if (_touch != null) _touch.Cinema = cinema;
            if (_touch != null) _touch.Playing = !_title.Visible && !_map.Visible && !_shop.Visible;
            if (_touch != null) _touch.ShowInteract = !_title.Visible && !_map.Visible && Interactables.AnyNear(Game);
            // O tempo de jogo conta só dentro de uma fase.
            // A música e o ambiente abaixam enquanto o Bipe fala.
            _audio.Duck = _voice.Busy || _narration.Busy || _cutscene.Talking || _opening.Talking || _films.Talking || _mini != null && _mini.Talking;
            _bipe.Talking = _narration.Busy || _cutscene.BipeTalking || _opening.BipeTalking || _films.BipeTalking;
            Boca.Fala(_bipe.transform, _narration.CurrentClip, _narration.CurrentTime);
            if (_cutscene.BipeTalking) Boca.Fala(_bipe.transform, _cutscene.SpeakingAudio, _cutscene.SpeakingTime);
            var icon = _narration.CurrentIcon;
            if (icon != _narrationIcon)
            {
                _narrationIcon = icon;
                _bipe.ShowIcon(icon);
            }
            if (_clock == null) return;
            _clock.Playing = !_title.Visible && !_map.Visible;
            _clock.Tick(Time.unscaledDeltaTime);
        }

        private void OnApplicationPause(bool paused) { if (paused) _clock?.Flush(); }
        private void OnApplicationQuit() => _clock?.Flush();

        // As duas telas de escolha entre o perfil e o mapa. Voltar de qualquer uma leva ao título.
        private void BuildChoices()
        {
            _difficultyScreen = DifficultyScreen.Create(Game, _store, transform);
            _storyScreen = StoryScreen.Create(Game, transform);
            // Cada cartão pede a fala dele (o nome); sem a gravação, nada toca (Voice.Line devolve null).
            _difficultyScreen.CardTapped += level =>
            {
                var line = DifficultyScreen.VoiceLine(level);
                if (Voice.Line(line) != null) _voice.Say(line, false);
            };
            _storyScreen.CardTapped += id =>
            {
                var line = StoryScreen.VoiceLine(id);
                if (Voice.Line(line) != null) _voice.Say(line, false);
            };
            _difficultyScreen.Confirmed += _ => AfterDifficulty();
            _difficultyScreen.Cancelled += () => Cover(TransitionKind.MenuBack, _difficultyScreen.Hide);
            _storyScreen.Chosen += id => Cover(TransitionKind.Menu, () =>
            {
                _title.SelectStory(id);
                Play(_pendingSlot, _pendingMode);
            });
            _storyScreen.Cancelled += () => Cover(TransitionKind.MenuBack, _storyScreen.Hide);
        }

        // Jogar no título: perfil que nunca escolheu a dificuldade escolhe agora; depois, a historinha.
        private void AskBeforePlay(int slot, ViewMode mode)
        {
            _pendingSlot = slot;
            _pendingMode = mode;
            if (!Difficulty.Chosen(_store, slot)) { Cover(TransitionKind.Menu, () => _difficultyScreen.Show(slot)); return; }
            if (AsksStory) { Cover(TransitionKind.Menu, ShowStories); return; }
            Cover(TransitionKind.Menu, () => Play(slot, mode));
        }

        private void AfterDifficulty() => Cover(TransitionKind.Menu, () =>
        {
            _difficultyScreen.Hide();
            if (AsksStory) ShowStories();
            else Play(_pendingSlot, _pendingMode);
        });

        private bool AsksStory => !_storyForced && _title.Stories.Length >= 2;

        private void ShowStories() => _storyScreen.Show(_title.Stories, _title.Story);

        private void ShowTitle()
        {
            _mini?.Stop();
            PlayMusicFor(null);
            _narration.StopAll();
            _cutscene.Clear();
            _opening.Stop();
            _films.Stop();
            _pause.Close();
            _map.Hide();
            _friends.End();
            Game.Player.Frozen = true;
            _hud.SetVisible(false);
            SetLevelLights(false);
            _title.Show();
        }

        // A fase fica carregada atrás do título; as luzes dela apagadas deixam o palco só com o sol dele (sombra limpa nos robôs).
        // Só volta a acender o que esta chamada apagou, para não ligar luz que a fase mantinha desligada.
        private readonly System.Collections.Generic.List<Light> _muted = new System.Collections.Generic.List<Light>();

        private void SetLevelLights(bool on)
        {
            if (on)
            {
                foreach (var light in _muted) if (light != null) light.enabled = true;
                _muted.Clear();
                return;
            }
            if (Game.LevelRoot == null) return;
            foreach (var light in Game.LevelRoot.GetComponentsInChildren<Light>(false))
                if (light.enabled) { light.enabled = false; _muted.Add(light); }
        }

        /// <summary>Abre o perfil escolhido e mostra o mapa dos mundos.</summary>
        public void Play(int slot, ViewMode mode)
        {
            _slot = slot;
            _difficultyScreen.Hide();
            _storyScreen.Hide();
            SetLevelLights(true);
            _title.Hide();
            _cameras.Switch(mode);

            UseStory(_storyForced ? _story : _title.Story);

            _save?.Dispose();
            _save = new SaveService(Game, _store, _slot, _story);
            JourneyRestart.Run(_store, _slot);
            // O perfil guarda cada historinha à parte: aqui vem só a escolhida.
            _saved = StoryProgress.ForStory(_store.Load(_slot), _story);
            // Cada perfil é só dele: a memória do perfil jogado antes não vaza para o que abre agora (perfil novo sai do zero).
            Game.Inventory.Clear();
            Game.Player.Abilities.RevokeAll();
            Game.Items.Configure(BarMode.Free, Game.Inventory);
            Game.Items.ClearBarChoices();   // as escolhas da barra são de cada perfil
            Game.Items.Load(null, null); // perfil novo começa só com a bolha; o save, se houver, devolve os itens
            if (_saved != null) _save.Apply(_saved);
            if (Game.Inventory.Get(ScenesAgainKey + _story) == 0)
            {
                _save.ClearSeen();
                Game.Inventory.Set(ScenesAgainKey + _story, 1);
            }
            // Cartão 112: fácil = cinto solto como sempre; normal = barra de 5; difícil = barra de 3 com liga/desliga.
            // Save antigo não tem bar:/off: e entra com todos os itens achados na barra até encher.
            Game.Items.Configure(ItemBelt.ModeOf(Difficulty.Load(_store, _slot)), Game.Inventory);
            // O pulo duplo vem desde o começo (pedido do dono): criança pequena espera que o segundo toque pule.
            Game.Player.Abilities.Grant(Ability.DoubleJump);
            // A vista também mora no inventário (como a dificuldade): o próximo save não a apaga.
            Game.Inventory.Set(ViewChoice.SaveKind, (int)ViewChoice.Load(_store, _slot));
            // Idem a dificuldade: perfil novo ainda não tem a historinha gravada, e sem isto o primeiro save a apagava.
            if (Difficulty.Chosen(_store, _slot)) Game.Inventory.Set(Difficulty.SaveKind, (int)Difficulty.Load(_store, _slot));
            _motor.Avatar?.SetCharacter(CharacterRoster.InGame(_story, _slot));
            // Cada historinha veste os itens dela (a Viagem ao espaço tem os seus); o save é o mesmo inventário.
            _wardrobe.Story = _story;

            _done.Clear();
            if (_saved?.completedLevels != null) _done.AddRange(_saved.completedLevels);
            _lastLevel = _saved != null && System.Array.IndexOf(_levels, _saved.level) >= 0 ? _saved.level : null;
            ShowMap(_lastLevel);
        }

        // O guarda-roupa da partida: o mesmo da tela inicial, sobre o inventário com que a criança está jogando.
        private void ShowWardrobe()
        {
            _shopFromTitle = false;
            Game.Audio?.Play(Cue.UiOpen);
            _shop.Show(_slot, _story, Game);
        }

        // Volume dos efeitos e das vozes juntos (o controle dos pais e o botão de som da pausa usam o mesmo caminho).
        private void ApplySfx(float v)
        {
            _audio.SfxVolume = v; _voice.Volume = v; _narration.Volume = v; _cutscene.Volume = v; _opening.Volume = v; _films.Volume = v;
        }

        // "Recomeçar" da pausa: volta ao último ponto salvo sem perder coração (não é queda).
        private void RestartFromCheckpoint()
        {
            Game.Player.Teleport(Game.Player.RespawnPoint, 0f);
            Game.Camera.Snap();
        }

        // Troca de vista pela pausa: vale na hora e fica no perfil.
        private void ChangeView(ViewMode mode)
        {
            _cameras.Switch(mode);
            ViewChoice.Save(_store, _slot, mode);
            Game.Inventory.Set(ViewChoice.SaveKind, (int)ViewChoice.Clean(mode));
        }

        // Troca a historinha da partida: as fases passam a ser as dela.
        private void UseStory(string story)
        {
            if (string.IsNullOrEmpty(story) || story == _story) return;
            _story = story;
            _levels = LevelLoader.Levels(story);
            _narration.UseStory(story);
            _cutscene.UseStory(story);
            WarnMissingMechanics(story);
        }

        // Aviso para quem escreve o pacote: a historinha pede uma mecânica que nenhum pacote registrou.
        private void WarnMissingMechanics(string story)
        {
            var info = StoryCatalog.Find(story);
            if (info == null) return;
            foreach (var name in info.Mechanics)
                if (!Game.Mechanics.Has(name)) Debug.LogWarning($"Bento: a historinha '{story}' pede a mecânica '{name}', que não está registrada.");
        }

        private void ShowMap(string current)
        {
            PlayMusicFor(null);
            _secretHost = null; _secretSave = null; _secretMove = 0;
            _map.SetSecret(Game.Inventory.Get(SecretKey) > 0, Game.Inventory.Get(SecretKey) > 1);
            // Sem fase indicada (saiu da nave, save antigo): volta para onde a criança estava, nunca para o começo.
            if (System.Array.IndexOf(_levels, current) < 0) current = _lastLevel;
            // Historinha sem lista de fases (pacote de amostra, sem story.json): não há mapa para mostrar.
            if (_levels.Length == 0) { Debug.LogWarning($"Bento: a historinha '{_story}' não tem fases no story.json."); return; }
            var index = System.Array.IndexOf(_levels, current);
            if (index < 0) { index = FirstOpen(); current = _levels[index]; }
            _lastLevel = current;
            ShowPage(index / LevelsPerPage, current);
        }

        // Um mundo por tela. O próximo mundo só abre com este inteiro terminado.
        private void ShowPage(int page, string current)
        {
            _narration.StopAll();
            _cutscene.Clear();
            _films.Stop();
            Game.Player.Frozen = true;
            _hud.SetVisible(false);
            _friends.Bridge?.UnbindLevel();
            var perPage = LevelsPerPage;
            var pages = (_levels.Length + perPage - 1) / perPage;
            _page = Mathf.Clamp(page, 0, pages - 1);
            var from = _page * perPage;
            var count = Mathf.Min(perPage, _levels.Length - from);
            var world = new string[count];
            System.Array.Copy(_levels, from, world, 0, count);
            // O mundo seguinte abre com este terminado, ou se a criança já chegou mais longe (fases novas entraram no meio depois).
            var reached = System.Array.TrueForAll(world, _done.Contains) || Frontier() >= from + count
                || System.Array.IndexOf(_levels, _lastLevel) >= from + count;
            var themes = new string[count];
            for (var i = 0; i < count; i++) themes[i] = LevelLoader.Load(_story, world[i])?.theme;
            _map.SetWorld(themes);
            _map.SetPaging(_page, pages, reached, from);
            _map.Show(world, _done.ToArray(), current);
        }

        private int FirstOpen()
        {
            return Mathf.Clamp(Frontier(), 0, Mathf.Max(0, _levels.Length - 1));
        }

        // A fase logo depois da mais avançada já terminada. Fase pulada lá atrás não puxa a criança de volta.
        private int Frontier()
        {
            for (var i = _levels.Length - 1; i >= 0; i--)
                if (_done.Contains(_levels[i])) return i + 1;
            return 0;
        }

        private void ShowAlbum()
        {
            var captured = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var species in AlbumSpecies) captured[species] = Game.Inventory.Get(AlbumPrefix + species);
            // Os vilões que foram para a mochila ganham página no mesmo álbum.
            var all = new System.Collections.Generic.List<string>(AlbumSpecies);
            // A sombra das salas amarelas só ganha página depois de entregue: antes disso ninguém sabe que ela existe.
            if (Game.Inventory.Get(AlbumPrefix + SecretSpecies) > 0)
            {
                all.Add(SecretSpecies);
                captured[SecretSpecies] = Game.Inventory.Get(AlbumPrefix + SecretSpecies);
            }
            foreach (var look in VillainLooks)
            {
                all.Add(AlbumScreen.VillainPrefix + look);
                captured[AlbumScreen.VillainPrefix + look] = Game.Inventory.Get(AlbumScreen.VillainPrefix + look);
            }
            _album.Show(all.ToArray(), captured);
        }

        /// <summary>Entra num nível (continua de onde parou, se o save for dele).</summary>
        public void Enter(string levelId)
        {
            _map.Hide();
            // Na primeira vez que a história começa, conta como a nave caiu.
            // O save que a jornada nova recomeçou (ou um perfil que só abriu a primeira fase) também é "a primeira vez":
            // antes, qualquer save pulava a abertura, e no perfil de quem já jogava ela nunca mais aparecia.
            if (levelId == _levels[0] && _done.Count == 0 && FreshStart(_saved) && !_introSeen)
            {
                _introSeen = true;
                // A historinha com abertura em 3D (cartão 121) a passa dentro da fase; as outras ainda usam o cartão desenhado.
                if (OpeningFilm.Has(_narration.Book)) { Begin(levelId, true); return; }
                // Quando a abertura acaba, o fade das cenas leva à fase.
                _storyCard.PlayIntro(StoryCatalog.Find(_story)?.Intro, () => Game.TransitForce(TransitionKind.Cut, () => Begin(levelId)));
                return;
            }
            Begin(levelId);
        }

        // Cartão 122: toda troca de tela passa por aqui. Toque durante outra troca é jogado fora (devolve falso).
        private bool Cover(TransitionKind kind, System.Action work, Vector2? focus = null, System.Action done = null, System.Func<Vector2> focusAfter = null) =>
            Game.Transit(kind, work, focus, focusAfter, done);

        private Vector2 PlayerFocus() => TransitionFocus.OfPlayer(Game);

        // A abertura da história toca antes da primeira fase? (a mesma conta de Enter)
        private bool StartsWithIntro(string levelId) =>
            levelId == _levels[0] && _done.Count == 0 && FreshStart(_saved) && !_introSeen;

        // A historinha tem abertura em 3D? (falas "opening" no narration.json dela)
        private bool HasOpening(string story) =>
            !string.IsNullOrEmpty(story) && OpeningFilm.Has(NarrationBook.FromJson(_narration.TextLoader?.Invoke(Narration.Folder(story) + Narration.ManifestName)));

        // Botão do filme no título: passa a abertura de novo (para mostrar à criança) e volta para o título.
        private void ReplayOpening()
        {
            if (_opening.Playing || !HasOpening(_storyForced ? _story : _title.Story)) return;
            Play(_title.Slot, ViewMode.Screen);
            _map.Hide();
            Begin(_levels[0], true, true);
        }

        // Cinema do título (cartão 126): a abertura e os filmes que este perfil já viu, com o desenho da primeira fala.
        private System.Collections.Generic.IList<System.Collections.Generic.KeyValuePair<string, string>> CinemaList(int slot, string story)
        {
            var list = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>>();
            story = _storyForced ? _story : story;
            if (!HasOpening(story)) return list;
            list.Add(new System.Collections.Generic.KeyValuePair<string, string>(CinemaOpening, "ship"));
            var seen = StoryProgress.ForStory(_store.Load(slot), story)?.seen;
            if (seen == null) return list;
            var book = NarrationBook.FromJson(_narration.TextLoader?.Invoke(Narration.Folder(story) + Narration.ManifestName));
            foreach (var def in book.films)
            {
                if (def == null || System.Array.IndexOf(seen, def.id) < 0 || StoryFilms.For(def) == null) continue;
                var icon = "star";
                foreach (var line in def.lines) if (line?.icons != null && line.icons.Length > 0) { icon = line.icons[0]; break; }
                list.Add(new System.Collections.Generic.KeyValuePair<string, string>(def.id, icon));
            }
            return list;
        }

        private const string CinemaOpening = "abertura";

        // Toca um filme da fileira do cinema e volta para o título.
        private void ReplayCinema(string id)
        {
            if (id == CinemaOpening) { ReplayOpening(); return; }
            if (_films.Playing) return;
            Play(_title.Slot, ViewMode.Screen);
            if (!ReplayFilm(id, () => Game.TransitForce(TransitionKind.Cut, ShowTitle))) Game.TransitForce(TransitionKind.Cut, ShowTitle);
        }

        // Ainda no comecinho da história: sem save, ou parado na primeira fase sem missão andada nem ponto de volta.
        private bool FreshStart(SaveData saved) =>
            saved == null || ((saved.completedLevels == null || saved.completedLevels.Length == 0)
                              && (string.IsNullOrEmpty(saved.level) || saved.level == _levels[0])
                              && string.IsNullOrEmpty(saved.mission) && !saved.hasRespawn);

        private void Begin(string levelId, bool film = false, bool replay = false)
        {
            _mini?.Stop();
            _hud.SetVisible(true);
            _wardrobe.Apply(_motor.Avatar);
            Open(levelId, PointFor(levelId) ?? _saved);
            // A visita à nave (ou à fase escondida) não gasta o save da fase: ao voltar, a fase continua de onde parou.
            if (levelId != HubLevel && levelId != SecretLevel) { _saved = null; _lastLevel = levelId; }
            Game.Player.Frozen = false;
            // A abertura passa antes de tudo; o tutorial espera ela acabar. Vista de novo pelo título, volta para o título.
            // A fala do começo da fase repetiria o filme e seguraria a criança parada logo depois dele: o filme a substitui.
            if (film && _opening.Play(_story, _narration.Book.opening, () => { if (replay) Game.TransitForce(TransitionKind.Cut, ShowTitle); else { _narration.Silence(Narration.ClipName(levelId, Narration.Intro)); if (!EntryFilm(levelId, () => StartCoach(levelId))) StartCoach(levelId); } })) return;
            // Cartão 126: a primeira fase de cada capítulo abre com o filme dele, e qualquer fase com a cena
            // transicao-<fase>-entrada, uma vez por perfil (a fala da fase vem depois).
            if (!film && EntryFilm(levelId, () => StartCoach(levelId))) return;
            StartCoach(levelId);
        }

        // Fase que não é a do save mas ficou pela metade: volta ao ponto guardado dela. null = vale o _saved.
        private SaveData PointFor(string levelId)
        {
            if (levelId == HubLevel || levelId == SecretLevel || _done.Contains(levelId) || _saved?.level == levelId) return null;
            var profile = StoryProgress.ForStory(_store.Load(_slot), _story);
            var point = System.Array.Find(profile?.levelPoints ?? System.Array.Empty<LevelPoint>(), p => p.level == levelId);
            if (point == null || string.IsNullOrEmpty(point.mission)) return null;
            return new SaveData
            {
                story = _story, level = levelId, mission = point.mission, step = point.step,
                respawnX = point.x, respawnY = point.y, respawnZ = point.z, hasRespawn = true,
            };
        }

        // Os filmes de entrada desta fase (o do capítulo, depois a transição), um atrás do outro, só os não vistos
        // e só enquanto a fase não foi terminada. Visto só quando acaba ou é pulado; sem roteiro ou com erro, segue.
        private bool EntryFilm(string levelId, System.Action then)
        {
            if (_save == null || _done.Contains(levelId)) return false;
            var book = _narration.Book;
            var entry = book.Transition(levelId, false);
            var chapter = book.FilmAt(levelId);
            // A transição que já conta o capítulo toca no lugar do filme dele (regra do transicoes.json).
            if (entry != null && chapter != null && entry.chapter == chapter.id) chapter = null;
            if (chapter != null && !_save.HasSeen(chapter.id) && PlayFilm(chapter, () => { if (!EntryFilm(levelId, then)) then?.Invoke(); })) return true;
            if (entry == null || _save.HasSeen(entry.id)) return false;
            // Na primeira vez a transição substitui a fala de entrada da fase; ao repetir a fase, só a fala toca.
            if (!PlayFilm(entry, then)) return false;
            _narration.Silence(Narration.ClipName(levelId, Narration.Intro));
            return true;
        }

        // Passa um filme de história; done roda depois de marcado como visto (também quando pulado).
        private bool PlayFilm(NarrationFilm def, System.Action done, bool holdEnd = false)
        {
            var script = StoryFilms.For(def);
            if (script == null) return false;
            var id = def.id;
            return _films.Play(_story, def, script, () => { _save?.MarkSeen(id); done?.Invoke(); }, holdEnd);
        }

        /// <summary>Passa de novo um filme de história já visto (cinema do título); done volta para o título.</summary>
        public bool ReplayFilm(string id, System.Action done)
        {
            var def = _narration.Book.Film(id);
            if (def == null || StoryFilms.For(def) == null) return false;
            var level = string.IsNullOrEmpty(def.level) ? _levels[_levels.Length - 1] : def.level;
            _map.Hide();
            _hud.SetVisible(true);
            _wardrobe.Apply(_motor.Avatar);
            Open(level, null);
            Game.Player.Frozen = false;
            // O cinema volta ao título por uma troca de tela: o filme segura o último quadro até ela cobrir.
            if (PlayFilm(def, done, true)) return true;
            done?.Invoke();
            return false;
        }

        // Só a primeira fase ensina os controles, uma vez: quem já concluiu alguma fase (ou terminou o tutorial) já sabe.
        private bool TutorialPending(string levelId) =>
            _coach != null && !_coach.Finished && _levels != null && _levels.Length > 0 && levelId == _levels[0]
            && Game.Inventory.Get(TutorialDone) == 0 && !(_save?.Current?.completedLevels?.Length > 0) && _done.Count == 0;   // _done vem do save ao abrir o perfil

        // O tutorial só começa quando a troca acaba de abrir: o relógio dele não anda com a tela coberta.
        private void StartCoach(string levelId)
        {
            if (!TutorialPending(levelId) || _coach.Running) return;
            if (Game.Transition != null) Game.Transition.WhenIdle(() => { if (!_coach.Running && !_coach.Finished) _coach.Begin(); });
            else _coach.Begin();
        }

        private void Open(string levelId, SaveData saved)
        {
            if (_level != null)
            {
                _missions.Dispose();
                LevelBuilder.Unload(Game, _level);
                _level = null;
            }

            var def = LevelLoader.Load(_story, levelId);
            if (def == null) return;
            _level = LevelBuilder.Build(Game, def, transform);
            _audio.SetAmbience(def.theme);
            _fx.SetTheme(def.theme);
            PlayMusicFor(def.theme);
            Game.Camera.Follow(Game.Player);
            Game.Camera.Snap();

            _levelId = def.id;
            _lives?.Dispose();
            _lives = new Lives(Game, Difficulty.Load(_store, _slot));
            Game.Lives = _lives;   // bichos e perigos tiram coração por aqui (cartão 119)
            _lives.Announce();

            // A fala do começo da fase (só na primeira vez) toma o lugar do "vamos lá" do Bipe.
            var narrated = _narration.LevelStarted(def.id);
            // As cenas escutam os gatilhos antes da primeira missão começar.
            _cutscene.UseLevel(def.id == HubLevel ? "" : def.id, _level);
            _missions = new MissionRunner(Game, def.id, def.missions);
            var resuming = saved != null && saved.level == def.id;
            if (resuming && !string.IsNullOrEmpty(saved.mission)) _missions.RestoreSaved(saved.mission, saved.step);
            _brief?.Dispose();
            _brief = new LevelBrief(Game, _level, _missions, Difficulty.Load(_store, _slot));
            _brief.SetHearts(_lives.Left, _lives.Max);
            _pause.Bind(_brief);
            _hud.SetChecklist(System.Array.ConvertAll(def.missions, m => m.steps.Length > 0 ? m.steps[0].icon : "star"), _missions.MissionIndex);
            // O save liga ANTES da primeira missão começar (cartão 124): a fala que ensina o objetivo é marcada como ouvida
            // quando começa, e esse registro tem de cair no save desta fase, não no da anterior.
            // Na nave o save continua apontando para a fase da historinha (sem missão: o ponto de volta é da nave).
            if (def.id == HubLevel) _save.Bind(_lastLevel ?? def.id, null);
            // Na fase escondida o save fica solto (SaveSecret grava à mão): nada de lá vira "fase atual" nem ponto de volta.
            else if (def.id == SecretLevel) _save.Dispose();
            else _save.Bind(def.id, _missions);
            _missions.Start();
            // Sem fala de história para o começo (já ouvida ou sem áudio), o "vamos lá" do Bipe também só toca uma vez.
            if (!narrated) _voice.Say("start", true);
            // Ponto de volta salvo sem chão embaixo (a fase mudou de desenho): fica o começo da fase.
            if (resuming && saved.hasRespawn && !string.IsNullOrEmpty(saved.mission) && HasGroundBelow(new Vector3(saved.respawnX, saved.respawnY, saved.respawnZ)))
            {
                var point = new Vector3(saved.respawnX, saved.respawnY, saved.respawnZ);
                Game.Player.RespawnPoint = point;
                Game.Player.Teleport(point, 0f);
                Game.Camera.Snap();
            }
            _friends.Bridge?.BindLevel(def.id, _level.Spawned, def, _missions);
        }

        /// <summary>Verdadeiro com a criança dentro da fase escondida.</summary>
        public bool InSecret => _level != null && _levelId == SecretLevel;

        // Atravessou a parede: guarda de onde veio (fase, ponto e progresso) e abre as salas amarelas.
        private void EnterSecret()
        {
            if (_level == null || _levelId == SecretLevel || _levelId == HubLevel) return;
            _secretHost = _levelId;
            _secretSpot = Game.Player.Body.position;
            _secretYaw = Game.Player.Body.eulerAngles.y + 180f;   // na volta, de costas para a parede
            _secretSave = _save.Capture(_secretHost, _missions);
            if (Game.Inventory.Get(SecretKey) < 1) Game.Inventory.Set(SecretKey, 1);
            Open(SecretLevel, null);
            SaveSecret();
            Game.Player.Frozen = false;
        }

        // Porta de saída: volta para a fase de onde entrou, no mesmo lugar e na mesma missão. Veio pelo mapa: volta ao mapa.
        private void LeaveSecret()
        {
            if (!InSecret) return;
            SaveSecret();
            if (_secretHost == null) { ShowMap(null); return; }
            var host = _secretHost; var spot = _secretSpot; var yaw = _secretYaw; var saved = _secretSave;
            _secretHost = null; _secretSave = null;
            Open(host, saved);
            if (_level == null) { ShowMap(null); return; }
            if (HasGroundBelow(spot))
            {
                Game.Player.Teleport(spot, yaw);
                Game.Camera.Snap();
            }
            Game.Player.Frozen = false;
        }

        // Grava o perfil estando na fase escondida: inventário de agora (achou a fase, presente, álbum), mas fase,
        // missão e ponto de volta da fase de fora. Quem fechar o jogo lá dentro reabre na fase de fora, sem perder nada.
        private void SaveSecret()
        {
            if (!InSecret || _save == null) return;
            // Veio pelo mapa: o progresso de fora é o que já está gravado no perfil.
            var outside = _secretSave ?? StoryProgress.ForStory(_store.Load(_slot), _story);
            var data = _save.Capture(_secretHost ?? outside?.level ?? _lastLevel ?? _levels[FirstOpen()], null);
            if (outside != null && outside.level == data.level)
            {
                data.mission = outside.mission; data.step = outside.step;
                data.respawnX = outside.respawnX; data.respawnY = outside.respawnY; data.respawnZ = outside.respawnZ;
                data.hasRespawn = outside.hasRespawn;
            }
            else data.hasRespawn = false;
            _store.Save(_slot, StoryProgress.Merge(_store.Load(_slot), data));
        }

        /// <summary>Há chão (colisor sólido, fora o corpo da criança) até SavedGroundProbeM abaixo do ponto?</summary>
        public bool HasGroundBelow(Vector3 point)
        {
            Physics.SyncTransforms();
            var from = point + Vector3.up * SavedGroundLiftM;
            var hits = Physics.RaycastAll(from, Vector3.down, SavedGroundProbeM + SavedGroundLiftM, ~0, QueryTriggerInteraction.Ignore);
            var body = Game.Player?.Body;
            foreach (var hit in hits)
                if (body == null || !hit.collider.transform.IsChildOf(body)) return true;
            return false;
        }

        // Convidado: vai para a fase em que o anfitrião entrou (se ela existe nesta historinha).
        private void FollowFriend(string levelId)
        {
            if (_title.Visible || _storyCard == null) return;
            if (levelId != HubLevel && System.Array.IndexOf(_levels, levelId) < 0) return;
            if (_level != null && _level.Def.id == levelId && !_map.Visible) return;
            _pause.Close();
            Game.TransitForce(TransitionKind.Iris, () => { _map.Hide(); Begin(levelId); }, TransitionFocus.Center);
        }

        // Música do lugar: cada tema tem a sua lista; null é o menu (título e mapa). Não recomeça se já é a mesma.
        private void PlayMusicFor(string theme)
        {
            // Título e mapa não têm som de lugar: o fundo da fase que acabou (inseto, vento, ronco) não fica tocando.
            if (theme == null) _audio.SetAmbience(null);
            var key = theme ?? "";
            if (key == _musicKey) return;
            _musicKey = key;
            var playlist = theme == null ? Music.Playlist() : Music.PlaylistFor(theme);
            // Lugar com música própria gerada (Lua, Marte, Doce) começa por ela; o resto sorteia a primeira.
            if (playlist.Length > 0) _audio.PlayPlaylist(playlist, Music.IsGenerated(playlist[0]) ? 0 : -1); else _audio.PlayMusic(Music.Calm());
        }

        // Acabaram os corações: ninguém "morre". A criança volta ao último ponto seguro (o checkpoint) com os corações cheios,
        // sem recomeçar a fase inteira (cartão 119).
        private IEnumerator Retry()
        {
            Game.Player.Frozen = true;
            yield return new WaitForSeconds(SecondsBeforeRetry);
            if (_level == null || _title.Visible || _map.Visible) yield break;
            // Volta ao ponto salvo com um círculo curto na criança; com a tela coberta o respawn roda na hora.
            Game.TransitForce(TransitionKind.Respawn, () =>
            {
                Game.Player.Respawn();   // com Lives vazio o respawn não tira nada
                _lives.Reset();
                Game.Player.Frozen = false;
            }, PlayerFocus(), PlayerFocus);
        }

        // Depois da comemoração volta ao mapa, com o próximo mundo aberto.
        private IEnumerator Next(string finished)
        {
            // Sair da nave não é terminar fase: só volta ao mapa.
            if (finished == HubLevel) { Game.TransitForce(TransitionKind.Iris, () => ShowMap(null), PlayerFocus()); yield break; }
            if (!_done.Contains(finished)) _done.Add(finished);
            // A fala do fim toca antes do mapa: espera a comemoração e a fala (pulável), nunca muito mais que ela.
            var outro = _narration.LevelFinished(finished);
            // A cena de saída (cartão 126) substitui a fala do fim: as duas diriam a mesma coisa.
            var exit = _narration.Book.Transition(finished, true);
            if (exit != null && _save != null && !_save.HasSeen(exit.id) && StoryFilms.For(exit) != null)
            {
                _narration.Silence(Narration.ClipName(finished, Narration.Outro));
                outro = 0f;
            }
            else exit = null;
            var limit = SecondsAfterLevelDone + (outro > 0f ? outro + OutroSafetySeconds : 0f);
            for (var t = 0f; t < limit; t += Time.deltaTime)
            {
                // A cena da última missão toca antes da fala do fim: o tempo dela não conta no limite.
                if (_cutscene.Busy) limit += Time.deltaTime;
                if (t >= SecondsAfterLevelDone && !_narration.Busy && !_narration.HasQueued && !_cutscene.Busy) break;
                yield return null;
            }
            // Cartão 126: a cena transicao-<fase>-saida, uma vez por perfil, ainda na fase, antes do mapa.
            if (exit != null)
            {
                var over = false;
                // Segura o último quadro (sem HUD, sem câmera de jogo): a troca de tela para o mapa cobre e para o filme.
                if (PlayFilm(exit, () => over = true, true))
                {
                    while (!over && _films.Playing) yield return null;
                    if (!over) yield break;   // parado por fora (título): quem parou já cuida da tela
                }
            }
            // Modo Fácil: algumas fases fecham com um mini game (pulável), só na tela; no óculos ele não aparece.
            if (_cameras.Mode == ViewMode.Screen)
            {
                var played = false;
                _mini = MiniGameBook.Open(finished, Difficulty.Load(_store, _slot), Game, transform, _narration.Volume, () => played = true);
                if (_mini != null)
                {
                    Game.Player.Frozen = true;
                    var mini = _mini;
                    while (!played && mini.Running) yield return null;
                    _mini = null;
                    if (!played) yield break;   // parado por fora (título): quem parou já cuida da tela
                }
            }
            var index = System.Array.IndexOf(_levels, finished);
            if (index + 1 < _levels.Length)
            {
                var next = _levels[index + 1];
                Game.TransitForce(TransitionKind.Iris, () => ShowMap(next), PlayerFocus());
                yield break;
            }
            // Última fase: a nave consertada vai embora, e só depois volta o mapa (fade das cenas nos dois lados).
            Game.TransitForce(TransitionKind.Cut, () =>
            {
                _films.Stop();   // a cena de saída da última fase, segurada até aqui
                Game.Player.Frozen = true;
                _hud.SetVisible(false);
                // Cartão 126: o final em 3D na própria fase (a nave consertada, os amigos, a decolagem); sem ele, o cartão desenhado.
                var final = _narration.Book.Film(StoryFilms.FinalOf(_story));
                if (final != null && PlayFilm(final, () => Game.TransitForce(TransitionKind.Cut, () => ShowMap(finished)))) return;
                _storyCard.PlayEnding(StoryCatalog.Find(_story)?.Ending, () => Game.TransitForce(TransitionKind.Cut, () => ShowMap(finished)));
            });
        }

        // A mão de fumaça da montanha-5 já é a fala do fim daquela fase: as duas não tocam.
        private void OnCutsceneStarted(CutsceneDef def)
        {
            if (def.replacesOutro) _narration.Silence(Narration.ClipName(def.level, Narration.Outro));
        }

        private void OnDestroy()
        {
            _missions?.Dispose();
            _save?.Dispose();
        }
    }
}
