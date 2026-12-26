using System.Collections;
using System.Collections.Generic;
using System.IO;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos, custo e vídeo do gráfico novo (cartão 90): cada fase com o visual de hoje (nível Off) e com a proposta,
    /// das mesmas câmeras. Só roda com BENTO_GRAFICO_FOTOS=pasta. BENTO_GRAFICO_FASES troca a lista;
    /// BENTO_GRAFICO_VIDEO=fase,fase grava a criança andando (quadros .ppm, 30 por segundo).
    /// </summary>
    public class GraficoFotoPlayTests
    {
        private const int Width = 1600, Height = 900;
        private const int VideoWidth = 1280, VideoHeight = 720;
        private const int Samples = 4;
        private const int TimedFrames = 30;
        private const int VideoFps = 30;
        private const float VideoSeconds = 12f;
        private const string DefaultLevels = "floresta-1,lago-4,caverna-4,vulcao-1";

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Grafico_fotos_custo_e_video()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_GRAFICO_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var list = System.Environment.GetEnvironmentVariable("BENTO_GRAFICO_FASES");
            if (string.IsNullOrEmpty(list)) list = DefaultLevels;
            var video = System.Environment.GetEnvironmentVariable("BENTO_GRAFICO_VIDEO") ?? "";
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            Grafico.Locked = true;
            var story = "nave-do-bipe";
            var tiers = new[] { (Grafico.Level.Off, "hoje"), (Grafico.Level.Completo, "proposta"), (Grafico.Level.Medio, "medio"), (Grafico.Level.Leve, "leve") };

            foreach (var entry in list.Split(','))
            {
                var level = entry.Trim();
                if (level.Length == 0) continue;
                foreach (var (tier, tag) in tiers)
                {
                    Grafico.Tier = tier;
                    var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter(level);
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(2f);
                    var game = app.Game;
                    var fx = game.LevelRoot.GetComponent<GraficoLevel>();
                    for (var t = 0f; tier != Grafico.Level.Off && fx != null && !fx.Baked && t < 20f; t += Time.deltaTime) yield return null;
                    yield return new WaitForSeconds(1f);
                    game.Player.Frozen = true;
                    yield return new WaitForSeconds(0.3f);
                    var cam = game.Camera.Camera;
                    var views = Views(game);
                    // Fotos só de hoje e da proposta; os níveis do meio entram na medida de custo.
                    if (tier == Grafico.Level.Off || tier == Grafico.Level.Completo)
                        for (var i = 0; i < views.Count; i++) Shoot(cam, views[i], Path.Combine(dir, $"{level}-{i}-{tag}.ppm"), Width, Height);
                    var keepPos = cam.transform.position; var keepRot = cam.transform.rotation;
                    for (var i = 0; i < Mathf.Min(2, views.Count); i++)
                    {
                        cam.transform.SetPositionAndRotation(views[i].eye, Quaternion.LookRotation(views[i].at - views[i].eye));
                        Debug.Log($"GRAFICO {level} {tag} vista{i}: {Cost(cam)}");
                    }
                    cam.transform.SetPositionAndRotation(keepPos, keepRot);
                    game.Player.Frozen = false;
                    Object.Destroy(app.gameObject);
                    yield return null;
                    yield return null;
                }
            }

            foreach (var entry in video.Split(','))
            {
                var level = entry.Trim();
                if (level.Length == 0) continue;
                foreach (var (tier, tag) in new[] { (Grafico.Level.Off, "hoje"), (Grafico.Level.Completo, "proposta") })
                {
                    Grafico.Tier = tier;
                    var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter(level);
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(3f);
                    var game = app.Game;
                    var input = new ScriptedInput();
                    game.Input = input;
                    var cam = game.Camera.Camera;
                    var folder = Path.Combine(dir, $"video-{level}-{tag}");
                    Directory.CreateDirectory(folder);
                    // Passo fixo: as duas gravações andam o mesmo caminho, quadro a quadro.
                    Time.captureFramerate = VideoFps;
                    var frames = Mathf.RoundToInt(VideoSeconds * VideoFps);
                    for (var f = 0; f < frames; f++)
                    {
                        var s = f / (float)VideoFps;
                        // Anda para a frente, com uma curva lenta para os dois lados e um pulo no meio.
                        input.Held = new InputFrame
                        {
                            Move = new Vector2(-0.3f + Mathf.Sin(s * 0.9f) * 0.2f, 0.55f),
                            Look = new Vector2(Mathf.Sin(s * 0.5f) * 14f, 0f),
                            JumpPressed = f == frames / 2, JumpHeld = f >= frames / 2 && f < frames / 2 + 8,
                        };
                        yield return null;
                        Shoot(cam, (cam.transform.position, cam.transform.position + cam.transform.forward), Path.Combine(folder, $"f{f:0000}.ppm"), VideoWidth, VideoHeight);
                    }
                    Time.captureFramerate = 0;
                    Object.Destroy(app.gameObject);
                    yield return null;
                    yield return null;
                }
            }
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
        }

        // Câmera do jogo, vista baixa com céu, de perto, a fase de cima, e para a água e para a luz mais perto se houver.
        private static List<(Vector3 eye, Vector3 at)> Views(GameContext game)
        {
            var cam = game.Camera.Camera.transform;
            var p = game.Player.Center;
            var forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.5f) forward = Vector3.forward;
            var side = Vector3.Cross(Vector3.up, forward);
            var ground = game.LevelRoot.Find("Tops").GetComponent<Renderer>().bounds;
            var views = new List<(Vector3, Vector3)>
            {
                (cam.position, cam.position + cam.forward),
                (p - forward * 6f + side * 2.5f + Vector3.up * 1.6f, p + forward * 8f + Vector3.up * 1.2f),
                (p - forward * 2.6f + side * 1.6f + Vector3.up * 0.6f, p + Vector3.up * 0.2f),
                (p + new Vector3(0f, 16f, -16f), p + forward * 2f),
                (ground.center + new Vector3(0f, 26f, -26f), ground.center),
            };
            var water = game.LevelRoot.Find("Water");
            var wr = water != null ? water.GetComponent<Renderer>() : null;
            if (wr != null && wr.bounds.size.x > 1f)
            {
                var to = Vector3.ProjectOnPlane(wr.bounds.ClosestPoint(p) - p, Vector3.up);
                var dirW = to.sqrMagnitude > 0.5f ? to.normalized : forward;
                var shore = p + to;
                views.Add((shore - dirW * 7f + Vector3.up * 3.2f, shore + dirW * 6f));
                views.Add((shore - dirW * 3f + Vector3.Cross(Vector3.up, dirW) * 4f + Vector3.up * 1.5f, shore + dirW * 10f + Vector3.up * 0.5f));
            }
            GlowSource near = null;
            foreach (var g in game.LevelRoot.GetComponentsInChildren<GlowSource>())
                if (near == null || (g.transform.position - p).sqrMagnitude < (near.transform.position - p).sqrMagnitude) near = g;
            if (near != null)
            {
                var l = near.transform.position;
                var to = Vector3.ProjectOnPlane(l - p, Vector3.up).normalized;
                if (to.sqrMagnitude < 0.5f) to = forward;
                views.Add((l - to * 6f + Vector3.Cross(Vector3.up, to) * 2f + Vector3.up * 1.4f, l + Vector3.down * 0.6f));
            }
            return views;
        }

        // Tempo médio de um quadro da câmera: só a CPU do Render() e com a placa de vídeo terminando
        // (lê um ponto de volta a cada quadro).
        private static string Cost(Camera camera)
        {
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = Samples };
            var keep = camera.targetTexture;
            camera.targetTexture = target;
            var probe = new Texture2D(1, 1, TextureFormat.RGB24, false);
            camera.Render();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (var i = 0; i < TimedFrames; i++) camera.Render();
            var cpu = watch.Elapsed.TotalMilliseconds / TimedFrames;
            RenderTexture.active = target;
            probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            watch.Restart();
            for (var i = 0; i < TimedFrames; i++)
            {
                camera.Render();
                RenderTexture.active = target;
                probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            }
            var gpu = watch.Elapsed.TotalMilliseconds / TimedFrames;
            RenderTexture.active = null;
            camera.targetTexture = keep;
            Object.Destroy(probe);
            target.Release();
            Object.Destroy(target);
            return $"cpu={cpu:0.00}ms comgpu={gpu:0.00}ms";
        }

        private static void Shoot(Camera camera, (Vector3 eye, Vector3 at) view, string path, int width, int height)
        {
            var t = camera.transform;
            var keepPos = t.position; var keepRot = t.rotation;
            t.position = view.eye;
            t.rotation = Quaternion.LookRotation(view.at - view.eye);
            var target = new RenderTexture(width, height, 24) { antiAliasing = Samples };
            camera.targetTexture = target;
            camera.aspect = width / (float)height;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            camera.targetTexture = null;
            camera.ResetAspect();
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
                        var c = pixels[y * width + x];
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
