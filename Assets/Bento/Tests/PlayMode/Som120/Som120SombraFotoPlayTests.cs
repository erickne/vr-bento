using System.Collections;
using System.IO;
using System.Text;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos das sombras do cartão 120 com a qualidade do iOS (Medium). Só roda com BENTO_SOMBRA_FOTOS=pasta;
    /// BENTO_SOMBRA_TAG (antes ou depois) dá o prefixo dos arquivos. Fotografa o título (robôs) e algumas fases
    /// (floresta de dia, caverna com tochas, arena de chefe, vulcão) e escreve as luzes e a qualidade vistas em cada uma.
    /// </summary>
    public class Som120SombraFotoPlayTests
    {
        private const int W = 2048, H = 1536;
        private const int IosQuality = 2;   // PerPlatformDefaultQuality do iPhone/iPad
        private static readonly string[] Levels = { "floresta-2", "caverna-1", "caverna-6", "vulcao-1" };

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Som120_fotos_das_sombras()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_SOMBRA_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            var tag = System.Environment.GetEnvironmentVariable("BENTO_SOMBRA_TAG");
            if (string.IsNullOrEmpty(tag)) tag = "depois";
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var keepQuality = QualitySettings.GetQualityLevel();
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            QualitySettings.SetQualityLevel(IosQuality, true);
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            var log = new StringBuilder();
            log.AppendLine("Cartão 120, sombras com qualidade " + QualitySettings.names[IosQuality] + " (" + tag + ")");
            Abertura107Tela.SetSize(W, H);
            for (var i = 0; i < 6; i++) yield return null;

            var app = GameApp.Create(new MemorySaveStore());
            yield return null;
            var stage = app.Title.Stage;
            while (stage.Intro) yield return null;
            for (var i = 0; i < 10; i++) yield return null;
            yield return new WaitForSeconds(0.5f);
            Describe(log, "titulo", stage.Camera);
            Shoot(stage.Camera, Path.Combine(dir, tag + "-titulo.ppm"));
            for (var i = 0; i < 3; i++)
            {
                var v = stage.PedestalViewport(i);
                log.AppendLine($"pos titulo robo{i} {v.x * W:0},{(1f - v.y) * H:0}");
            }

            app.Play(0, ViewMode.Screen);
            foreach (var level in Levels)
            {
                app.Enter(level);
                app.Story.Advance(999f);
                for (var i = 0; i < 20; i++) yield return null;
                yield return new WaitForSeconds(1.2f);
                var cam = app.Game.Camera.Camera;
                Describe(log, level, cam);
                var p = cam.WorldToScreenPoint(app.Game.Player.Body.position + Vector3.up * 0.5f);
                log.AppendLine($"pos {level} jogador {p.x:0},{H - p.y:0}");
                Shoot(cam, Path.Combine(dir, tag + "-" + level + ".ppm"));
            }
            // De volta ao título depois de uma fase: a fase fica carregada atrás, com o sol dela (é o caso do aparelho).
            typeof(GameApp).GetMethod("ShowTitle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(app, null);
            yield return null;
            while (stage.Intro) yield return null;
            yield return new WaitForSeconds(0.8f);
            Describe(log, "titulo-depois-da-fase", stage.Camera);
            Shoot(stage.Camera, Path.Combine(dir, tag + "-titulo-depois-da-fase.ppm"));
            File.WriteAllText(Path.Combine(dir, tag + "-luzes.txt"), log.ToString());
            Object.Destroy(app.gameObject);
            QualitySettings.SetQualityLevel(keepQuality, true);
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
            yield return null;
        }

        // Quais luzes existem e como a sombra está configurada (o que decide se o desenho fica limpo).
        private static void Describe(StringBuilder log, string shot, Camera cam)
        {
            log.AppendLine($"[{shot}] cam near={cam.nearClipPlane} far={cam.farClipPlane} aa={QualitySettings.antiAliasing}"
                           + $" sombras={QualitySettings.shadows} res={QualitySettings.shadowResolution} proj={QualitySettings.shadowProjection}"
                           + $" cascatas={QualitySettings.shadowCascades} dist={QualitySettings.shadowDistance} nearOffset={QualitySettings.shadowNearPlaneOffset}");
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.isActiveAndEnabled)
                    log.AppendLine($"  luz {l.name} {l.type} sombra={l.shadows} forca={l.shadowStrength:0.00} bias={l.shadowBias:0.000} normal={l.shadowNormalBias:0.000}"
                                   + $" res={l.shadowResolution} perto={l.shadowNearPlane:0.00} alcance={l.range:0.0} int={l.intensity:0.00}");
        }

        private static void Shoot(Camera cam, string path)
        {
            var aa = Mathf.Max(1, QualitySettings.antiAliasing);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = aa };
            rt.Create();
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            var plain = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(rt, plain);
            var keep = RenderTexture.active;
            RenderTexture.active = plain;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = keep;
            var px = tex.GetPixels32();
            using (var file = new FileStream(path, FileMode.Create))
            {
                var header = Encoding.ASCII.GetBytes($"P6\n{W} {H}\n255\n");
                file.Write(header, 0, header.Length);
                var row = new byte[W * 3];
                for (var y = H - 1; y >= 0; y--)
                {
                    for (var x = 0; x < W; x++) { var c = px[y * W + x]; row[x * 3] = c.r; row[x * 3 + 1] = c.g; row[x * 3 + 2] = c.b; }
                    file.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(tex);
            rt.Release(); plain.Release(); Object.Destroy(rt); Object.Destroy(plain);
            if (cam.GetComponent<Camera>() != null) cam.ResetAspect();
        }
    }
}
