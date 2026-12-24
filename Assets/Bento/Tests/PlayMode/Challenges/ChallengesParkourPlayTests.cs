using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Parkour do cartão 67: dá para pular, carrega quem está em cima, avisa antes de machucar.</summary>
    public class ChallengesParkourPlayTests
    {
        private ChallengesKit _kit;

        [SetUp] public void SetUp() => _kit = new ChallengesKit(new Vector3(40f, 0f, 40f));
        [TearDown] public void TearDown() => _kit.Dispose();

        [UnityTest]
        public IEnumerator Pillars_StepsNeverPassOneMeter()
        {
            var p = _kit.Spawn<Pillars>("pillars", Vector3.zero, "n=7;rise=0.9");
            yield return null;
            Assert.AreEqual(7, p.Heights.Length);
            for (var i = 1; i < p.Heights.Length; i++) Assert.LessOrEqual(p.Heights[i] - p.Heights[i - 1], 1.001f);
            Assert.IsTrue(ChallengesKit.Floor(new Vector3(0f, 0f, 1.1f)));
            Assert.IsFalse(ChallengesKit.Floor(new Vector3(0f, 0f, 2.2f)), "entre os pilares é vão");
        }

        [UnityTest]
        public IEnumerator Pillars_RealChildJumpsToTheNext()
        {
            _kit.Bank(-4f, 0f, 0f);
            _kit.Spawn<Pillars>("pillars", Vector3.zero, "n=2;gap=2.2;heights=0.4,1.2");
            var motor = _kit.Real(new Vector3(0f, 0.6f, 1.1f));
            yield return ChallengesKit.Seconds(0.5f);
            _kit.Input.Held = new InputFrame { Move = new Vector2(0f, 1f), JumpPressed = true, JumpHeld = true };
            yield return null;
            _kit.Input.Held = new InputFrame { Move = new Vector2(0f, 1f), JumpHeld = true };
            yield return ChallengesKit.Seconds(0.45f);
            _kit.Input.Held = default;
            yield return ChallengesKit.Seconds(1f);
            Assert.Greater(motor.Body.position.y, 1f, "subiu no pilar mais alto");
        }

        [UnityTest]
        public IEnumerator BlinkPads_AlwaysOverlapAndWarnBeforeVanishing()
        {
            var pads = _kit.Spawn<BlinkPads>("blinkpads", Vector3.zero, "n=4;beat=4;overlap=1");
            var sawWarn = false;
            for (var t = 0f; t < 4.2f; t += Time.deltaTime)
            {
                var any = false;
                for (var i = 0; i < pads.Count; i++) { any |= pads.Solid(i); sawWarn |= pads.Warning(i); }
                Assert.IsTrue(any, "sempre há plataforma");
                // As duas vizinhas nunca somem juntas: dá sempre para pular de uma para a outra.
                Assert.IsTrue(pads.Solid(0) || pads.Solid(1));
                yield return null;
            }
            Assert.IsTrue(sawWarn);
        }

        [UnityTest]
        public IEnumerator SpinPads_CarryTheChildAround()
        {
            var spin = _kit.Spawn<SpinPads>("spinpads", Vector3.zero, "n=4;r=2.4;speed=40");
            _kit.Stand(new Vector3(0f, 0.4f, 2.4f));
            yield return ChallengesKit.Seconds(1f);
            var p = _kit.Fake.Body.position;
            Assert.Greater(p.x, 0.8f, "girou junto");
            Assert.AreEqual(2.4f, new Vector2(p.x, p.z).magnitude, 0.2f);
        }

        [UnityTest]
        public IEnumerator LiftPads_LiftTheChild()
        {
            var lift = _kit.Spawn<LiftPads>("liftpads", Vector3.zero, "n=1;h=2;period=4");
            _kit.Stand(new Vector3(0f, 0f, 1.1f));
            yield return ChallengesKit.Seconds(2.1f);
            Assert.Greater(lift.HeightOf(0), 1.9f);
            Assert.Greater(_kit.Fake.Body.position.y, 1.8f, "subiu junto");
        }

        [UnityTest]
        public IEnumerator Conveyor_CarriesForward()
        {
            _kit.Spawn<Conveyor>("conveyor", Vector3.zero, "length=8;speed=2");
            _kit.Stand(new Vector3(0f, 0.5f, 1f));
            yield return ChallengesKit.Seconds(1f);
            Assert.Greater(_kit.Fake.Body.position.z, 2.6f);
        }

        [UnityTest]
        public IEnumerator Trampolines_LaunchTowardTheNext()
        {
            var t = _kit.Spawn<Trampolines>("trampolines", Vector3.zero, "n=3;gap=3;height=3");
            _kit.Stand(new Vector3(0f, 0.45f, 2f));
            yield return null; yield return null;
            Assert.AreEqual(1, t.Bounces);
            var v = _kit.Fake.LastLaunch;
            Assert.Greater(v.y, 11f, "joga para o alto");
            Assert.Greater(v.z, 1f, "e para a frente");
        }

        [UnityTest]
        public IEnumerator Trampolines_RealChildReachesTheNextBed()
        {
            var t = _kit.Spawn<Trampolines>("trampolines", Vector3.zero, "n=2;gap=3;height=3");
            var motor = _kit.Real(new Vector3(0f, 1.5f, 2f));
            _kit.Input.Held = new InputFrame { Move = new Vector2(0f, 1f) };
            for (var s = 0f; s < 3f && t.Bounces < 2; s += Time.deltaTime) yield return null;
            _kit.Input.Held = default;
            Assert.AreEqual(2, t.Bounces, "caiu na segunda cama e pulou de novo");
            Assert.AreEqual(5f, motor.Body.position.z, 0.9f, "segurando para a frente chega na próxima cama");
        }

        [UnityTest]
        public IEnumerator Pendulums_SwingThroughThePath()
        {
            var p = _kit.Spawn<Pendulums>("pendulums", Vector3.zero, "n=2;swing=30;chain=4");
            var min = 9f; var max = 0f;
            for (var t = 0f; t < 4f; t += Time.deltaTime) { min = Mathf.Min(min, p.OffLine(0)); max = Mathf.Max(max, p.OffLine(0)); yield return null; }
            Assert.Less(min, 0.3f, "passa na linha do caminho");
            Assert.Greater(max, 1.5f, "e sai dela");
        }

        [UnityTest]
        public IEnumerator Hammers_WarnThenHitOnlyOnTheStripe()
        {
            var h = _kit.Spawn<Hammers>("hammers", Vector3.zero, "n=1;gap=3;up=1.5");
            _kit.Stand(new Vector3(0f, 0f, 1.5f));
            var warned = false;
            while (!h.Down(0)) { warned |= h.Warning(0); Assert.AreEqual(0, h.Hurts, "não bate sem avisar"); yield return null; }
            Assert.IsTrue(warned);
            yield return ChallengesKit.Frames(3);
            Assert.AreEqual(1, h.Hurts, "bateu em quem estava na faixa");
            Assert.AreEqual(1, _kit.Fake.Respawns);
        }

        [UnityTest]
        public IEnumerator Hammers_SafeBesideTheStripe()
        {
            var h = _kit.Spawn<Hammers>("hammers", Vector3.zero, "n=1;gap=3;up=1.5");
            _kit.Stand(new Vector3(0f, 0f, 0.2f));
            yield return ChallengesKit.Seconds(5f);
            Assert.AreEqual(0, h.Hurts);
        }

        [UnityTest]
        public IEnumerator SawRun_RestsWarnsAndHurtsOnTouch()
        {
            var saws = _kit.Spawn<SawRun>("sawrun", Vector3.zero, "n=1;w=3;speed=2;rest=1.5");
            _kit.Stand(new Vector3(0f, 0f, 1.25f));
            var warned = false;
            for (var t = 0f; t < 4f && saws.Hurts == 0; t += Time.deltaTime) { warned |= saws.Warning(0); yield return null; }
            Assert.IsTrue(warned, "piscou antes de sair");
            Assert.AreEqual(1, saws.Hurts, "o disco passou pela criança");
        }

        [UnityTest]
        public IEnumerator SongBlocks_ExistOnlyWhileTheMusicPlays()
        {
            var song = _kit.Spawn<SongBlocks>("songblocks", Vector3.zero, "n=3;play=3;rest=2");
            _kit.Stand(new Vector3(0f, 0f, -3f));
            yield return null;
            Assert.IsTrue(song.Playing && song.Solid(0));
            yield return ChallengesKit.Seconds(3.2f);
            Assert.IsFalse(song.Playing);
            Assert.IsFalse(song.Solid(0));
            yield return ChallengesKit.Seconds(2f);
            Assert.IsTrue(song.Solid(0), "a música voltou");
        }

        [UnityTest]
        public IEnumerator SongBlocks_KeepTheBlockUnderTheChild()
        {
            var song = _kit.Spawn<SongBlocks>("songblocks", Vector3.zero, "n=2;play=3;rest=2;rise=0");
            _kit.Stand(new Vector3(0f, 0.3f, 1.15f));
            yield return ChallengesKit.Seconds(3.5f);
            Assert.IsFalse(song.Playing);
            Assert.IsTrue(song.Solid(0), "não some debaixo dela");
            Assert.IsFalse(song.Solid(1));
        }

        [UnityTest]
        public IEnumerator AutoStairs_PullDownButWalkingClimbs()
        {
            _kit.Bank(-6f, 0f, 0f);
            _kit.Spawn<AutoStairs>("autostairs", Vector3.zero, "h=2;length=6;speed=1");
            var motor = _kit.Real(new Vector3(0f, 0.1f, -1f));
            _kit.Input.Held = new InputFrame { Move = new Vector2(0f, 1f) };
            for (var s = 0f; s < 6f && motor.Body.position.z < 6.3f; s += Time.deltaTime) yield return null;
            _kit.Input.Held = default;
            yield return ChallengesKit.Seconds(0.3f);
            Assert.Greater(motor.Body.position.y, 1.8f, "subiu andando");
            Assert.Greater(motor.Body.position.z, 6f);
        }
    }
}
