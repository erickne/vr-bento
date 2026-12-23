using System.Collections;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    public class AmbiencePlayTests
    {
        [Test]
        public void ClipsAreEightSecondsCachedAndDifferent()
        {
            string[] themes = { "forest", "cave", "lake", "mountain", "night" };
            var seen = new System.Collections.Generic.List<AudioClip>();
            foreach (var t in themes)
            {
                var clip = Ambience.Clip(t);
                Assert.AreEqual(8f, clip.length, 0.001f, t);
                Assert.AreSame(clip, Ambience.Clip(t), t);
                Assert.IsFalse(seen.Contains(clip), t);
                seen.Add(clip);
                var data = new float[clip.samples];
                clip.GetData(data, 0);
                Assert.Less(Mathf.Abs(data[0]), 0.01f, t);
                Assert.Less(Mathf.Abs(data[data.Length - 1]), 0.01f, t);
            }
            Assert.AreSame(Ambience.Clip("forest"), Ambience.Clip("playground"));
        }

        [UnityTest]
        public IEnumerator SetAmbienceChangesCurrentAndStops()
        {
            var audio = SynthAudio.Create(new GameContext(), null);
            audio.SetAmbience("cave");
            yield return null;
            Assert.AreEqual("cave", audio.CurrentAmbience);
            audio.SetAmbience("lake");
            Assert.AreEqual("lake", audio.CurrentAmbience);
            audio.SetAmbience(null);
            Assert.IsNull(audio.CurrentAmbience);
            Object.Destroy(audio.gameObject);
        }

        [UnityTest]
        public IEnumerator DuckLowersAndRestoresWithoutTouchingMusicVolume()
        {
            var audio = SynthAudio.Create(new GameContext(), null);
            audio.MusicVolume = 0.4f;
            yield return null;
            Assert.AreEqual(1f, audio.DuckLevel, 0.001f);
            audio.Duck = true;
            float t = 0f;
            while (audio.DuckLevel > 0.351f && t < 0.5f) { yield return null; t += Time.unscaledDeltaTime; }
            Assert.AreEqual(0.35f, audio.DuckLevel, 0.01f);
            Assert.Less(t, 0.5f);
            Assert.AreEqual(0.4f, audio.MusicVolume, 0.0001f);
            audio.Duck = false;
            t = 0f;
            while (audio.DuckLevel < 0.999f && t < 1f) { yield return null; t += Time.unscaledDeltaTime; }
            Assert.AreEqual(1f, audio.DuckLevel, 0.01f);
            Assert.Less(t, 1f);
            Assert.AreEqual(0.4f, audio.MusicVolume, 0.0001f);
            Object.Destroy(audio.gameObject);
        }
    }
}
