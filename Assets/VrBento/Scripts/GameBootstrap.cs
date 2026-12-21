using System.Collections;
using UnityEngine;

namespace VrBento
{
    /// <summary>Monta o jogo por código e conduz a história: cena, mundo, peça, cena, mundo...</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const float CelebrationSeconds = 6f;
        private const string SavedWorld = "world";

        private BiomePhase _phase;
        private PlayerRig _player;
        private Hud _hud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            var game = new GameObject("VrBento").AddComponent<GameBootstrap>();
            DontDestroyOnLoad(game.gameObject);
        }

        private IEnumerator Start()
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

            // Continua de onde parou; um número inválido recomeça do primeiro mundo.
            var index = PlayerPrefs.GetInt(SavedWorld, 0);
            if (index < 0 || index >= Biomes.All.Length) index = 0;
            while (true)
            {
                var biome = Biomes.All[index];
                var shipParts = index == 0 ? 0 : Biomes.All[index - 1].ShipParts;
                if (biome.LaunchBefore) yield return Cutscene.Play(_player, "lancamento", shipParts, true);
                yield return Cutscene.Play(_player, "intro_" + biome.Id, shipParts, false);
                yield return RunWorld(biome);

                index++;
                if (index >= Biomes.All.Length)
                {
                    yield return Cutscene.Play(_player, "fim", Biomes.All[Biomes.All.Length - 1].ShipParts, false);
                    index = 0;
                }
                PlayerPrefs.SetInt(SavedWorld, index);
            }
        }

        private IEnumerator RunWorld(Biome biome)
        {
            if (_phase != null) Destroy(_phase.gameObject);
            // O mundo antigo só some no fim do quadro; depois disso libera as malhas combinadas.
            yield return null;
            yield return Resources.UnloadUnusedAssets();

            _phase = BiomePhase.Create(biome);
            _phase.transform.SetParent(transform);
            _player.ResetTo(Vector3.zero, _phase.PlayRadius);
            _phase.Build(System.Environment.TickCount, _player.Head);
            _hud.Bind(_phase, biome.PieceColor);

            var done = false;
            _phase.Progress.Completed += () => done = true;
            while (!done) yield return null;

            var fanfare = gameObject.AddComponent<AudioSource>();
            fanfare.PlayOneShot(SoundSynth.Fanfare());
            yield return new WaitForSeconds(CelebrationSeconds);
            Destroy(fanfare);
        }
    }
}
