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
    /// Fotos e vídeo de antes e depois das peças do cartão 100 (grupo 2). Só roda com BENTO_PECAS100=pasta.
    /// BENTO_PECAS100_BLOCO=a|b|c escolhe a fileira; BENTO_PECAS100_FASE a fase (padrão floresta-1). Monta as peças
    /// numa fileira na frente da criança, tira duas fotos de perto e grava 10 s da câmera do jogo com a criança
    /// andando ao lado delas, em pasta/bloco-antes e pasta/bloco-depois (tools/objetos-video.sh junta).
    /// </summary>
    public class Pecas100FotoPlayTests
    {
        private const int Width = 1280, Height = 720, VideoWidth = 854, VideoHeight = 480, VideoFps = 30, Samples = 4;
        private const float VideoSeconds = 10f;
        private const float StepM = 1.2f;        // m entre uma peça e outra no caminho
        private const float SideStepM = 2f;      // m entre uma peça e outra das que ficam ao lado do caminho
        private const float RowM = 12f;          // m de fileira que as fotos cobrem
        private const int Photos = 3;
        private const float FirstM = 3f;         // m da criança até a primeira peça

        // m ao lado do caminho da criança onde ficam os coletáveis: perto para crescerem, longe para o imã não puxar
        // (pegar o primeiro dispara a ceninha da fase e a criança para).
        private const float Lane = 1.7f;

        // (mecânica, argumentos, metros para o lado do caminho da criança)
        private static readonly Dictionary<string, (string type, string args, float side)[]> Rows = new Dictionary<string, (string, string, float)[]>
        {
            ["a"] = new[]
            {
                ("nut", "", Lane), ("nut", "", Lane), ("gear", "", Lane), ("heart", "", Lane), ("nut", "", Lane),
                ("crystal", "", Lane), ("firestone", "", Lane), ("candy", "", Lane), ("collectible", "kind=wood", Lane), ("nut", "", Lane),
                ("checkpoint", "id=foto", 1.3f), ("secret", "id=lua_botas", -1.9f), ("powerup", "stat=speed", 3.3f),
                ("powerup", "stat=jump", -1.9f), ("powerup", "stat=magnet", 3.3f), ("ability", "id=foto", -1.9f), ("itempickup", "id=icegun", 3.3f),
            },
        };

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Pecas100_fotos_e_video()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_PECAS100");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var block = System.Environment.GetEnvironmentVariable("BENTO_PECAS100_BLOCO");
            if (string.IsNullOrEmpty(block)) block = "a";
            var level = System.Environment.GetEnvironmentVariable("BENTO_PECAS100_FASE");
            if (string.IsNullOrEmpty(level)) level = "floresta-1";
            Assert.IsTrue(Rows.ContainsKey(block), $"bloco desconhecido: {block}");
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked; var keepOff = Objetos.Off;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            var story = "nave-do-bipe";
            foreach (var (off, tag) in new[] { (true, "antes"), (false, "depois") })
            {
                Objetos.Off = off;
                var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(level);
                app.Story.Advance(999f);
                yield return new WaitForSeconds(3f);
                var game = app.Game;
                var cam = game.Camera.Camera;
                var input = new ScriptedInput();
                game.Input = input;
                var forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                var side = Vector3.Cross(Vector3.up, forward);
                var start = game.Player.Center;
                var row = Rows[block];
                var triangles = 0;
                int onPath = 0, beside = 0;
                for (var i = 0; i < row.Length; i++)
                {
                    var along = row[i].side == Lane ? FirstM + onPath++ * StepM : FirstM + beside++ * SideStepM;
                    var p = start + forward * along + side * row[i].side;
                    if (Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out var hit, 14f, ~0, QueryTriggerInteraction.Ignore)) p = hit.point;
                    var piece = game.Mechanics.Spawn(row[i].type, new SpawnContext
                    {
                        Game = game, Parent = game.LevelRoot, Position = p, Yaw = Quaternion.LookRotation(forward).eulerAngles.y, Args = new Params(row[i].args),
                    });
                    Assert.IsNotNull(piece, row[i].type);
                                        var count = 0;
                    foreach (var filter in piece.GetComponentsInChildren<MeshFilter>())
                        if (filter.sharedMesh != null) count += filter.sharedMesh.triangles.Length / 3;
                    triangles += count;
                    Debug.Log($"PECAS100 {block} {tag} {row[i].type} {row[i].args}: triangulos={count} pecas={piece.GetComponentsInChildren<MeshRenderer>().Length} colisores={piece.GetComponentsInChildren<Collider>().Length}");
                }
                Debug.Log($"PECAS100 {block} {tag} total: triangulos={triangles}");
                yield return new WaitForSeconds(0.5f);
                // Fotos de perto, de lado, cada uma com um trecho da fileira.
                for (var shot = 0; shot < Photos; shot++)
                {
                    var mid = start + forward * (FirstM + RowM * (shot + 0.5f) / Photos - 0.5f);
                    if (Physics.Raycast(mid + Vector3.up * 4f, Vector3.down, out var ground, 14f, ~0, QueryTriggerInteraction.Ignore)) mid = ground.point;
                    Shoot(cam, (mid - side * 4.6f + Vector3.up * 1.9f, mid + Vector3.up * 0.8f), Path.Combine(dir, $"{block}-{tag}-foto{shot}.ppm"), Width, Height);
                }
                var folder = Path.Combine(dir, $"{block}-{tag}");
                Directory.CreateDirectory(folder);
                // Passo fixo: as duas gravações têm os mesmos instantes, quadro a quadro.
                Time.captureFramerate = VideoFps;
                var frames = Mathf.RoundToInt(VideoSeconds * VideoFps);
                for (var f = 0; f < frames; f++)
                {
                    input.Held = new InputFrame { Move = new Vector2(0f, 0.6f) };
                    yield return null;
                    Shoot(cam, (cam.transform.position, cam.transform.position + cam.transform.forward), Path.Combine(folder, $"f{f:0000}.ppm"), VideoWidth, VideoHeight);
                }
                Time.captureFramerate = 0;
                Object.Destroy(app.gameObject);
                yield return null;
                yield return null;
            }
            Time.captureFramerate = 0;
            Grafico.Tier = keepTier; Grafico.Locked = keepLock; Objetos.Off = keepOff;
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
                var line = new byte[width * 3];
                for (var y = height - 1; y >= 0; y--)
                {
                    for (var x = 0; x < width; x++)
                    {
                        var c = pixels[y * width + x];
                        line[x * 3] = c.r; line[x * 3 + 1] = c.g; line[x * 3 + 2] = c.b;
                    }
                    file.Write(line, 0, line.Length);
                }
            }
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
            t.SetPositionAndRotation(keepPos, keepRot);
        }
    }
}
