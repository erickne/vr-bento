using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos e linha do tempo do cartão 117, imitando o aparelho: qualidade do iOS (Medium, sem MSAA na tela), tela
    /// pequena no começo, um quadro travado de 2 s logo depois de abrir. "antes" = o palco numa textura de até 1600 px
    /// esticada na tela (o caminho velho); "depois" = o palco direto na tela. Só roda com BENTO_PALCO_FOTOS=pasta.
    /// </summary>
    public class Palco117FotoPlayTests
    {
        private const int W = 2048, H = 1536;
        private const int OldMaxWidth = 1600, OldSamples = 2;   // o caminho velho (TitleStage antes do cartão 117)
        private const int IosQuality = 2;                       // PerPlatformDefaultQuality do iPhone/iPad
        private const int HitchMs = 2000;

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Palco117_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_PALCO_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var keepQuality = QualitySettings.GetQualityLevel();
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            QualitySettings.SetQualityLevel(IosQuality, true);
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            var log = new StringBuilder();
            log.AppendLine("Cartão 117, linha do tempo emulando o aparelho (editor): qualidade " + QualitySettings.names[IosQuality]
                           + " aa=" + QualitySettings.antiAliasing + ", tela começa 320x240, quadro travado de " + HitchMs + " ms logo depois do título.");

            Abertura107Tela.SetSize(320, 240);
            for (var i = 0; i < 4; i++) yield return null;
            var app = GameApp.Create(new MemorySaveStore());
            yield return null;                      // Start: o título aparece e a entrada é pedida
            var stage = app.Title.Stage;
            var t0 = Time.realtimeSinceStartup;
            var f0 = Time.frameCount;
            log.AppendLine($"título pedido: q={f0} t={t0:0.000} tela={Screen.width}x{Screen.height} palco alvo={(stage.Camera.targetTexture == null ? "tela" : "textura")} aspecto={stage.Camera.aspect:0.000}");
            Thread.Sleep(HitchMs);                  // o primeiro desenho do aparelho (shaders, malhas)
            var naive = 0f;                         // relógio sem cuidado (antes do 0ddabef): soma do unscaledDeltaTime
            var naiveEnd = -1f;
            var sized = false;
            while (Time.realtimeSinceStartup - t0 < 6f)
            {
                yield return null;
                naive += Time.unscaledDeltaTime;
                if (naiveEnd < 0f && naive >= TitleStage.IntroSeconds) naiveEnd = Time.realtimeSinceStartup - t0;
                if (!sized && Time.realtimeSinceStartup - t0 > 3f) { sized = true; Abertura107Tela.SetSize(W, H); }
                log.AppendLine($"q={Time.frameCount - f0,4} real={Time.realtimeSinceStartup - t0:0.000} dt={Time.unscaledDeltaTime:0.000}"
                               + $" relogioIngenuo={naive:0.000}{(naive >= TitleStage.IntroSeconds ? "(acabou)" : "")} entradaDoTitulo={(stage.Intro ? "andando" : "acabou")}"
                               + $" tela={Screen.width}x{Screen.height} aspectoPalco={stage.Camera.aspect:0.000}");
                if (!stage.Intro && naiveEnd >= 0f && Time.realtimeSinceStartup - t0 > 3.6f) break;
            }
            log.AppendLine($"RESUMO título: o relógio ingênuo acabaria a entrada {naiveEnd:0.00} s depois de pedida (o quadro travado a comia inteira);"
                           + " o IntroClock só começa a contar depois do travado e a mostra inteira.");

            for (var i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(W, Screen.width, "o editor não trocou o tamanho da tela");
            foreach (var tier in new[] { Grafico.Level.Completo, Grafico.Level.Off })
            {
                Grafico.Tier = tier;
                for (var i = 0; i < 8; i++) yield return null;
                yield return new WaitForSeconds(0.3f);
                var tag = tier == Grafico.Level.Completo ? "completo" : "off";
                var game = app.Game.Camera.Camera;
                WritePpm(After(game, stage.Camera, false), Path.Combine(dir, $"depois-{tag}.ppm"));
                WritePpm(Before(stage.Camera, tier), Path.Combine(dir, $"antes-{tag}.ppm"));
                WritePpm(After(game, stage.Camera, true), Path.Combine(dir, $"depois-ui-{tag}.ppm"));
                for (var i = 0; i < 3; i++)
                {
                    var v = stage.PedestalViewport(i);
                    log.AppendLine($"foto {tag}: pedestal {i} na tela em ({v.x * W:0},{(1f - v.y) * H:0}) px (de cima)");
                }
            }
            Object.Destroy(app.gameObject);
            yield return null; yield return null;

            // Cenas de história: um quadro travado de 2 s logo no começo da cena.
            log.AppendLine();
            log.AppendLine("Cena de história (CutsceneDirector), quadro travado de 2 s no começo:");
            var g = TestKit.Game(out var player, out _, Vector3.zero);
            var root = new GameObject("Palco117Cena");
            var d = CutsceneDirector.Create(g, root.transform);
            d.TextLoader = _ => null; d.ClipLoader = _ => null;
            d.UseBook(new CutsceneBook
            {
                story = "teste",
                scenes = new[] { new CutsceneDef { id = "s1", level = "t", trigger = Cutscene.MissionEnd, mission = "m", seconds = 4f,
                    shots = new[] { new CutsceneShot { type = Cutscene.ShotHero, target = "hero", seconds = 1f } } } }
            }, "teste");
            d.UseLevel("t", null);
            d.Play("s1");
            for (var i = 0; !d.Playing && i < 200; i++) yield return null;
            var s0 = Time.realtimeSinceStartup;
            var oldClock = 0f;   // o relógio de antes: Time.deltaTime (o Unity corta em 0,333 s)
            Thread.Sleep(HitchMs);
            for (var i = 0; i < 12; i++)
            {
                yield return null;
                oldClock += Time.deltaTime;
                log.AppendLine($"cena q={i + 1,2} real={Time.realtimeSinceStartup - s0:0.000} deltaTime={Time.deltaTime:0.000} relogioAntigo={oldClock:0.000} relogioNovo={d.Elapsed:0.000}");
            }
            d.Clear();
            Object.Destroy(root);
            Object.Destroy(g.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);

            // Historinha da abertura (StoryCard): o mesmo travado.
            log.AppendLine();
            log.AppendLine("Historinha da abertura (StoryCard), quadro travado de 2 s no começo:");
            var cardRoot = new GameObject("Palco117Card");
            var card = StoryCard.Create(cardRoot.transform);
            card.PlayIntro(() => { });
            yield return null;
            var c0 = Time.realtimeSinceStartup;
            var cardOld = 0f;
            Thread.Sleep(HitchMs);
            for (var i = 0; i < 8; i++)
            {
                yield return null;
                cardOld += Time.unscaledDeltaTime;
                log.AppendLine($"historinha q={i + 1,2} real={Time.realtimeSinceStartup - c0:0.000} relogioIngenuo={cardOld:0.000} relogioDaCena={card.Elapsed:0.000}");
            }
            Object.Destroy(cardRoot);

            File.WriteAllText(Path.Combine(dir, "intro-linha-do-tempo.txt"), log.ToString());
            QualitySettings.SetQualityLevel(keepQuality, true);
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
            yield return null;
        }

        // Depois: a câmera do jogo e o palco desenham na "tela" (uma textura do tamanho dela com o MSAA da qualidade).
        private static RenderTexture After(Camera game, Camera stage, bool ui)
        {
            var aa = Mathf.Max(1, QualitySettings.antiAliasing);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = aa };
            rt.Create();
            game.targetTexture = rt; game.Render(); game.targetTexture = null;
            var moved = new List<Canvas>();
            if (ui)
                foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay || !canvas.gameObject.activeInHierarchy) continue;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = stage;
                    canvas.planeDistance = 1f + 0.0005f * (200 - canvas.sortingOrder);
                    moved.Add(canvas);
                }
            Canvas.ForceUpdateCanvases();
            stage.targetTexture = rt; stage.Render(); stage.targetTexture = null;
            foreach (var canvas in moved) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            stage.ResetAspect();
            return rt;
        }

        // Antes: o palco numa textura de no máximo 1600 px (1024 no Off), 2x MSAA, esticada na tela com filtro suave (RawImage).
        private static RenderTexture Before(Camera stage, Grafico.Level tier)
        {
            var w = Mathf.Min(W, tier == Grafico.Level.Off ? 1024 : OldMaxWidth);
            var h = Mathf.RoundToInt(w * (float)H / W);
            var small = PreviewShot.Create("Antes", w, h, OldSamples);
            stage.targetTexture = small; stage.aspect = (float)w / h; stage.Render(); stage.targetTexture = null;
            stage.ResetAspect();
            var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.Create();
            Graphics.Blit(small, rt);
            PreviewShot.Release(small);
            return rt;
        }

        private static void WritePpm(RenderTexture rt, string path)
        {
            var keep = RenderTexture.active;
            var plain = rt;
            if (rt.antiAliasing > 1)
            {
                plain = new RenderTexture(rt.width, rt.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(rt, plain);
            }
            RenderTexture.active = plain;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = keep;
            var px = tex.GetPixels32();
            using (var file = new FileStream(path, FileMode.Create))
            {
                var header = Encoding.ASCII.GetBytes($"P6\n{rt.width} {rt.height}\n255\n");
                file.Write(header, 0, header.Length);
                var row = new byte[rt.width * 3];
                for (var y = rt.height - 1; y >= 0; y--)
                {
                    for (var x = 0; x < rt.width; x++) { var p = px[y * rt.width + x]; row[x * 3] = p.r; row[x * 3 + 1] = p.g; row[x * 3 + 2] = p.b; }
                    file.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(tex);
            if (plain != rt) { plain.Release(); Object.Destroy(plain); }
            rt.Release(); Object.Destroy(rt);
        }
    }
}
