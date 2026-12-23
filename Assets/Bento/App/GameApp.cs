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

        private string _story = "nave-do-bipe";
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
        private TitleScreen _title;
        private Hud _hud;

        public GameContext Game { get; private set; }
        public TitleScreen Title => _title;
        public string CurrentLevel => _level?.Def.id;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            // Os testes de PlayMode montam o que precisam; o jogo inteiro só atrapalharia.
            if (SceneManager.GetActiveScene().name.StartsWith("InitTestScene")) return;
            Create(new PlayerPrefsSaveStore());
        }

        public static GameApp Create(ISaveStore store, string story = null, string[] levels = null)
        {
            var go = new GameObject("Bento");
            go.SetActive(false);
            var app = go.AddComponent<GameApp>();
            app._store = store;
            if (story != null) { app._story = story; app._levels = levels; }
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
            BasicMechanics.Register(Game.Mechanics);
            CaptureMechanics.Register(Game.Mechanics);
            ItemMechanics.Register(Game.Mechanics);

            _audio = SynthAudio.Create(Game, transform);
            _audio.MusicVolume = ParentsPanel.SavedMusic;
            _audio.SfxVolume = ParentsPanel.SavedSfx;
            _audio.PlayMusic(Music.Calm());

            InputRouter.CreateDefault(Game, transform);
            _touch = GetComponentInChildren<TouchInput>(true);
            var player = PlayerMotor.Create(Game, transform);
            BlobShadow.Attach(player.transform, PlayerShadowRadius);
            _cameras = CameraDirector.Create(Game, transform, ViewMode.Screen);
            _hud = Hud.Create(Game, transform);
            _pause = PauseMenu.Create(Game, transform);
            _pause.HomeRequested += ShowTitle;
            BubblerTool.Attach(Game, transform);
            Bipe.Attach(Game, transform);
            FxDirector.Create(Game, transform);

            _title = TitleScreen.Create(Game, _store, transform);
            _title.ShowGoggles = GogglesDisplay.Supported;
            _title.PlayRequested += Play;
            _title.Parents.MusicChanged += v => _audio.MusicVolume = v;
            _title.Parents.SfxChanged += v => _audio.SfxVolume = v;

            Game.Events.Subscribe<LevelCompleted>(done => StartCoroutine(Next(done.Level)));
        }

        private void Start() => ShowTitle();

        private void Update()
        {
            if (_touch != null) _touch.ShowInteract = !_title.Visible && Interactables.AnyNear(Game);
        }

        private void ShowTitle()
        {
            _pause.Close();
            Game.Player.Frozen = true;
            _hud.SetVisible(false);
            _title.Show();
        }

        /// <summary>Começa ou continua a historinha no perfil escolhido.</summary>
        public void Play(int slot, ViewMode mode)
        {
            _slot = slot;
            _title.Hide();
            _hud.SetVisible(true);
            _cameras.Switch(mode);

            _save?.Dispose();
            _save = new SaveService(Game, _store, _slot, _story);
            var saved = _store.Load(_slot);
            if (saved != null && saved.story == _story) _save.Apply(saved); else saved = null;

            var level = saved != null && System.Array.IndexOf(_levels, saved.level) >= 0 ? saved.level : _levels[0];
            Open(level, saved);
            Game.Player.Frozen = false;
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
            Game.Camera.Follow(Game.Player);
            Game.Camera.Snap();

            _missions = new MissionRunner(Game, def.id, def.missions);
            var resuming = saved != null && saved.level == def.id;
            if (resuming && !string.IsNullOrEmpty(saved.mission)) _missions.Restore(saved.mission, saved.step);
            _missions.Start();
            if (resuming && saved.hasRespawn)
            {
                var point = new Vector3(saved.respawnX, saved.respawnY, saved.respawnZ);
                Game.Player.RespawnPoint = point;
                Game.Player.Teleport(point, 0f);
                Game.Camera.Snap();
            }
            _save.Bind(def.id, _missions);
        }

        // Depois da comemoração vai ao próximo nível; no último, volta ao primeiro.
        private IEnumerator Next(string finished)
        {
            yield return new WaitForSeconds(SecondsAfterLevelDone);
            var index = System.Array.IndexOf(_levels, finished);
            Open(_levels[(index + 1) % _levels.Length], null);
        }

        private void OnDestroy()
        {
            _missions?.Dispose();
            _save?.Dispose();
        }
    }
}
