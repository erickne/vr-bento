using System.Linq;
using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Cartão 127: a dificuldade só é perguntada uma vez e os robôs do espaço têm o corpo dos robôs das fases.</summary>
    public class Telas127Tests
    {
        [Test]
        public void DificuldadeSoContaComoEscolhidaDepoisDeGuardada()
        {
            var store = new MemorySaveStore();
            Assert.IsFalse(Difficulty.Chosen(store, 0), "perfil novo");
            store.Save(0, new SaveData { story = "nave-do-bipe" });
            Assert.IsFalse(Difficulty.Chosen(store, 0), "perfil com jogo, mas sem escolha");
            Difficulty.Save(store, 0, DifficultyLevel.Easy);
            Assert.IsTrue(Difficulty.Chosen(store, 0), "Fácil também vale como escolha");
            Assert.IsFalse(Difficulty.Chosen(store, 1), "cada perfil tem a sua");
            Assert.IsFalse(Difficulty.Chosen(null, 0));
        }

        [Test]
        public void TrocarADificuldadeNaoMexeNoProgresso()
        {
            var store = new MemorySaveStore();
            store.Save(2, new SaveData { story = "nave-do-bipe", level = "b", completedLevels = new[] { "a" } });
            Difficulty.Save(store, 2, DifficultyLevel.Hard);
            Difficulty.Save(store, 2, DifficultyLevel.Normal);
            var data = store.Load(2);
            Assert.AreEqual("b", data.level);
            CollectionAssert.AreEqual(new[] { "a" }, data.completedLevels);
            Assert.AreEqual(DifficultyLevel.Normal, Difficulty.Load(store, 2));
        }

        [Test]
        public void RobosDoEspacoTemOMesmoCorpoETamanhoDosRobosDasFases()
        {
            foreach (var c in StoryCatalog.Find("espaco").Characters)
            {
                Assert.IsFalse(c.FullSuit, c.Id);
                Assert.AreEqual(1f, c.Scale, c.Id);
            }
            Assert.IsTrue(StoryCatalog.Find("espaco").Characters.Select(c => c.Main).Distinct().Count() == 3, "as cores continuam diferentes");
        }

        [Test]
        public void CadaCartaoDeDificuldadeTemUmaFala()
        {
            var lines = new[] { DifficultyLevel.Easy, DifficultyLevel.Normal, DifficultyLevel.Hard }.Select(DifficultyScreen.VoiceLine).ToArray();
            Assert.AreEqual(3, lines.Distinct().Count());
            foreach (var line in lines) Assert.IsFalse(string.IsNullOrEmpty(line));
        }
    }
}
