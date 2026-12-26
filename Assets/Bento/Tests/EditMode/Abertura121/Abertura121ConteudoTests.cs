using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>A abertura em 3D (cartão 121): falas, áudios, ícones e tamanho das tomadas.</summary>
    public class Abertura121ConteudoTests
    {
        private const string Story = "nave-do-bipe";

        private static NarrationBook Book() =>
            NarrationBook.FromJson(Resources.Load<TextAsset>(Narration.Folder(Story) + Narration.ManifestName)?.text);

        [Test]
        public void Abertura121_tem_uma_fala_com_audio_por_tomada()
        {
            var book = Book();
            Assert.IsTrue(OpeningFilm.Has(book));
            Assert.AreEqual(6, book.opening.Length);
            foreach (var line in book.opening)
            {
                Assert.IsNotEmpty(line.clip);
                Assert.IsNotEmpty(line.text.Trim());
                var clip = Resources.Load<AudioClip>(Narration.ClipPath(Story, line.clip));
                Assert.IsNotNull(clip, line.clip + " sem áudio");
                foreach (var icon in line.icons) Assert.IsTrue(Icons.Has(icon), line.clip + " ícone " + icon);
            }
        }

        [Test]
        public void Abertura121_tomada_cabe_a_fala_com_folga()
        {
            Assert.AreEqual(5.6f, OpeningFilm.ShotSeconds(0, 0f), 1e-4f);
            Assert.Greater(OpeningFilm.ShotSeconds(0, 6f), 6.5f);
        }

        [Test]
        public void Abertura121_historinha_sem_abertura_fica_sem_filme()
        {
            Assert.IsFalse(OpeningFilm.Has(NarrationBook.FromJson("{\"lines\":[]}")));
            Assert.IsFalse(OpeningFilm.Has(null));
        }
    }
}
