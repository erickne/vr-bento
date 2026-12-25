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
    /// Fotos e custo dos objetos com volume (cartão 98), das mesmas câmeras, em três colunas: antes (gráfico completo
    /// com os objetos de antes), depois (completo com os objetos novos) e o nível Off. Só roda com
    /// BENTO_OBJETOS_FOTOS=pasta. BENTO_OBJETOS_FASES troca a lista de fases e BENTO_OBJETOS_COLUNAS a de colunas.
    /// </summary>
    public class ObjetosFotoPlayTests
    {
        private const int Width = 1600, Height = 900;
        private const int Samples = 4;
        private const int TimedFrames = 30;
        private const float TallM = 2f;            // m: enfeite alto (árvore, torre) para a vista de perto
        private const string DefaultLevels = "floresta-1,deserto-1,gelo-1,caverna-4,vulcao-1,nuvens-1,pantano-1,montanha-1";

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Objetos_fotos_e_custo()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var list = System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_FASES");
            if (string.IsNullOrEmpty(list)) list = DefaultLevels;
            // BENTO_OBJETOS_COLUNAS=depois refaz só essas colunas (antes, depois, off, leve, medio).
            var only = System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_COLUNAS");
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked; var keepOff = Objetos.Off;
            Grafico.Locked = true;
            var story = "nave-do-bipe";
            var columns = new[]
            {
                (Grafico.Level.Completo, true, "antes"), (Grafico.Level.Completo, false, "depois"),
                (Grafico.Level.Off, false, "off"), (Grafico.Level.Leve, false, "leve"), (Grafico.Level.Medio, false, "medio"),
            };

            foreach (var entry in list.Split(','))
            {
                var level = entry.Trim();
                if (level.Length == 0) continue;
                foreach (var (tier, off, tag) in columns)
                {
                    if (!string.IsNullOrEmpty(only) && System.Array.IndexOf(only.Split(','), tag) < 0) continue;
                    Grafico.Tier = tier;
                    Objetos.Off = off;
                    var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter(level);
                    app.Story.Advance(999f);
                    yield return new WaitForSeconds(2f);
                    var game = app.Game;
                    var fx = game.LevelRoot.GetComponent<GraficoLevel>();
                    for (var t = 0f; tier != Grafico.Level.Off && fx != null && !fx.Baked && t < 20f; t += Time.deltaTime) yield return null;
                    yield return new WaitForSeconds(1f);
                    game.Player.Frozen = true;
                    yield return new WaitForSeconds(0.3f);
                    var cam = game.Camera.Camera;
                    var views = Views(game);
                    if (tag != "leve" && tag != "medio")
                        for (var i = 0; i < views.Count; i++) Shoot(cam, views[i], Path.Combine(dir, $"{level}-{i}-{tag}.ppm"), Width, Height);
                    var keepPos = cam.transform.position; var keepRot = cam.transform.rotation;
                    for (var i = 0; i < 2; i++)
                    {
                        cam.transform.SetPositionAndRotation(views[i].eye, Quaternion.LookRotation(views[i].at - views[i].eye));
                        var meter = StyleMeter.Measure(game.LevelRoot);
                        Debug.Log($"OBJETOS {level} {tag} vista{i}: pecas={meter.Renderers} triangulos={meter.Triangles} materiais={meter.Materials} malhas={meter.Meshes} {Cost(cam)}");
                    }
                    cam.transform.SetPositionAndRotation(keepPos, keepRot);
                    game.Player.Frozen = false;
                    Object.Destroy(app.gameObject);
                    yield return null;
                    yield return null;
                }
            }
            Grafico.Tier = keepTier; Grafico.Locked = keepLock; Objetos.Off = keepOff;
        }

        // Câmera do jogo, o enfeite alto mais perto, o enfeite médio mais perto, a parede mais perto e a criança de cima.
        private static List<(Vector3 eye, Vector3 at)> Views(GameContext game)
        {
            var cam = game.Camera.Camera.transform;
            var p = game.Player.Center;
            var forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.5f) forward = Vector3.forward;
            // A parede de chão mais perto: procura em roda, a 1 m de altura.
            var wall = forward; var best = 30f;
            for (var a = 0; a < 16; a++)
            {
                var d = Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward;
                if (Physics.Raycast(p + Vector3.up * 0.8f, d, out var hit, best, ~0, QueryTriggerInteraction.Ignore) && (hit.collider.name == "Sides" || hit.collider.name == "Border") && hit.distance > 3f)
                { best = hit.distance; wall = d; }
            }
            var foot = p + wall * best;
            var wallSide = Vector3.Cross(Vector3.up, wall);
            return new List<(Vector3, Vector3)>
            {
                (cam.position, cam.position + cam.forward),
                Close(game, p, TallM, 99f),
                Close(game, p, 0.7f, TallM),
                (foot - wall * 5.5f + wallSide * 3f + Vector3.up * 1.7f, foot + Vector3.up * 1.6f - wallSide * 1.5f),
                (p + new Vector3(0f, 16f, -16f), p + forward * 2f),
            };
        }

        // Vista de perto do enfeite do cenário mais perto da criança com altura entre min e max.
        private static (Vector3 eye, Vector3 at) Close(GameContext game, Vector3 p, float min, float max)
        {
            var scenery = game.LevelRoot.Find("Scenery");
            var found = false; var bestD = float.MaxValue; var box = new Bounds();
            if (scenery != null)
                foreach (Transform child in scenery)
                {
                    if (child.name == "Cloud" || child.name == "Rainbow") continue;
                    var renderers = child.GetComponentsInChildren<Renderer>();
                    if (renderers.Length == 0) continue;
                    var b = renderers[0].bounds;
                    for (var i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                    if (b.size.y < min || b.size.y >= max || b.size.y > 12f) continue;
                    var d = (b.center - p).sqrMagnitude;
                    if (d < bestD) { bestD = d; box = b; found = true; }
                }
            if (!found) return (p + new Vector3(3f, 2f, -4f), p);
            var from = Vector3.ProjectOnPlane(p - box.center, Vector3.up);
            from = from.sqrMagnitude < 0.01f ? Vector3.back : from.normalized;
            var size = Mathf.Max(box.size.y, box.size.x, box.size.z);
            var eye = box.center + from * Mathf.Max(2.2f, size * 1.25f) + Vector3.Cross(Vector3.up, from) * size * 0.35f + Vector3.up * (size * 0.15f);
            return (eye, box.center);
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
