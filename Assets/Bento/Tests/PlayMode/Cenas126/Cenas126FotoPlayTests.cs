using System.Collections;
using System.IO;
using System.Text;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos dos filmes de história (cartão 126): três por tomada no iPad (2048x1536) e, se pedido, os quadros do vídeo
    /// (1024x768, 20 por segundo) com a hora de cada fala. Só roda com BENTO_CENAS_FOTOS=pasta.
    /// BENTO_CENAS_LISTA=abertura,cap2,...,final escolhe os filmes; BENTO_CENAS_VIDEO=cap7,final escolhe os vídeos.
    /// BENTO_CENAS_UMA=1: uma foto só, no meio de cada tomada, em 1024x768 (folha de todas as transições).
    /// </summary>
    public class Cenas126FotoPlayTests
    {
        private const string MainStory = "nave-do-bipe", SpaceStory = "espaco";
        private static readonly float[] Middle = { 0.5f };
        private const int VideoFps = 20;
        private static readonly float[] At = { 0.15f, 0.5f, 0.85f };

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Cenas126_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_CENAS_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var list = System.Environment.GetEnvironmentVariable("BENTO_CENAS_LISTA");
            if (string.IsNullOrEmpty(list)) list = "abertura,cap2,cap3,cap4,cap5,cap6,cap7,cap8,final";
            var videos = System.Environment.GetEnvironmentVariable("BENTO_CENAS_VIDEO") ?? "";
            foreach (var id in list.Split(','))
            {
                yield return Run(dir, id, false);
                if (System.Array.IndexOf(videos.Split(','), id) >= 0) yield return Run(dir, id, true);
            }
        }

        private IEnumerator Run(string dir, string id, bool video)
        {
            var one = System.Environment.GetEnvironmentVariable("BENTO_CENAS_UMA") == "1";
            var at = one ? Middle : At;
            var Story = id.StartsWith(Narration.TransitionPrefix + SpaceStory + "-") ? SpaceStory : MainStory;
            if (video || one) Hud109Tela.SetSize(1024, 768); else Hud109Tela.SetSize(2048, 1536);
            for (var i = 0; i < 20; i++) yield return null;
            var levels = LevelLoader.Levels(Story);
            var app = GameApp.Create(new MemorySaveStore(), Story, levels);
            yield return null;
            app.Play(0, ViewMode.Screen);
            Time.captureFramerate = VideoFps;
            var opening = id == "abertura";
            var book = NarrationBook.FromJson(Resources.Load<TextAsset>(Narration.Folder(Story) + Narration.ManifestName)?.text);
            var def = book.Film(id);
            if (opening) app.Enter(levels[0]);
            else if (id.StartsWith(Narration.TransitionPrefix)) app.ReplayFilm(id, null);
            else if (def != null && !string.IsNullOrEmpty(def.level)) app.Enter(def.level);
            else app.ReplayFilm(id, null);
            var tag = id + (video ? "-video" : "");
            for (var i = 0; i < 160 && !(opening ? app.Opening.Playing : app.Films.Playing); i++) yield return null;
            var log = new StringBuilder();
            log.AppendLine($"CENAS126 {tag} tela={Screen.width}x{Screen.height} tocando={(opening ? app.Opening.Playing : app.Films.Playing)}");
            var last = -1;
            var frame = 0;
            string clip = null;
            float[] starts = null;
            var taken = new bool[16, at.Length];
            while (opening ? app.Opening.Playing : app.Films.Playing && !app.Films.Holding)
            {
                yield return null;
                var shot = opening ? app.Opening.Shot : app.Films.Shot;
                var t = opening ? app.Opening.Elapsed : app.Films.Elapsed;
                var list = opening ? app.Opening.Starts : app.Films.Starts;
                if (starts == null && list.Count > 0)
                {
                    starts = new float[list.Count];
                    for (var i = 0; i < starts.Length; i++) starts[i] = list[i];
                    log.AppendLine($"duracao={starts[starts.Length - 1]:0.00} tomadas={starts.Length - 1}");
                }
                if (shot != last && shot >= 0)
                {
                    last = shot;
                    log.AppendLine($"tomada {shot} começa em {t:0.00} s");
                }
                var now = opening ? app.Opening.SpeakingClip : app.Films.SpeakingClip;
                if (now != clip)
                {
                    clip = now;
                    if (clip != null) log.AppendLine($"fala {clip} em {t:0.00} s ({(opening ? app.Opening.Speaker : app.Films.Speaker)})");
                }
                if (video) { Shoot(app, dir, $"{tag}-{frame++:0000}"); continue; }
                if (shot < 0 || shot >= 16) continue;
                if (starts == null || shot + 1 >= starts.Length) continue;
                var a = starts[shot];
                var b = starts[shot + 1];
                for (var k = 0; k < at.Length; k++)
                {
                    if (taken[shot, k] || t < a + at[k] * (b - a)) continue;
                    taken[shot, k] = true;
                    Shoot(app, dir, $"{id}-t{shot + 1}-{k + 1}");
                    log.AppendLine($"foto {id}-t{shot + 1}-{k + 1} em {t:0.00} s");
                }
            }
            // O vídeo acaba com o filme: o que vem depois é a troca de tela do jogo, não a fase de novo.
            for (var i = 0; i < 12; i++) yield return null;
            if (!video && !one) Shoot(app, dir, $"{id}-jogo");
            log.AppendLine($"acabou: congelado={app.Game.Player.Frozen} quadros={frame}");
            for (var i = 0; i < 30; i++) yield return null;
            log.AppendLine($"1,5 s depois: congelado={app.Game.Player.Frozen}");
            File.WriteAllText(Path.Combine(dir, tag + "-linha.txt"), log.ToString());
            Debug.Log(log.ToString());
            Time.captureFramerate = 0;
            Object.Destroy(app.gameObject);
            yield return null;
            yield return null;
        }

        private static void Shoot(GameApp app, string dir, string name) =>
            Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(dir, name + ".ppm"));
    }
}
