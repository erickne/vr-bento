using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Peças que voam e combinados de vento do cartão 67.</summary>
    public class ChallengesSkyPlayTests
    {
        private ChallengesKit _kit;

        [SetUp] public void SetUp() => _kit = new ChallengesKit(new Vector3(40f, 0f, 40f));
        [TearDown] public void TearDown() => _kit.Dispose();

        [UnityTest]
        public IEnumerator BirdLine_BirdsAreSolidAndCarry()
        {
            var line = _kit.Spawn<BirdLine>("birdline", Vector3.zero, "n=3;rise=0.3;bob=0.4");
            yield return null;
            var bird = line.Bird(0);
            Assert.IsTrue(ChallengesKit.Floor(bird), "as costas seguram");
            _kit.Stand(bird);
            var y0 = _kit.Fake.Body.position.y;
            var moved = 0f;
            for (var t = 0f; t < 1.5f; t += Time.deltaTime) { moved = Mathf.Max(moved, Mathf.Abs(_kit.Fake.Body.position.y - y0)); yield return null; }
            Assert.Greater(moved, 0.15f, "sobe e desce com o pássaro");
        }

        [UnityTest]
        public IEnumerator Flock_WarnsThenPushesWithoutHurting()
        {
            var flock = _kit.Spawn<Flock>("flock", Vector3.zero, "span=10;every=4;push=1.5");
            _kit.Stand(Vector3.zero);
            var warned = false;
            while (!flock.Crossing) { warned |= flock.Warning; yield return null; }
            Assert.IsTrue(warned, "piou e fez sombra antes");
            for (var t = 0f; t < 2.5f && flock.Pushes == 0; t += Time.deltaTime) yield return null;
            Assert.AreEqual(1, flock.Pushes);
            yield return ChallengesKit.Seconds(0.6f);
            Assert.Greater(_kit.Fake.Body.position.x, 1f, "foi empurrada para o lado");
            Assert.AreEqual(0, _kit.Fake.Respawns);
        }

        [UnityTest]
        public IEnumerator Balloons_UseLiftsToTheLanding()
        {
            var b = _kit.Spawn<Balloons>("balloons", Vector3.zero, "h=4;dz=4;seconds=2");
            _kit.Stand(new Vector3(0f, 0f, 0.5f));
            yield return null;
            _kit.Input.Held = new InputFrame { UsePressed = true };
            yield return null;
            _kit.Input.Held = default;
            yield return null;
            Assert.IsTrue(b.Riding);
            Assert.IsTrue(_kit.Fake.Held);
            yield return ChallengesKit.Seconds(2.2f);
            Assert.IsFalse(b.Riding);
            Assert.IsFalse(_kit.Fake.Held);
            var p = _kit.Fake.Body.position;
            Assert.AreEqual(4f, p.y, 0.2f);
            Assert.AreEqual(4f, p.z, 0.2f);
        }

        [UnityTest]
        public IEnumerator SoapBubbles_CarryThenWarnAndPop()
        {
            var bubbles = _kit.Spawn<SoapBubbles>("soapbubbles", Vector3.zero, "life=3;every=4;drift=1");
            _kit.Stand(new Vector3(0f, 0f, -0.7f));
            for (var t = 0f; t < 3f && !bubbles.Carrying; t += Time.deltaTime) yield return null;
            Assert.IsTrue(bubbles.Carrying, "a bolha pegou a criança");
            var z0 = _kit.Fake.Body.position.z;
            var warned = false;
            while (bubbles.Carrying) { warned |= bubbles.Warning; yield return null; }
            Assert.IsTrue(warned, "tremeu antes de estourar");
            Assert.IsFalse(_kit.Fake.Held);
            Assert.Greater(_kit.Fake.Body.position.z, z0 + 0.5f, "levou para a frente");
        }

        [UnityTest]
        public IEnumerator LeafRide_LeavesCarryForward()
        {
            var ride = _kit.Spawn<LeafRide>("leafride", Vector3.zero, "n=3;length=12;speed=1.5");
            yield return null;
            var i = 0;
            for (var k = 0; k < ride.Count; k++) if (ride.Solid(k) && ride.LeafAt(k).z < 8f) { i = k; break; }
            _kit.Stand(ride.LeafAt(i));
            var z0 = _kit.Fake.Body.position.z;
            yield return ChallengesKit.Seconds(1f);
            Assert.Greater(_kit.Fake.Body.position.z, z0 + 1f);
        }

        [UnityTest]
        public IEnumerator Airship_FliesTheChildToTheEnd()
        {
            var ship = _kit.Spawn<Airship>("airship", Vector3.zero, "dz=10;dy=2;arc=1;seconds=3;wait=2");
            _kit.Stand(Vector3.zero);
            yield return ChallengesKit.Seconds(5.3f);
            Assert.AreEqual(1f, ship.Progress, 0.01f);
            Assert.AreEqual(10f, _kit.Fake.Body.position.z, 0.4f);
            Assert.AreEqual(2f, _kit.Fake.Body.position.y, 0.3f);
        }

        [UnityTest]
        public IEnumerator FloatRocks_StepsAreJumpableAndCarry()
        {
            var rocks = _kit.Spawn<FloatRocks>("floatrocks", Vector3.zero, "n=4;rise=0.6");
            yield return null;
            for (var i = 1; i < 4; i++) Assert.Less(rocks.RockAt(i).y - rocks.RockAt(i - 1).y, 1.6f, "degrau pulável");
            _kit.Stand(rocks.RockAt(0));
            var y0 = _kit.Fake.Body.position.y;
            var moved = 0f;
            for (var t = 0f; t < 2f; t += Time.deltaTime) { moved = Mathf.Max(moved, Mathf.Abs(_kit.Fake.Body.position.y - y0)); yield return null; }
            Assert.Greater(moved, 0.1f);
        }

        [UnityTest]
        public IEnumerator VoidWind_UsesTheGustAndFallingHurts()
        {
            var v = _kit.Spawn<VoidWind>("voidwind", Vector3.zero, "length=10");
            yield return null;
            Assert.IsNotNull(v.Wind, "a rajada do cartão 60 entrou");
            Assert.IsTrue(ChallengesKit.Floor(new Vector3(0f, 0f, 5f)));
            _kit.Stand(new Vector3(2f, -3.5f, 5f));
            yield return null; yield return null;
            Assert.AreEqual(1, v.Hurts);
        }

        [UnityTest]
        public IEnumerator GustCorridor_HasTheHeadwindAndObstacles()
        {
            var g = _kit.Spawn<GustCorridor>("gustcorridor", Vector3.zero, "length=12");
            yield return null;
            Assert.IsNotNull(g.Tunnel);
            Assert.IsTrue(ChallengesKit.Floor(new Vector3(0f, 0f, 1f)));
        }

        [UnityTest]
        public IEnumerator WindFerry_TailwindCarriesTheJumpAcross()
        {
            var ferry = _kit.Spawn<WindFerry>("windferry", Vector3.zero, "gap=4.5");
            var motor = _kit.Real(new Vector3(0f, 0.1f, -0.6f));
            Assert.IsNotNull(ferry.Wind);
            yield return ChallengesKit.Seconds(0.3f);
            _kit.Input.Held = new InputFrame { Move = new Vector2(0f, 1f), Run = true, JumpPressed = true, JumpHeld = true };
            yield return null;
            _kit.Input.Held = new InputFrame { Move = new Vector2(0f, 1f), Run = true, JumpHeld = true };
            yield return ChallengesKit.Seconds(0.9f);
            _kit.Input.Held = default;
            yield return ChallengesKit.Seconds(0.6f);
            Assert.AreEqual(0, ferry.Hurts, "não caiu no vão");
            Assert.Greater(motor.Body.position.z, 4.5f, "chegou na outra ilha");
            Assert.Greater(motor.Body.position.y, -0.5f, "pousou na ilha sem passar da outra ponta");
        }

        [UnityTest]
        public IEnumerator VortexLift_IslandSitsBelowTheMouth()
        {
            var v = _kit.Spawn<VortexLift>("vortexlift", Vector3.zero, "height=6");
            yield return null;
            Assert.IsNotNull(v.Vortex);
            Assert.Less(v.Top.y, 6f);
            Assert.IsTrue(ChallengesKit.Floor(v.Top + Vector3.forward * 0.5f));
        }
    }
}
