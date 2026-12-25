using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Identidade única (cartão 109): o MenuKit usa as cores do Estilo e o evento do chefão carrega a vida.</summary>
    public class Hud109IdentidadeTests
    {
        [Test]
        public void Hud109_menukit_usa_paleta_do_estilo()
        {
            Assert.AreEqual(Estilo.Accent, MenuKit.Yellow);
            Assert.AreEqual(Estilo.Good, MenuKit.Green);
            Assert.AreEqual(Estilo.Primary, MenuKit.Blue);
            Assert.AreEqual(Estilo.Bad, MenuKit.Red);
            Assert.AreEqual(Estilo.Ink, MenuKit.Ink);
        }

        [Test]
        public void Hud109_evento_do_chefe_guarda_vida()
        {
            var e = new BossHealthChanged { Id = "pantano", Current = 3, Max = 6, Visible = true };
            Assert.AreEqual(0.5f, (float)e.Current / e.Max);
            Assert.IsTrue(e.Visible);
        }
    }
}
