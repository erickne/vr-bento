using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Nível do visual escolhido pelo pai (cartão 97): ciclo do botão, guardado no aparelho, teto da queda automática.</summary>
    public class EfeitosVisualSettingsTests
    {
        private Grafico.Level _tier, _chosen;
        private bool _locked, _had;
        private int _saved;

        [SetUp]
        public void Guardar()
        {
            _tier = Grafico.Tier; _chosen = Grafico.Chosen; _locked = Grafico.Locked;
            _had = PlayerPrefs.HasKey(Grafico.PrefsKey);
            _saved = PlayerPrefs.GetInt(Grafico.PrefsKey, 0);
        }

        [TearDown]
        public void Voltar()
        {
            Grafico.Choose(_chosen);
            Grafico.Tier = _tier; Grafico.Locked = _locked;
            if (_had) PlayerPrefs.SetInt(Grafico.PrefsKey, _saved); else PlayerPrefs.DeleteKey(Grafico.PrefsKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void Efeitos_visual_o_botao_desce_um_nivel_e_volta_ao_completo()
        {
            Assert.AreEqual(Grafico.Level.Medio, Grafico.Next(Grafico.Level.Completo));
            Assert.AreEqual(Grafico.Level.Leve, Grafico.Next(Grafico.Level.Medio));
            Assert.AreEqual(Grafico.Level.Off, Grafico.Next(Grafico.Level.Leve));
            Assert.AreEqual(Grafico.Level.Completo, Grafico.Next(Grafico.Level.Off));
            Assert.AreEqual(0, Grafico.FxQuality(Grafico.Level.Off));
            Assert.AreEqual(3, Grafico.FxQuality(Grafico.Level.Completo));
        }

        [Test]
        public void Efeitos_visual_escolhido_fica_guardado_no_aparelho()
        {
            Grafico.Choose(Grafico.Level.Leve);
            Assert.AreEqual(Grafico.Level.Leve, Grafico.Tier, "vale na hora");
            Assert.AreEqual(Grafico.Level.Leve, Grafico.Chosen);
            Assert.AreEqual((int)Grafico.Level.Leve, PlayerPrefs.GetInt(Grafico.PrefsKey, -1));
            Assert.AreEqual(Grafico.Level.Leve, Grafico.Saved, "abrir o jogo de novo lê o mesmo nível");
            Grafico.Choose(Grafico.Level.Off);
            Assert.AreEqual(Grafico.Level.Off, Grafico.Saved);
        }

        [Test]
        public void Efeitos_visual_a_queda_automatica_so_desce_da_escolha()
        {
            Grafico.Locked = false;
            Grafico.Choose(Grafico.Level.Medio);
            Assert.IsTrue(Grafico.Drop(), "quadros lentos ainda podem descer");
            Assert.AreEqual(Grafico.Level.Leve, Grafico.Tier);
            Assert.AreEqual(Grafico.Level.Medio, Grafico.Chosen, "a escolha do pai não muda");
            Assert.LessOrEqual((int)Grafico.Tier, (int)Grafico.Chosen);
            // Escolher de novo volta ao teto escolhido.
            Grafico.Choose(Grafico.Level.Completo);
            Assert.AreEqual(Grafico.Level.Completo, Grafico.Tier);
        }
    }
}
