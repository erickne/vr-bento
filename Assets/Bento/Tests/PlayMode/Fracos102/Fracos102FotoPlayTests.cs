using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos de antes e depois dos pontos fracos do cartão 102: caixote, enfeite da casa sumindo, cara do robô
    /// chefão e chuva. Só roda com BENTO_FRACOS102=pasta (precisa de placa de vídeo, sem -nographics);
    /// BENTO_FRACOS102_TAG nomeia a rodada e BENTO_FRACOS102_ONLY escolhe as partes (caixote,casa,robo,chuva).
    /// </summary>
    public class Fracos102FotoPlayTests
    {
        private const int Width = 960, Height = 540, Samples = 4;
        private const string Story = "nave-do-bipe";
        private const int FadeFrames = 12;       // quadros a 30 por segundo depois de a criança entrar na casa
        private const float RigDt = 1f / 30f;

        private static string Dir => System.Environment.GetEnvironmentVariable("BENTO_FRACOS102");
        private static string Tag => System.Environment.GetEnvironmentVariable("BENTO_FRACOS102_TAG") ?? "x";

        private static bool Want(string part)
        {
            var only = System.Environment.GetEnvironmentVariable("BENTO_FRACOS102_ONLY");
            return string.IsNullOrEmpty(only) || only.Contains(part);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Fracos102_fotos()
        {
            if (string.IsNullOrEmpty(Dir)) yield break;
            Directory.CreateDirectory(Dir);
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            GameApp app = null;

            if (Want("caixote") || Want("casa") || Want("robo"))
            {
                yield return Open("floresta-1", a => app = a);
                var game = app.Game;
                var cam = game.Camera.Camera;
                var forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                var side = Vector3.Cross(Vector3.up, forward);
                var start = game.Player.Center;
                game.Player.Frozen = true;

                if (Want("caixote"))
                {
                    var mid = Ground(start + forward * 3.2f + side * 4f);
                    for (var i = 0; i < 2; i++)
                    {
                        var crate = game.Mechanics.Spawn("crate", new SpawnContext
                        {
                            Game = game, Parent = game.LevelRoot, Position = Ground(mid + side * (i * 1.5f - 0.75f)),
                            Yaw = Quaternion.LookRotation(forward).eulerAngles.y + i * 35f, Args = new Params(""),
                        });
                        var triangles = 0;
                        foreach (var filter in crate.GetComponentsInChildren<MeshFilter>())
                            if (filter.sharedMesh != null) triangles += filter.sharedMesh.triangles.Length / 3;
                        Debug.Log($"FRACOS102 {Tag} caixote: triangulos={triangles} pecas={crate.GetComponentsInChildren<MeshRenderer>().Length}");
                    }
                    yield return new WaitForSeconds(0.3f);
                    Shoot(cam, mid - forward * 2.6f + Vector3.up * 1.5f, mid + Vector3.up * 0.45f, "caixote");
                    Shoot(cam, mid - forward * 1.5f - side * 1.4f + Vector3.up * 1.9f, mid + Vector3.up * 0.5f, "caixote-cima");
                }

                if (Want("robo"))
                {
                    var at = Ground(start + forward * 5f - side * 7f);
                    var root = new GameObject("Fracos102Robo");
                    root.transform.SetParent(game.LevelRoot, false);
                    root.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-forward));
                    root.transform.localScale = Vector3.one * 2f;
                    var look = BaddieLook.Build(root.transform, "robot");
                    look.Heavy();
                    look.AddCrown(0.55f);
                    var target = new GameObject("Fracos102Alvo").transform;
                    target.SetParent(game.LevelRoot, false);
                    // A criança do lado direito do robô: a cabeça (se tiver) vira bastante.
                    target.position = at - forward * 1.5f - side * 5f + Vector3.up * 1.5f;
                    look.Watch(target, null);
                    for (var i = 0; i < 45; i++) look.Rig.Step(RigDt);
                    var front = at - forward * 6.5f + Vector3.up * 2.4f;
                    Shoot(cam, front, at + Vector3.up * 1.9f, "robo-olha-lado");
                    Shoot(cam, at - forward * 4f + side * 5f + Vector3.up * 2.6f, at + Vector3.up * 1.9f, "robo-olha-lado-34");
                    look.SetWeak(true);
                    for (var i = 0; i < 60; i++) look.Rig.Step(RigDt);
                    Shoot(cam, front, at + Vector3.up * 1.9f, "robo-fraco");
                    Shoot(cam, at + side * 6.5f + Vector3.up * 2.2f, at + Vector3.up * 1.9f, "robo-fraco-perfil");
                    Debug.Log($"FRACOS102 {Tag} robo: cabeca={(look.Head != null ? look.Head.name : "sem junta")} cara={(look.Get("Face") != null ? "pivo" : "solta")}");
                    Object.Destroy(root);
                    Object.Destroy(target.gameObject);
                }

                if (Want("casa"))
                {
                    var at = Ground(start + forward * 11f + side * 9f);
                    var house = game.Mechanics.Spawn("house", new SpawnContext
                    {
                        Game = game, Parent = game.LevelRoot, Position = at, Yaw = Quaternion.LookRotation(forward).eulerAngles.y, Args = new Params(""),
                    });
                    yield return null;
                    yield return null;
                    var eye = at - forward * 9f + side * 3.5f + Vector3.up * 6.5f;
                    var aim = at + Vector3.up * 2.6f;
                    Shoot(cam, eye, aim, "casa-inteira");
                    Time.captureFramerate = 30;
                    game.Player.Frozen = false;
                    game.Player.Teleport(at + Vector3.up * 0.2f, 0f);
                    game.Player.Frozen = true;
                    for (var f = 0; f < FadeFrames; f++)
                    {
                        yield return null;
                        Shoot(cam, eye, aim, $"casa-some-{f:00}");
                    }
                    // E a volta: a criança sai.
                    game.Player.Frozen = false;
                    game.Player.Teleport(start, 0f);
                    game.Player.Frozen = true;
                    for (var f = 0; f < FadeFrames; f++)
                    {
                        yield return null;
                        Shoot(cam, eye, aim, $"casa-volta-{f:00}");
                    }
                    Time.captureFramerate = 0;
                    Debug.Log($"FRACOS102 {Tag} casa: dentro={house.GetComponent<House>().Inside}");
                }
                Object.Destroy(app.gameObject);
                yield return null;
            }

            if (Want("chuva"))
            {
                yield return Open("pantano-4", a => app = a);
                yield return new WaitForSeconds(2f);
                var cam = app.Game.Camera.Camera;
                var eye = cam.transform.position;
                Shoot(cam, eye, eye + cam.transform.forward, "chuva");
                var flat = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                Shoot(cam, eye, eye + flat + Vector3.up * 0.15f, "chuva-frente");
                Shoot(cam, eye, eye - flat * 0.6f + Vector3.Cross(Vector3.up, flat) + Vector3.up * 0.1f, "chuva-lado");
                foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                    if (ps.name.StartsWith("Rain"))
                        Debug.Log($"FRACOS102 {Tag} chuva {ps.name}: vivas={ps.particleCount} teto={ps.main.maxParticles} tamanho={ps.main.startSize.constantMin:0.000}-{ps.main.startSize.constantMax:0.000}");
                Object.Destroy(app.gameObject);
                yield return null;
            }

            if (Want("lago"))
            {
                yield return Open("lago-4", a => app = a);
                var game = app.Game;
                var cam = game.Camera.Camera;
                var def = LevelLoader.Load(Story, "lago-4");
                // Lago de cima da fase: linhas 5 a 10, colunas 12 a 19, barranco de 1 m em volta.
                Vector3 At(int r, int c) => game.LevelRoot.TransformPoint(def.CellCenter(r, c));
                var nw = At(5, 12); var ne = At(5, 19); var mid = (At(5, 12) + At(10, 19)) * 0.5f;
                var half = def.cell * 0.5f;
                var corner = new Vector3(nw.x - half, TerrainMesher.WaterSurfaceY, nw.z + half);
                Shoot(cam, corner + new Vector3(1.5f, 7f, -1.5f), corner + new Vector3(1.4f, 0f, -1.4f), "lago-canto-cima");
                Shoot(cam, mid + new Vector3(0f, 6.5f, -7f), new Vector3(mid.x, 0f, nw.z + half), "lago-fundo");
                Shoot(cam, mid + new Vector3(3f, 3f, -1f), new Vector3(ne.x + half, 0f, ne.z + half), "lago-canto-perto");
                foreach (var filter in game.LevelRoot.GetComponentsInChildren<MeshFilter>())
                {
                    if (filter.name != "Water" || filter.sharedMesh == null) continue;
                    var marks = new System.Collections.Generic.List<Vector2>();
                    filter.sharedMesh.GetUVs(1, marks);
                    var round = 0;
                    foreach (var m in marks) if (m.y > 0.5f) round++;
                    Debug.Log($"FRACOS102 {Tag} lago: pontos={marks.Count} margem_redonda={round} material={filter.GetComponent<MeshRenderer>().sharedMaterial.shader.name}");
                }
                Object.Destroy(app.gameObject);
                yield return null;
            }

            Grafico.Tier = keepTier;
            Grafico.Locked = keepLock;
        }

        private static IEnumerator Open(string level, System.Action<GameApp> got)
        {
            var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(level);
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return new WaitForSeconds(2.5f);
            got(app);
        }

        private static Vector3 Ground(Vector3 p) =>
            Physics.Raycast(p + Vector3.up * 5f, Vector3.down, out var hit, 16f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : p;

        private static void Shoot(Camera camera, Vector3 eye, Vector3 at, string name)
        {
            var t = camera.transform;
            var keepPos = t.position; var keepRot = t.rotation;
            t.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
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
            t.SetPositionAndRotation(keepPos, keepRot);
            var pixels = image.GetPixels32();
            using (var file = new FileStream(Path.Combine(Dir, $"{name}-{Tag}.ppm"), FileMode.Create))
            {
                var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{Width} {Height}\n255\n");
                file.Write(header, 0, header.Length);
                var line = new byte[Width * 3];
                for (var y = Height - 1; y >= 0; y--)
                {
                    for (var x = 0; x < Width; x++)
                    {
                        var c = pixels[y * Width + x];
                        line[x * 3] = c.r; line[x * 3 + 1] = c.g; line[x * 3 + 2] = c.b;
                    }
                    file.Write(line, 0, line.Length);
                }
            }
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
        }
    }
}
