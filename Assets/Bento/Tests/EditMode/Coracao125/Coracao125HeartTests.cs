using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>O coração único do jogo (cartão 125): cheio e vazio, simétrico, de borda lisa e com o mesmo contorno.</summary>
    public class Coracao125HeartTests
    {
        private static Color32[] Pixels(string name) => Icons.Get(name).texture.GetPixels32();

        [Test]
        public void FullAndEmptyHeartsExistAndDiffer()
        {
            Assert.IsTrue(Icons.Has("heart"));
            Assert.IsTrue(Icons.Has("heart-empty"));
            Assert.AreNotSame(Icons.Get("heart"), Icons.Get("heart-empty"));
        }

        [Test]
        public void HeartIsLeftRightSymmetric()
        {
            foreach (var name in new[] { "heart", "heart-empty" })
            {
                var px = Pixels(name);
                var n = Icons.Get(name).texture.width;
                var worst = 0;
                for (var y = 0; y < n; y++)
                for (var x = 0; x < n / 2; x++)
                    worst = Mathf.Max(worst, Mathf.Abs(px[y * n + x].a - px[y * n + (n - 1 - x)].a));
                Assert.LessOrEqual(worst, 6, name);
            }
        }

        [Test]
        public void HeartEdgeIsAntiAliased()
        {
            // Muitos pixels de alfa parcial na borda (supersample), não degraus de 0 ou 255.
            var partial = Pixels("heart").Count(p => p.a > 20 && p.a < 235);
            Assert.GreaterOrEqual(partial, 250);
        }

        [Test]
        public void EmptyHeartKeepsTheOutlineButHasAClearTranslucentFill()
        {
            var full = Pixels("heart");
            var empty = Pixels("heart-empty");
            var n = Icons.Get("heart").texture.width;
            var mid = (n / 2) + (n / 2 + 8) * n;                       // dentro do coração, acima do centro
            Assert.Greater(full[mid].a, 240);
            Assert.Less(empty[mid].a, 200, "miolo translúcido");
            Assert.Greater(empty[mid].a, 60, "miolo ainda se vê");
            // O mesmo contorno por fora: os dois têm a mesma silhueta (alfa quase igual na borda de fora).
            var diff = 0;
            for (var i = 0; i < full.Length; i++) if (full[i].a == 0 != (empty[i].a == 0)) diff++;
            Assert.LessOrEqual(diff, 40);
        }

        [Test]
        public void HeartKeepsADarkOutline()
        {
            foreach (var name in new[] { "heart", "heart-empty" })
                Assert.GreaterOrEqual(Pixels(name).Count(p => p.a > 200 && p.r < 90 && p.g < 70), 250, name);
        }

        [Test]
        public void HeartStaysInsideTheTexture()
        {
            foreach (var name in new[] { "heart", "heart-empty" })
            {
                var px = Pixels(name);
                var n = Icons.Get(name).texture.width;
                for (var i = 0; i < n; i++)
                {
                    Assert.Less(px[i].a, 30, name);
                    Assert.Less(px[(n - 1) * n + i].a, 30, name);
                    Assert.Less(px[i * n].a, 30, name);
                    Assert.Less(px[i * n + n - 1].a, 30, name);
                }
            }
        }
    }
}
