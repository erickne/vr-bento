using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Abertura e final da historinha: início, fim, pulo e troca de cena.</summary>
    public class StoryCardPlayTests
    {
        private sealed class Recorder : IAudio
        {
            public readonly List<string> Cues = new List<string>();
            public void Play(string cue, Vector3? at = null, float volume = 1f) => Cues.Add(cue);
        }

        private GameObject _root;
        private StoryCard _card;
        private Recorder _audio;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("StoryCardTestRoot");
            _audio = new Recorder();
            _card = StoryCard.Create(_root.transform, _audio);
        }

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        [UnityTest]
        public IEnumerator StartsIdleAndHidden()
        {
            yield return null;
            Assert.IsFalse(_card.Playing);
            Assert.IsFalse(_card.Visible);
            Assert.AreEqual("", _card.Scene);
        }

        [UnityTest]
        public IEnumerator IntroEndsAndCallsDoneOnce()
        {
            var done = 0;
            _card.PlayIntro(() => done++);
            Assert.IsTrue(_card.Playing);
            Assert.AreEqual("intro", _card.Scene);
            yield return null;
            _card.Advance(12f);
            yield return null;
            Assert.AreEqual(1, done);
            Assert.IsFalse(_card.Playing);
            Assert.IsFalse(_card.Visible);
            CollectionAssert.Contains(_audio.Cues, Cue.Spring);
        }

        [UnityTest]
        public IEnumerator EndingEndsAndCallsDoneOnce()
        {
            var done = 0;
            _card.PlayEnding(() => done++);
            Assert.AreEqual("ending", _card.Scene);
            yield return null;
            _card.Advance(12f);
            yield return null;
            Assert.AreEqual(1, done);
            Assert.IsFalse(_card.Playing);
            CollectionAssert.Contains(_audio.Cues, Cue.LevelDone);
        }

        [UnityTest]
        public IEnumerator SkipOnlyWorksAfterOneSecond()
        {
            var done = 0;
            _card.PlayIntro(() => done++);
            _card.Skip();
            Assert.AreEqual(0, done);
            Assert.IsTrue(_card.Playing);
            _card.Advance(1.1f);
            _card.Skip();
            Assert.AreEqual(1, done);
            Assert.IsFalse(_card.Playing);
            _card.Skip();
            yield return null;
            Assert.AreEqual(1, done);
        }

        [UnityTest]
        public IEnumerator NewSceneEndsTheOldOneOnce()
        {
            var first = 0;
            var second = 0;
            _card.PlayIntro(() => first++);
            yield return null;
            _card.PlayEnding(() => second++);
            Assert.AreEqual(1, first);
            Assert.AreEqual(0, second);
            Assert.AreEqual("ending", _card.Scene);
            Assert.IsTrue(_card.Playing);
            _card.Advance(12f);
            Assert.AreEqual(1, first);
            Assert.AreEqual(1, second);
        }

        [UnityTest]
        public IEnumerator IntroShowsFourGears()
        {
            _card.PlayIntro(() => { });
            yield return null;
            _card.Advance(6f);
            var gears = 0;
            foreach (var t in _root.GetComponentsInChildren<Transform>(false))
                if (t.name.StartsWith("Gear")) gears++;
            Assert.GreaterOrEqual(gears, 4);
        }
    }
}
