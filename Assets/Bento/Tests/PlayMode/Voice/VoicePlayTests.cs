using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class VoicePlayTests
    {
        private static readonly string[] Lines =
        {
            "start", "nuts", "flags", "animals", "workshop", "gears", "ship", "caught", "escaped",
            "delivered", "need_nuts", "double_jump", "glide", "done", "again", "nice",
        };

        [Test]
        public void EveryLineHasARecording()
        {
            foreach (var line in Lines) Assert.IsNotNull(Voice.Line(line), "falta a fala " + line);
        }

        [Test]
        public void EveryMissionGoalKindHasALine()
        {
            foreach (var goal in new[] { "collect:nut", "collect:gear", "checkpoint:*", "deliver:*", "ability:double_jump", "zone:motor" })
                Assert.IsNotEmpty(BipeVoice.LineFor(goal), goal);
        }

        [UnityTest]
        public IEnumerator SpeaksTheStepAndDoesNotRepeatItRightAway()
        {
            var game = TestKit.Game(out var player, out _);
            var voice = BipeVoice.Attach(game, null);
            game.Events.Publish(new MissionStepStarted { Mission = "m", Goal = "collect:nut", Count = 6, Icon = "nut" });
            yield return null;
            Assert.AreEqual("nuts", voice.LastLine);
            Assert.AreEqual(1, voice.SpokenCount);
            game.Events.Publish(new MissionStepStarted { Mission = "m", Goal = "collect:nut", Count = 6, Icon = "nut" });
            yield return null;
            Assert.AreEqual(1, voice.SpokenCount);
            Object.Destroy(voice.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
        }

        [UnityTest]
        public IEnumerator ImportantLineWaitsItsTurnAndChatterIsDropped()
        {
            var game = TestKit.Game(out var player, out _);
            var voice = BipeVoice.Attach(game, null);
            Assert.Greater(Voice.Line("animals").length, 3f, "duração da fala");
            voice.Say("animals", true);                                   // 3,6 s de fala
            game.Events.Publish(new CreatureBubbled { Species = "fox" }); // enfeite: descartada
            game.Events.Publish(new LevelCompleted { Level = "x" });      // importante: espera
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("animals", voice.LastLine);
            Assert.AreEqual(1, voice.SpokenCount);
            yield return new WaitForSeconds(4.5f);
            Assert.AreEqual("done", voice.LastLine);
            Assert.AreEqual(2, voice.SpokenCount);
            Object.Destroy(voice.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
        }
    }
}
