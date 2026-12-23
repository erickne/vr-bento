using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Testes da matemática do direcional de toque.</summary>
    public class InputTouchMathTests
    {
        [Test]
        public void CenterIsZero() =>
            Assert.AreEqual(Vector2.zero, TouchStickMath.Move(new Vector2(100, 100), new Vector2(100, 100), 50f));

        [Test]
        public void AtRadiusIsOne()
        {
            var move = TouchStickMath.Move(Vector2.zero, new Vector2(0, 50), 50f);
            Assert.AreEqual(1f, move.magnitude, 0.0001f);
            Assert.AreEqual(1f, move.y, 0.0001f);
        }

        [Test]
        public void NeverAboveOne()
        {
            var move = TouchStickMath.Move(Vector2.zero, new Vector2(400, 300), 50f);
            Assert.LessOrEqual(move.magnitude, 1.0001f);
            Assert.AreEqual(1f, move.magnitude, 0.0001f);
        }

        [Test]
        public void HalfwayIsHalf() =>
            Assert.AreEqual(0.5f, TouchStickMath.Move(Vector2.zero, new Vector2(25, 0), 50f).x, 0.0001f);
    }
}
