using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Pegadas (cartão 110): chão por tema, tetos por qualidade e anel de marcas que somem.</summary>
    public class Pegadas110EditTests
    {
        [TestCase("desert", Ground.Sand)]
        [TestCase("ice", Ground.Snow)]
        [TestCase("swamp", Ground.Mud)]
        [TestCase("volcano", Ground.Ash)]
        [TestCase("forest", Ground.Grass)]
        [TestCase("cave", Ground.Hard)]
        public void ThemeGround(string theme, Ground expected) => Assert.AreEqual(expected, FootGround.ForTheme(theme));

        [Test]
        public void HardAndWaterNeverPrint()
        {
            Assert.IsFalse(FootGround.Prints(Ground.Hard, true));
            Assert.IsFalse(FootGround.Prints(Ground.Water, true));
            Assert.IsFalse(FootGround.Prints(Ground.Sand, false), "plataforma não marca");
            Assert.IsTrue(FootGround.Prints(Ground.Sand, true));
        }

        [Test]
        public void CapsScaleWithQuality()
        {
            Assert.AreEqual(0, Footprints.CapFor(0));
            Assert.Less(Footprints.CapFor(1), Footprints.CapFor(2));
            Assert.AreEqual(96, Footprints.CapFor(3));
        }

        [Test]
        public void RingOverwritesOldestAndFades()
        {
            var root = new GameObject("t");
            try
            {
                var p = new Footprints(root.transform);
                for (var i = 0; i < 80; i++) p.Add(Vector3.zero, Vector3.up, 0f, 0.4f, 0.4f, Color.gray, 0.7f, 8f, false, 0f);
                p.Tick(0.1f);
                Assert.LessOrEqual(p.Alive, Footprints.Capacity);
                p.Tick(20f);
                Assert.AreEqual(0, p.Alive);
                p.Add(Vector3.zero, Vector3.up, 0f, 0.4f, 0.4f, Color.gray, 0.7f, 8f, false, 20f);
                p.Clear();
                Assert.AreEqual(0, p.Alive);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
