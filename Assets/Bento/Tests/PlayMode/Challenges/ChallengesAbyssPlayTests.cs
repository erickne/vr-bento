using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Abismo do cartão 67: cair é de verdade (um coração, volta à beira) e dá para atravessar.</summary>
    public class ChallengesAbyssPlayTests
    {
        private ChallengesKit _kit;

        [SetUp] public void SetUp() => _kit = new ChallengesKit(new Vector3(40f, 0f, 40f));
        [TearDown] public void TearDown() => _kit.Dispose();

        [UnityTest]
        public IEnumerator Chasm_RealFallReturnsToTheEdgeWithAHeart()
        {
            _kit.Bank(-6f, 0f);
            var chasm = _kit.Spawn<Chasm>("chasm", Vector3.zero, "span=7;w=4");
            var motor = _kit.Real(new Vector3(0f, 0.1f, -1f));
            motor.RespawnPoint = new Vector3(0f, 0.1f, -5f);
            yield return ChallengesKit.Seconds(0.3f);
            Assert.AreEqual(-1f, motor.RespawnPoint.z, 0.2f, "a beira virou ponto seguro");
            motor.Teleport(new Vector3(0f, -0.5f, 1.2f), 0f); // no vão, entre a beira e a pedra
            yield return ChallengesKit.Seconds(1.2f);
            Assert.AreEqual(1, chasm.Hurts);
            Assert.Greater(motor.Body.position.y, -0.5f, "voltou para cima");
            Assert.Less(motor.Body.position.z, 0f, "na beira de partida");
        }

        [UnityTest]
        public IEnumerator Chasm_StonesHoldAndGapsAreJumpable()
        {
            var chasm = _kit.Spawn<Chasm>("chasm", Vector3.zero, "span=7");
            yield return null;
            Assert.Greater(chasm.Stones.Length, 0);
            var last = -0f;
            foreach (var s in chasm.Stones)
            {
                Assert.IsTrue(ChallengesKit.Floor(s), "a pedra segura");
                Assert.Less(s.z - last, 2.6f, "nenhum vão grande demais");
                last = s.z;
            }
            Assert.Less(7f - last, 2.6f);
        }

        [UnityTest]
        public IEnumerator NarrowPath_HoldsAlongTheZigzagAndFallingHurts()
        {
            var path = _kit.Spawn<NarrowPath>("narrowpath", Vector3.zero, "length=8;turns=3;zig=1.2");
            yield return null;
            for (var i = 0; i < path.Points.Length; i++) Assert.IsTrue(ChallengesKit.Floor(path.Points[i]), "viga no ponto " + i);
            Assert.IsTrue(ChallengesKit.Floor((path.Points[0] + path.Points[1]) * 0.5f));
            _kit.Stand(new Vector3(1.6f, -3.5f, 4f));
            yield return null; yield return null;
            Assert.AreEqual(1, path.Hurts);
        }

        [UnityTest]
        public IEnumerator GhostBridge_IsSolidButShowsOnlyNearTheChild()
        {
            var bridge = _kit.Spawn<GhostBridge>("ghostbridge", Vector3.zero, "length=8;reveal=2.5");
            _kit.Stand(new Vector3(0f, 0f, -0.5f));
            yield return ChallengesKit.Seconds(1f);
            Assert.IsTrue(ChallengesKit.Floor(new Vector3(0f, 0f, 7f)), "longe também está lá");
            Assert.Greater(bridge.Shown(0), 0.9f, "perto aparece");
            Assert.Less(bridge.Shown(bridge.Count - 1), 0.05f, "longe não aparece");
            _kit.Stand(new Vector3(0f, 0f, 7f));
            yield return ChallengesKit.Seconds(1f);
            Assert.Greater(bridge.Shown(bridge.Count - 1), 0.9f);
        }

        [UnityTest]
        public IEnumerator ChainLift_CarriesUp()
        {
            var lift = _kit.Spawn<ChainLift>("chainlift", Vector3.zero, "h=4;seconds=2;wait=1.5");
            _kit.Stand(new Vector3(0f, 0f, 0f));
            yield return ChallengesKit.Seconds(1f);
            Assert.AreEqual(0f, lift.Height, 0.01f, "espera embaixo");
            yield return ChallengesKit.Seconds(2.7f);
            Assert.AreEqual(4f, lift.Height, 0.05f);
            Assert.Greater(_kit.Fake.Body.position.y, 3.8f, "subiu junto");
        }

        [UnityTest]
        public IEnumerator CableCar_CarriesAcross()
        {
            var car = _kit.Spawn<CableCar>("cablecar", Vector3.zero, "dz=8;dy=2;seconds=3;wait=2");
            _kit.Stand(Vector3.zero);
            yield return ChallengesKit.Seconds(5.3f);
            Assert.AreEqual(1f, car.Progress, 0.01f);
            var p = _kit.Fake.Body.position;
            Assert.AreEqual(8f, p.z, 0.3f, "chegou do outro lado");
            Assert.AreEqual(2f, p.y, 0.3f);
        }
    }
}
