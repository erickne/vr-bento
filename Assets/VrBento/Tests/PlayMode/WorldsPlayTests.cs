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

            foreach (var biome in Biomes.All)
            {
                var phase = BiomePhase.Create(biome);
                player.ResetTo(Vector3.zero, phase.PlayRadius);
                phase.Build(1, player.Head);
                hud.Bind(phase, biome.PieceColor);
                Assert.AreEqual(5, phase.Progress.Total, biome.Id);
                Assert.AreEqual(5, phase.Targets.Count, biome.Id);

                // Anda até cada bicho: ele entrega a peça, e a peça conta ao encostar.
                for (var i = 0; i < 5; i++)
                {
                    var animal = phase.Targets[0];
                    player.ResetTo(animal.position - animal.forward * 1.75f, phase.PlayRadius);
                    yield return null;
                    yield return null;
                    yield return null;
                    var piece = phase.Targets[phase.Targets.Count - 1];
                    player.ResetTo(piece.position, phase.PlayRadius);
                    yield return null;
                    yield return null;
                }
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
