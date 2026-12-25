using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>O estilo único da interface: tamanhos de toque, desenhos em cache e glifos de bioma.</summary>
    public class Hud109EstiloTests
    {
        private static readonly string[] Themes =
            { "candy", "cave", "clouds", "desert", "forest", "ice", "lake", "mars", "moon", "mountain", "night", "oculta", "playground", "swamp", "volcano" };

        [Test]
        public void TouchTargetsAreBigEnoughAtReference()
        {
            Assert.GreaterOrEqual(Estilo.TouchMin, 88f);
            Assert.GreaterOrEqual(Estilo.TouchBig, Estilo.TouchMin);
        }

        [Test]
        public void SpritesAreCachedPerColor()
        {
            Assert.AreSame(Estilo.SpritePanel(Estilo.Surface), Estilo.SpritePanel(Estilo.Surface));
            Assert.AreNotSame(Estilo.SpritePanel(Estilo.Surface), Estilo.SpritePanel(Estilo.Good));
            Assert.Greater(Estilo.SpritePanel(Estilo.Surface).border.x, 0f);
            Assert.AreEqual(Vector4.zero, Estilo.SpriteDisc(Estilo.Primary).border);
        }

        [Test]
        public void EveryThemeHasABiomeGlyph()
        {
            foreach (var theme in Themes)
            {
                Assert.IsNotNull(Estilo.Glyph(Estilo.BiomeGlyph(theme)), theme);
                Assert.AreNotEqual(Color.clear, Estilo.BiomeColor(theme), theme);
            }
        }

        [Test]
        public void OwnGlyphsDrawAndGameIconsFallThrough()
        {
            foreach (var name in new[] { "sound", "sound-off", "music", "music-off", "restart", "lock", "pad", "map", "swipe", "tick" })
                Assert.IsTrue(Estilo.HasGlyph(name), name);
            Assert.IsFalse(Estilo.HasGlyph("nut"));
            Assert.IsNotNull(Estilo.Glyph("nut"));
        }

        [Test]
        public void LevelNumberComesFromTheIdSuffix()
        {
            Assert.AreEqual(3, LevelBrief.ParseNumber("floresta-3"));
            Assert.AreEqual(0, LevelBrief.ParseNumber("nave"));
            Assert.AreEqual(0, LevelBrief.ParseNumber(null));
        }
    }
}
