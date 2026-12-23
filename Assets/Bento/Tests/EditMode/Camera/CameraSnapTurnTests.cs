using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Giro em degraus da câmera de primeira pessoa (lógica pura).</summary>
    public class CameraSnapTurnTests
    {
        [Test]
        public void TurnsOnceUntilStickReturns()
        {
            var ready = true;
            Assert.AreEqual(30f, FirstPersonCamera.StepTurn(90f, ref ready));
            Assert.AreEqual(0f, FirstPersonCamera.StepTurn(90f, ref ready));
            Assert.AreEqual(0f, FirstPersonCamera.StepTurn(30f, ref ready));
            Assert.AreEqual(0f, FirstPersonCamera.StepTurn(0f, ref ready));
            Assert.AreEqual(-30f, FirstPersonCamera.StepTurn(-90f, ref ready));
        }
    }
}
