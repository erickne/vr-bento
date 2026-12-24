using System.Collections;
using System.Threading;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// A entrada não pode perder o começo: o primeiro quadro desenhado no aparelho trava (monta o jogo,
    /// compila shaders) e o quadro seguinte chega com um Time.unscaledDeltaTime de segundos.
    /// Aqui a trava é simulada dormindo no meio de um quadro.
    /// </summary>
    public class AberturaPlayTests
    {
        private const int HitchMs = 2000;   // maior que a entrada inteira do título (1,7 s)
        private GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("AberturaTestRoot");

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        [UnityTest]
        public IEnumerator TitleIntroSurvivesFirstFrameHitch()
        {
            var stage = TitleStage.Create(_root.transform, new[] { Color.red, Color.green, Color.blue });
            stage.PlayIntro();
            yield return null;
            Thread.Sleep(HitchMs);
            yield return null;
            yield return null;
            Assert.IsTrue(stage.Intro, "um quadro travado de 2 s não pode pular a entrada do título");
        }

        [UnityTest]
        public IEnumerator StoryIntroSurvivesFirstFrameHitch()
        {
            var card = StoryCard.Create(_root.transform);
            card.PlayIntro(() => { });
            yield return null;
            Thread.Sleep(HitchMs);
            yield return null;
            yield return null;
            Assert.IsTrue(card.Playing);
            Assert.Less(card.Elapsed, 0.3f, "a nave tem de começar a cair do começo, não 2 s adiante");
        }

        [UnityTest]
        public IEnumerator TitleFadesInAfterFirstFrame()
        {
            var game = TestKit.Game(out var player, out _);
            var screen = TitleScreen.Create(game, new MemorySaveStore(), _root.transform);
            var fade = screen.transform.Find("Fade");
            Assert.IsNotNull(fade, "véu de entrada");
            Assert.IsTrue(fade.gameObject.activeSelf, "o primeiro quadro fica parado embaixo do véu");
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(fade.gameObject.activeSelf, "o véu some logo");
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
        }
    }
}
