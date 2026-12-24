using Bento.Mechanics;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Tabela de forte e fraco das armas e o teto da dancinha (cartão 71).</summary>
    public class ViloesTabelaTests
    {
        [Test]
        public void ViloesTabela_le_forte_fraco_e_normal_por_tipo()
        {
            Assert.AreEqual(ToyTargets.Strong, ToyTargets.Affinity(IceRayTool.Name, "magma"), "gelo apaga a lava");
            Assert.AreEqual(ToyTargets.Weak, ToyTargets.Affinity(IceRayTool.Name, "snowman"), "gelo quase não pega no gelo");
            Assert.AreEqual(ToyTargets.Strong, ToyTargets.Affinity(BlowerTool.Name, "bat"), "sopro leva o leve");
            Assert.AreEqual(ToyTargets.Weak, ToyTargets.Affinity(BlowerTool.Name, "giant"), "sopro não mexe no grande");
            Assert.AreEqual(ToyTargets.Strong, ToyTargets.Affinity(PaintTool.Name, "cannon"), "tinta tapa a mira");
            Assert.AreEqual(ToyTargets.Strong, ToyTargets.Affinity(MagnetTool.Name, "knight"), "ímã puxa o escudo");
            Assert.AreEqual(ToyTargets.Normal, ToyTargets.Affinity(BoomerangTool.Name, "hopper"), "fora da tabela vale 1");
            Assert.AreEqual(ToyTargets.Normal, ToyTargets.Affinity("jetpack", "magma"), "arma sem coluna vale 1");
            Assert.AreEqual(ToyTargets.Strong, ToyTargets.Affinity(IceRayTool.Name, "villain"), "os antigos continuam iguais");
            Assert.AreEqual(ToyTargets.Weak, ToyTargets.Affinity(IceRayTool.Name, "thief"));
        }

        [Test]
        public void ViloesDanca_para_perto_volta_quando_acaba_e_tem_teto()
        {
            var watch = new DanceWatch();
            Assert.IsTrue(watch.Tick(true, 2f, 0f, 0.1f), "perto olha");
            Assert.IsFalse(new DanceWatch().Tick(true, DanceWatch.RadiusM + 1f, 0f, 0.1f), "longe nem liga");
            Assert.IsFalse(new DanceWatch().Tick(true, 2f, 0f, 0.1f, false), "chefão não liga");
            Assert.IsFalse(watch.Tick(false, 2f, 0f, 0.1f), "parou de dançar, volta ao normal");
            var t = 0f;
            while (watch.Tick(true, 2f, 0f, 0.1f) && t < 60f) t += 0.1f;
            Assert.LessOrEqual(t, DanceWatch.MaxS + 0.2f, "dançar não vira invencibilidade");
            Assert.IsFalse(watch.Tick(true, 2f, 0f, 0.1f), "no teto, mesmo dançando, volta ao normal");
        }
    }
}
