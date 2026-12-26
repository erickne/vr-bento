using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using Bento.Mechanics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos de antes e depois do estilo (cartão 70): monta cada fase com o visual antigo (A) e de novo com o estilo
    /// (B), das mesmas câmeras, e mede peças, triângulos e materiais. Só roda com BENTO_PREVIEW=pasta de saída;
    /// BENTO_PREVIEW_LEVELS troca a lista ("historinha/fase,historinha/fase").
    /// </summary>
    public class EstiloPreviewPlayTests
    {
        private const int Width = 1200, Height = 900;   // px de cada foto
        private const int Samples = 4;                  // suavização de borda (a mesma do óculos)
        private const int MaxZones = 2;                 // zonas de clima fotografadas por fase
        private const float ZoneWaitS = 1.8f;           // a mistura do clima da zona leva 1 s
        private const string DefaultLevels =
            "nave-do-bipe/floresta-1,nave-do-bipe/caverna-1,nave-do-bipe/vulcao-1,nave-do-bipe/gelo-1,playground/amostra-visual";

        [UnityTest]
        public IEnumerator Estilo_previa_antes_e_depois()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_PREVIEW");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var list = System.Environment.GetEnvironmentVariable("BENTO_PREVIEW_LEVELS");
            if (string.IsNullOrEmpty(list)) list = DefaultLevels;

            foreach (var entry in list.Split(','))
            {
                var parts = entry.Trim().Split('/');
                var story = parts[0];
                var level = parts[1];
                var levels = story == "playground" ? new[] { level } : LevelLoader.Levels(story);
                var app = GameApp.Create(new MemorySaveStore(), story, levels);
                yield return null;
                app.Play(0, ViewMode.Screen);
                foreach (var (off, tag) in new[] { (true, "A"), (false, "B") })
                {
                    ToyLook.Off = off;
                    app.Enter(level);
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(2f);
                    var game = app.Game;
                    game.Player.Frozen = true;
                    yield return new WaitForSeconds(0.3f);
                    var views = Views(game);
                    for (var i = 0; i < views.Length; i++)
                        Shoot(game.Camera.Camera, views[i], Path.Combine(dir, $"{level}-{i}-{tag}.ppm"));
                    var cam = game.Camera.Camera;
                    var keepPos = cam.transform.position; var keepRot = cam.transform.rotation;
                    cam.transform.SetPositionAndRotation(views[3].eye, Quaternion.LookRotation(views[3].at - views[3].eye));
                    Debug.Log($"PREVIA {level} {(off ? "hoje" : "proposta")}: {StyleMeter.Measure(game.LevelRoot, cam, 30)}");
                    cam.transform.SetPositionAndRotation(keepPos, keepRot);
                    game.Player.Frozen = false;
                    // Cartão 77: também de dentro das zonas de clima (caverna, mina, masmorra), onde a luz muda.
                    var zones = game.LevelRoot.GetComponentsInChildren<MoodZone>();
                    for (var z = 0; z < Mathf.Min(MaxZones, zones.Length); z++)
                    {
                        game.Player.Teleport(zones[z].transform.position + Vector3.up * 0.4f, zones[z].transform.eulerAngles.y);
                        yield return new WaitForSeconds(ZoneWaitS);
                        game.Player.Frozen = true;
                        var p = game.Player.Center;
                        var gameCam = game.Camera.Camera.transform;
                        var fwd = Vector3.ProjectOnPlane(gameCam.forward, Vector3.up).normalized;
                        if (fwd.sqrMagnitude < 0.5f) fwd = Vector3.forward;
                        Shoot(game.Camera.Camera, (gameCam.position, gameCam.position + gameCam.forward), Path.Combine(dir, $"{level}-z{z}-0-{tag}.ppm"));
                        Shoot(game.Camera.Camera, (p - fwd * 3.2f + Vector3.up * 1.4f, p + fwd * 3f), Path.Combine(dir, $"{level}-z{z}-1-{tag}.ppm"));
                        game.Player.Frozen = false;
                    }
                }
                ToyLook.Off = false;
                Object.Destroy(app.gameObject);
                yield return null;
            }
        }

        // Câmera do jogo (atrás da criança), meia altura perto dela, de perto, e a fase toda de cima.
        private static (Vector3 eye, Vector3 at)[] Views(GameContext game)
        {
            var cam = game.Camera.Camera.transform;
            var p = game.Player.Center;
            var forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.5f) forward = Vector3.forward;
            var side = Vector3.Cross(Vector3.up, forward);
            var ground = game.LevelRoot.Find("Tops").GetComponent<Renderer>().bounds;
            return new[]
            {
                (cam.position, cam.position + cam.forward),
                (p - forward * 5f + side * 2.5f + Vector3.up * 2.2f, p + forward * 4f),
                (p - forward * 2.6f + side * 1.6f + Vector3.up * 0.6f, p + Vector3.up * 0.2f),
                (ground.center + new Vector3(0f, 26f, -26f), ground.center),
            };
        }

        // PPM: o módulo de PNG não está no projeto; a folha converte depois.
        private static void WritePpm(Texture2D image, string path)
        {
            var pixels = image.GetPixels32();
            using var file = new FileStream(path, FileMode.Create);
            var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{image.width} {image.height}\n255\n");
            file.Write(header, 0, header.Length);
            var row = new byte[image.width * 3];
            for (var y = image.height - 1; y >= 0; y--)
            {
                for (var x = 0; x < image.width; x++)
                {
                    var c = pixels[y * image.width + x];
                    row[x * 3] = c.r; row[x * 3 + 1] = c.g; row[x * 3 + 2] = c.b;
                }
                file.Write(row, 0, row.Length);
            }
        }

        private static void Shoot(Camera camera, (Vector3 eye, Vector3 at) view, string path)
        {
            var t = camera.transform;
            var keepPos = t.position; var keepRot = t.rotation; var keepFov = camera.fieldOfView;
            t.position = view.eye;
            t.rotation = Quaternion.LookRotation(view.at - view.eye);
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = Samples };
            camera.targetTexture = target;
            camera.aspect = Width / (float)Height;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            camera.targetTexture = null;
            camera.ResetAspect();
            RenderTexture.active = null;
            WritePpm(image, path);
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
            t.SetPositionAndRotation(keepPos, keepRot);
            camera.fieldOfView = keepFov;
        }
    }
}
