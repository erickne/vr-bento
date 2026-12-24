using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>As pontes do cartão 67: seguram, avisam antes de falhar e dá para atravessar.</summary>
    public class ChallengesBridgesPlayTests
    {
        private ChallengesKit _kit;

        [SetUp] public void SetUp() => _kit = new ChallengesKit(new Vector3(40f, 0f, 40f));
        [TearDown] public void TearDown() => _kit.Dispose();

        [Test]
        public void ChallengesAreAllRegistered()
        {
            foreach (var name in ChallengeMechanics.Names) Assert.IsTrue(_kit.Game.Mechanics.Has(name), name);
            Assert.GreaterOrEqual(ChallengeMechanics.Names.Length, 30);
        }

        [UnityTest]
        public IEnumerator SwayBridge_SwaysUnderTheChildAndCarriesHer()
        {
            var bridge = _kit.Spawn<SwayBridge>("swaybridge", Vector3.zero, "length=10");
            yield return null;
            Assert.IsTrue(ChallengesKit.Floor(new Vector3(0f, 0f, 5f)), "a ponte segura no meio");
            var idle = 0f;
            // Tempo de jogo, não quadros: sem tela os quadros são curtíssimos.
            for (var s = 0f; s < 2f; s += Time.deltaTime) { idle = Mathf.Max(idle, Mathf.Abs(bridge.SwayNow)); yield return null; }
            _kit.Stand(new Vector3(0f, -0.1f, 5f));
            var loaded = 0f;
            var start = _kit.Fake.Body.position;
            var moved = 0f;
            for (var s = 0f; s < 2.5f; s += Time.deltaTime)
            {
                loaded = Mathf.Max(loaded, Mathf.Abs(bridge.SwayNow));
                moved = Mathf.Max(moved, (_kit.Fake.Body.position - start).magnitude);
                yield return null;
            }
            Assert.IsTrue(bridge.PlayerOn);
            Assert.Greater(loaded, idle * 2f, "com peso balança mais");
            Assert.Greater(moved, 0.05f, "a criança balança junto");
            Assert.AreEqual(0, _kit.Fake.Respawns);
        }

        [UnityTest]
        public IEnumerator SwayBridge_RealChildWalksAcross()
        {
            _kit.Bank(-6f, 0f);
            _kit.Bank(10f, 16f);
            _kit.Spawn<SwayBridge>("swaybridge", Vector3.zero, "length=10");
            var motor = _kit.Real(new Vector3(0f, 0.1f, -2f));
            _kit.Input.Held = new InputFrame { Move = new Vector2(0f, 1f) };
            yield return ChallengesKit.Seconds(5f);
            _kit.Input.Held = default;
            Assert.Greater(motor.Body.position.z, 11f, "chegou do outro lado");
            Assert.Greater(motor.Body.position.y, -0.5f, "não caiu");
        }

        [UnityTest]
        public IEnumerator PlankRun_FallsOneByOneAfterAWarning()
        {
            var run = _kit.Spawn<PlankRun>("plankrun", Vector3.zero, "n=6;pace=0.8");
            yield return null;
            Assert.IsFalse(run.Running);
            _kit.Stand(new Vector3(0f, 0f, 0.6f));
            yield return null; yield return null;
            Assert.IsTrue(run.Running);
            _kit.Stand(new Vector3(0f, 0f, -3f));
            yield return ChallengesKit.Seconds(1.4f);
            Assert.IsTrue(run.Shaking(0), "a primeira treme antes de cair");
            Assert.IsTrue(run.Holds(0));
            yield return ChallengesKit.Seconds(1f);
            Assert.IsFalse(run.Holds(0), "a primeira caiu");
            Assert.IsTrue(run.Holds(5), "a última ainda segura");
            yield return ChallengesKit.Seconds(8f);
            Assert.IsFalse(run.Running, "voltaram");
            Assert.IsTrue(run.Holds(0));
        }

        [UnityTest]
        public IEnumerator PlankRun_RealChildWalkingMakesIt()
        {
            _kit.Bank(-6f, 0f);
            _kit.Bank(9.6f, 16f);
            _kit.Spawn<PlankRun>("plankrun", Vector3.zero, "n=8");
            var motor = _kit.Real(new Vector3(0f, 0.1f, -1f));
            _kit.Input.Held = new InputFrame { Move = new Vector2(0f, 1f) };
            yield return ChallengesKit.Seconds(4.5f);
            _kit.Input.Held = default;
            Assert.Greater(motor.Body.position.z, 10f, "chegou do outro lado");
            Assert.Greater(motor.Body.position.y, -0.5f, "não caiu");
        }

        [UnityTest]
        public IEnumerator SpinBridge_TurnsAwayAfterTheWarningAndCarries()
        {
            var bridge = _kit.Spawn<SpinBridge>("spinbridge", Vector3.zero, "length=8;open=2;closed=2");
            yield return null;
            Assert.IsTrue(bridge.Aligned);
            Assert.IsTrue(ChallengesKit.Floor(new Vector3(0f, 0f, 7f)), "alinhada, chega na ponta");
            _kit.Stand(new Vector3(0f, 0f, 6f));
            yield return ChallengesKit.Seconds(2f + 2.1f);
            Assert.AreEqual(90f, bridge.Angle, 1f);
            var p = _kit.Fake.Body.position;
            Assert.Less(Mathf.Abs(p.z - 4f), 0.5f, "girou junto: saiu da linha");
            Assert.Greater(Mathf.Abs(p.x), 1.5f);
            Assert.IsFalse(ChallengesKit.Floor(new Vector3(0f, 0f, 7.5f)), "fechada, a ponta não está lá");
        }

        [UnityTest]
        public IEnumerator ButtonBridge_AppearsOnTheButtonAndFadesOnlyWhenEmpty()
        {
            var bridge = _kit.Spawn<ButtonBridge>("buttonbridge", Vector3.zero, "length=6;stay=3");
            yield return null;
            Assert.AreEqual(0, bridge.Shown);
            Assert.IsFalse(ChallengesKit.Floor(new Vector3(0f, 0f, 3f)));
            _kit.Stand(new Vector3(0f, 0f, -1.2f));
            yield return ChallengesKit.Seconds(1.2f);
            Assert.AreEqual(bridge.Count, bridge.Shown);
            Assert.IsTrue(ChallengesKit.Floor(new Vector3(0f, 0f, 3f)));
            _kit.Stand(new Vector3(0f, 0f, 3f));
            yield return ChallengesKit.Seconds(6f);
            Assert.AreEqual(bridge.Count, bridge.Shown, "não some debaixo da criança");
            _kit.Stand(new Vector3(0f, 0f, 12f));
            yield return ChallengesKit.Seconds(3.5f);
            Assert.IsTrue(bridge.Blinking, "pisca antes de sumir");
            yield return ChallengesKit.Seconds(2f);
            Assert.AreEqual(0, bridge.Shown);
        }

        [UnityTest]
        public IEnumerator IceBridge_MeltsWhereSheStandsButNotWhenWalking()
        {
            var ice = _kit.Spawn<IceBridge>("icebridge", Vector3.zero, "length=7.5;melt=1.5");
            yield return null;
            yield return _kit.Walk(new Vector3(0f, 0f, 0.3f), new Vector3(0f, 0f, 7.4f), 3f);
            for (var i = 0; i < ice.Count; i++) Assert.IsTrue(ice.Holds(i), "andando nenhum cai: " + i);
            _kit.Stand(new Vector3(0f, 0f, 0.6f));
            yield return ChallengesKit.Seconds(0.9f);
            Assert.Greater(ice.Wear(0), 0.4f, "derrete parado");
            Assert.IsTrue(ice.Holds(0));
            yield return ChallengesKit.Seconds(0.9f);
            Assert.IsFalse(ice.Holds(0), "parado demais, cai");
            _kit.Stand(new Vector3(0f, 0f, -4f));
            yield return ChallengesKit.Seconds(5.2f);
            Assert.IsTrue(ice.Holds(0), "congela de novo");
        }

        [UnityTest]
        public IEnumerator CrankBridge_CrankLowersItBitByBit()
        {
            var bridge = _kit.Spawn<CrankBridge>("crankbridge", Vector3.zero, "length=6;seconds=1.5");
            yield return null;
            Assert.IsFalse(ChallengesKit.Floor(new Vector3(0f, 0f, 4f)), "em pé não há chão sobre o vão");
            _kit.Stand(new Vector3(-2.3f, 0f, -1f));
            _kit.Input.Held = new InputFrame { UseHeld = true };
            yield return ChallengesKit.Seconds(0.6f);
            _kit.Input.Held = default;
            var half = bridge.Lowered;
            Assert.Greater(half, 0.2f);
            Assert.Less(half, 1f);
            yield return ChallengesKit.Seconds(0.5f);
            Assert.AreEqual(half, bridge.Lowered, 0.001f, "soltou, a catraca segura");
            _kit.Input.Held = new InputFrame { UseHeld = true };
            yield return ChallengesKit.Seconds(1.5f);
            _kit.Input.Held = default;
            Assert.IsTrue(bridge.Down);
            yield return null;
            Assert.IsTrue(ChallengesKit.Floor(new Vector3(0f, 0f, 4f)), "deitada, dá para passar");
        }

        [UnityTest]
        public IEnumerator CrankBridge_SignalLowersIt()
        {
            var bridge = _kit.Spawn<CrankBridge>("crankbridge", Vector3.zero, "signal=ponte");
            yield return null;
            _kit.Game.Events.Publish(new Signal { Name = "ponte" });
            yield return ChallengesKit.Seconds(2f);
            Assert.IsTrue(bridge.Down);
        }

        [UnityTest]
        public IEnumerator Rainbow_BlinksVanishesAndComesBack()
        {
            var bow = _kit.Spawn<RainbowBridge>("rainbow", Vector3.zero, "length=6;on=3;off=2;arc=0");
            _kit.Stand(new Vector3(0f, 0f, -2f));
            yield return null;
            Assert.IsTrue(bow.Visible);
            Assert.IsTrue(ChallengesKit.Floor(new Vector3(0f, 0f, 3f)));
            yield return ChallengesKit.Seconds(2f);
            Assert.IsTrue(bow.Blinking, "avisa antes");
            yield return ChallengesKit.Seconds(1.3f);
            Assert.IsFalse(bow.Visible);
            Assert.IsFalse(ChallengesKit.Floor(new Vector3(0f, 0f, 3f)));
            yield return ChallengesKit.Seconds(2f);
            Assert.IsTrue(bow.Visible, "voltou");
        }

        [UnityTest]
        public IEnumerator LogRoll_PushesSideways()
        {
            var log = _kit.Spawn<LogRoll>("logroll", Vector3.zero, "length=8;push=1");
            _kit.Stand(new Vector3(0f, 0.3f, 4f));
            yield return null;
            var x0 = _kit.Fake.Body.position.x;
            yield return ChallengesKit.Seconds(0.4f);
            Assert.IsTrue(log.PlayerOn);
            Assert.Greater(_kit.Fake.Body.position.x - x0, 0.2f, "o tronco empurra para o lado");
        }
    }
}
