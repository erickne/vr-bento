using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Lava do cartão 67: avisa antes, machuca quando deve e deixa passar na janela.</summary>
    public class ChallengesLavaPlayTests
    {
        private ChallengesKit _kit;

        [SetUp] public void SetUp() => _kit = new ChallengesKit(new Vector3(40f, 0f, 40f));
        [TearDown] public void TearDown() => _kit.Dispose();

        [UnityTest]
        public IEnumerator LavaRiver_RaftsCarryAndLavaHurts()
        {
            var river = _kit.Spawn<LavaRiver>("lavariver", Vector3.zero, "lanes=2;span=10;drift=1");
            _kit.Stand(new Vector3(0f, 0f, -1f));
            yield return null;
            Assert.AreEqual(_kit.Fake.Body.position, _kit.Fake.RespawnPoint, "margem vira ponto seguro");
            var raft = river.Raft(0, 0);
            for (var k = 1; k < 3; k++) if (Mathf.Abs(river.Raft(0, k).x) < Mathf.Abs(raft.x)) raft = river.Raft(0, k);
            _kit.Stand(raft);
            yield return ChallengesKit.Seconds(0.5f);
            Assert.AreEqual(0, river.Hurts, "em cima da pedra não machuca");
            Assert.Greater(Mathf.Abs(_kit.Fake.Body.position.x - raft.x), 0.3f, "a pedra levou a criança");
            _kit.Stand(new Vector3(0f, -0.7f, 2.7f));
            yield return null; yield return null;
            Assert.AreEqual(1, river.Hurts, "na lava machuca");
        }

        [UnityTest]
        public IEnumerator LavaTide_WarnsThenCoversTheLowStones()
        {
            var tide = _kit.Spawn<LavaTide>("lavatide", Vector3.zero, "n=4;gap=2;low=3;high=2");
            _kit.Stand(new Vector3(0f, 0f, 2f)); // pedra baixa
            yield return ChallengesKit.Seconds(2.5f);
            Assert.AreEqual(0, tide.Hurts);
            var warned = false;
            while (tide.Level < 0.05f) { warned |= tide.Warning; yield return null; if (tide.Hurts > 0) break; }
            Assert.IsTrue(warned, "roncou antes de subir");
            yield return ChallengesKit.Frames(3);
            Assert.AreEqual(1, tide.Hurts, "a maré pegou quem ficou na pedra baixa");
        }

        [UnityTest]
        public IEnumerator LavaTide_IslandIsAlwaysSafe()
        {
            var tide = _kit.Spawn<LavaTide>("lavatide", Vector3.zero, "n=4;gap=2;low=3;high=2");
            _kit.Stand(new Vector3(0f, 0.9f, 4f)); // ilha
            yield return ChallengesKit.Seconds(8f);
            Assert.AreEqual(0, tide.Hurts);
        }

        [UnityTest]
        public IEnumerator LavaFall_DripsBeforePouringAndHurtsOnlyWhenPouring()
        {
            var fall = _kit.Spawn<LavaFall>("lavafall", Vector3.zero, "w=3;on=2;off=3;offset=2.1");
            _kit.Stand(new Vector3(0f, 0f, 0.6f));
            yield return ChallengesKit.Seconds(1f);
            Assert.IsFalse(fall.Pouring);
            Assert.AreEqual(0, fall.Hurts, "seca: passa");
            var warned = false;
            while (!fall.Pouring) { warned |= fall.Warning; yield return null; }
            Assert.IsTrue(warned, "pingou antes");
            yield return ChallengesKit.Seconds(0.5f);
            Assert.AreEqual(1, fall.Hurts);
        }

        [UnityTest]
        public IEnumerator LavaHop_RingLightsBeforeTheBlobAndBlobHurts()
        {
            var hop = _kit.Spawn<LavaHop>("lavahop", Vector3.zero, "n=1;w=3;every=3.5");
            _kit.Stand(new Vector3(0f, 0f, 1.25f));
            var warnedFirst = false;
            while (!hop.Flying(0)) { warnedFirst |= hop.Warning(0); Assert.AreEqual(0, hop.Hurts); yield return null; }
            Assert.IsTrue(warnedFirst, "o anel acendeu antes do pulo");
            yield return ChallengesKit.Seconds(1.4f);
            Assert.AreEqual(1, hop.Hurts, "a bolha passou por quem estava no anel");
        }

        [UnityTest]
        public IEnumerator HotFloor_OneGroupIsAlwaysSafe()
        {
            var floor = _kit.Spawn<HotFloor>("hotfloor", Vector3.zero, "n=4;warm=1;hot=1");
            for (var t = 0f; t < 6f; t += Time.deltaTime)
            {
                Assert.IsFalse(floor.IsHot(0) && floor.IsHot(1), "as duas fileiras nunca ficam quentes juntas");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator HotFloor_WarmsThenBurns()
        {
            var floor = _kit.Spawn<HotFloor>("hotfloor", Vector3.zero, "n=4;warm=1;hot=1");
            _kit.Stand(new Vector3(0f, 0.05f, 0.75f));
            var warned = false;
            while (!floor.IsHot(0)) { warned |= floor.IsWarm(0); Assert.AreEqual(0, floor.Hurts); yield return null; }
            Assert.IsTrue(warned);
            yield return null; yield return null;
            Assert.AreEqual(1, floor.Hurts);
        }
    }
}
