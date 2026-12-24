using System.IO;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    public class MusicThemeTests
    {
        private const long MaxFileBytes = 1_500_000; // 1,5 MB por arquivo, para o app não crescer demais

        [Test]
        public void EveryThemeHasAtLeastOneTrack()
        {
            foreach (var theme in Music.Themes)
                Assert.GreaterOrEqual(Music.PlaylistFor(theme).Length, 1, "sem música em Resources/Music/" + theme);
            Assert.AreEqual(10, Music.Themes.Length);
        }

        [Test]
        public void UnknownThemeFallsBackToForest()
        {
            var forest = Music.PlaylistFor("forest").Select(c => c.name).ToArray();
            CollectionAssert.AreEqual(forest, Music.PlaylistFor("tema-que-nao-existe").Select(c => c.name).ToArray());
            CollectionAssert.AreEqual(forest, Music.PlaylistFor(null).Select(c => c.name).ToArray());
            CollectionAssert.AreEqual(forest, Music.PlaylistFor("").Select(c => c.name).ToArray());
        }

        [Test]
        public void MenuPlaylistIsNotEmptyAndMenuThemeMatchesIt()
        {
            var menu = Music.Playlist();
            Assert.GreaterOrEqual(menu.Length, 1);
            CollectionAssert.AreEqual(menu.Select(c => c.name).ToArray(), Music.PlaylistFor("menu").Select(c => c.name).ToArray());
        }

        [Test]
        public void ThemesDoNotShareTracks()
        {
            // Cada tema soa diferente: nenhum arquivo repete em dois temas (comparado pelo nome).
            var all = Music.Themes.Concat(new[] { "menu" })
                .SelectMany(t => Music.PlaylistFor(t).Select(c => c.name).Distinct().Select(n => t + "/" + n)).ToList();
            var names = all.Select(x => x.Substring(x.IndexOf('/') + 1)).ToList();
            Assert.AreEqual(names.Count, names.Distinct().Count(), "música repetida em dois temas");
        }

        [Test]
        public void NoMusicFileIsOverTheSizeLimit()
        {
            var dir = Path.Combine(Application.dataPath, "Bento", "Resources", "Music");
            var files = Directory.GetFiles(dir, "*.mp3", SearchOption.AllDirectories);
            Assert.Greater(files.Length, 0);
            foreach (var f in files)
                Assert.LessOrEqual(new FileInfo(f).Length, MaxFileBytes, f);
        }
    }
}
