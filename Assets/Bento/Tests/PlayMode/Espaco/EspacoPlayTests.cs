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
    /// A prova da regra de ouro do cartão 55: a Viagem ao espaço, feita só de arquivos e mecânicas novas, aparece
    /// na abertura, abre a primeira fase da Lua com o tema "moon" e veste a criança com a astronauta laranja.
    /// </summary>
    public class EspacoPlayTests
    {
        private const string Story = "espaco";
        private const string FirstLevel = "lua-1";
        // Cores do pacote (themes.json e story.json).
        private static readonly Color MoonTop = new Color32(0xC9, 0xCB, 0xD3, 0xFF);
        private static readonly Color AstronautBody = new Color32(0xFF, 0x8A, 0x1F, 0xFF);
        // O chão varia um pouco em volta da cor do tema; a média fica perto dela.
        private const float TopTolerance = 0.12f;

        [UnityTest]
        public IEnumerator EspacoAbreALuaComTemaEPersonagemNovos()
        {
            var info = StoryCatalog.Find(Story);
            Assert.IsNotNull(info, "a historinha não entrou no catálogo");
            Assert.IsTrue(StoryCatalog.Listed().Any(s => s.Id == Story), "a historinha não está listada");
            Assert.AreEqual(FirstLevel, info.Levels[0]);
            Assert.AreEqual("moon", LevelLoader.Load(Story, FirstLevel).theme);

            var app = GameApp.Create(new MemorySaveStore());
            yield return null;
            try
            {
                // O seletor da abertura tem o botão da viagem; tocar nele troca os robôs dos pedestais.
                var listed = StoryCatalog.Listed();
                app.Title.StoryButtons[System.Array.FindIndex(listed, s => s.Id == Story)].onClick.Invoke();
                Assert.AreEqual(Story, app.Title.Story);
                yield return null;
                var robots = app.Title.Stage.GetComponentsInChildren<PlayerAvatar>(true);
                Assert.IsTrue(robots.Any(a => a.Head == HeadShape.Tall), "a abertura não mostra a astronauta");

                app.Play(0, ViewMode.Screen);
                app.Enter(FirstLevel);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(FirstLevel, app.CurrentLevel);

                // Tema da Lua: chão cinza-claro.
                // Pelo objeto do chão, não pelo nome da malha: o terreno novo (cartão 96) troca a malha de desenho.
                var tops = app.Game.LevelRoot.Find(PathClearance.GroundTops).GetComponent<MeshFilter>().sharedMesh;
                var mean = Mean(tops.colors);
                Assert.AreEqual(MoonTop.r, mean.r, TopTolerance, "vermelho do chão");
                Assert.AreEqual(MoonTop.g, mean.g, TopTolerance, "verde do chão");
                Assert.AreEqual(MoonTop.b, mean.b, TopTolerance, "azul do chão");

                // Personagem novo: cabeça comprida e macacão laranja.
                var avatar = app.GetComponentsInChildren<PlayerAvatar>(true).First(a => a.transform.IsChildOf(app.Game.Player.Body));
                Assert.AreEqual(HeadShape.Tall, avatar.Head);
                Assert.AreEqual(AstronautBody, avatar.CharacterMain);

                // A gravidade da Lua vale assim que a fase abre.
                Assert.IsTrue(app.Game.LevelRoot.GetComponentsInChildren<Bento.Mechanics.LowGravity>(true).Any(z => z.PlayerInside),
                    "a criança deveria estar dentro da zona de gravidade baixa");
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
