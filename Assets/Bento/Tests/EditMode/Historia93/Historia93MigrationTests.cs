using System;
using System.IO;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// A ordem nova das fases recomeça a jornada da nave do Bipe no save real do iPad (cópia de
    /// .backups/ipad-20261224-1957/save-0.json): a posição volta para a primeira fase e todo o resto fica igual.
    /// </summary>
    public class Historia93MigrationTests
    {
        private const string Fixture = "ipad-20261224-1957-save-0.json";
        private const string Backups = "/Volumes/ruby-ssd/projects/projects-personal/vr-bento/.backups";
        private string _dir;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "bento-historia93-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static string FixturePath =>
            Path.Combine(Application.dataPath, "Bento", "Tests", "EditMode", "Historia93", "Fixtures", Fixture);

        // Copia o save real para uma pasta temporária como save-0.json e abre com o FileSaveStore do jogo.
        private FileSaveStore RealStore()
        {
            File.Copy(FixturePath, Path.Combine(_dir, "save-0.json"));
            return new FileSaveStore(_dir);
        }

        private string FileText(int slot = 0) => File.ReadAllText(Path.Combine(_dir, "save-" + slot + ".json"));

        private static string[] Counters(SaveData data) =>
            data.inventory.Select(c => c.kind + "=" + c.total).ToArray();

        [Test]
        public void SaveRealRecomecaNaPrimeiraFaseDaOrdemNova()
        {
            var store = RealStore();
            var before = store.Load(0);
            Assert.AreEqual(0, before.journey, "o save real é de antes da ordem nova");
            Assert.AreEqual("lago-4", before.level);
            Assert.AreEqual(30, before.completedLevels.Length);

            Assert.IsTrue(JourneyRestart.Run(store, 0));

            var after = store.Load(0);
            var first = LevelLoader.Levels(JourneyRestart.Story)[0];
            Assert.AreEqual("floresta-1", first);
            Assert.AreEqual(JourneyRestart.Story, after.story);
            Assert.AreEqual(first, after.level);
            Assert.IsTrue(string.IsNullOrEmpty(after.mission));
            Assert.AreEqual(0, after.step);
            Assert.IsEmpty(after.completedLevels, "todas as fases voltam a ser para jogar");
            Assert.IsFalse(after.hasRespawn, "o ponto de volta era da lago-4");
            Assert.IsEmpty(after.heard, "as falas da jornada nova tocam de novo");
            Assert.AreEqual(JourneyRestart.Current, after.journey);
        }

        [Test]
        public void SaveRealGuardaItensRoupasAlbumEOutraHistorinha()
        {
            var store = RealStore();
            var before = store.Load(0);
            JourneyRestart.Run(store, 0);
            var after = store.Load(0);

            CollectionAssert.AreEqual(Counters(before), Counters(after), "inventário (porcas, álbum, roupas, dificuldade, vista)");
            Assert.IsTrue(after.inventory.Any(c => c.kind.StartsWith("album:")), "álbum");
            Assert.IsTrue(after.inventory.Any(c => c.kind.StartsWith("skin:")), "roupas achadas");
            Assert.IsTrue(after.inventory.Any(c => c.kind.StartsWith("wear:") && c.total > 0), "o que está vestido");
            CollectionAssert.AreEqual(before.items, after.items, "itens do cinto");
            Assert.AreEqual(before.activeItem, after.activeItem);
            CollectionAssert.AreEqual(before.abilities, after.abilities, "habilidades");
            Assert.AreEqual(Difficulty.Load(new MemoryFrom(before), 0), Difficulty.Load(new MemoryFrom(after), 0));
            var space = before.stories.Single(s => s.story == "espaco");
            Assert.AreEqual(space.data, after.stories.Single(s => s.story == "espaco").data, "a Viagem ao espaço fica igual");
        }

        [Test]
        public void SaveRealGuardaUmaCopiaDoProgressoAntigo()
        {
            var store = RealStore();
            var before = store.Load(0);
            JourneyRestart.Run(store, 0);
            var copy = SaveData.FromJson(store.Load(0).stories.Single(s => s.story == JourneyRestart.BackupStory).data);
            Assert.AreEqual(before.level, copy.level);
            Assert.AreEqual(before.mission, copy.mission);
            CollectionAssert.AreEqual(before.completedLevels, copy.completedLevels);
            // A cópia não é uma historinha que o jogo abre.
            Assert.IsNull(StoryProgress.ForStory(store.Load(0), JourneyRestart.BackupStory + "x"));
            Assert.AreEqual(JourneyRestart.Story, StoryProgress.ForStory(store.Load(0), JourneyRestart.Story).story);
        }

        [Test]
        public void RodarDuasVezesNaoMudaNada()
        {
            var store = RealStore();
            Assert.IsTrue(JourneyRestart.Run(store, 0));
            var once = FileText();
            Assert.IsFalse(JourneyRestart.Run(store, 0), "a segunda vez não faz nada");
            Assert.AreEqual(once, FileText());
            // Mesmo no objeto, sem passar pelo arquivo.
            var data = store.Load(0);
            Assert.IsFalse(JourneyRestart.Run(data));
            Assert.AreEqual(once, SaveForCompare(data));
        }

        // O mesmo carimbo de versão que o FileSaveStore põe no arquivo.
        private static string SaveForCompare(SaveData data)
        {
            var copy = SaveData.FromJson(data.ToJson());
            copy.version = FileSaveStore.CurrentVersion;
            return copy.ToJson();
        }

        [Test]
        public void SaveDoFormatoNovoNaoEhTocado()
        {
            var store = new FileSaveStore(_dir);
            var data = new SaveData
            {
                story = JourneyRestart.Story, level = "caverna-4", mission = "torre", step = 1,
                completedLevels = new[] { "floresta-1", "lago-1" }, heard = new[] { "floresta-1-intro" },
                inventory = new[] { new SaveData.Counter { kind = "nut", total = 5 } },
            };
            Assert.AreEqual(JourneyRestart.Current, data.journey, "save feito agora já é da jornada nova");
            store.Save(0, data);
            var text = FileText();
            Assert.IsFalse(JourneyRestart.Run(store, 0));
            Assert.AreEqual(text, FileText(), "o arquivo não foi regravado");
            Assert.AreEqual("caverna-4", store.Load(0).level);
        }

        [Test]
        public void NaveDoBipeGuardadaAtrasDoEspacoTambemRecomeca()
        {
            var old = SaveData.FromJson(File.ReadAllText(FixturePath));
            var spaceJson = old.stories.Single(s => s.story == "espaco").data;
            // Perfil antigo em que a historinha de cima é a do espaço e a nave está guardada na lista.
            var nave = SaveData.FromJson(old.ToJson());
            nave.stories = Array.Empty<SaveData.StorySlot>();
            var profile = SaveData.FromJson(spaceJson);
            profile.stories = new[] { new SaveData.StorySlot { story = JourneyRestart.Story, data = Strip(nave.ToJson()) } };
            var json = Strip(profile.ToJson());
            File.WriteAllText(Path.Combine(_dir, "save-0.json"), json);
            var store = new FileSaveStore(_dir);
            Assert.AreEqual(0, store.Load(0).journey);

            Assert.IsTrue(JourneyRestart.Run(store, 0));

            var after = store.Load(0);
            Assert.AreEqual("espaco", after.story);
            Assert.AreEqual("marte-1", after.level, "a viagem ao espaço continua onde estava");
            CollectionAssert.AreEqual(new[] { "lua-1" }, after.completedLevels);
            var naveAfter = StoryProgress.ForStory(after, JourneyRestart.Story);
            Assert.AreEqual("floresta-1", naveAfter.level);
            Assert.IsEmpty(naveAfter.completedLevels);
            CollectionAssert.AreEqual(Counters(old), Counters(naveAfter));
            Assert.IsTrue(after.stories.Any(s => s.story == JourneyRestart.BackupStory));
            Assert.IsFalse(JourneyRestart.Run(store, 0));
        }

        // Tira o campo journey do JSON, como nos saves de antes desta mudança.
        private static string Strip(string json) =>
            System.Text.RegularExpressions.Regex.Replace(json, ",\"journey\":-?\\d+", "");

        [Test]
        public void TodosOsSavesReaisDoIpadMigramSemPerderNada()
        {
            if (!Directory.Exists(Backups)) Assert.Ignore("sem a pasta .backups nesta máquina (o fixture cobre o save mais novo)");
            var newest = Directory.GetDirectories(Backups, "ipad-*").OrderBy(d => d).Last();
            var files = Directory.GetFiles(newest, "save-*.json");
            Assert.IsNotEmpty(files);
            foreach (var file in files)
            {
                var slot = int.Parse(Path.GetFileNameWithoutExtension(file).Substring("save-".Length));
                File.Copy(file, Path.Combine(_dir, Path.GetFileName(file)));   // a pasta de backup é só leitura
                var store = new FileSaveStore(_dir);
                var before = store.Load(slot);
                Assert.IsNotNull(before, file);
                JourneyRestart.Run(store, slot);
                var after = store.Load(slot);
                var nave = StoryProgress.ForStory(after, JourneyRestart.Story);
                if (nave != null)
                {
                    Assert.AreEqual("floresta-1", nave.level, file);
                    Assert.IsEmpty(nave.completedLevels, file);
                }
                CollectionAssert.AreEqual(Counters(before), Counters(after), file);
                CollectionAssert.AreEqual(before.items, after.items, file);
                Assert.IsFalse(JourneyRestart.Run(store, slot), file);
            }
        }

        // Um store de memória com um perfil só, para ler a dificuldade pelo caminho do jogo.
        private sealed class MemoryFrom : ISaveStore
        {
            private readonly SaveData _data;
            public MemoryFrom(SaveData data) => _data = data;
            public SaveData Load(int slot) => _data;
            public void Save(int slot, SaveData data) { }
            public void Delete(int slot) { }
            public bool Exists(int slot) => true;
        }
    }
}
