using System.Collections;
using System.Collections.Generic;
using System.Globalization;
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
    /// Fotos e medida das luzes (cartão 79): em cada fase, a vista do jogo e a criança ao lado de até três luzes
    /// (fogueira, tocha, cristal), mais o custo de desenho. Só roda com BENTO_LUZ=pasta; BENTO_LUZ_LEVELS troca a lista.
    /// Os lugares fotografados ficam em pontos-fase.txt na pasta: a segunda rodada (depois) usa os mesmos.
    /// </summary>
    public class LuzFotoPlayTests
    {
        private const int Width = 1200, Height = 900;   // px de cada foto
        private const int Samples = 4;
        private const int Spots = 3;                    // luzes fotografadas por fase
        private const float SpotSpacingM = 8f;          // luzes fotografadas ficam pelo menos isto longe uma da outra
        private const int TimedFrames = 20;             // quadros medidos com espera da placa de vídeo
        private const string DefaultLevels =
            "caverna-1,floresta-7,vulcao-1,lago-4,vulcao-4,floresta-4,gelo-4,montanha-2";

        [UnityTest]
        public IEnumerator Luz_fotos_e_custo()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_LUZ");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var list = System.Environment.GetEnvironmentVariable("BENTO_LUZ_LEVELS");
            if (string.IsNullOrEmpty(list)) list = DefaultLevels;
            var tag = System.Environment.GetEnvironmentVariable("BENTO_LUZ_TAG") ?? "x";
            var story = "nave-do-bipe";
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
                // BENTO_LUZ_REAL=0 ou 1 desliga ou liga a sombra de verdade na luz mais perto (para medir o custo).
                var field = game.LevelRoot.GetComponent<GlowField>();
                var real = System.Environment.GetEnvironmentVariable("BENTO_LUZ_REAL");
                if (field != null && !string.IsNullOrEmpty(real)) field.RealShadow = real == "1";
                game.Player.Frozen = true;
                yield return new WaitForSeconds(0.3f);
                Shoot(cam, (cam.transform.position, cam.transform.position + cam.transform.forward), Path.Combine(dir, $"{level}-0-{tag}.ppm"));
                var glows = game.LevelRoot.GetComponentsInChildren<GlowSource>().Length;
                Debug.Log($"LUZ {level} {tag}: luzes={glows} {StyleMeter.Measure(game.LevelRoot, cam, 30)} gpu={GpuMs(cam):0.00}ms");
                game.Player.Frozen = false;

                var spots = SpotsFor(dir, level, game);
                for (var s = 0; s < spots.Count; s++)
                {
                    var (stand, light) = spots[s];
                    game.Player.Teleport(stand, Quaternion.LookRotation(Flat(light - stand)).eulerAngles.y);
                    yield return new WaitForSeconds(1.6f);
                    game.Player.Frozen = true;
                    var p = game.Player.Center;
                    var toLight = Flat(light - p);
                    var side = Vector3.Cross(Vector3.up, toLight);
                    var eye = p - toLight * 3.6f + side * 1.8f + Vector3.up * 1.9f;
                    // Câmera fora das paredes: se algo fica entre a cabeça da criança e o olho, o olho para antes.
                    var head = p + Vector3.up * 0.8f;
                    if (Physics.Linecast(head, eye, out var wall, ~0, QueryTriggerInteraction.Ignore)) eye = Vector3.Lerp(head, wall.point, 0.85f);
                    var at = Vector3.Lerp(p, light, 0.4f) + Vector3.down * 0.4f;
                    Shoot(cam, (eye, at), Path.Combine(dir, $"{level}-s{s}-{tag}.ppm"));
                    Debug.Log($"LUZ {level} {tag} s{s}: {State()}");
                    if (s == 0)
                    {
                        // De lado, olhando o chão atrás da criança: onde cai a sombra dela na luz.
                        var sideEye = p + side * 3.2f - toLight * 1.6f + Vector3.up * 1.4f;
                        Shoot(cam, (sideEye, p - toLight * 1.3f + Vector3.down * 0.5f), Path.Combine(dir, $"{level}-t{s}-{tag}.ppm"));
                        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
                        Debug.Log($"LUZ {level} {tag} perto: {StyleMeter.Measure(game.LevelRoot, cam, 30)} gpu={GpuMs(cam):0.00}ms");
                    }
                    game.Player.Frozen = false;
                }
                Object.Destroy(app.gameObject);
                yield return null;
            }
        }

        // O que o shader está vendo agora: escuro, caverna, quantas luzes e as duas primeiras.
        private static string State()
        {
            var lights = Shader.GetGlobalVectorArray("_VrGlow");
            var colors = Shader.GetGlobalVectorArray("_VrGlowColor");
            var text = $"dark={Shader.GetGlobalFloat("_VrDark"):0.00} cave={Shader.GetGlobalFloat("_VrCave"):0.00} n={Shader.GetGlobalFloat("_VrGlowCount")}";
            for (var i = 0; lights != null && colors != null && i < Mathf.Min(3, lights.Length); i++) text += $" [{lights[i]} {colors[i]}]";
            return text;
        }

        /// <summary>Banco de prova da sombra barata: chão liso, uma tocha, a criança e um bicho, no breu, sem sombra de verdade.</summary>
        [UnityTest]
        public IEnumerator Luz_foto_sombra_barata()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_LUZ");
            if (string.IsNullOrEmpty(dir)) yield break;
            var game = TestKit.Game(out var player, out _, new Vector3(0f, 0f, 0f));
            var field = GlowField.Apply(game, game.LevelRoot, 1f);
            field.RealShadow = false;
            // Chão e parede de cenário (sem contorno): pegam a cor da luz como o cenário do jogo.
            var floorColor = new Color(0.62f, 0.6f, 0.58f);
            Art.Part(PrimitiveType.Cube, game.LevelRoot, new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f), floorColor)
                .GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(floorColor, ToyLook.Finish.Matte, ToyLook.Kind.Stone);
            Art.Part(PrimitiveType.Cube, game.LevelRoot, new Vector3(0f, 2f, -3f), new Vector3(20f, 5f, 1f), floorColor)
                .GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(floorColor, ToyLook.Finish.Matte, ToyLook.Kind.Stone);
            Art.Part(PrimitiveType.Sphere, player.Body, new Vector3(0f, 0.6f, 0f), new Vector3(0.7f, 1.2f, 0.7f), new Color(0.9f, 0.9f, 0.95f));
            GlowSource.Add(game.LevelRoot, new Vector3(0f, 2.2f, 2.5f), 7f, GlowSource.FireTint, 0f);
            var critter = new GameObject("Critter").transform;
            critter.SetParent(game.LevelRoot, false);
            critter.localPosition = new Vector3(2f, 0f, 0.5f);
            Art.Part(PrimitiveType.Sphere, critter, new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.9f), new Color(0.9f, 0.5f, 0.3f));
            LightBlocker.Attach(critter, 0.45f, 0.45f);
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            yield return null;
            yield return null;
            Shoot(cam, (new Vector3(5f, 4f, 6f), new Vector3(0f, 0f, -1.5f)), Path.Combine(dir, "banco-sombra.ppm"));
            Debug.Log($"LUZ banco: blocos={field.Blockers} {State()}");
            Object.Destroy(cam.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 0.0001f ? Vector3.forward : v.normalized;
        }

        // Lugares das fotos: lidos da pasta (rodada de depois) ou escolhidos agora e gravados (rodada de antes).
        private static List<(Vector3 stand, Vector3 light)> SpotsFor(string dir, string level, GameContext game)
        {
            var file = Path.Combine(dir, $"pontos-{level}.txt");
            var spots = new List<(Vector3, Vector3)>();
            if (File.Exists(file))
            {
                foreach (var line in File.ReadAllLines(file))
                {
                    var n = line.Split(' ');
                    if (n.Length < 6) continue;
                    float F(int i) => float.Parse(n[i], CultureInfo.InvariantCulture);
                    spots.Add((new Vector3(F(0), F(1), F(2)), new Vector3(F(3), F(4), F(5))));
                }
                return spots;
            }
            var start = game.Player.Center;
            var sources = new List<GlowSource>(game.LevelRoot.GetComponentsInChildren<GlowSource>());
            sources.Sort((a, b) => (a.transform.position - start).sqrMagnitude.CompareTo((b.transform.position - start).sqrMagnitude));
            var lines = new List<string>();
            foreach (var g in sources)
            {
                if (spots.Count >= Spots) break;
                if (g.Radius < 4f) continue;
                var light = g.transform.position;
                var far = true;
                foreach (var (_, l) in spots) if ((l - light).sqrMagnitude < SpotSpacingM * SpotSpacingM) far = false;
                if (!far) continue;
                // Em pé no chão a 1,8 m da luz, do lado de onde a criança veio.
                var from = Flat(start - light);
                var probe = light + from * 1.8f + Vector3.up * 3f;
                if (!Physics.Raycast(probe, Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore)) continue;
                var stand = hit.point + Vector3.up * 0.05f;
                spots.Add((stand, light));
                lines.Add(string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5}", stand.x, stand.y, stand.z, light.x, light.y, light.z));
            }
            File.WriteAllLines(file, lines);
            return spots;
        }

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
