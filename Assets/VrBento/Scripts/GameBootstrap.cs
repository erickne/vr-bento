using System;
using System.Collections;
using UnityEngine;

namespace VrBento
{
    /// <summary>Monta o jogo por código: a cena do Unity fica vazia.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const float CelebrationSeconds = 6f;

        // Novas temáticas entram aqui.
        private static readonly Type[] Phases = { typeof(ForestPhase) };

        private Phase _phase;
        private PlayerRig _player;
        private Hud _hud;
        private int _round;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            var game = new GameObject("VrBento").AddComponent<GameBootstrap>();
            DontDestroyOnLoad(game.gameObject);
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            _player = PlayerRig.Create(transform);
            gameObject.AddComponent<CardboardSession>();
            _hud = Hud.Create(_player.Head);

            var music = gameObject.AddComponent<AudioSource>();
            music.clip = SoundSynth.Music();
            music.loop = true;
            music.volume = 0.18f;
            music.Play();
            LoadPhase();
            Narrator.Say("intro");
        }

        private void LoadPhase()
        {
            if (_phase != null) Destroy(_phase.gameObject);

            var type = Phases[_round % Phases.Length];
            _phase = (Phase)new GameObject(type.Name).AddComponent(type);
            _phase.transform.SetParent(transform);
            _player.ResetTo(Vector3.zero, _phase.PlayRadius);
            _phase.Build(Environment.TickCount, _player.Head);
            _hud.Bind(_phase.Progress);
            _phase.Progress.Completed += () => StartCoroutine(NextRound());
        }

        private IEnumerator NextRound()
        {
            var fanfare = gameObject.AddComponent<AudioSource>();
            fanfare.PlayOneShot(SoundSynth.Fanfare());
            yield return new WaitForSeconds(CelebrationSeconds);
            Destroy(fanfare);
            _round++;
            LoadPhase();
            // A fase antiga só é destruída no fim do quadro; depois disso libera as malhas combinadas.
            yield return null;
            yield return Resources.UnloadUnusedAssets();
        }
    }
}
