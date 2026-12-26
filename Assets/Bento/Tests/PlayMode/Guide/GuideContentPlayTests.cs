using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Conteúdo: em toda fase de toda historinha, em cada passo de cada missão, a seta amarela acha um alvo.
    /// A criança não lê: sem seta ela fica sem saber para onde ir.
    /// </summary>
    public class GuideContentPlayTests
    {
        private static readonly string[] Stories = { "nave-do-bipe", "espaco" };

        private static IEnumerable<string> Levels() =>
            Stories.SelectMany(story => LevelLoader.Levels(story).Select(level => story + "/" + level));

        [UnityTest]
        public IEnumerator EveryMissionStepHasAnArrow([ValueSource(nameof(Levels))] string storyLevel)
        {
            var slash = storyLevel.IndexOf('/');
            var story = storyLevel.Substring(0, slash);
            var levelId = storyLevel.Substring(slash + 1);
            var def = LevelLoader.Load(story, levelId);
            var app = GameApp.Create(new MemorySaveStore(), story);
            try
            {
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(levelId);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(0.3f);
                var guide = app.GetComponentInChildren<GoalGuide>();
                Assert.IsNotNull(guide);

                var missing = new List<string>();
                foreach (var mission in def.missions)
                    foreach (var step in mission.steps)
                    {
                        app.Game.Events.Publish(new MissionStepStarted { Mission = mission.id, Goal = step.goal, Icon = step.icon, Count = Mathf.Max(1, step.count) });
                        yield return null;
                        yield return null;
                        if (guide.Target == null) missing.Add($"{mission.id}: {step.goal}");
                        else if (guide.UsingFallback) Debug.Log($"GUIDE-FALLBACK {storyLevel} {mission.id} {step.goal} -> {guide.ActiveGoal}");
                    }
                Assert.IsEmpty(missing, storyLevel + " sem seta em: " + string.Join(", ", missing));
            }
            finally
            {
                Object.Destroy(app.gameObject);
            }
        }
    }
}
