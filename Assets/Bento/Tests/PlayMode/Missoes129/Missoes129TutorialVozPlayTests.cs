using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using Bento.App;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Confere o tutorial falado da floresta-1: o Bipe diz um controle por vez e a dica da coleta só vem depois do último.
    /// Só roda com BENTO_TUT_LOG=arquivo (sem ela, passa em branco).
    /// </summary>
    public class Missoes129TutorialVozPlayTests
    {
        private const string Story = "nave-do-bipe";

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Missoes129_tutorial_fala_cada_controle()
        {
            var file = Environment.GetEnvironmentVariable("BENTO_TUT_LOG");
            if (string.IsNullOrEmpty(file)) yield break;
            LogAssert.ignoreFailingMessages = true;
            var log = new StringBuilder();
            var store = new MemorySaveStore();
            Difficulty.Save(store, 0, DifficultyLevel.Normal);
            var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter("floresta-1");
            app.Story.Advance(999f);
            var voice = (BipeVoice)typeof(GameApp).GetField("_voice", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app);
            var coach = app.Coach;
            var advance = typeof(TutorialCoach).GetMethod("Advance", BindingFlags.NonPublic | BindingFlags.Instance);
            var t0 = Time.time;
            while (!coach.Running && Time.time < t0 + 150f) yield return null;
            log.AppendLine("tutorial comecou: " + coach.Running + " em " + (Time.time - t0).ToString("0.0") + " s");
            for (var step = 0; step < 5 && coach.Running; step++)
            {
                yield return new WaitForSeconds(0.3f);
                var started = Time.time;
                while (!voice.LastLine.StartsWith("tut_") && Time.time < started + 3f) yield return null;
                log.AppendLine("passo " + step + " (indice " + coach.StepIndex + "): fala=" + voice.LastLine + ", falando=" + voice.Busy);
                while (voice.Busy && Time.time < started + 8f) yield return null;
                advance.Invoke(coach, null);
            }
            yield return new WaitForSeconds(0.5f);
            var wait = Time.time + 6f;
            while (voice.LastLine != "nuts" && Time.time < wait) yield return null;
            log.AppendLine("tutorial acabou: " + coach.Finished + "; depois do tutorial a fala foi: " + voice.LastLine);
            File.WriteAllText(file, log.ToString());
            UnityEngine.Object.Destroy(app.gameObject);
            yield return null;
        }
    }
}
