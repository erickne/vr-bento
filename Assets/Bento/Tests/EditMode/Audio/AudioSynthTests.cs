using System.Linq;
using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    public class AudioSynthTests
    {
        [Test]
        public void ToneHasExpectedLengthRangeAndSoftEdges()
        {
            var t = Synth.Tone(440f, 0.5f, 1f);
            Assert.AreEqual(22050, t.Length);
            Assert.IsTrue(t.All(v => v >= -1f && v <= 1f));
            Assert.Less(System.Math.Abs(t[0]), 0.05f);
            Assert.Less(System.Math.Abs(t[t.Length - 1]), 0.05f);
        }

        [Test]
        public void MixNeverExceedsOne()
        {
            var m = Synth.Mix(Synth.Tone(440f, 0.3f, 1f), Synth.Tone(440f, 0.3f, 1f), Synth.Noise(0.3f, 1f, 1f));
            Assert.IsTrue(m.All(v => System.Math.Abs(v) <= 1f));
        }

        [Test]
        public void EveryCueHasAShortClip()
        {
            var names = CueLibrary.Names.ToList();
            Assert.GreaterOrEqual(names.Count, 18);
            foreach (var n in names)
            {
                var clip = CueLibrary.Get(n);
                Assert.IsNotNull(clip, n);
                Assert.Greater(clip.samples, 500, n);
                Assert.Less(clip.length, 3f, n);
            }
        }

        [Test]
        public void CalmMusicLoopsWithoutClick()
        {
            var clip = Music.Calm();
            Assert.GreaterOrEqual(clip.length, 30f);
            Assert.LessOrEqual(clip.length, 50f);
            var d = new float[clip.samples];
            clip.GetData(d, 0);
            Assert.Less(System.Math.Abs(d[0] - d[d.Length - 1]), 0.05f);
        }
    }
}
