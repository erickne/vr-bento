using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Relógio da entrada: espera a tela aparecer, pula os quadros pesados e corta quadro travado.</summary>
    public class AberturaClockTests
    {
        [Test]
        public void WarmupFramesDoNotCount()
        {
            var clock = new IntroClock();
            clock.Restart();
            for (var i = 0; i < IntroClock.WarmupFrames; i++) Assert.AreEqual(0f, clock.Tick(1f));
            Assert.IsTrue(clock.Started);
            Assert.AreEqual(0.02f, clock.Tick(0.02f), 1e-6f);
        }

        [Test]
        public void HitchIsClamped()
        {
            var clock = new IntroClock();
            for (var i = 0; i < IntroClock.WarmupFrames; i++) clock.Tick(0.016f);
            Assert.AreEqual(IntroClock.MaxStepSeconds, clock.Tick(3f), 1e-6f);
            Assert.AreEqual(IntroClock.MaxStepSeconds, clock.Time, 1e-6f);
        }

        [Test]
        public void WaitsForScreen()
        {
            var clock = new IntroClock();
            for (var i = 0; i < 10; i++) Assert.AreEqual(0f, clock.Tick(0.5f, false));
            Assert.IsFalse(clock.Started, "logo do Unity na frente: nem o aquecimento conta");
            clock.Tick(0.016f);
            clock.Tick(0.016f);
            Assert.Greater(clock.Tick(0.016f), 0f);
        }

        [Test]
        public void RestartGoesBackToZero()
        {
            var clock = new IntroClock();
            for (var i = 0; i < 5; i++) clock.Tick(0.03f);
            clock.Restart();
            Assert.AreEqual(0f, clock.Time);
            Assert.IsFalse(clock.Started);
        }
    }
}
