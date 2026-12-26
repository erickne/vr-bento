using System.Collections;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 127: depois do perfil vêm a dificuldade (uma vez só) e a historinha; a área dos pais troca vista e dificuldade.</summary>
    public class Telas127PlayTests
    {
        private const float CoverS = 1.2f;   // tempo de sobra para a troca de tela coberta terminar

        [UnityTest]
        public IEnumerator PerfilNovoEscolheDificuldadeEDepoisAHistorinha()
        {
            var store = new MemorySaveStore();
            var app = GameApp.Create(store);
            try
            {
                yield return null;
                Assert.IsTrue(app.Title.Visible);
                app.Title.Select(1);
                app.Title.PlayButton.onClick.Invoke();
                yield return new WaitForSeconds(CoverS);
                Assert.IsTrue(app.DifficultyScreen.Visible, "perfil novo: pergunta a dificuldade");
                Assert.IsFalse(app.Map.Visible);

                app.DifficultyScreen.Cards[2].onClick.Invoke();
                Assert.AreEqual(DifficultyLevel.Hard, app.DifficultyScreen.Level);
                Assert.IsFalse(Difficulty.Chosen(store, 1), "marcar não guarda; só o ✓");
                app.DifficultyScreen.OkButton.onClick.Invoke();
                yield return new WaitForSeconds(CoverS);
                Assert.IsTrue(Difficulty.Chosen(store, 1));
                Assert.AreEqual(DifficultyLevel.Hard, Difficulty.Load(store, 1));
                Assert.IsFalse(app.DifficultyScreen.Visible);

                // Duas historinhas listadas: vem a escolha, com a nave marcada. O primeiro toque no espaço só marca
                // (e diz o nome); o segundo começa.
                Assert.IsTrue(app.StoryScreen.Visible);
                Assert.AreEqual(StoryCatalog.Listed().Length, app.StoryScreen.Buttons.Length);
                var espaco = System.Array.FindIndex(StoryCatalog.Listed(), s => s.Id == "espaco");
                string heard = null;
                app.StoryScreen.CardTapped += id => heard = id;
                app.StoryScreen.Buttons[espaco].onClick.Invoke();
                yield return null;
                Assert.IsTrue(app.StoryScreen.Visible, "primeiro toque só marca");
                Assert.AreEqual("espaco", app.StoryScreen.Marked);
                Assert.AreEqual("espaco", heard);
                Assert.AreEqual("story_espaco", StoryScreen.VoiceLine("espaco"));
                app.StoryScreen.Buttons[espaco].onClick.Invoke();
                yield return new WaitForSeconds(CoverS);
                Assert.IsFalse(app.StoryScreen.Visible);
                Assert.AreEqual("espaco", app.Title.Story);
                Assert.IsTrue(app.Map.Visible, "depois das escolhas vem o mapa");
            }
            finally { Object.Destroy(app.gameObject); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator QuemJaEscolheuNaoEPerguntadoDeNovoEVoltarLevaAoTitulo()
        {
            var store = new MemorySaveStore();
            Difficulty.Save(store, 0, DifficultyLevel.Normal);
            var app = GameApp.Create(store);
            try
            {
                yield return null;
                app.Title.Select(0);
                app.Title.PlayButton.onClick.Invoke();
                yield return new WaitForSeconds(CoverS);
                Assert.IsFalse(app.DifficultyScreen.Visible, "já escolheu: não pergunta de novo");
                Assert.IsTrue(app.StoryScreen.Visible);

                app.StoryScreen.BackButton.onClick.Invoke();
                yield return new WaitForSeconds(CoverS);
                Assert.IsFalse(app.StoryScreen.Visible);
                Assert.IsTrue(app.Title.Visible);
                Assert.IsFalse(app.Map.Visible);
            }
            finally { Object.Destroy(app.gameObject); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator AreaDosPaisTrocaVistaEDificuldadeSemMexerNoProgresso()
        {
            var store = new MemorySaveStore();
            store.Save(0, new SaveData { story = "nave-do-bipe", completedLevels = new[] { "x" } });
            Difficulty.Save(store, 0, DifficultyLevel.Easy);
            var app = GameApp.Create(store);
            try
            {
                yield return null;
                app.Title.Select(0);
                var parents = app.Title.Parents;
                parents.Open();
                yield return null;

                parents.ViewButtons[1].onClick.Invoke();
                Assert.AreEqual(ViewMode.FirstPerson, app.Title.View);
                Assert.AreEqual(ViewMode.FirstPerson, ViewChoice.Load(store, 0));

                var heard = -1;
                parents.DifficultyChanged += (slot, level) => heard = slot;
                parents.DifficultyButtons[2].onClick.Invoke();
                Assert.AreEqual(0, heard);
                Assert.AreEqual(DifficultyLevel.Hard, Difficulty.Load(store, 0));
                CollectionAssert.AreEqual(new[] { "x" }, store.Load(0).completedLevels, "o progresso continua");
                parents.Close();
            }
            finally { Object.Destroy(app.gameObject); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator TituloNaoTemMaisBotaoDeVistaNemDeOculos()
        {
            var app = GameApp.Create(new MemorySaveStore());
            try
            {
                yield return null;
                foreach (var b in app.Title.GetComponentsInChildren<UnityEngine.UI.Button>(false))
                    Assert.IsFalse(b.name.Contains("View") || b.name.Contains("Goggles"), b.name);
                Assert.IsNull(app.GetComponentInChildren<DifficultyPicker>(true), "a dificuldade saiu do título");
            }
            finally { Object.Destroy(app.gameObject); }
            yield return null;
        }
    }
}
