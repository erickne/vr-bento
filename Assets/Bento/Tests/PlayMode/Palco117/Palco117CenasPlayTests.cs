using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 117: as cenas tocam inteiras. Um quadro travado não adianta o relógio da cena, a cena que a fase interrompeu
    /// não conta como vista, a historinha não pula por Submit de joystick e o palco do título desenha direto na tela.
    /// </summary>
    public class Palco117CenasPlayTests
    {
        private const int HitchMs = 2000;
        private GameContext _game;
        private FakePlayer _player;
        private GameObject _root;
        private readonly HashSet<string> _seen = new HashSet<string>();

        private static CutsceneBook Book(float seconds) => new CutsceneBook
        {
            story = "teste",
            scenes = new[]
            {
                new CutsceneDef
                {
                    id = "s1", level = "t", trigger = Cutscene.MissionEnd, mission = "m", seconds = seconds,
                    shots = new[] { new CutsceneShot { type = Cutscene.ShotHero, target = "hero", seconds = 1f } },
                }
            }
        };

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _, Vector3.zero);
            _root = new GameObject("Palco117Root");
            _seen.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            if (_game.LevelRoot != null) Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
        }

        private CutsceneDirector Director(float seconds)
        {
            var d = CutsceneDirector.Create(_game, _root.transform);
            d.TextLoader = _ => null;
            d.ClipLoader = _ => null;
            d.IsSeen = id => _seen.Contains(id);
            d.MarkSeen = id => _seen.Add(id);
            d.UseBook(Book(seconds), "teste");
            d.UseLevel("t", null);
            return d;
        }

        private static IEnumerator UntilPlaying(CutsceneDirector d)
        {
            for (var i = 0; !d.Playing && i < 600; i++) yield return null;
            Assert.IsTrue(d.Playing, "a cena não começou");
        }

        [UnityTest]
        public IEnumerator Palco117_HitchDoesNotEatTheScene()
        {
            var d = Director(4f);
            Assert.IsTrue(d.Play("s1"));
            yield return UntilPlaying(d);
            Thread.Sleep(HitchMs);
            yield return null;
            yield return null;
            Assert.LessOrEqual(d.Elapsed, IntroClock.MaxStepSeconds * 2f + 0.001f, "2 s travados não podem virar 2 s de cena");
        }

        [UnityTest]
        public IEnumerator Palco117_InterruptedSceneIsNotSeen()
        {
            var d = Director(4f);
            Assert.IsTrue(d.Play("s1"));
            yield return UntilPlaying(d);
            yield return new WaitForSeconds(0.5f);
            d.Clear();
            Assert.IsFalse(d.Playing);
            CollectionAssert.DoesNotContain(_seen, "s1", "a fase saiu no meio: a cena toca de novo depois");
        }

        [UnityTest]
        public IEnumerator Palco117_FinishedSceneIsSeen()
        {
            var d = Director(3f);
            d.ClockSpeed = 6f;
            Assert.IsTrue(d.Play("s1"));
            yield return UntilPlaying(d);
            for (var i = 0; d.Busy && i < 900; i++) yield return null;
            Assert.IsFalse(d.Busy);
            CollectionAssert.Contains(_seen, "s1");
        }

        [UnityTest]
        public IEnumerator Palco117_StoryCardIgnoresSubmit()
        {
            var card = StoryCard.Create(_root.transform);
            yield return null;
            Assert.AreEqual(0, card.GetComponentsInChildren<Button>(true).Length, "nenhum botão que o Submit do joystick aperte");
            Assert.Greater(card.GetComponentsInChildren<EventTrigger>(true).Length, 0, "o toque novo pula");
            Object.Destroy(card.gameObject);
        }

        [UnityTest]
        public IEnumerator Palco117_TitleStageDrawsToScreen()
        {
            var stage = TitleStage.Create(_root.transform, new[] { Color.red, Color.green, Color.blue });
            yield return null;
            Assert.IsNull(stage.Camera.targetTexture, "sem textura no meio");
            Assert.Greater(stage.Camera.depth, 0f, "desenha depois da câmera do jogo");
            Assert.AreEqual((float)Screen.width / Screen.height, stage.Camera.aspect, 0.01f, "o aspecto segue a tela");
            var v = stage.PedestalViewport(1);
            Assert.That(v.x, Is.InRange(0f, 1f));
            Assert.That(v.y, Is.InRange(0f, 1f));
        }
    }
}
