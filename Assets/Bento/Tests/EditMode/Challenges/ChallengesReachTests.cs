using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Todo desafio do cartão 67 está no catálogo e diz ao teste de alcance por onde leva.</summary>
    public class ChallengesReachTests
    {
        [Test]
        public void EveryChallengeIsRegisteredAndDeclaresAPath()
        {
            var registry = new MechanicRegistry();
            ChallengeMechanics.Register(registry);
            Assert.GreaterOrEqual(ChallengeMechanics.Names.Length, 30);
            foreach (var name in ChallengeMechanics.Names)
            {
                Assert.IsTrue(registry.Has(name), name);
                Assert.IsTrue(ChallengeReach.Link(name, Params.Empty, out var from, out var to, out _), name);
                Assert.Greater((to - from).magnitude, 1f, name);
            }
        }

        [Test]
        public void FamiliesHaveTheMinimumTheCardAsks()
        {
            Assert.GreaterOrEqual(ChallengeMechanics.Bridges.Length, 6);
            Assert.GreaterOrEqual(ChallengeMechanics.Parkour.Length, 8);
            Assert.GreaterOrEqual(ChallengeMechanics.Lava.Length, 4);
            Assert.GreaterOrEqual(ChallengeMechanics.Abyss.Length, 4);
            Assert.GreaterOrEqual(ChallengeMechanics.Flying.Length, 6);
            Assert.GreaterOrEqual(ChallengeMechanics.Wind.Length, 3);
        }

        [Test]
        public void NewSoundsBuild()
        {
            foreach (var cue in new[] { Cue.Creak, Cue.Tick, Cue.Tweet, Cue.Sizzle, Cue.Chime })
                Assert.IsNotNull(CueLibrary.Get(cue), cue);
        }
    }
}
