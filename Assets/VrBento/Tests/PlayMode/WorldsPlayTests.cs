using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace VrBento.Tests
{
    /// <summary>Monta cada mundo de verdade (cena, bichos, radar, cena de transição) e procura exceções.</summary>
    public class WorldsPlayTests
    {
        [UnityTest]
        public IEnumerator EveryWorldBuildsAndPlays()
        {
            var root = new GameObject("Test").transform;
            var player = PlayerRig.Create(root);
            var hud = Hud.Create(player.Head);
            var hands = Hands.Create(player.Head);

            foreach (var biome in Biomes.All)
            {
                var phase = BiomePhase.Create(biome);
                phase.Hands = hands;
                phase.Hud = hud;
                player.ResetTo(Vector3.zero, phase.PlayRadius);
                phase.Build(1, player.Head);
                hud.Bind(phase, biome.PieceColor);
                hud.ShowRadar(!biome.Blizzard);
                hands.Equip(biome.Tools, phase);
                Challenge.Attach(phase, hands);
                Narrator.Say("intro_" + biome.Id);
                yield return null;
                Assert.AreEqual(5, phase.Progress.Total, biome.Id);
                Assert.IsFalse(phase.Unlocked && phase.Objective != null, biome.Id + ": bichos só chamam depois da missão");
                for (var mission = 0; mission < 4 && !phase.Unlocked; mission++)
                {
                    Assert.Greater(phase.Targets.Count, 0, biome.Id);
                    if (phase.Objective is CatchObjective)
                    {
                        Assert.AreEqual(biome.Catch, Critter.All.Count, biome.Id);
                        // A rede lançada em cima de uma borboleta pega.
                        CaptureNet.Throw(Critter.All[0].transform.position, Vector3.forward);
                        yield return null;
                        yield return null;
                        Assert.AreEqual(biome.Catch - 1, Critter.All.Count, biome.Id + ": rede não pegou");
                    }
                    phase.Objective.ForceComplete();
                }
                Assert.IsTrue(phase.Unlocked, biome.Id);
                Assert.AreEqual(5, phase.Targets.Count, biome.Id);

                // Checkpoint: retomar com dois bichos já entregues deixa três por achar.
                var again = BiomePhase.Create(biome);
                again.Hands = hands;
                again.Hud = hud;
                again.Build(1, player.Head);
                again.Restore(0b00101, true);
                Assert.AreEqual(2, again.Progress.Found, biome.Id);
                Assert.AreEqual(3, again.Targets.Count, biome.Id);
                Object.Destroy(again.gameObject);
                yield return null;

                // Anda até o primeiro alvo da lista (bicho ou peça) até o mundo terminar. Bichos
                // próximos podem ser achados juntos, então não se conta passos: só há um limite de segurança.
                for (var step = 0; step < 30 && !phase.Progress.IsComplete; step++)
                {
                    Assert.Greater(phase.Targets.Count, 0, $"{biome.Id}: sem alvos antes de completar");
                    player.ResetTo(phase.Targets[0].position, phase.PlayRadius);
                    yield return null;
                    yield return null;
                    yield return null;
                }
                yield return null;
                var fog = Challenge.FogFor(biome, hands.Current);
                Assert.Less(fog.x, fog.y, biome.Id);
                Assert.IsTrue(phase.Progress.IsComplete, biome.Id);
                Object.Destroy(phase.gameObject);
                yield return null;
            }

            yield return Cutscene.Play(player, "lancamento", 4, true);
            Assert.IsFalse(player.Frozen);
            Object.Destroy(root.gameObject);
        }
    }
}
