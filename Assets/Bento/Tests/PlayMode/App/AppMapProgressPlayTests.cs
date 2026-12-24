using System.Collections;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// O mapa nunca puxa a criança de volta para o começo: fase pulada lá atrás e visita à nave não mexem
    /// na fase em que ela está (aconteceu no tablet em 24/12/2026).
    /// </summary>
    public class AppMapProgressPlayTests
    {
        private const string Story = "nave-do-bipe";

        private static SaveData Profile(string level, int doneUpTo, params int[] skipped)
        {
            var levels = LevelLoader.Levels(Story);
            var done = new System.Collections.Generic.List<string>();
            for (var i = 0; i <= doneUpTo; i++)
                if (System.Array.IndexOf(skipped, i) < 0) done.Add(levels[i]);
            return new SaveData { story = Story, level = level, completedLevels = done.ToArray() };
        }

        private static GameApp Start(SaveData profile, out MemorySaveStore store)
        {
            store = new MemorySaveStore();
            store.Save(0, profile);
            return GameApp.Create(store);
        }

        [UnityTest]
        public IEnumerator SaveSemFaseValidaAbreDepoisDaMaisAvancada()
        {
            var levels = LevelLoader.Levels(Story);
            // Fases 3 a 6 puladas, terminou até a 22, e o save aponta para a nave (como ficou no tablet).
            var app = Start(Profile(GameApp.HubLevel, 21, 2, 3, 4, 5), out _);
            yield return null;
            app.Play(0, ViewMode.Screen);
            yield return null;
            Assert.IsTrue(app.Map.Visible);
            Assert.AreEqual(22 / app.LevelsPerPage, app.Map.Page, "o mapa deveria abrir no mundo da fase 23");
            CollectionAssert.Contains(app.Map.Open, levels[22]);
            Object.Destroy(app.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SairDaNaveVoltaParaAFaseEmQueEstava()
        {
            var levels = LevelLoader.Levels(Story);
            var app = Start(Profile(levels[22], 21, 2, 3, 4, 5), out var store);
            yield return null;
            app.Play(0, ViewMode.Screen);
            yield return null;
            app.Map.HubButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(GameApp.HubLevel, app.CurrentLevel);
            app.Game.Events.Publish(new LevelCompleted { Level = GameApp.HubLevel });
            yield return null;
            Assert.IsTrue(app.Map.Visible);
            Assert.AreEqual(22 / app.LevelsPerPage, app.Map.Page, "sair da nave mandou para outro mundo");
            Assert.AreEqual(levels[22], store.Load(0).level, "a visita à nave trocou a fase gravada");
            Object.Destroy(app.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FasePuladaNoComecoNaoTrancaOsMundosSeguintes()
        {
            var levels = LevelLoader.Levels(Story);
            var app = Start(Profile(levels[2], 21, 2, 3, 4, 5), out _);
            yield return null;
            app.Play(0, ViewMode.Screen);
            yield return null;
            Assert.AreEqual(0, app.Map.Page);
            Assert.IsTrue(app.Map.NextButton.gameObject.activeSelf, "o mundo seguinte deveria estar aberto");
            Object.Destroy(app.gameObject);
            yield return null;
        }
    }
}
