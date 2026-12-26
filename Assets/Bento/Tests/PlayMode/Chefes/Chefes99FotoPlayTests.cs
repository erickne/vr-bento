using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos das arenas do cartão 99 (precisa de placa de vídeo): de cima e pela câmera do jogo, chegando no portão.
    /// Só roda com BENTO_CHEFES99=pasta (sem ela, passa sem fazer nada).
    /// </summary>
    public class Chefes99FotoPlayTests
    {
        private const int Width = 1200, Height = 900;   // px de cada foto
        private const float TopM = 34f;                  // altura da foto de cima
        private const float ApproachM = 6f;              // a criança fica tanto fora do portão

        [UnityTest]
        public IEnumerator Chefes99_fotos_das_arenas()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_CHEFES99");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            foreach (var entry in Chefes99PlayTests.Placed)
            {
                var slash = entry.IndexOf('/');
                var story = entry.Substring(0, slash);
                var level = entry.Substring(slash + 1);
                var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(level);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(2f);
                var game = app.Game;
                var cam = game.Camera.Camera;
                var arena = game.LevelRoot.GetComponentInChildren<Arena>();
                if (arena != null)
                {
                    var t = arena.transform;
                    var gate = t.position + t.forward * arena.Radius;
                    game.Player.Teleport(gate + t.forward * ApproachM, Quaternion.LookRotation(-t.forward).eulerAngles.y);
                    yield return new WaitForSeconds(1.5f);
                    Shoot(cam, cam.transform.position, cam.transform.position + cam.transform.forward, Path.Combine(dir, $"{level}-jogo.ppm"));
                    var eye = t.position + t.forward * 6f + Vector3.up * TopM;
                    Shoot(cam, eye, t.position, Path.Combine(dir, $"{level}-cima.ppm"));
                }
                else Debug.Log($"CHEFES99 {level}: sem arena");
                Object.Destroy(app.gameObject);
                yield return null;
            }
        }

        private static void Shoot(Camera camera, Vector3 eye, Vector3 at, string path)
        {
            var t = camera.transform;
            var keepPos = t.position; var keepRot = t.rotation;
            t.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.aspect = Width / (float)Height;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            camera.targetTexture = null;
            camera.ResetAspect();
            RenderTexture.active = null;
            // PPM (sem o módulo de imagem do Unity): cabeçalho e as linhas de cima para baixo.
            var pixels = image.GetPixels32();
            using (var file = new FileStream(path, FileMode.Create))
            {
                var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{Width} {Height}\n255\n");
                file.Write(header, 0, header.Length);
                var row = new byte[Width * 3];
                for (var y = Height - 1; y >= 0; y--)
                {
                    for (var x = 0; x < Width; x++)
                    {
                        var c = pixels[y * Width + x];
                        row[x * 3] = c.r; row[x * 3 + 1] = c.g; row[x * 3 + 2] = c.b;
                    }
                    file.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
            t.SetPositionAndRotation(keepPos, keepRot);
        }
    }
}
