using System.Collections;
using System.Collections.Generic;
using System.IO;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos do cartão 127 no iPad (2360x1640): tela de início, escolha da dificuldade, modo estrela (Viagem ao espaço)
    /// e a área dos pais com as telas dela. Só roda com BENTO_TELAS_FOTOS=pasta (sem ela, passa em branco).
    /// </summary>
    public class Telas127FotoPlayTests
    {
        private const int W = 2360, H = 1640;

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Telas127_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_TELAS_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            Hud109Tela.SetSize(W, H);
            for (var i = 0; i < 20; i++) yield return null;

            // Perfil 0 já jogou a nave (dificuldade já escolhida); perfil 1 é novo.
            var store = new MemorySaveStore();
            var levels = LevelLoader.Levels("nave-do-bipe");
            store.Save(0, new SaveData { story = "nave-do-bipe", level = levels[2], completedLevels = new[] { levels[0], levels[1] } });
            Difficulty.Save(store, 0, DifficultyLevel.Normal);
            Difficulty.SaveCounter(store, 0, Difficulty.GuideKind, 1);
            var pad = InputSystem.AddDevice<Gamepad>();

            var app = GameApp.Create(store);
            yield return new WaitForSeconds(4f);
            Shoot(app, dir, "inicio");

            // Dificuldade: o perfil novo aperta jogar e cai na escolha (só na primeira vez).
            app.Title.Select(1);
            yield return new WaitForSeconds(0.8f);
            app.Title.PlayButton.onClick.Invoke();
            yield return new WaitForSeconds(1.2f);
            app.DifficultyScreen.Pick(DifficultyLevel.Normal);
            yield return new WaitForSeconds(0.6f);
            Shoot(app, dir, "dificuldade");
            app.DifficultyScreen.BackButton.onClick.Invoke();
            yield return new WaitForSeconds(1.2f);

            // Historinha: o perfil 0 (que já escolheu a dificuldade) aperta jogar e escolhe entre a nave e o espaço.
            app.Title.Select(0);
            yield return new WaitForSeconds(0.8f);
            app.Title.PlayButton.onClick.Invoke();
            yield return new WaitForSeconds(1.2f);
            Shoot(app, dir, "historia");
            app.StoryScreen.BackButton.onClick.Invoke();
            yield return new WaitForSeconds(1.2f);

            // Modo estrela: os robôs da Viagem ao espaço nos pedestais.
            app.Title.SelectStory("espaco");
            yield return new WaitForSeconds(2.5f);
            Shoot(app, dir, "estrela");
            app.Title.SelectStory("nave-do-bipe");
            yield return new WaitForSeconds(1f);

            // Área dos pais e as telas dela.
            app.Title.Parents.Open();
            yield return new WaitForSeconds(0.8f);
            Shoot(app, dir, "configuracoes");
            // Rola até o fim (perfis): o apagar fica lá embaixo.
            app.Title.Parents.Scroll.verticalNormalizedPosition = 0f;
            yield return new WaitForSeconds(0.3f);
            app.Title.Parents.DeleteButton(0).onClick.Invoke();
            yield return new WaitForSeconds(0.4f);
            Shoot(app, dir, "configuracoes-apagar");
            app.Title.Parents.CalibrateButton.onClick.Invoke();
            yield return new WaitForSeconds(0.8f);
            Shoot(app, dir, "configuracoes-joystick");

            InputSystem.RemoveDevice(pad);
            Object.Destroy(app.gameObject);
            yield return null;
            yield return null;
        }

        // Foto com o palco do título por baixo (a câmera dele desenha por cima da do jogo) e as telas por cima.
        private static void Shoot(GameApp app, string dir, string name)
        {
            var stage = app.Title.Stage != null && app.Title.Stage.gameObject.activeInHierarchy ? app.Title.Stage.Camera : null;
            var camera = stage != null ? stage : app.Game.Camera.Camera;
            var path = Path.Combine(dir, name + ".ppm");
            int width = Screen.width, height = Screen.height;
            var target = new RenderTexture(width, height, 24);
            var game = app.Game.Camera.Camera;
            if (stage != null)
            {
                game.targetTexture = target;
                game.Render();
                game.targetTexture = null;
            }
            camera.targetTexture = target;
            var moved = new List<Canvas>();
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay || !canvas.gameObject.activeInHierarchy) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 0.05f + 0.0005f * (400 - canvas.sortingOrder);
                moved.Add(canvas);
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            foreach (var canvas in moved) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            camera.targetTexture = null;
            RenderTexture.active = null;
            var pixels = image.GetPixels32();
            using (var file = new FileStream(path, FileMode.Create))
            {
                var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{width} {height}\n255\n");
                file.Write(header, 0, header.Length);
                var row = new byte[width * 3];
                for (var y = height - 1; y >= 0; y--)
                {
                    for (var x = 0; x < width; x++)
                    {
                        var p = pixels[y * width + x];
                        row[x * 3] = p.r; row[x * 3 + 1] = p.g; row[x * 3 + 2] = p.b;
                    }
                    file.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
        }
    }
}
