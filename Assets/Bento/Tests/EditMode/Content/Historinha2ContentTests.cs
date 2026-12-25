using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Os itens escondidos da Viagem ao espaço: próprios, únicos, cada um numa fase e ao alcance.</summary>
    public class Historinha2ContentTests
    {
        private const string Space = "espaco";

        // (fase, id) de cada baú-presente das fases da historinha.
        private static List<(string level, string id)> Secrets(string story)
        {
            var found = new List<(string, string)>();
            foreach (var level in LevelLoader.Levels(story))
            {
                var def = LevelLoader.Load(story, level);
                foreach (var p in ContentStories.Pieces(def).Where(p => p.type == "secret"))
                    found.Add((level, p.args.GetString("id", "")));
            }
            return found;
        }

        [Test]
        public void Historinha2TemQuinzeItensProprios_CincoPorMundo_ESemColidirComANaveDoBipe()
        {
            var space = CosmeticCatalog.ForStory(Space);
            Assert.AreEqual(15, space.Count);   // 9 de antes + 6 do cartão 105 (dois por mundo)
            Assert.AreEqual(15, space.Select(c => c.Id).Distinct().Count(), "ids repetidos");
            CollectionAssert.AreEqual(CosmeticWorld.Space, CosmeticCatalog.Worlds(Space));
            foreach (var world in CosmeticWorld.Space)
                Assert.AreEqual(5, space.Count(c => c.World == world), world);
            var bipe = CosmeticCatalog.ForStory(StoryCatalog.Default).Select(c => c.Id).ToList();
            Assert.AreEqual(54, bipe.Count, "a nave do Bipe tem os 39 de antes e os 15 do cartão 105");
            foreach (var c in space)
            {
                CollectionAssert.DoesNotContain(bipe, c.Id, c.Id);
                CollectionAssert.DoesNotContain(CosmeticWorld.All, c.World, c.Id);
                Assert.AreSame(c, CosmeticCatalog.Find(c.Id), c.Id);
                Assert.IsTrue(c.Build != null || c.Slot == CosmeticSlot.Body, c.Id + " sem desenho");
            }
            // Toda aba do guarda-roupa tem ao menos um item para achar.
            foreach (var slot in CosmeticSlot.All)
                Assert.GreaterOrEqual(CosmeticCatalog.ForSlot(Space, slot).Count, 1, slot);
        }

        [Test]
        public void Historinha2CadaItemEstaEscondidoUmaVez_NoMundoDele()
        {
            var secrets = Secrets(Space);
            var space = CosmeticCatalog.ForStory(Space);
            foreach (var item in space)
            {
                var where = secrets.Where(s => s.id == item.Id).ToList();
                Assert.AreEqual(1, where.Count, item.Id + " deveria estar em exatamente uma fase");
                StringAssert.StartsWith(item.World + "-", where[0].level, item.Id + " fica no mundo dele");
            }
            foreach (var s in secrets)
                Assert.IsTrue(space.Any(c => c.Id == s.id), $"{s.level} esconde '{s.id}', que não é da Viagem ao espaço");
        }

        [Test]
        public void Historinha2ANaveDoBipeNaoEscondeItemDoEspaco()
        {
            var space = CosmeticCatalog.ForStory(Space).Select(c => c.Id).ToList();
            foreach (var s in Secrets(StoryCatalog.Default))
                CollectionAssert.DoesNotContain(space, s.id, s.level);
        }

        [Test]
        public void Historinha2CadaItemDaParaAlcancar()
        {
            var errors = new List<string>();
            foreach (var level in LevelLoader.Levels(Space))
            {
                var def = LevelLoader.Load(Space, level);
                var placed = ContentStories.Pieces(def).Where(p => p.type == "secret").Select(p => p.args.GetString("id", "")).ToList();
                if (placed.Count == 0) continue;
                var reached = ReachabilityTests.ReachableAtEnd(def).Where(p => p.type == "secret").Select(p => p.args.GetString("id", "")).ToList();
                foreach (var id in placed)
                    if (!reached.Contains(id)) errors.Add($"{level}: '{id}' fora de alcance");
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void Historinha2AsFasesEMissoesDeAntesNaoMudaram()
        {
            // O save guarda fase, missão e passo pelo id e pela posição: nada disso pode mudar.
            CollectionAssert.AreEqual(new[] { "lua-1", "marte-1", "doces-1", "lua-2", "marte-2", "doces-2", "lua-3", "marte-3", "doces-3" },
                LevelLoader.Levels(Space));
            var bipe = LevelLoader.Levels(StoryCatalog.Default);
            Assert.AreEqual(47, bipe.Length);
            Assert.AreEqual("floresta-1", bipe[0]);
            Assert.AreEqual("vulcao-4", bipe[46]);
        }
    }
}
