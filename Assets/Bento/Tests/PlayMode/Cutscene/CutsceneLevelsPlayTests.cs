using System.Collections;
using System.Collections.Generic;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cada uma das 25 cenas, na fase de verdade pelo app: dispara o gatilho e a cena vai até o fim sem erro.</summary>
    public class CutsceneLevelsPlayTests
    {
        // Relógio só de teste: a cena corre mais rápido para caber em 10 s por lote.
        private const float TestClock = 12f;
        private const float MaxWaitSeconds = 4f;
        private const int BatchSize = 3;

        private static IEnumerable<int> Batches()
        {
            for (var i = 0; i * BatchSize < 25; i++) yield return i;
        }

        private static List<(string story, CutsceneDef def)> All()
        {
            var list = new List<(string, CutsceneDef)>();
            foreach (var story in new[] { "nave-do-bipe", "espaco" })
                foreach (var def in CutsceneBook.FromJson(Resources.Load<TextAsset>(Cutscene.Path(story)).text).scenes)
                    list.Add((story, def));
            return list;
        }

        [UnityTest]
        public IEnumerator EverySceneRunsToTheEndInItsLevel([ValueSource(nameof(Batches))] int batch)
        {
            var all = All();
            Assert.AreEqual(25, all.Count);
            for (var i = batch * BatchSize; i < Mathf.Min(all.Count, (batch + 1) * BatchSize); i++)
            {
                var (story, def) = all[i];
                var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(def.level);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                Assert.AreEqual(def.level, app.CurrentLevel, def.id);
                var director = app.Cutscenes;
                director.ClockSpeed = TestClock;
                var started = new List<string>();
                var ended = new List<string>();
                director.Started += d => started.Add(d.id);
                director.Ended += d => ended.Add(d.id);
                yield return null;

                if (!director.Seen(def.id)) Fire(app.Game, def);
                for (var t = 0f; !ended.Contains(def.id) && t < MaxWaitSeconds; t += Time.deltaTime) yield return null;
                CollectionAssert.Contains(ended, def.id, $"{def.id} não chegou ao fim");
                Assert.IsFalse(app.Game.Pause.Active, $"{def.id}: o mundo ficou pausado");
                Assert.IsFalse(app.Game.Player.Frozen, $"{def.id}: a criança ficou presa");
                Assert.AreEqual(0, director.Fallbacks, $"{def.id}: algum alvo não foi achado na fase");
                Object.Destroy(app.gameObject);
                yield return null;
            }
        }

        // O mesmo evento que a fase publicaria.
        private static void Fire(GameContext game, CutsceneDef def)
        {
            switch (def.trigger)
            {
                case Cutscene.MissionStart: game.Events.Publish(new MissionStepStarted { Mission = def.mission, Step = 0 }); break;
                case Cutscene.MissionEnd: game.Events.Publish(new MissionCompleted { Mission = def.mission }); break;
                case Cutscene.Event: game.Events.Publish(new Collected { Kind = def.@event.Substring(def.@event.IndexOf(':') + 1), Amount = 1 }); break;
            }
        }
    }
}
