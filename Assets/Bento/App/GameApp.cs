using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bento.App
{
    /// <summary>
    /// Liga o jogo: monta os serviços do motor, registra as mecânicas e abre um nível de uma historinha.
    /// É o único lugar que conhece as três camadas ao mesmo tempo.
    /// </summary>
    public sealed class GameApp : MonoBehaviour
    {
        private const string Story = "playground";
        private const string FirstLevel = "parquinho";
        private const int Slot = 0;
        private const float SecondsAfterLevelDone = 5f;

        private LevelInstance _level;
        private MissionRunner _missions;
        private SaveService _save;
        private TouchInput _touch;
        private CameraDirector _cameras;
        private PauseMenu _pause;

        public GameContext Game { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            // Os testes de PlayMode montam o que precisam; o jogo inteiro só atrapalharia.
            if (SceneManager.GetActiveScene().name.StartsWith("InitTestScene")) return;
            Create();
        }

        public static GameApp Create()
        {
            var app = new GameObject("Bento").AddComponent<GameApp>();
            DontDestroyOnLoad(app.gameObject);
            return app;
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            Game = new GameContext();
            BasicMechanics.Register(Game.Mechanics);
            CaptureMechanics.Register(Game.Mechanics);
            ItemMechanics.Register(Game.Mechanics);

            var audio = SynthAudio.Create(Game, transform);
            audio.PlayMusic(Music.Calm());
            InputRouter.CreateDefault(Game, transform);
            _touch = GetComponentInChildren<TouchInput>(true);
            PlayerMotor.Create(Game, transform);
            _cameras = CameraDirector.Create(Game, transform, ViewMode.Screen);
            Hud.Create(Game, transform);
            _pause = PauseMenu.Create(Game, transform);
            BubblerTool.Attach(Game, transform);

            _save = new SaveService(Game, new PlayerPrefsSaveStore(), Slot, Story);
            Game.Events.Subscribe<LevelCompleted>(_ => StartCoroutine(Replay()));
        }

        private void Start()
        {
            var saved = new PlayerPrefsSaveStore().Load(Slot);
            if (saved != null) _save.Apply(saved);
            Open(FirstLevel, saved);
        }

        private void Update()
        {
            if (_touch != null) _touch.ShowInteract = Interactables.AnyNear(Game);
        }

        /// <summary>Troca entre tela e óculos. O título vai chamar isto; por enquanto é para testes.</summary>
        public void SetView(ViewMode mode) => _cameras.Switch(mode);

        private void Open(string levelId, SaveData saved)
        {
            if (_level != null)
            {
                _missions.Dispose();
                LevelBuilder.Unload(Game, _level);
            }

            var def = LevelLoader.Load(Story, levelId);
            if (def == null) return;
            _level = LevelBuilder.Build(Game, def, transform);
            Game.Camera.Follow(Game.Player);
            Game.Camera.Snap();

            _missions = new MissionRunner(Game, def.id, def.missions);
            var resuming = saved != null && saved.level == def.id;
            if (resuming && !string.IsNullOrEmpty(saved.mission)) _missions.Restore(saved.mission, saved.step);
            else _missions.Start();
            if (resuming && saved.hasRespawn)
            {
                var point = new Vector3(saved.respawnX, saved.respawnY, saved.respawnZ);
                Game.Player.RespawnPoint = point;
                Game.Player.Teleport(point, 0f);
                Game.Camera.Snap();
            }
            _save.Bind(def.id, _missions);
        }

        // Enquanto só existe um nível, terminar recomeça o mesmo nível do zero.
        private IEnumerator Replay()
        {
            yield return new WaitForSeconds(SecondsAfterLevelDone);
            Open(FirstLevel, null);
        }

        private void OnDestroy()
        {
            _missions?.Dispose();
            _save?.Dispose();
        }
    }
}
