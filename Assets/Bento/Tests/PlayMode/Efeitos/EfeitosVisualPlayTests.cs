using System.Collections;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Botão do visual na área dos pais e os efeitos seguindo o nível do gráfico (cartão 97).</summary>
    public class EfeitosVisualPlayTests
    {
        private Grafico.Level _tier, _chosen;
        private bool _locked, _had;
        private int _saved, _quality;

        [SetUp]
        public void Guardar()
        {
            _tier = Grafico.Tier; _chosen = Grafico.Chosen; _locked = Grafico.Locked; _quality = Fx.Quality;
            _had = PlayerPrefs.HasKey(Grafico.PrefsKey);
            _saved = PlayerPrefs.GetInt(Grafico.PrefsKey, 0);
        }

        [TearDown]
        public void Voltar()
        {
            Grafico.Choose(_chosen);
            Grafico.Tier = _tier; Grafico.Locked = _locked; Fx.Quality = _quality;
            if (_had) PlayerPrefs.SetInt(Grafico.PrefsKey, _saved); else PlayerPrefs.DeleteKey(Grafico.PrefsKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator Efeitos_visual_botao_dos_pais_gira_os_niveis_e_acende_os_raios()
        {
            var root = new GameObject("VisualTestRoot");
            var panel = ParentsPanel.Create(new MemorySaveStore(), root.transform);
            Grafico.Choose(Grafico.Level.Completo);
            panel.Open();
            yield return null;
            Assert.AreEqual(3, panel.Visual.RaysLit, "completo: três raios");
            panel.Visual.Button.onClick.Invoke();
            Assert.AreEqual(Grafico.Level.Medio, Grafico.Chosen);
            Assert.AreEqual(2, panel.Visual.RaysLit);
            panel.Visual.Button.onClick.Invoke();
            panel.Visual.Button.onClick.Invoke();
            Assert.AreEqual(Grafico.Level.Off, Grafico.Chosen);
            Assert.AreEqual(0, panel.Visual.RaysLit, "visual antigo: nenhum raio");
            Assert.AreEqual((int)Grafico.Level.Off, PlayerPrefs.GetInt(Grafico.PrefsKey, -1), "guardado como os volumes");
            panel.Visual.Button.onClick.Invoke();
            Assert.AreEqual(Grafico.Level.Completo, Grafico.Chosen, "do antigo volta ao completo");
            Object.Destroy(root);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Efeitos_visual_os_efeitos_seguem_o_grafico_na_fase()
        {
            Grafico.Locked = false;
            Grafico.Choose(Grafico.Level.Completo);
            var story = "nave-do-bipe";
            var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter("floresta-1");
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return null;
            yield return null;
            Assert.AreEqual(3, Fx.Quality, "completo: efeitos cheios");
            Assert.IsTrue(Grafico.Drop(), "quadros lentos descem um nível");
            yield return null;
            Assert.AreEqual(2, Fx.Quality, "a fumaça desce junto");
            Grafico.Choose(Grafico.Level.Off);
            yield return null;
            Assert.AreEqual(0, Fx.Quality, "visual antigo: só os efeitos que avisam");
            Grafico.Choose(Grafico.Level.Leve);
            yield return null;
            Assert.AreEqual(1, Fx.Quality, "o pai escolheu de novo: vale na hora");
            Object.Destroy(app.gameObject);
            yield return null;
        }
    }
}
