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
    /// Fotos da abertura em 3D (cartão 121): duas por tomada no iPad (2048x1536), uma por tomada no iPhone largo
    /// (2532x1170) e os quadros do vídeo (1024x768, 20 por segundo). Só roda com BENTO_ABERTURA_FOTOS=pasta.
    /// BENTO_ABERTURA_MODOS=ipad,largo,video refaz só uma parte.
    /// </summary>
    public class Abertura121FotoPlayTests
    {
        private const string Story = "nave-do-bipe";
        private const int VideoFps = 20;                       // passo de 0,05 s: o relógio protegido da cena não perde tempo
        private static readonly float[] IpadShots = { 0.2f, 0.55f, 0.9f };
        private static readonly float[] WideShots = { 0.3f, 0.8f };

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Abertura121_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_ABERTURA_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var modes = System.Environment.GetEnvironmentVariable("BENTO_ABERTURA_MODOS");
            if (Wanted(modes, "ipad")) yield return Run(dir, "ipad", 2048, 1536, IpadShots, false);
            if (Wanted(modes, "largo")) yield return Run(dir, "largo", 2532, 1170, WideShots, false);
            if (Wanted(modes, "video")) yield return Run(dir, "video", 1024, 768, null, true);
        }

        private IEnumerator Run(string dir, string tag, int w, int h, float[] at, bool video)
        {
            Hud109Tela.SetSize(w, h);
            for (var i = 0; i < 20; i++) yield return null;
            var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            Time.captureFramerate = VideoFps;
            app.Enter(LevelLoader.Levels(Story)[0]);
            var film = app.Opening;
            // A troca de tela (corte) vem antes do filme: espera ele começar.
            for (var i = 0; i < 120 && !film.Playing; i++) yield return null;
            var log = new StringBuilder();
            log.AppendLine($"ABERTURA121 {tag} tela={Screen.width}x{Screen.height} tocando={film.Playing} duracao={film.Duration:0.00}");
            var shotStart = new float[film.ShotCount + 1];
            var taken = new bool[film.ShotCount, at?.Length ?? 0];
            var frame = 0;
            var last = -1;
            var shotLen = new float[film.ShotCount];
            while (film.Playing)
            {
                yield return null;
                if (film.Shot != last && film.Shot >= 0)
                {
                    last = film.Shot;
                    shotStart[last] = film.Elapsed;
                    log.AppendLine($"tomada {last} começa em {film.Elapsed:0.00} s");
                }
                if (video) Shoot(app, dir, $"{tag}-{frame++:0000}");
                else if (at != null && film.Shot >= 0)
                {
                    var s = film.Shot;
                    var len = (s + 1 < film.ShotCount ? EstimateNext(film, s) : film.Duration) - shotStart[s];
                    for (var k = 0; k < at.Length; k++)
                        if (!taken[s, k] && film.Elapsed - shotStart[s] >= at[k] * len)
                        {
                            taken[s, k] = true;
                            Shoot(app, dir, $"{tag}-t{s + 1}-{k + 1}");
                            log.AppendLine($"foto {tag}-t{s + 1}-{k + 1} em {film.Elapsed:0.00} s");
                        }
                }
            }
            for (var i = 0; i < (video ? VideoFps : 10); i++)
            {
                if (video) Shoot(app, dir, $"{tag}-{frame++:0000}");
                yield return null;
            }
            if (!video) Shoot(app, dir, $"{tag}-jogo");
            log.AppendLine($"acabou: pulada={film.Skipped} congelado={app.Game.Player.Frozen} quadros={frame}");
            for (var i = 0; i < 30; i++) yield return null;
            log.AppendLine($"1,5 s depois: congelado={app.Game.Player.Frozen}");
            File.WriteAllText(Path.Combine(dir, tag + "-linha.txt"), log.ToString());
            Debug.Log(log.ToString());
            Time.captureFramerate = 0;
            Object.Destroy(app.gameObject);
            yield return null;
            yield return null;
        }

        // Começo da próxima tomada: as tomadas têm o tamanho da fala (ShotSeconds), lido do tempo que a voz dura.
        private static float EstimateNext(Bento.Mechanics.OpeningFilm film, int shot)
        {
            var book = NarrationBook.FromJson(Resources.Load<TextAsset>(Narration.Folder(Story) + Narration.ManifestName)?.text);
            var t = 0f;
            for (var i = 0; i <= shot; i++)
            {
                var clip = i < book.opening.Length ? Resources.Load<AudioClip>(Narration.ClipPath(Story, book.opening[i].clip)) : null;
                t += Bento.Mechanics.OpeningFilm.ShotSeconds(i, clip != null ? clip.length : 0f);
            }
            return t;
        }

        private static bool Wanted(string list, string item) =>
            string.IsNullOrEmpty(list) || System.Array.IndexOf(list.Split(','), item) >= 0;

        private static void Shoot(GameApp app, string dir, string name) =>
            Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(dir, name + ".ppm"));
    }
}
