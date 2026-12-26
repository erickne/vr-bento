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
    /// Fotos e medida da arena do chefão e da bolha (cartão 82): em cada fase, fora da arena, entrando, no meio da luta
    /// (seta amarela e "!" acesos à força), logo depois da vitória e com a luz de volta; e um bicho na bolha de perto e
    /// pela câmera do jogo. Só roda com BENTO_ARENA=pasta; BENTO_ARENA_LEVELS troca a lista, BENTO_ARENA_TAG o sufixo.
    /// A vitória da foto é o chefão tirado de cena (a captura de verdade depende da janela de cada chefão).
    /// </summary>
    public class ArenaFotoPlayTests
    {
        private const int Width = 1200, Height = 900;   // px de cada foto
        private const int Samples = 4;
        private const int TimedFrames = 20;             // quadros medidos com espera da placa de vídeo
        private const string DefaultLevels = "gelo-3,caverna-6";

        [UnityTest]
        public IEnumerator Arena_fotos_e_custo()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_ARENA");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var list = System.Environment.GetEnvironmentVariable("BENTO_ARENA_LEVELS");
            if (string.IsNullOrEmpty(list)) list = DefaultLevels;
            var tag = System.Environment.GetEnvironmentVariable("BENTO_ARENA_TAG") ?? "x";
            const string story = "nave-do-bipe";
            foreach (var entry in list.Split(','))
            {
                var level = entry.Trim();
                var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(level);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(2f);
                var game = app.Game;
                var cam = game.Camera.Camera;
                var arena = game.LevelRoot.GetComponentInChildren<Arena>();
                if (arena == null) { Debug.Log($"ARENA {level}: sem arena"); Object.Destroy(app.gameObject); yield return null; continue; }
                var t = arena.transform;
                var r = arena.Radius;
                var center = t.position;
                var high = (center + t.forward * (r + 3f) + Vector3.up * 8f, center + Vector3.up * 0.5f);

                // 0: fora, pela câmera do jogo, e o custo sem luta.
                game.Player.Teleport(center + t.forward * (r + 5f), Yaw(-t.forward));
                yield return new WaitForSeconds(1.4f);
                Shoot(cam, Here(cam), Path.Combine(dir, $"{level}-0fora-{tag}.ppm"));
                Debug.Log($"ARENA {level} {tag} fora: {StyleMeter.Measure(game.LevelRoot, cam, 30)} gpu={GpuMs(cam):0.00}ms {State()}");

                // 1 e 2: entrando (o escuro começando) e já na luta.
                game.Player.Teleport(center + t.forward * (r - 3.2f), Yaw(-t.forward));
                yield return new WaitForSeconds(0.35f);
                Shoot(cam, Here(cam), Path.Combine(dir, $"{level}-1entra-{tag}.ppm"));
                yield return new WaitForSeconds(1.6f);
                game.Player.Frozen = true;
                Shoot(cam, Here(cam), Path.Combine(dir, $"{level}-2luta-{tag}.ppm"));
                Shoot(cam, high, Path.Combine(dir, $"{level}-3alto-{tag}.ppm"));
                Debug.Log($"ARENA {level} {tag} luta: estado={arena.State} {StyleMeter.Measure(game.LevelRoot, cam, 30)} gpu={GpuMs(cam):0.00}ms {State()}");

                // 4 e 5: no meio da luta, seta amarela e "!" acesos (o chefão parado para a foto).
                var boss = arena.Boss;
                if (boss != null)
                {
                    var b = boss.GetComponent<Baddie>();
                    var height = b != null ? b.HeightM : 2f;
                    if (b != null) b.enabled = false;
                    foreach (Transform child in boss.transform)
                    {
                        if (child.name == "WeakSign") { child.gameObject.SetActive(true); child.localPosition = Vector3.up * (height + 0.5f); }
                        if (child.name == "Alert") { child.gameObject.SetActive(true); child.localPosition = Vector3.up * (height + 1.4f); child.localScale = Vector3.one * 2f; }
                    }
                    var bossAt = boss.transform.position;
                    var gate = center + t.forward * r;
                    game.Player.Frozen = false;
                    game.Player.Teleport(bossAt + Flat(gate - bossAt) * 4.5f, Yaw(bossAt - gate));
                    yield return new WaitForSeconds(1.2f);
                    game.Player.Frozen = true;
                    Shoot(cam, Here(cam), Path.Combine(dir, $"{level}-4seta-{tag}.ppm"));
                    var p = game.Player.Center;
                    var side = Vector3.Cross(Vector3.up, Flat(bossAt - p));
                    Shoot(cam, (p - Flat(bossAt - p) * 2.5f + side * 1.5f + Vector3.up * 1.6f, Vector3.Lerp(p, bossAt + Vector3.up * height * 0.6f, 0.6f)),
                        Path.Combine(dir, $"{level}-5seta-perto-{tag}.ppm"));
                    // 6 e 7: vitória (chefão sai de cena) e a luz de volta.
                    game.Player.Frozen = false;
                    Object.Destroy(boss);
                }
                yield return new WaitForSeconds(0.45f);
                Shoot(cam, high, Path.Combine(dir, $"{level}-6vitoria-{tag}.ppm"));
                yield return new WaitForSeconds(2.2f);
                Shoot(cam, high, Path.Combine(dir, $"{level}-7depois-{tag}.ppm"));
                Debug.Log($"ARENA {level} {tag} depois: estado={arena.State} {State()}");

                // 8 e 9: um bicho na bolha, de perto e pela câmera do jogo (fora da arena, onde a criança anda).
                game.Player.Frozen = false;
                game.Player.Teleport(center + t.forward * (r + 6f), Yaw(t.forward));
                yield return new WaitForSeconds(1.2f);
                var pc = game.Player.Body;
                var spot = pc.position + pc.forward * 3.2f;
                var hopper = game.Mechanics.Spawn("hopper", new SpawnContext { Game = game, Parent = game.LevelRoot, Position = spot, Yaw = Yaw(-pc.forward), Args = new Params("hp=5;speed=0.01") });
                var chaser = game.Mechanics.Spawn("charger", new SpawnContext { Game = game, Parent = game.LevelRoot, Position = spot + pc.right * 2.2f, Yaw = Yaw(-pc.forward), Args = new Params("hp=5") });
                yield return new WaitForSeconds(0.5f);
                foreach (var go in new[] { hopper, chaser })
                    if (go != null && go.GetComponent<IBubbleTarget>() is IBubbleTarget target) target.OnBubbleHit();
                yield return new WaitForSeconds(0.7f);
                game.Player.Frozen = true;
                Shoot(cam, Here(cam), Path.Combine(dir, $"{level}-8bolha-jogo-{tag}.ppm"));
                var hb = hopper != null ? hopper.transform.position : spot;
                Shoot(cam, (hb - pc.forward * 2.6f + pc.right * 0.9f + Vector3.up * 1.3f, hb + Vector3.up * 0.8f), Path.Combine(dir, $"{level}-9bolha-perto-{tag}.ppm"));
                cam.transform.SetPositionAndRotation(hb - pc.forward * 2.6f + Vector3.up * 1.3f, Quaternion.LookRotation(pc.forward));
                Debug.Log($"ARENA {level} {tag} bolha: {StyleMeter.Measure(game.LevelRoot, cam, 30)} gpu={GpuMs(cam):0.00}ms");
                game.Player.Frozen = false;
                Object.Destroy(app.gameObject);
                yield return null;
            }
        }

        private static (Vector3, Vector3) Here(Camera cam) => (cam.transform.position, cam.transform.position + cam.transform.forward);

        private static float Yaw(Vector3 dir) => Quaternion.LookRotation(Flat(dir)).eulerAngles.y;

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 0.0001f ? Vector3.forward : v.normalized;
        }

        private static string State() =>
            $"dark={Shader.GetGlobalFloat("_VrDark"):0.00} cave={Shader.GetGlobalFloat("_VrCave"):0.00} luzes={Shader.GetGlobalFloat("_VrGlowCount")}";

        // Quadro inteiro com espera da placa de vídeo (ReadPixels só volta quando o desenho acabou), em ms.
        private static float GpuMs(Camera camera)
        {
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = Samples };
            var keep = camera.targetTexture;
            camera.targetTexture = target;
            var probe = new Texture2D(1, 1, TextureFormat.RGB24, false);
            camera.Render();
            RenderTexture.active = target;
            probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (var i = 0; i < TimedFrames; i++)
            {
                camera.Render();
                RenderTexture.active = target;
                probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            }
            var ms = (float)watch.Elapsed.TotalMilliseconds / TimedFrames;
            RenderTexture.active = null;
            camera.targetTexture = keep;
            Object.Destroy(probe);
            target.Release();
            Object.Destroy(target);
            return ms;
        }

        private static void Shoot(Camera camera, (Vector3 eye, Vector3 at) view, string path)
        {
            var t = camera.transform;
            var keepPos = t.position; var keepRot = t.rotation;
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
