using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 123: ajuste por dificuldade, mapa do save antigo, missões com desafio e conteúdo das fases 1 a 8.</summary>
    public class Missoes123Tests
    {
        private const string Story = "nave-do-bipe";
        private static readonly string[] Levels =
            { "floresta-1", "lago-1", "caverna-1", "floresta-2", "pantano-1", "lago-2", "caverna-2", "pantano-2" };
        // O tipo novo de cada fase, na ordem. A primeira fase não tem especial (a corrida estreia na pantano-1).
        private static readonly string[] NewKinds =
            { null, "chase", "escape", "defend", "race", "chase", "escape", "defend" };
        // Missões e número de passos antes do cartão 123: o save antigo depende disso continuar igual.
        private static readonly Dictionary<string, string> OldShape = new Dictionary<string, string>
        {
            ["floresta-1"] = "andar1 pular1 bolha1 bichos1 colina1 motor2",
            ["lago-1"] = "andar1 bandeiras1 bichos1 morro1 farol1 motor1 nave1",
            ["caverna-1"] = "nozes1 pedras1 bichos1 saliencia1 troncos1 nave2",
            ["floresta-2"] = "andar1 bolha1 torre1 caixas1 bichos1 motor2",
            ["pantano-1"] = "porcas1 bandeiras1 sapos1 mirante1 botao1 chefe1 nave2",
            ["lago-2"] = "andar1 bichos1 jangada1 torre1 vigia1 motor1 nave1",
            ["caverna-2"] = "nozes1 geiser1 botao1 bichos1 subida1 nave2",
            ["pantano-2"] = "porcas1 bichos1 vilao1 torre1 botao1 chefe1 nave2",
        };

        private static MissionDef Mission(string id, params StepDef[] steps) => new MissionDef { id = id, steps = steps };
        private static StepDef Step(string goal, int count = 1) => new StepDef { goal = goal, count = count, icon = "i" };

        // ---- Ajuste ----

        [Test]
        public void Missoes123EasyIsLighterAndHardIsTighter()
        {
            var easy = ChallengeTuning.For(DifficultyLevel.Easy, 0);
            var normal = ChallengeTuning.For(DifficultyLevel.Normal, 0);
            var hard = ChallengeTuning.For(DifficultyLevel.Hard, 0);
            Assert.Greater(easy.TimeFactor, normal.TimeFactor);
            Assert.Greater(normal.TimeFactor, hard.TimeFactor);
            Assert.Less(easy.SpeedFactor, normal.SpeedFactor);
            Assert.Greater(hard.SpeedFactor, normal.SpeedFactor);
            Assert.Greater(easy.ReachFactor, normal.ReachFactor);
            Assert.Less(easy.Count(3), normal.Count(3));
            Assert.Greater(hard.Count(3), normal.Count(3));
            Assert.IsFalse(easy.Trail);
        }

        [Test]
        public void Missoes123TwoFailsGiveTrailAndFourOnEasyGiveEasierVariant()
        {
            Assert.IsFalse(ChallengeTuning.For(DifficultyLevel.Normal, 1).Trail);
            Assert.IsTrue(ChallengeTuning.For(DifficultyLevel.Normal, 2).Trail);
            Assert.IsTrue(ChallengeTuning.For(DifficultyLevel.Easy, 2).Trail);
            Assert.IsFalse(ChallengeTuning.For(DifficultyLevel.Easy, 3).Easier);
            var easier = ChallengeTuning.For(DifficultyLevel.Easy, 4);
            Assert.IsTrue(easier.Easier);
            Assert.Less(easier.SpeedFactor, ChallengeTuning.For(DifficultyLevel.Easy, 0).SpeedFactor);
            Assert.AreEqual(1, easier.Count(3), "uma onda só");
            Assert.IsFalse(ChallengeTuning.For(DifficultyLevel.Hard, 9).Easier, "só o Fácil fica mais fácil sozinho");
        }

        [Test]
        public void Missoes123KindsAreRecognized()
        {
            Assert.IsTrue(ChallengeKinds.Is("race:trilha"));
            Assert.IsTrue(ChallengeKinds.Is("defend:x"));
            Assert.IsFalse(ChallengeKinds.Is("collect:nut"));
            Assert.IsFalse(ChallengeKinds.Is("race"));
            Assert.IsFalse(ChallengeKinds.Is(null));
        }

        [Test]
        public void Missoes123HintSignalRoundTrips()
        {
            var name = ChallengeHint.Make("race", "clock", "flag");
            CollectionAssert.AreEqual(new[] { "race", "clock", "flag" }, ChallengeHint.Parse(name));
            Assert.IsNull(ChallengeHint.Parse("workshop_need"));
            Assert.IsNull(ChallengeHint.Parse(ChallengeHint.SignalPrefix));
        }

        // ---- Missões ----

        [Test]
        public void Missoes123ChallengeWonAdvancesOnlyItsOwnStep()
        {
            var game = new GameContext();
            var runner = new MissionRunner(game, "l1", new[] { Mission("a", Step("race:trilha")), Mission("b", Step("zone:nave")) });
            runner.Start();
            game.Events.Publish(new ChallengeWon { Kind = "race", Id = "outra" });
            Assert.AreEqual("a", runner.CurrentMission);
            game.Events.Publish(new ChallengeWon { Kind = "race", Id = "trilha" });
            Assert.AreEqual("b", runner.CurrentMission);
        }

        [Test]
        public void Missoes123ChallengeWonEarlyDoesNotCountLater()
        {
            var game = new GameContext();
            var runner = new MissionRunner(game, "l1", new[] { Mission("a", Step("collect:nut")), Mission("b", Step("chase:x")) });
            runner.Start();
            game.Events.Publish(new ChallengeWon { Kind = "chase", Id = "x" });
            game.Events.Publish(new Collected { Kind = "nut", Amount = 1 });
            Assert.AreEqual("b", runner.CurrentMission, "o desafio vale só na hora do passo");
        }

        // ---- Save antigo ----

        [Test]
        public void Missoes123ChildSaveRestartsAndarAtTheDefense()
        {
            var def = LevelLoader.Load(Story, "floresta-2");
            Assert.AreEqual(("andar", 0), MissionSaveMap.Map("floresta-2", "andar", 3, def.missions));

            var game = new GameContext();
            string goal = null;
            var completed = new List<string>();
            game.Events.Subscribe<MissionStepStarted>(e => goal = e.Goal);
            game.Events.Subscribe<MissionCompleted>(e => completed.Add(e.Mission));
            var runner = new MissionRunner(game, def.id, def.missions);
            runner.RestoreSaved("andar", 3);
            runner.Start();
            Assert.AreEqual("andar", runner.CurrentMission);
            Assert.AreEqual(0, runner.CurrentStep);
            Assert.AreEqual("defend:fogueira", goal);
            Assert.IsEmpty(completed, "nada marcado como feito, nada perdido");
            Assert.IsFalse(runner.Finished);
        }

        [Test]
        public void Missoes123SaveMapKeepsValidStepsAndNeverFails()
        {
            var missions = new[] { Mission("m1", Step("collect:nut")), Mission("m2", Step("race:a"), Step("zone:z")) };
            Assert.AreEqual(("m2", 1), MissionSaveMap.Map("x", "m2", 1, missions));
            Assert.AreEqual(("m2", 0), MissionSaveMap.Map("x", "m2", 7, missions), "passo além do fim: começo da missão");
            Assert.AreEqual(("m2", 0), MissionSaveMap.Map("x", "m2", -3, missions));
            Assert.AreEqual(((string)null, 0), MissionSaveMap.Map("x", "sumiu", 0, missions), "missão desconhecida: a fase começa do começo");
            Assert.AreEqual(((string)null, 0), MissionSaveMap.Map("x", null, 0, null));
        }

        [Test]
        public void Missoes123EveryOldSavePointLoadsInsideTheLevel()
        {
            foreach (var level in Levels)
            {
                var def = LevelLoader.Load(Story, level);
                foreach (var shape in OldShape[level].Split(' '))
                {
                    var id = shape.Substring(0, shape.Length - 1);
                    var steps = int.Parse(shape.Substring(shape.Length - 1));
                    for (var step = 0; step <= steps + 2; step++)
                    {
                        var (m, s) = MissionSaveMap.Map(level, id, step, def.missions);
                        Assert.AreEqual(id, m, $"{level}/{id}/{step}: a missão continua existindo");
                        var mission = def.missions.First(x => x.id == m);
                        Assert.Less(s, mission.steps.Length, $"{level}/{id}/{step}");
                        if (step < steps) Assert.AreEqual(step, s, $"{level}/{id}/{step}: passo válido fica");
                    }
                }
            }
        }

        // ---- Conteúdo das fases 1 a 8 ----

        [Test]
        public void Missoes123LevelsKeepMissionIdsAndStepCounts()
        {
            foreach (var level in Levels)
            {
                var def = LevelLoader.Load(Story, level);
                var shape = string.Join(" ", def.missions.Select(m => m.id + m.steps.Length));
                Assert.AreEqual(OldShape[level], shape, level);
            }
        }

        [Test]
        public void Missoes123AtMostTwoCollectMissionsAndOneNewKindEach()
        {
            for (var i = 0; i < Levels.Length; i++)
            {
                var def = LevelLoader.Load(Story, Levels[i]);
                var collects = def.missions.Count(m => m.steps.Any(s => s.goal.StartsWith("collect:")));
                Assert.LessOrEqual(collects, 2, Levels[i]);
                var kinds = def.missions.SelectMany(m => m.steps).Where(s => ChallengeKinds.Is(s.goal)).Select(s => s.goal.Split(':')[0]).Distinct().ToList();
                CollectionAssert.AreEqual(NewKinds[i] == null ? new string[0] : new[] { NewKinds[i] }, kinds, Levels[i]);
                if (i > 1) Assert.AreNotEqual(NewKinds[i - 1], NewKinds[i], "não repete o tipo da fase anterior");
            }
        }

        [Test]
        public void Missoes123EachChallengeStepHasItsPieceAndIcon()
        {
            foreach (var level in Levels)
            {
                var def = LevelLoader.Load(Story, level);
                foreach (var step in def.missions.SelectMany(m => m.steps).Where(s => ChallengeKinds.Is(s.goal)))
                {
                    var parts = step.goal.Split(':');
                    var pieces = def.entities.Where(e => e.type == parts[0] && new Params(e.args).GetString("id", parts[0]) == parts[1]).ToList();
                    Assert.AreEqual(1, pieces.Count, $"{level}: uma peça para {step.goal}");
                    Assert.IsFalse(string.IsNullOrEmpty(step.icon), $"{level}: passo sem ícone");
                    Assert.IsTrue(Icons.Has(step.icon), step.icon);
                }
            }
        }

        [Test]
        public void Missoes123LevelsNineAndTenGetTargetsAndRescue()
        {
            foreach (var (level, goal) in new[] { ("floresta-3", "targets:baloes"), ("lago-3", "rescue:gaiolas") })
            {
                var def = LevelLoader.Load(Story, level);
                var first = def.missions[0];
                Assert.AreEqual("andar", first.id, level);
                Assert.AreEqual(1, first.steps.Length, level);
                Assert.AreEqual(goal, first.steps[0].goal, level);
                var parts = goal.Split(':');
                Assert.AreEqual(1, def.entities.Count(e => e.type == parts[0] && new Params(e.args).GetString("id", parts[0]) == parts[1]), level);
            }
        }

        [Test]
        public void Missoes123CutsceneMissionsStillExist()
        {
            var expected = new[] { ("floresta-1", "colina"), ("floresta-2", "torre"), ("pantano-1", "mirante"), ("lago-2", "motor"), ("pantano-2", "vilao") };
            foreach (var (level, mission) in expected)
                Assert.IsTrue(LevelLoader.Load(Story, level).missions.Any(m => m.id == mission), level + "/" + mission);
        }

        [Test]
        public void Missoes123ChallengeIconsAreDrawn()
        {
            foreach (var kind in ChallengeKinds.All)
            {
                Assert.IsTrue(Icons.Has(kind), kind);
                Assert.AreNotSame(Icons.Get("circle"), Icons.Get(kind), kind);
            }
        }
    }
}
