using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Contas do modo óculos: segurar para sair, altura do olho suavizada e quanto a vinheta fecha.</summary>
    public class OculosLogicTests
    {
        [Test]
        public void OculosHoldTwoSecondsExitsOnce()
        {
            var held = 0f;
            var fired = 0;
            for (var i = 0; i < 300; i++) if (CameraDirector.HoldToExit(true, 0.01f, ref held)) fired++;
            Assert.AreEqual(1, fired);
        }

        [Test]
        public void OculosShortTapDoesNotExit()
        {
            var held = 0f;
            for (var i = 0; i < 20; i++) Assert.IsFalse(CameraDirector.HoldToExit(true, 0.05f, ref held));
            Assert.IsFalse(CameraDirector.HoldToExit(false, 0.05f, ref held));
            Assert.AreEqual(0f, held);
            for (var i = 0; i < 20; i++) Assert.IsFalse(CameraDirector.HoldToExit(true, 0.05f, ref held));
        }

        [Test]
        public void OculosEyeHeightCushionsLanding()
        {
            // Caiu 0,6 m de uma vez: o olho não acompanha no mesmo quadro, mas chega em uns 0,1 s.
            var y = FirstPersonCamera.SmoothEye(0.6f, 0f, 1f / 60f);
            Assert.Greater(y, 0f);
            Assert.LessOrEqual(y, 0.25f + 1e-4f);
            for (var i = 0; i < 12; i++) y = FirstPersonCamera.SmoothEye(y, 0f, 1f / 60f);
            Assert.Less(y, 0.05f);
        }

        [Test]
        public void OculosVignetteTargetFollowsSpeedAndTurn()
        {
            Assert.AreEqual(0f, ComfortVignette.TargetClosure(0f, 0f));
            Assert.AreEqual(0.5f, ComfortVignette.TargetClosure(2f, 0f), 1e-4f);
            Assert.AreEqual(1f, ComfortVignette.TargetClosure(8f, 0f));
            Assert.AreEqual(1f, ComfortVignette.TargetClosure(0f, -1800f));
        }
    }
}
