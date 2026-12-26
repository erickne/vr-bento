using System.Collections;
using System.Collections.Generic;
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
    /// Fotos das trocas de tela (cartão 122): para cada jeito, quatro quadros (começo, fechando, abrindo, fim) e um da tela coberta,
    /// sobre uma fase de verdade. Só roda com BENTO_TRANSICAO_FOTOS=pasta (sem ela, passa em branco). Não afirma nada: serve para olhar.
    /// </summary>
    public class Transicao122FotoPlayTests
    {
        private const int W = 1600, H = 800;
        private const string Story = "nave-do-bipe";
        private const string Level = "floresta-1";

        private static readonly (string Name, TransitionKind Kind, bool Goggles)[] Rows =
        {
            ("menu", TransitionKind.Menu, false),
            ("iris", TransitionKind.Iris, false),
            ("respawn", TransitionKind.Respawn, false),
            ("cena", TransitionKind.Cut, false),
            ("chefao", TransitionKind.Boss, false),
            ("oculos", TransitionKind.Fade, true),
        };

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Transicao122_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_TRANSICAO_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            Abertura107Tela.SetSize(W, H);
            for (var i = 0; i < 20; i++) yield return null;

            var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(Level);
            app.Story.Advance(999f);
            yield return new WaitForSeconds(2f);
            var game = app.Game;
            game.Player.Frozen = true;
            yield return new WaitForSeconds(0.5f);
            var t = game.Transition;
            t.Enabled = true;
            t.Manual = true;
            var log = new StringBuilder();
            log.AppendLine($"tela {Screen.width}x{Screen.height}");

            foreach (var row in Rows)
            {
                t.ForceGoggles = row.Goggles;
                var focus = TransitionFocus.OfPlayer(game);
                log.AppendLine($"{row.Name}: foco {focus.x:0.00},{focus.y:0.00}");
                Assert.IsTrue(t.Run(row.Kind, () => { }, null, focus, () => TransitionFocus.OfPlayer(game)));
                t.Step(0f);
                yield return null;
                Shoot(app, dir, row.Name, "1-comeco");
                var n = 0;
                while (t.Running && !(t.Phase == ScreenTransition.PhaseKind.Closing && t.Progress >= 0.5f) && n++ < 500) t.Step(0.016f);
                yield return null;
                Shoot(app, dir, row.Name, "2-fechando");
                n = 0;
                while (t.Running && t.Phase != ScreenTransition.PhaseKind.Covered && n++ < 500) t.Step(0.016f);
                t.Step(0f);
                yield return null;
                Shoot(app, dir, row.Name, "5-coberta");
                n = 0;
                while (t.Running && !(t.Phase == ScreenTransition.PhaseKind.Opening && t.Progress >= 0.5f) && n++ < 500) t.Step(0.016f);
                yield return null;
                Shoot(app, dir, row.Name, "3-abrindo");
                n = 0;
                while (t.Running && n++ < 500) t.Step(0.016f);
                yield return null;
                Shoot(app, dir, row.Name, "4-fim");
                log.AppendLine($"{row.Name}: acabou={!t.Running} relogioLivre={IntroClock.ScreenReady} holds={IntroClock.Holds}");
            }
            File.WriteAllText(Path.Combine(dir, "transicoes-log.txt"), log.ToString());
            Object.Destroy(app.gameObject);
            yield return null;
        }

        // A tela do jogo mais as telas por cima (a nossa é a mais alta) numa foto PPM.
        private static void Shoot(GameApp app, string dir, string row, string frame)
        {
            var camera = app.Game.Camera.Camera;
            int width = Screen.width, height = Screen.height;
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            var moved = new List<Canvas>();
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay || !canvas.gameObject.activeInHierarchy) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f + 0.001f * (1000 - canvas.sortingOrder);
                moved.Add(canvas);
            }
            Canvas.ForceUpdateCanvases();
            app.Game.Transition.Step(0f);   // redesenha já no tamanho do canvas de foto
            Canvas.ForceUpdateCanvases();
            camera.Render();
            foreach (var canvas in moved) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            camera.targetTexture = null;
            RenderTexture.active = null;
            var pixels = image.GetPixels32();
            using (var file = new FileStream(Path.Combine(dir, $"{row}-{frame}.ppm"), FileMode.Create))
            {
                var header = Encoding.ASCII.GetBytes($"P6\n{width} {height}\n255\n");
                file.Write(header, 0, header.Length);
                var line = new byte[width * 3];
                for (var y = height - 1; y >= 0; y--)
                {
                    for (var x = 0; x < width; x++) { var p = pixels[y * width + x]; line[x * 3] = p.r; line[x * 3 + 1] = p.g; line[x * 3 + 2] = p.b; }
                    file.Write(line, 0, line.Length);
                }
            }
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
        }
    }
}
