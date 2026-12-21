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
        private Hands _hands;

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
            _hands = Hands.Create(_player.Head);

            var music = gameObject.AddComponent<AudioSource>();
            music.clip = SoundSynth.Music();
            music.loop = true;
            music.volume = 0.18f;
            music.Play();

            // Continua de onde parou (mundo e checkpoint); um número inválido recomeça do primeiro mundo.
            var index = Save.World;
            if (index < 0 || index >= Biomes.All.Length) { index = 0; Save.StartWorld(0); }
            var resuming = Save.HasCheckpoint;
            while (true)
            {
                var biome = Biomes.All[index];
                var shipParts = index == 0 ? 0 : Biomes.All[index - 1].ShipParts;
                if (!resuming)
                {
                    if (biome.LaunchBefore) yield return Scene("lancamento", shipParts, true);
                    yield return Scene("intro_" + biome.Id, shipParts, false);
                }
                yield return RunWorld(biome, index, resuming);
                resuming = false;

                index++;
                if (index >= Biomes.All.Length)
                {
                    yield return Scene("fim", Biomes.All[Biomes.All.Length - 1].ShipParts, false);
                    index = 0;
                }
                Save.StartWorld(index);
            }
        }

        /// <summary>Cena entre os mundos: sem mãos nem inventário na frente da nave.</summary>
        private IEnumerator Scene(string line, int shipParts, bool launch)
        {
            _hands.SetVisible(false);
            _hud.Show(false);
            yield return Cutscene.Play(_player, line, shipParts, launch);
            _hands.SetVisible(true);
            _hud.Show(true);
        }

        // Mesma semente no mesmo mundo e checkpoint, para os bichos voltarem aos mesmos lugares.
        private static int Seed(int index, bool resuming)
        {
            if (!resuming) PlayerPrefs.SetInt("seed", System.Environment.TickCount);
            return PlayerPrefs.GetInt("seed", index + 1);
        }

        private IEnumerator Hint(float delay, string text)
        {
            yield return new WaitForSeconds(delay);
            _hud.Caption(text, 7f);
        }

        private void Checkpoint(Biome biome, int index)
        {
            var position = _player.Head.position;
            Flag.Plant(_phase.transform, position, biome.PieceColor);
            Save.Checkpoint(index, _phase.Progress.Mask, _phase.Unlocked, position);
        }

        private IEnumerator RunWorld(Biome biome, int index, bool resuming)
        {
            if (_phase != null) Destroy(_phase.gameObject);
            // O mundo antigo só some no fim do quadro; depois disso libera as malhas combinadas.
            yield return null;
            yield return Resources.UnloadUnusedAssets();

            _phase = BiomePhase.Create(biome);
            _phase.transform.SetParent(transform);
            _player.ResetTo(Vector3.zero, _phase.PlayRadius);
            _phase.Hands = _hands;
            _phase.Hud = _hud;
            _phase.Build(Seed(index, resuming), _player.Head);
            _hud.Bind(_phase, biome.PieceColor);
            _hud.ShowRadar(!biome.Blizzard);
            _hands.Equip(biome.Tools, _phase);
            Challenge.Attach(_phase, _hands);
            var lead = 0f;
            if (resuming)
            {
                // O mundo é o mesmo de antes (mesma semente): bichos entregues somem e a criança volta à bandeirinha.
                _phase.Restore(Save.Mask, Save.Open);
                _player.ResetTo(Save.Position, biome.Radius);
                Flag.Plant(_phase.transform, Save.Position, biome.PieceColor);
                lead = Narrator.Say("retomar");
            }
            else
            {
                Save.StartWorld(index);
                lead = Narrator.Say("obj_" + biome.Id);
            }
            _phase.Progress.TargetFound += _ => Checkpoint(biome, index);
            _phase.UnlockedNow += () => Checkpoint(biome, index);

            var tools = biome.Tools;
            if (tools.Length > 0)
                StartCoroutine(Hint(lead + 3f, System.Array.IndexOf(tools, Tool.Sino) < 0 && System.Array.IndexOf(tools, Tool.Rede) < 0
                    ? "A ferramenta funciona sozinha na sua mão." + (tools.Length > 1 ? "\nY troca de ferramenta." : "")
                    : "X usa a ferramenta da mão (sininho ou rede)." + (tools.Length > 1 ? "\nY troca de ferramenta." : "")));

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
