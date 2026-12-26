using System.Collections;
using System.Linq;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// A prova do cartão 54: uma historinha feita só de arquivos (Resources/Stories/pacote-teste, ao lado deste teste)
    /// aparece na abertura, abre, usa o tema novo e veste a criança com o personagem novo, sem tipo novo no Core.
    /// </summary>
    public class PacotesPlayTests
    {
        private const string Pack = "pacote-teste";
        private const string PackLevel = "teste-1";
        // Cores do pacote (themes.json e story.json).
        private static readonly Color PackTop = new Color32(0xD9, 0xD9, 0xE6, 0xFF);
        private static readonly Color PackBody = new Color32(0x33, 0xCC, 0x88, 0xFF);
        // O chão varia um pouco em volta da cor do tema; a média fica perto dela.
        private const float TopTolerance = 0.12f;

        [UnityTest]
        public IEnumerator UmaHistorinhaSoDeArquivosAbreComTemaEPersonagemNovos()
        {
            var app = GameApp.Create(new MemorySaveStore());
            yield return null;
            try
            {
                // No jogo de verdade há duas historinhas (a nave e a viagem ao espaço): o seletor aparece,
                // e a abertura começa na nave.
                Assert.AreEqual(StoryCatalog.Listed().Length, app.Title.StoryButtons.Length, "um botão por historinha listada");
                Assert.AreEqual(StoryCatalog.Default, app.Title.Story);

                // Com o pacote de teste, entra mais um botão, e ele troca os robôs dos pedestais.
                var stories = StoryCatalog.Listed(true);
                Assert.IsTrue(stories.Any(s => s.Id == Pack), "o pacote não entrou no catálogo");
                app.Title.SetStories(stories);
                Assert.AreEqual(StoryCatalog.Listed().Length + 1, app.Title.StoryButtons.Length);
                app.Title.StoryButtons[System.Array.FindIndex(stories, s => s.Id == Pack)].onClick.Invoke();
                Assert.AreEqual(Pack, app.Title.Story);
                yield return null;
                var robots = app.Title.Stage.GetComponentsInChildren<PlayerAvatar>(true);
                Assert.IsTrue(robots.Any(a => a.Head == HeadShape.Square), "a abertura não mostra o personagem do pacote");

                app.Play(0, ViewMode.Screen);
                app.Enter(PackLevel);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(PackLevel, app.CurrentLevel);

                // Tema novo: a cor do chão é a do themes.json.
                // Pelo objeto do chão, não pelo nome da malha: o terreno novo (cartão 96) troca a malha de desenho.
                var tops = app.Game.LevelRoot.Find(PathClearance.GroundTops).GetComponent<MeshFilter>().sharedMesh;
                var mean = Mean(tops.colors);
                Assert.AreEqual(PackTop.r, mean.r, TopTolerance, "vermelho do chão");
                Assert.AreEqual(PackTop.g, mean.g, TopTolerance, "verde do chão");
                Assert.AreEqual(PackTop.b, mean.b, TopTolerance, "azul do chão");
                // O chão copiou o jeito do gelo e as partículas são as pedidas.
                Assert.AreEqual(1f, Art.Ground("teste-lua").GetFloat("_Gloss"));
                // O ambiente do jogo mora na raiz da cena; um próprio aqui mostra as camadas que o tema pede.
                var ambient = Ambient.Create(app.Game, null);
                ambient.SetTheme("teste-lua");
                var layers = ambient.GetComponentsInChildren<ParticleSystem>(true).Select(p => p.name).ToArray();
                Object.Destroy(ambient.gameObject);
                CollectionAssert.AreEqual(new[] { "Sparkles" }, layers, "partículas do tema");

                // Personagem novo: cabeça quadrada, macacão verde, um pouco maior.
                var avatar = app.GetComponentsInChildren<PlayerAvatar>(true).First(a => a.transform.IsChildOf(app.Game.Player.Body));
                Assert.AreEqual(HeadShape.Square, avatar.Head);
                Assert.AreEqual(PackBody, avatar.CharacterMain);
                Assert.AreEqual(1.2f, avatar.CharacterScale, 0.001f);
                Assert.IsTrue(app.Game.Player.Grounded, "a criança deveria estar no chão");
            }
            finally
            {
                Object.Destroy(app.gameObject);
            }
            yield return null;
        }

        private static Color Mean(Color[] colors)
        {
            var sum = Color.clear;
            foreach (var c in colors) sum += c;
            return sum / Mathf.Max(1, colors.Length);
        }
    }
}
