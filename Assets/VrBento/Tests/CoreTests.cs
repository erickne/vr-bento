using NUnit.Framework;
using UnityEngine;

namespace VrBento.Tests
{
    public class CoreTests
    {
        [Test]
        public void StickInsideDeadZoneDoesNotMove() =>
            Assert.AreEqual(Vector3.zero, Locomotion.PlanarVelocity(new Vector2(0.1f, 0f), 0f, 2f, 0.2f));

        [Test]
        public void ForwardFollowsWhereTheHeadLooks()
        {
            var velocity = Locomotion.PlanarVelocity(Vector2.up, 90f, 2f, 0.2f);
            Assert.AreEqual(2f, velocity.x, 1e-4f);
            Assert.AreEqual(0f, velocity.z, 1e-4f);
        }

        [Test]
        public void PlayerCannotLeaveThePlayArea() =>
            Assert.AreEqual(10f, Locomotion.ClampToRadius(new Vector3(30f, 0f, 0f), 10f).x, 1e-4f);

        [Test]
        public void SnapTurnFiresOncePerPush()
        {
            var snap = new SnapTurn();
            Assert.AreEqual(30f, snap.Step(1f, 30f));
            Assert.AreEqual(0f, snap.Step(1f, 30f));
            snap.Step(0f, 30f);
            Assert.AreEqual(-30f, snap.Step(-1f, 30f));
        }

        [Test]
        public void EachTargetCountsOnceAndCompletionFiresOnce()
        {
            var progress = new PhaseProgress(2);
            var completions = 0;
            progress.Completed += () => completions++;

            Assert.IsTrue(progress.MarkFound(0));
            Assert.IsFalse(progress.MarkFound(0));
            Assert.IsTrue(progress.MarkFound(1));

            Assert.IsTrue(progress.IsComplete);
            Assert.AreEqual(1, completions);
        }

        [Test]
        public void EveryWorldHasFiveUniqueCreaturesAndABuilder()
        {
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var biome in Biomes.All)
            {
                Assert.IsTrue(ids.Add(biome.Id), biome.Id);
                Assert.AreEqual(5, biome.Creatures.Length, biome.Id);
                Assert.IsNotNull(biome.Scenery, biome.Id);
                Assert.IsNotNull(biome.Piece, biome.Id);
            }
        }

        [Test]
        public void ShipPartsNeverDecrease()
        {
            var parts = 0;
            foreach (var biome in Biomes.All)
            {
                Assert.GreaterOrEqual(biome.ShipParts, parts, biome.Id);
                parts = biome.ShipParts;
            }
        }

        [Test]
        public void ChallengesStartEmptyHandedAndEscalate()
        {
            Assert.IsEmpty(Biomes.All[0].Tools, "o primeiro mundo é só aprender a ouvir");
            Assert.AreEqual(new[] { Tool.Lanterna }, Biomes.All[1].Tools);
            Assert.AreEqual(4, Biomes.All[Biomes.All.Length - 1].Tools.Length);
            Assert.Contains(Tool.Rede, Biomes.All[2].Tools, "o lago ensina a rede");
        }

        [Test]
        public void LanternOnlyWidensFogInDarkWorlds()
        {
            var cave = Biomes.All[1];
            Assert.Greater(Challenge.FogFor(cave, Tool.Lanterna).y, Challenge.FogFor(cave, null).y);
            var forest = Biomes.All[0];
            Assert.AreEqual(Challenge.FogFor(forest, null), Challenge.FogFor(forest, Tool.Lanterna));
        }

        [Test]
        public void EveryStoryLineHasVoiceAndText()
        {
            foreach (var line in Narrator.Lines())
            {
                Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.AudioClip>("Voice/" + line.Key), line.Key);
                Assert.IsNotEmpty(line.Value.text, line.Key);
            }
            foreach (var biome in Biomes.All) Assert.IsTrue(Narrator.Lines().ContainsKey("intro_" + biome.Id), biome.Id);
        }

        [Test]
        public void MelodyMustBeRepeatedInOrderAndMistakesRestart()
        {
            var game = new SequenceGame(new[] { 2, 0, 3 });
            Assert.AreEqual(PadResult.Right, game.Press(2));
            Assert.AreEqual(PadResult.Wrong, game.Press(1));
            Assert.AreEqual(PadResult.Right, game.Press(2), "depois do erro recomeça do primeiro");
            Assert.AreEqual(PadResult.Right, game.Press(0));
            Assert.AreEqual(PadResult.Complete, game.Press(3));
        }

        [Test]
        public void ExposureFillsAwayFromShelterAndRecoversNearIt()
        {
            var exposure = new Exposure(10f);
            Assert.IsFalse(exposure.Tick(6f, false));
            Assert.AreEqual(0.6f, exposure.Fraction, 0.001f);
            Assert.IsFalse(exposure.Tick(1f, true));
            Assert.Less(exposure.Fraction, 0.4f);
            Assert.IsTrue(exposure.Tick(10f, false));
            Assert.AreEqual(0f, exposure.Level);
        }

        [Test]
        public void ProgressMaskRemembersWhichTargetsWereFound()
        {
            var progress = new PhaseProgress(5);
            progress.MarkFound(0);
            progress.MarkFound(3);
            Assert.AreEqual(0b01001, progress.Mask);
        }

        [Test]
        public void EveryWorldHasAMissionAndAStoryLineForIt()
        {
            foreach (var biome in Biomes.All)
            {
                Assert.AreNotEqual(Mechanic.None, biome.Mechanic, biome.Id);
                Assert.IsTrue(Narrator.Lines().ContainsKey("obj_" + biome.Id), biome.Id);
            }
        }
    }
}
