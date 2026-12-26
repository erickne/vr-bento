using System.Collections;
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
    /// Fotos e vídeo das pegadas e da poeira do pé (cartão 110): a criança anda, corre, pula e a câmera fica atrás e em
    /// cima, mostrando o rastro. Só roda com BENTO_PEGADAS_FOTOS=pasta (fotos) ou BENTO_PEGADAS_VIDEO=pasta (quadros do vídeo).
    /// BENTO_PEGADAS_FASES troca a lista de fases (padrão: uma por chão).
    /// </summary>
    public class Pegadas110FotoPlayTests
    {
        private const int Width = 1600, Height = 900, Samples = 4;
        private const int VideoWidth = 854, VideoHeight = 480, VideoFps = 30;
        private const string DefaultLevels = "floresta-1,gelo-1,deserto-1,pantano-1,vulcao-1";
        private const float WalkS = 2.4f, RunS = 1.9f;       // s andando e depois correndo antes da foto
        private const float WalkStick = 0.55f;               // meia alavanca: anda sem correr
        private const string Story = "nave-do-bipe";

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Pegadas110_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_PEGADAS_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var list = System.Environment.GetEnvironmentVariable("BENTO_PEGADAS_FASES");
            if (string.IsNullOrEmpty(list)) list = DefaultLevels;
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            foreach (var entry in list.Split(','))
            {
                var level = entry.Trim();
                if (level.Length == 0) continue;
                var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(level);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(2f);
                var game = app.Game;
                var fx = game.LevelRoot.GetComponent<GraficoLevel>();
                for (var t = 0f; fx != null && !fx.Baked && t < 20f; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(1f);
                var input = new ScriptedInput();
                game.Input = input;
                yield return new WaitForSeconds(0.3f);
                var cam = game.Camera.Camera;

                var go = OpenWay(game.Player.Body.position);
                var start = game.Player.Body.position;
                yield return Hold(game, input, go, WalkStick, WalkS, false, false);
                Debug.Log($"PEGADAS {level} andou: de {start} para {game.Player.Body.position} (queria {go}) vel={game.Player.Velocity} camfrente={game.Camera.PlanarForward}");
                yield return Hold(game, input, go, 1f, 0.05f, true, false);     // Run liga a corrida (é um interruptor)
                yield return Hold(game, input, go, 1f, RunS, false, false);
                yield return Hold(game, input, go, 1f, 0.05f, false, true);
                yield return Hold(game, input, go, 1f, 0.9f, false, false);     // voa e pousa correndo
                input.Held = default;
                yield return new WaitForSeconds(0.25f);
                game.Player.Frozen = true;

                var body = game.Player.Body;
                var p = body.position;
                var h = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
                var side = Vector3.Cross(Vector3.up, h);
                var views = new[]
                {
                    (p - h * 7f + Vector3.up * 6f, p - h * 3.6f),                                  // atrás e em cima: o rastro entre a câmera e a criança
                    (p - h * 2.3f + side * 1.3f + Vector3.up * 1.5f, p - h * 1.2f),                    // de perto, na altura do pé
                    (p - h * 5.5f + side * 6.5f + Vector3.up * 4.4f, p - h * 5f),                      // de lado, o rastro todo
                };
                for (var i = 0; i < views.Length; i++) Shoot(cam, views[i], Path.Combine(dir, $"{level}-{i}.ppm"), Width, Height);
                Debug.Log($"PEGADAS foto {level}: pos={p} vel={game.Player.Velocity}");
                game.Player.Frozen = false;
                Object.Destroy(app.gameObject);
                yield return null;
                yield return null;
            }
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
        }

        /// <summary>Vídeo: uma pasta de quadros por fase (andando e depois correndo), câmera atrás e em cima da criança.</summary>
        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Pegadas110_video()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_PEGADAS_VIDEO");
            if (string.IsNullOrEmpty(dir)) yield break;
            var list = System.Environment.GetEnvironmentVariable("BENTO_PEGADAS_FASES");
            if (string.IsNullOrEmpty(list)) list = "deserto-1,gelo-1";
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            foreach (var entry in list.Split(','))
            {
                var level = entry.Trim();
                if (level.Length == 0) continue;
                var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(level);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(3f);
                var game = app.Game;
                var fx = game.LevelRoot.GetComponent<GraficoLevel>();
                for (var t = 0f; fx != null && !fx.Baked && t < 20f; t += Time.deltaTime) yield return null;
                var input = new ScriptedInput();
                game.Input = input;
                yield return new WaitForSeconds(0.3f);
                var cam = game.Camera.Camera;
                var folder = Path.Combine(dir, level);
                Directory.CreateDirectory(folder);
                Time.captureFramerate = VideoFps;
                var frames = Mathf.RoundToInt((WalkS + RunS + 1.2f) * VideoFps);
                var runAt = Mathf.RoundToInt(WalkS * VideoFps);
                var smooth = Vector3.ProjectOnPlane(game.Player.Body.forward, Vector3.up).normalized;
                var go = OpenWay(game.Player.Body.position);
                var low = System.Environment.GetEnvironmentVariable("BENTO_PEGADAS_PASSO") == "1";
                var avatar = game.Player.Body.GetComponentInChildren<PlayerAvatar>();
                var boots = new System.Collections.Generic.List<Transform>();
                foreach (var tr in avatar.GetComponentsInChildren<Transform>()) if (tr.name == "Foot") boots.Add(tr);
                var frameNow = 0;
                var lastAt = new Vector3[2];
                avatar.FootDown += c =>
                {
                    var boot = boots[c.Side].position;
                    var gap = Vector2.Distance(new Vector2(boot.x, boot.z), new Vector2(c.Ankle.x, c.Ankle.z));
                    var stride = lastAt[c.Side] == Vector3.zero ? 0f : Vector3.Distance(lastAt[c.Side], c.Ankle);
                    lastAt[c.Side] = c.Ankle;
                    Debug.Log($"PEGADAS contato {level} f={frameNow} lado={c.Side} vel={c.Speed:0.0} ankle={c.Ankle} folga_bota={gap:0.000} passada_mesmo_pe={stride:0.00}");
                };
                for (var f = 0; f < frames; f++)
                {
                    frameNow = f;
                    input.Held = Stick(game, go, f < runAt ? WalkStick : 1f, f == runAt, false);
                    yield return null;
                    var body = game.Player.Body;
                    var h = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
                    smooth = Vector3.Slerp(smooth, h, 0.08f);
                    var p = body.position;
                    var view = low ? (p - smooth * 2.2f + Vector3.up * 0.8f, p - smooth * 0.5f + Vector3.up * 0.05f)
                        : (p - smooth * 4.8f + Vector3.up * 3.4f, p - smooth * 0.5f + Vector3.up * 0.4f);
                    Shoot(cam, view, Path.Combine(folder, $"f{f:0000}.ppm"), VideoWidth, VideoHeight);
                }
                Time.captureFramerate = 0;
                Object.Destroy(app.gameObject);
                yield return null;
                yield return null;
            }
            Time.captureFramerate = 0;
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
        }

        private static IEnumerator Hold(GameContext game, ScriptedInput input, Vector3 go, float stick, float seconds, bool run, bool jump)
        {
            var first = true;
            for (var t = 0f; t < seconds || first; t += Time.deltaTime)
            {
                input.Held = Stick(game, go, stick, run && first, jump && first);
                first = false;
                yield return null;
            }
        }

        // A alavanca que leva a criança para a direção go (no mundo), qualquer que seja a vista da câmera agora.
        private static InputFrame Stick(GameContext game, Vector3 go, float amount, bool run, bool jump)
        {
            var forward = game.Camera.PlanarForward;
            var right = Vector3.Cross(Vector3.up, forward);
            return new InputFrame { Move = new Vector2(Vector3.Dot(go, right), Vector3.Dot(go, forward)).normalized * amount, Run = run, JumpPressed = jump, JumpHeld = jump };
        }

        // A direção (de 16) com mais chão livre pela frente: sem parede na altura do peito e com chão embaixo.
        private static Vector3 OpenWay(Vector3 from)
        {
            var best = Vector3.forward; var bestFree = -1f;
            for (var a = 0; a < 16; a++)
            {
                var dir = Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward;
                var free = 0f;
                for (var m = 1f; m <= 26f; m += 1f)
                {
                    var probe = from + dir * m;
                    if (Physics.Raycast(from + Vector3.up * 0.7f, dir, m, ~0, QueryTriggerInteraction.Ignore)) break;
                    if (!Physics.Raycast(probe + Vector3.up * 1.2f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore)) break;
                    free = m;
                }
                if (free > bestFree + 0.5f) { bestFree = free; best = dir; }
            }
            Debug.Log($"PEGADAS caminho livre: {bestFree} m para {best}");
            return best;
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
