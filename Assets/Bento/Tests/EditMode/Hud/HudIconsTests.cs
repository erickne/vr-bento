using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Todo ícone existe, tem o tamanho certo e não é nem vazio nem totalmente cheio.</summary>
    public class HudIconsTests
    {
        [Test]
        public void EveryIconIs128WithOpaqueAndTransparentPixels()
        {
            var names = Icons.Names.ToList();
            Assert.GreaterOrEqual(names.Count, 16);
            foreach (var name in names)
            {
                var sprite = Icons.Get(name);
                Assert.AreEqual(128, sprite.texture.width, name);
                Assert.AreEqual(128, sprite.texture.height, name);
                var pixels = sprite.texture.GetPixels32();
                Assert.GreaterOrEqual(pixels.Count(p => p.a >= 128), 500, name + " opaque");
                Assert.GreaterOrEqual(pixels.Count(p => p.a == 0), 500, name + " transparent");
            }
        }

        [Test]
        public void UnknownNameFallsBackToCircle()
        {
            Assert.AreSame(Icons.Get("circle"), Icons.Get("nao-existe"));
            Assert.AreSame(Icons.Get("circle"), Icons.Get(null));
        }

        [Test]
        public void SameNameIsCached()
        {
            Assert.AreSame(Icons.Get("nut"), Icons.Get("nut"));
        }
    }
}
