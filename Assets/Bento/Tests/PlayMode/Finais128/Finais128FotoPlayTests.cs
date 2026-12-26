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
    /// Vídeo (quadros + hora de cada fala) dos finais e de uma cena de fase com várias vozes (cartão 128).
    /// Só roda com BENTO_F128_DIR=pasta; BENTO_F128_LIST=historinha:filme,historinha:cena:id,...
    /// </summary>
    public class Finais128FotoPlayTests
    {
        private const int VideoFps = 20;

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Finais128_video()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_F128_DIR");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            foreach (var item in (System.Environment.GetEnvironmentVariable("BENTO_F128_LIST") ?? "").Split(','))
                if (item.Length > 0) yield return Run(dir, item);
        }

        private IEnumerator Run(string dir, string item)
        {
            var parts = item.Split(':');
            var story = parts[0];
            var scene = parts.Length > 2;
            var id = parts[parts.Length - 1];
            Hud109Tela.SetSize(1024, 768);
            for (var i = 0; i < 20; i++) yield return null;
            var levels = LevelLoader.Levels(story);
            var app = GameApp.Create(new MemorySaveStore(), story, levels);
            yield return null;
            app.Play(0, ViewMode.Screen);
            Time.captureFramerate = VideoFps;
            var log = new StringBuilder();
            CutsceneDirector director = null;
            System.Func<bool> playing;
            System.Func<string> clipNow, who;
            System.Func<float> elapsed;
            if (scene)
            {
                var book = CutsceneBook.FromJson(Resources.Load<TextAsset>(Cutscene.Path(story))?.text);
                var def = book.Find(id);
                app.Enter(def.level);
                for (var i = 0; i < 40; i++) yield return null;
                director = Object.FindFirstObjectByType<CutsceneDirector>();
                director.Play(id);
                playing = () => director.Current != null;
                clipNow = () => director.SpeakingClip;
                who = () => director.Speaker;
                elapsed = () => director.Elapsed;
            }
            else
            {
                app.ReplayFilm(id, null);
                playing = () => app.Films.Playing;
                clipNow = () => app.Films.SpeakingClip;
                who = () => app.Films.Speaker;
                elapsed = () => app.Films.Elapsed;
            }
            // Cena de fase espera a fala da fase acabar antes de começar: não grava a espera.
            for (var i = 0; i < (scene ? 1500 : 160) && !playing(); i++) yield return null;
            log.AppendLine($"F128 {id} tocando={playing()}");
            var tag = id + "-video";
            var frame = 0;
            var stride = int.TryParse(System.Environment.GetEnvironmentVariable("BENTO_F128_STRIDE"), out var sv) && sv > 1 ? sv : 1;   // grava 1 quadro a cada stride (folhas de contato)
            string clip = null, cena = null;
            var returning = false;
            while (playing())
            {
                yield return null;
                if (director != null && (director.Current?.id != cena || director.Returning != returning))
                {
                    cena = director.Current?.id;
                    returning = director.Returning;
                    log.AppendLine($"cena {cena ?? "nenhuma"} voltando={returning} no quadro {frame} ({director.Elapsed:0.00} s)");
                }
                var now = clipNow();
                if (now != clip)
                {
                    clip = now;
                    if (clip != null) log.AppendLine($"fala {clip} em {elapsed():0.00} s ({who()})");
                }
                if (frame % stride == 0)
                {
                    var cam = app.Game.Camera.Camera.transform;
                    // Diagnóstico da câmera: onde está e o que há logo na frente da lente (parede colada).
                    var hit = Physics.Raycast(cam.position, cam.forward, out var rh, 40f, ~0, QueryTriggerInteraction.Ignore);
                    log.AppendLine($"cam {frame:0000} pos={cam.position:0.0} frente={(hit ? rh.collider.name + "@" + rh.distance.ToString("0.0") + " caixa=" + rh.collider.bounds.center.ToString("0.0") + rh.collider.bounds.size.ToString("0.0") + " pai=" + (rh.collider.transform.parent != null ? rh.collider.transform.parent.name : "-") : "livre")}");
                    Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(dir, $"{tag}-{frame:0000}.ppm"));
                }
                frame++;
            }
            for (var i = 0; i < VideoFps; i++)
            {
                if (frame % stride == 0) Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(dir, $"{tag}-{frame:0000}.ppm"));
                frame++;
                yield return null;
            }
            log.AppendLine($"quadros={frame}");
            File.WriteAllText(Path.Combine(dir, tag + "-linha.txt"), log.ToString());
            Time.captureFramerate = 0;
            Object.Destroy(app.gameObject);
            yield return null;
            yield return null;
        }
    }
}
