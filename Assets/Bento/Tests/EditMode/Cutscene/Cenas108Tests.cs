using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 108: enquadramento por formato de tela, luz de cinema e o vocabulário novo das cenas (gestos, balões, clima).</summary>
    public class Cenas108Tests
    {
        private static readonly string[] Stories = { "nave-do-bipe", "espaco" };
        private static readonly string[] Gestures = { "hop", "jump", "cower", "dizzy", "laugh", "point", "cheer" };
        private const float Fov = 60f;

        private static CutsceneBook Book(string story) =>
            CutsceneBook.FromJson(Resources.Load<TextAsset>(Cutscene.Path(story)).text);

        private static float DistanceAt(float aspect, float width)
        {
            var pose = new Pose(new Vector3(0f, 1.5f, -6f), Quaternion.identity);
            var framed = CutsceneCamera.Frame(pose, Cutscene.ShotLook, new Vector3(0f, 1f, 0f), 1.2f, Fov, 0f, aspect, width);
            return Vector3.Distance(framed.position, new Vector3(0f, 1f, 0f));
        }

        [Test]
        public void WideSubjectBacksOffOnSquarerScreens()
        {
            Assert.Greater(DistanceAt(4f / 3f, 6f), DistanceAt(16f / 9f, 6f) + 0.2f);
        }

        [Test]
        public void WideSubjectNeverPassesTheScreenWidthAt43()
        {
            var width = 6f;
            var dist = DistanceAt(4f / 3f, width);
            var half = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            Assert.LessOrEqual(width / (2f * dist * half * (4f / 3f)), 0.72f);
        }

        [Test]
        public void SmallSubjectKeepsTheOldDistanceInUltrawide()
        {
            Assert.AreEqual(DistanceAt(0f, 0f), DistanceAt(21f / 9f, 0.5f), 0.01f);
        }

        [Test]
        public void HeroShotBacksOffOnlyBelowSixteenNine()
        {
            var pose = new Pose(new Vector3(0f, 1.5f, 4f), Quaternion.identity);
            var focus = Vector3.zero;
            Assert.AreEqual(pose.position, CutsceneCamera.Widen(pose, focus, 16f / 9f).position);
            Assert.AreEqual(pose.position, CutsceneCamera.Widen(pose, focus, 21f / 9f).position);
            Assert.Greater(CutsceneCamera.Widen(pose, focus, 4f / 3f).position.magnitude, pose.position.magnitude * 1.1f);
        }

        [Test]
        public void CinemaBarsAreThinnerThanAFifthOfTheScreen()
        {
            Assert.Less(CutsceneFrame.BarFraction * 2f, 0.15f);
        }

        [Test]
        public void LightsGetWeakerWithTheGraphicTierAndVanishInTheOldLook()
        {
            CutsceneLights.Intensity(Grafico.Level.Off, out var offKey, out var offRim);
            CutsceneLights.Intensity(Grafico.Level.Leve, out var lowKey, out _);
            CutsceneLights.Intensity(Grafico.Level.Completo, out var topKey, out var topRim);
            Assert.AreEqual(0f, offKey + offRim);
            Assert.Greater(lowKey, 0f);
            Assert.Greater(topKey, lowKey);
            Assert.Greater(topRim, 0f);
            Assert.IsNull(CutsceneLights.Create(null, Grafico.Level.Off));
        }

        [Test]
        public void EmotesUseIconsThatExistAndGesturesUseTheKnownNames([ValueSource(nameof(Stories))] string story)
        {
            foreach (var s in Book(story).scenes)
                foreach (var a in s.actions)
                {
                    if (a.act == Cutscene.ActEmote) Assert.IsTrue(Icons.Has(a.prop), $"{s.id}: ícone {a.prop}");
                    if (a.act == Cutscene.ActGesture) CollectionAssert.Contains(Gestures, a.prop, s.id);
                    if (a.act == Cutscene.ActEmote || a.act == Cutscene.ActGesture) Assert.Less(a.at, s.seconds, $"{s.id}: ação depois do fim");
                }
        }

        [Test]
        public void EveryScenePerformsSomething([ValueSource(nameof(Stories))] string story)
        {
            foreach (var s in Book(story).scenes)
            {
                var acts = s.actions.Count(a => a.act == Cutscene.ActEmote || a.act == Cutscene.ActGesture || a.act == Cutscene.ActWave);
                Assert.Greater(acts, 0, $"{s.id}: ninguém age");
            }
        }

        [Test]
        public void MoodWindowsAreInsideTheScene([ValueSource(nameof(Stories))] string story)
        {
            foreach (var s in Book(story).scenes)
            {
                if (string.IsNullOrEmpty(s.mood)) continue;
                Assert.AreEqual("tense", s.mood, s.id);
                Assert.GreaterOrEqual(s.moodAt, 0f, s.id);
                Assert.Less(s.moodAt, s.seconds, s.id);
                if (s.moodEnd > 0f) Assert.Greater(s.moodEnd, s.moodAt, s.id);
            }
        }

        [Test]
        public void ActionsNeverStartLaterThanTheSceneEnds([ValueSource(nameof(Stories))] string story)
        {
            foreach (var s in Book(story).scenes)
            {
                var late = s.actions.Where(a => a.at >= s.seconds).Select(a => a.act + "@" + a.at).ToList();
                Assert.IsEmpty(late, s.id);
            }
        }

        [Test]
        public void GroupShotsOnlyNameActorsTheSceneSpawns([ValueSource(nameof(Stories))] string story)
        {
            foreach (var s in Book(story).scenes)
            {
                var spawned = s.actions.Where(a => a.act == Cutscene.ActSpawn && !string.IsNullOrEmpty(a.name)).Select(a => "prop:" + a.name).ToList();
                foreach (var shot in s.shots)
                    foreach (var member in shot.also)
                        Assert.Contains(member, spawned, s.id + " usa " + member + " no grupo da tomada sem criar o ator");
            }
        }

        [Test]
        public void RabbitsSceneFramesAllThreeRabbits()
        {
            var scene = Book("nave-do-bipe").scenes.First(s => s.id == "cena-coelhinho");
            Assert.That(scene.shots[0].also, Is.EquivalentTo(new[] { "prop:h1", "prop:h2", "prop:h3", "prop:b1", "prop:b2", "prop:b3" }));
            Assert.That(scene.shots[1].also, Is.EquivalentTo(scene.shots[0].also));
        }
    }
}
