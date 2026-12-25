using System.IO;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>A história aprovada no jogo: a ordem nova das fases e uma fala do Bipe com áudio no começo e no fim de cada uma.</summary>
    public class Historia93ContentTests
    {
        // A ordem da tabela "Ordem nova das fases" de docs/historia/historia.md.
        private static readonly string[] NewOrder =
        {
            "floresta-1", "lago-1", "caverna-1", "floresta-2", "pantano-1",
            "lago-2", "caverna-2", "pantano-2", "floresta-3", "lago-3", "pantano-3",
            "deserto-1", "caverna-3", "deserto-2", "vulcao-1", "deserto-3",
            "montanha-1", "gelo-1", "montanha-2", "gelo-2", "montanha-3", "gelo-3",
            "floresta-4", "nuvens-1", "caverna-4", "nuvens-2", "lago-4",
            "floresta-5", "caverna-5", "nuvens-3", "lago-5", "vulcao-2", "montanha-4", "vulcao-3", "montanha-5",
            "floresta-6", "lago-6", "pantano-4", "deserto-4", "montanha-6", "gelo-4",
            "nuvens-4", "lago-7", "caverna-6", "floresta-7", "deserto-5", "vulcao-4",
        };

        private static NarrationBook Book(string story) =>
            NarrationBook.FromJson(Resources.Load<TextAsset>(Narration.Folder(story) + Narration.ManifestName)?.text);

        [Test]
        public void ANaveDoBipeSegueAOrdemNova()
        {
            CollectionAssert.AreEqual(NewOrder, LevelLoader.Levels("nave-do-bipe"));
        }

        [Test]
        public void ViagemAoEspacoMantemAOrdem()
        {
            CollectionAssert.AreEqual(
                new[] { "lua-1", "marte-1", "doces-1", "lua-2", "marte-2", "doces-2", "lua-3", "marte-3", "doces-3" },
                LevelLoader.Levels("espaco"));
        }

        [TestCase("nave-do-bipe")]
        [TestCase("espaco")]
        public void CadaFaseTemComecoEFimComAudioEIconesQueExistem(string story)
        {
            var book = Book(story);
            foreach (var level in LevelLoader.Levels(story))
                foreach (var kind in new[] { Narration.Intro, Narration.Outro })
                {
                    var line = book.Find(level, kind);
                    Assert.IsNotNull(line, level + " " + kind);
                    Assert.IsNotEmpty(line.text.Trim(), level + " " + kind);
                    foreach (var icon in line.icons) Assert.IsTrue(Icons.Has(icon), level + " ícone " + icon);
                    if (!string.IsNullOrEmpty(line.cutscene)) continue;
                    var clip = Resources.Load<AudioClip>(Narration.ClipPath(story, line.Clip));
                    Assert.IsNotNull(clip, level + " " + kind + " sem áudio");
                    // Plausível para o texto: entre 0,05 e 0,12 s por letra.
                    Assert.That(clip.length, Is.InRange(0.05f * line.text.Length, 0.12f * line.text.Length), line.Clip);
                }
        }

        [Test]
        public void ASaidaDoCumeEhAFalaDaMaoDeFumaca()
        {
            var line = Book("nave-do-bipe").Find("montanha-5", Narration.Outro);
            Assert.AreEqual("cena-mao-de-fumaca", line.cutscene, "a cena diz esta fala; a narração não pode repetir");
        }

        [Test]
        public void CadaCenaTemAudioComAFalaDoBipe()
        {
            var path = Path.Combine(Application.dataPath, "..", "docs", "historia", "cutscenes.json");
            var json = File.ReadAllText(path);
            var ids = System.Text.RegularExpressions.Regex.Matches(json, "\"id\": *\"(cena-[a-z-]+)\"").Cast<System.Text.RegularExpressions.Match>()
                .Select(m => m.Groups[1].Value).ToArray();
            var stories = System.Text.RegularExpressions.Regex.Matches(json, "\"historia\": *\"([a-z-]+)\"").Cast<System.Text.RegularExpressions.Match>()
                .Select(m => m.Groups[1].Value).ToArray();
            Assert.AreEqual(25, ids.Length);
            for (var i = 0; i < ids.Length; i++)
            {
                var clip = Resources.Load<AudioClip>(Narration.ClipPath(stories[i], ids[i]));
                Assert.IsNotNull(clip, ids[i]);
                Assert.Greater(clip.length, 2f, ids[i]);
            }
        }
    }
}
