using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    public class MissionsRunnerTests
    {
        private static MissionDef Mission(string id, params StepDef[] steps) => new MissionDef { id = id, steps = steps };
        private static StepDef Step(string goal, int count = 1) => new StepDef { goal = goal, count = count, icon = "i" };

        private static void Collect(GameContext g, int amount) =>
            g.Events.Publish(new Collected { Kind = "nut", Amount = amount });

        private static void Deliver(GameContext g) =>
            g.Events.Publish(new CreatureDelivered { Species = "fox" });

        [Test]
        public void PassingAZoneEarlyDoesNotCountLater()
        {
            var game = new GameContext();
            var runner = new MissionRunner(game, "l1",
                new[] { Mission("m1", Step("collect:nut", 1), Step("zone:ship", 1)) });
            runner.Start();

            game.Events.Publish(new ZoneEntered { Zone = "ship" }); // passou pela nave no começo
            Collect(game, 1);
            Assert.IsFalse(runner.Finished, "precisa voltar para a nave");
            game.Events.Publish(new ZoneEntered { Zone = "ship" });
            Assert.IsTrue(runner.Finished);
        }

        [Test]
        public void GoalKeyMatches()
        {
            Assert.IsTrue(GoalKey.Matches("collect:nut", "collect:nut"));
            Assert.IsTrue(GoalKey.Matches("Collect:NUT", "collect:nut"));
            Assert.IsFalse(GoalKey.Matches("collect:nut", "collect:gear"));
            Assert.IsTrue(GoalKey.Matches("deliver:*", "deliver:fox"));
            Assert.IsFalse(GoalKey.Matches("deliver:*", "collect:fox"));
        }

        [Test]
        public void ProgressNeverPassesCount()
        {
            var game = new GameContext();
            var progress = new List<MissionProgressed>();
            game.Events.Subscribe<MissionProgressed>(progress.Add);
            var runner = new MissionRunner(game, "l1", new[] { Mission("m1", Step("collect:nut", 3)) });
            runner.Start();

            Collect(game, 1);
            Assert.AreEqual(1, runner.Done);
            Collect(game, 2);
            Assert.IsTrue(runner.Finished);
            Collect(game, 5);

            Assert.AreEqual(2, progress.Count);
            foreach (var p in progress) Assert.LessOrEqual(p.Done, 3);
            Assert.AreEqual(3, progress[1].Done);
        }

        [Test]
        public void StepsRunInOrder()
        {
            var game = new GameContext();
            var runner = new MissionRunner(game, "l1",
                new[] { Mission("m1", Step("collect:nut", 1), Step("deliver:*", 1)) });
            runner.Start();

            Deliver(game); // antes da hora: o passo atual não anda, mas a entrega fica contada
            Assert.AreEqual(0, runner.CurrentStep);
            Assert.IsFalse(runner.Finished);
            Collect(game, 1);
            // A entrega já feita vale para o passo seguinte: ninguém fica preso por fazer fora de ordem.
            Assert.IsTrue(runner.Finished);
        }

        [Test]
        public void TwoMissionsPublishInOrder()
        {
            var game = new GameContext();
            var log = new List<string>();
            game.Events.Subscribe<MissionStepStarted>(e => log.Add("start:" + e.Mission));
            game.Events.Subscribe<MissionCompleted>(e => log.Add("done:" + e.Mission));
            game.Events.Subscribe<LevelCompleted>(e => log.Add("level:" + e.Level));
            var runner = new MissionRunner(game, "l1",
                new[] { Mission("m1", Step("collect:nut")), Mission("m2", Step("deliver:fox")) });
            runner.Start();

            Collect(game, 1);
            Deliver(game);

            CollectionAssert.AreEqual(
                new[] { "start:m1", "done:m1", "start:m2", "done:m2", "level:l1" }, log);
        }

        [Test]
        public void NoMissionsNeverCompletesLevel()
        {
            var game = new GameContext();
            var completed = false;
            game.Events.Subscribe<LevelCompleted>(_ => completed = true);
            new MissionRunner(game, "l1", new MissionDef[0]).Start();
            Assert.IsFalse(completed);
        }

        [Test]
        public void RestoreContinuesFromStep()
        {
            var game = new GameContext();
            var runner = new MissionRunner(game, "l1", new[]
            {
                Mission("m1", Step("collect:nut")),
                Mission("m2", Step("collect:nut"), Step("deliver:fox", 2)),
            });
            runner.Start();
            runner.Restore("m2", 1);

            Assert.AreEqual("m2", runner.CurrentMission);
            Assert.AreEqual(1, runner.CurrentStep);
            Assert.AreEqual(0, runner.Done);
            Collect(game, 1); // passo 0 já foi feito: não conta
            Assert.AreEqual(0, runner.Done);
            Deliver(game);
            Assert.AreEqual(1, runner.Done);
        }

        [Test]
        public void DisposeStopsListening()
        {
            var game = new GameContext();
            var runner = new MissionRunner(game, "l1", new[] { Mission("m1", Step("collect:nut", 2)) });
            runner.Start();
            runner.Dispose();
            Collect(game, 2);
            Assert.AreEqual(0, runner.Done);
            Assert.IsFalse(runner.Finished);
        }
    }
}
