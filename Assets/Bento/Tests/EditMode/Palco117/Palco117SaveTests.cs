using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Cartão 117: a jornada nova esquece as cenas vistas; o diagnóstico fica desligado sem o marcador.</summary>
    public class Palco117SaveTests
    {
        [Test]
        public void JourneyRestartForgetsSeenScenes()
        {
            var profile = new SaveData { story = JourneyRestart.Story, level = "x", journey = 0, seen = new[] { "cena-vale", "cena-cervo-olha" } };
            Assert.IsTrue(JourneyRestart.Run(profile, "floresta-1"));
            CollectionAssert.IsEmpty(profile.seen, "as cenas da ordem antiga tocam de novo na jornada nova");
        }

        [Test]
        public void DebugCaptureIsOffWithoutFlag()
        {
            System.Environment.SetEnvironmentVariable(DebugCapture.EnvName, null);
            DebugCapture.Reset();
            // O marcador nunca existe na pasta de dados do editor dos testes.
            Assert.IsFalse(DebugCapture.On);
            Assert.AreEqual("", DebugCapture.BootShot("nada"));
            DebugCapture.Reset();
        }
    }
}
