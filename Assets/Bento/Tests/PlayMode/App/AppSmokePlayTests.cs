using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>O jogo inteiro liga, abre o parquinho e roda alguns segundos sem erro.</summary>
    public class AppSmokePlayTests
    {
        [UnityTest]
        public IEnumerator Jogo_liga_e_abre_o_parquinho()
        {
            new PlayerPrefsSaveStore().Delete(0);
            var app = GameApp.Create();
            var completed = 0;
            app.Game.Events.Subscribe<LevelCompleted>(_ => completed++);
            yield return new WaitForSeconds(2f);

            var game = app.Game;
            Assert.IsNotNull(game.Player, "sem personagem");
            Assert.IsNotNull(game.Camera, "sem câmera");
            Assert.IsNotNull(game.LevelRoot, "sem nível");
            Assert.IsTrue(game.Player.Grounded, "a criança deveria estar no chão");
            Assert.Greater(game.Player.Body.position.y, -0.5f, "a criança caiu do nível");
            Assert.AreEqual(0, completed);

            // Entregar o que a missão pede termina o nível.
            game.Events.Publish(new Collected { Kind = "nut", Amount = 5 });
            game.Events.Publish(new CreatureDelivered { Species = "fox" });
            game.Events.Publish(new CreatureDelivered { Species = "bunny" });
            game.Events.Publish(new Collected { Kind = "gear", Amount = 3 });
            yield return null;
            Assert.AreEqual(1, completed);

            // Com BENTO_SHOT=arquivo.ppm, grava o que a câmera vê (para revisão visual fora do teste).
            var shot = System.Environment.GetEnvironmentVariable("BENTO_SHOT");
            if (!string.IsNullOrEmpty(shot)) Capture(game.Camera.Camera, shot);

            new PlayerPrefsSaveStore().Delete(0);
            Object.Destroy(app.gameObject);
            yield return null;
        }

        private static void Capture(Camera camera, string path)
        {
            const int width = 1600, height = 900;
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            camera.targetTexture = null;
            RenderTexture.active = null;

            var pixels = image.GetPixels32();
            using var file = new FileStream(path, FileMode.Create);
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
            Object.Destroy(image);
            target.Release();
        }
    }
}
