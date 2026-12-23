using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    public class AmbienceTests
    {
        private static readonly string[] Themes = { "forest", "cave", "lake", "mountain", "night" };

        [Test]
        public void EachThemeIsEightSecondsWithQuietEdgesAndPeak()
        {
            foreach (var t in Themes)
            {
                var d = Ambience.Build(t);
                Assert.AreEqual(8 * Synth.SampleRate, d.Length, t);
                Assert.Less(System.Math.Abs(d[0]), 0.01f, t);
                Assert.Less(System.Math.Abs(d[d.Length - 1]), 0.01f, t);
                float peak = 0f;
                foreach (var x in d) peak = System.Math.Max(peak, System.Math.Abs(x));
                Assert.AreEqual(0.25f, peak, 0.01f, t);
            }
        }

        [Test]
        public void ThemesDifferAndUnknownIsForest()
        {
            for (int a = 0; a < Themes.Length; a++)
                for (int b = a + 1; b < Themes.Length; b++)
                    Assert.AreNotEqual(Ambience.Build(Themes[a]), Ambience.Build(Themes[b]), Themes[a] + " x " + Themes[b]);
            Assert.AreEqual(Ambience.Build("forest"), Ambience.Build("playground"));
        }
    }
}
