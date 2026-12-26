using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 123: cada desafio vence, falha e recomeça com a criança de mentira.</summary>
    public class Missoes123PlayTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private GameObject _floor;
        private readonly List<ChallengeWon> _won = new List<ChallengeWon>();
        private readonly List<ChallengeFailed> _failed = new List<ChallengeFailed>();
        private readonly List<ChallengeMeter> _meters = new List<ChallengeMeter>();

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _, new Vector3(0f, 0f, -30f));
            _floor = TestKit.Floor(120f);
            Physics.SyncTransforms();
            MissionChallengeMechanics.Register(_game.Mechanics);
            _won.Clear(); _failed.Clear(); _meters.Clear();
            _game.Events.Subscribe<ChallengeWon>(e => _won.Add(e));
            _game.Events.Subscribe<ChallengeFailed>(e => _failed.Add(e));
            _game.Events.Subscribe<ChallengeMeter>(e => _meters.Add(e));
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
            Object.Destroy(_floor);
        }

        private T Spawn<T>(string type, Vector3 at, string args) where T : MissionChallenge =>
            _game.Mechanics.Spawn(type, TestKit.At(_game, at, args)).GetComponent<T>();

        private void StartStep(string goal) => _game.Events.Publish(new MissionStepStarted { Mission = "m", Step = 0, Goal = goal, Count = 1, Icon = "i" });

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        [UnityTest]
        public IEnumerator Missoes123RaceWinsThroughAllRingsInOrder()
        {
            var race = Spawn<RingRace>("race", Vector3.zero, "id=t;time=20;rings=0,0|0,6|0,12");
            yield return null;
            Assert.AreEqual(ChallengePhase.Off, race.Phase, "dorme até o passo dela");
            StartStep("race:t");
            Assert.AreEqual(ChallengePhase.Armed, race.Phase);
            _player.Teleport(new Vector3(0f, 0f, 12f), 0f);   // pular argola não vale
            yield return Frames(3);
            Assert.AreEqual(ChallengePhase.Armed, race.Phase);
            foreach (var z in new[] { 0f, 6f, 12f })
            {
                _player.Teleport(new Vector3(0f, 0f, z), 0f);
                yield return Frames(2);
            }
            Assert.AreEqual(1, _won.Count);
            Assert.AreEqual("race", _won[0].Kind);
            Assert.AreEqual(ChallengePhase.Won, race.Phase);
            Assert.IsTrue(_meters.Any(m => m.Visible && m.Pips == 3), "a barra mostra as argolas");
            Assert.IsFalse(_meters.Last().Visible, "a barra some no fim");
        }

        [UnityTest]
        public IEnumerator Missoes123RaceTimesOutWithoutHeartAndCanRetry()
        {
            var race = Spawn<RingRace>("race", Vector3.zero, "id=t;time=3;rings=0,0|0,6");
            StartStep("race:t");
            _player.Teleport(Vector3.zero, 0f);
            yield return Frames(2);
            Assert.AreEqual(ChallengePhase.Running, race.Phase);
            _player.Teleport(new Vector3(20f, 0f, 0f), 0f);
            yield return new WaitForSeconds(5f);   // 3 s x 1,5 no Fácil
            Assert.AreEqual(1, _failed.Count);
            Assert.AreEqual(ChallengePhase.Armed, race.Phase);
            Assert.AreEqual(0, _player.Respawns, "a corrida não tira coração");
            yield return new WaitForSeconds(1.6f);
            _player.Teleport(Vector3.zero, 0f);
            yield return Frames(2);
            _player.Teleport(new Vector3(0f, 0f, 6f), 0f);
            yield return Frames(2);
            Assert.AreEqual(1, _won.Count, "a segunda tentativa vence");
        }

        [UnityTest]
        public IEnumerator Missoes123RaceClockStopsWhileFrozen()
        {
            var race = Spawn<RingRace>("race", Vector3.zero, "id=t;time=10;rings=0,0|0,6");
            StartStep("race:t");
            _player.Teleport(Vector3.zero, 0f);
            yield return Frames(2);
            var left = race.TimeLeft;
            _player.Frozen = true;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(left, race.TimeLeft, 0.001f, "pausa e cena não gastam tempo");
            _player.Frozen = false;
        }

        [UnityTest]
        public IEnumerator Missoes123EscapeCatchSendsBackToStartAndExitWins()
        {
            var escape = Spawn<BoulderEscape>("escape", Vector3.zero, "id=p;speed=8;lead=0.2;path=0,-4|0,0|0,30");
            StartStep("escape:p");
            _player.Teleport(Vector3.zero, 0f);
            yield return Frames(2);
            Assert.AreEqual(ChallengePhase.Running, escape.Phase);
            Assert.AreEqual(escape.StartPoint, _player.RespawnPoint, "o ponto seguro vira o começo da fuga");
            _player.Teleport(new Vector3(0f, 0f, 3f), 0f);
            yield return new WaitForSeconds(3f);   // parada: a pedra chega
            Assert.AreEqual(1, _failed.Count);
            Assert.AreEqual(1, _player.Respawns, "pega pela pedra: volta como num buraco");
            Assert.Less(Vector3.Distance(_player.Body.position, escape.StartPoint), 0.1f);
            yield return new WaitForSeconds(1.7f);
            Assert.AreEqual(ChallengePhase.Running, escape.Phase, "recomeça sozinha no começo");
            _player.Teleport(escape.ExitPoint, 0f);
            yield return Frames(2);
            Assert.AreEqual(1, _won.Count);
            Assert.AreEqual(escape.ExitPoint, _player.RespawnPoint);
        }

        [UnityTest]
        public IEnumerator Missoes123EscapeBoulderAtBottomFirstLosesWithoutHeart()
        {
            var escape = Spawn<BoulderEscape>("escape", Vector3.zero, "id=p;speed=12;lead=0.2;path=0,-4|0,0|0,12");
            StartStep("escape:p");
            _player.Teleport(Vector3.zero, 0f);
            yield return Frames(2);
            Assert.AreEqual(ChallengePhase.Running, escape.Phase);
            _player.Teleport(new Vector3(4f, 0f, 0f), 0f);   // desvia para o lado e fica: a pedra passa e chega embaixo
            yield return new WaitForSeconds(4.5f);
            Assert.AreEqual(1, _failed.Count, "a pedra embaixo antes da criança: perdeu");
            Assert.AreEqual(0, _player.Respawns, "sem coração: ela não foi pega");
            Assert.AreEqual(ChallengePhase.Armed, escape.Phase);
        }

        [UnityTest]
        public IEnumerator Missoes123ChaseCatchByTouchAndBubbleStuns()
        {
            var chase = Spawn<ThiefChase>("chase", Vector3.zero, "id=c;speed=2;time=30;amount=0;path=0,0|8,0|8,8|0,8");
            StartStep("chase:c");
            _player.Teleport(new Vector3(-5f, 0f, 0f), 0f);
            yield return Frames(3);
            Assert.IsTrue(chase.Fleeing);
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(chase.ThiefPosition.x, 0.3f, "foge pelo caminho");
            ((IBubbleTarget)chase).OnBubbleHit();
            Assert.IsTrue(chase.Stunned);
            var at = chase.ThiefPosition;
            _player.Teleport(at, 0f);
            yield return Frames(2);
            Assert.AreEqual(1, _won.Count);
            Assert.AreEqual(0, _player.Respawns);
        }

        [UnityTest]
        public IEnumerator Missoes123ChaseTimeoutResetsThief()
        {
            var chase = Spawn<ThiefChase>("chase", Vector3.zero, "id=c;speed=2;time=5;amount=0;path=0,0|8,0|8,8|0,8");
            StartStep("chase:c");
            _player.Teleport(new Vector3(-5f, 0f, 0f), 0f);
            yield return Frames(2);
            _player.Teleport(new Vector3(-30f, 0f, 0f), 0f);
            yield return new WaitForSeconds(8f);   // 5 s x 1,5 no Fácil
            Assert.AreEqual(1, _failed.Count);
            Assert.Less(Vector3.Distance(chase.ThiefPosition, chase.Loop[0]), 0.5f, "volta para o começo");
            Assert.AreEqual(0, _player.Respawns);
        }

        [UnityTest]
        public IEnumerator Missoes123DefendFailsWhenFireIsOut()
        {
            _game.Lives = new Lives(_game, DifficultyLevel.Normal);
            var camp = Spawn<CampDefense>("defend", Vector3.zero, "id=f;waves=1;per=1;r=4;hp=1;speed=4");
            StartStep("defend:f");
            _player.Teleport(new Vector3(0f, 0f, 6.5f), 0f);   // perto, mas longe do bichinho
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(1, _failed.Count, "sem chama, recomeça");
            Assert.AreEqual(0, _player.Respawns, "a defesa não tira coração");
            Assert.AreEqual(camp.MaxHealth, camp.Health, "a fogueira reacende");
            _game.Lives.Dispose();
            _game.Lives = null;
        }

        [UnityTest]
        public IEnumerator Missoes123DefendWinsWhenGuarded()
        {
            _game.Lives = new Lives(_game, DifficultyLevel.Normal);
            var camp = Spawn<CampDefense>("defend", Vector3.zero, "id=f;waves=2;per=1;r=4;hp=1;speed=4");
            StartStep("defend:f");
            _player.Teleport(Vector3.zero, 0f);   // em cima da fogueira: espanta quem chega
            yield return new WaitForSeconds(7f);
            Assert.AreEqual(2, camp.Waves);
            Assert.AreEqual(1, _won.Count, "venceu as ondas");
            Assert.IsTrue(_meters.Any(m => m.Visible && m.Pips == 2), "bolinhas das ondas");
            _game.Lives.Dispose();
            _game.Lives = null;
        }

        [UnityTest]
        public IEnumerator Missoes123TargetsPopByBubbleOrTouch()
        {
            var targets = Spawn<BubbleTargets>("targets", Vector3.zero, "id=b;time=20;high=1.9;points=0,0|6,0|0,6");
            StartStep("targets:b");
            Assert.IsFalse(targets.IntroPending, "sem diretor de cenas: sem cena, o desafio já espera");
            _player.Teleport(new Vector3(0f, 0f, -3f), 0f);
            yield return Frames(2);
            Assert.AreEqual(ChallengePhase.Running, targets.Phase);
            targets.HitWithBubble(0);
            targets.HitWithBubble(1);
            Assert.AreEqual(2, targets.Popped);
            _player.Teleport(new Vector3(0f, 1.4f, 6f), 0f);   // pulando embaixo do terceiro
            yield return Frames(2);
            Assert.AreEqual(1, _won.Count);
            Assert.AreEqual("targets", _won[0].Kind);
        }

        [UnityTest]
        public IEnumerator Missoes123TargetsTimeoutBringsThemBack()
        {
            var targets = Spawn<BubbleTargets>("targets", Vector3.zero, "id=b;time=5;points=0,0|6,0");
            StartStep("targets:b");
            _player.Teleport(new Vector3(0f, 0f, -3f), 0f);
            yield return Frames(2);
            targets.HitWithBubble(0);
            _player.Teleport(new Vector3(30f, 0f, 0f), 0f);
            yield return new WaitForSeconds(8f);   // 5 s x 1,5 no Fácil
            Assert.AreEqual(1, _failed.Count);
            Assert.AreEqual(0, targets.Popped);
            Assert.IsFalse(targets.IsPopped(0), "o alvo volta");
            Assert.AreEqual(0, _player.Respawns);
        }

        [UnityTest]
        public IEnumerator Missoes123RescueOpensEveryCage()
        {
            var rescue = Spawn<CageRescue>("rescue", Vector3.zero, "id=g;time=20;points=0,0|5,0|0,5");
            StartStep("rescue:g");
            for (var i = 0; i < rescue.Count; i++)
            {
                _player.Teleport(rescue.CageAt(i), 0f);
                yield return Frames(2);
                Assert.IsTrue(rescue.IsOpen(i), "gaiola " + i);
            }
            Assert.AreEqual(1, _won.Count);
            Assert.AreEqual(0, _player.Respawns);
        }

        [UnityTest]
        public IEnumerator Missoes123GuideMarkAnswersOnlyDuringItsStep()
        {
            var race = Spawn<RingRace>("race", Vector3.zero, "id=t;rings=0,0|0,6");
            var mark = race.GetComponentInChildren<ChallengeMark>();
            Assert.IsNotNull(mark);
            Assert.IsFalse(mark.Answers("race:t"));
            StartStep("race:t");
            yield return null;
            Assert.IsTrue(mark.Answers("race:t"));
            Assert.IsFalse(mark.Answers("race:outra"));
            StartStep("zone:nave");
            Assert.AreEqual(ChallengePhase.Off, race.Phase, "outro passo: dorme");
            Assert.IsFalse(mark.Answers("race:t"));
        }
    }
}
