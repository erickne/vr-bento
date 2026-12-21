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
    }
}
