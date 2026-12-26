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
    /// Fotos da fase escondida (cartão 104): a passagem na caverna (normal e piscando) e as salas amarelas.
    /// Só roda com BENTO_OCULTA_FOTOS=pasta; grava .ppm.
    /// </summary>
    public class Oculta104FotoPlayTests
    {
        private const int Width = 1280, Height = 720;
        private const int Samples = 4;
        private const string Story = "nave-do-bipe";

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Oculta104_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_OCULTA_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;

            // 1. A passagem na caverna, vista de quem vem pelo corredor.
            var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter("caverna-3");
            yield return Ready(app);
            var game = app.Game;
            var entrance = game.LevelRoot.GetComponentInChildren<OcultaEntrance>();
            var at = entrance.transform.position;
            game.Player.Teleport(at + new Vector3(5f, 0f, -2.4f), 270f);
            game.Camera.Snap();
            yield return new WaitForSeconds(1f);
            game.Player.Frozen = true;
            var cam = game.Camera.Camera;
            Shoot(cam, null, Path.Combine(dir, "entrada-0-jogo.ppm"));
            Shoot(cam, (at + new Vector3(9f, 1.9f, -2.6f), at + new Vector3(0f, 1.6f, 0f)), Path.Combine(dir, "entrada-1-corredor.ppm"));
            Shoot(cam, (at + new Vector3(-1.5f, 1.7f, -5f), at + new Vector3(0f, 1.6f, 0f)), Path.Combine(dir, "entrada-2-perto.ppm"));
            for (var t = 0f; t < 12f; t += Time.deltaTime)
            {
                if (entrance.Glitching && entrance.transform.Find("Paper").gameObject.activeSelf) break;
                yield return null;
            }
            Shoot(cam, (at + new Vector3(-1.5f, 1.7f, -5f), at + new Vector3(0f, 1.6f, 0f)), Path.Combine(dir, "entrada-3-piscando.ppm"));
            Object.Destroy(app.gameObject);
            yield return null;
            yield return null;

            // 2. As salas amarelas.
            app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(GameApp.SecretLevel);
            yield return Ready(app);
            game = app.Game;
            cam = game.Camera.Camera;
            yield return new WaitForSeconds(0.3f);
            Shoot(cam, null, Path.Combine(dir, "oculta-0-jogo.ppm"));
            // Cada sala com a criança lá dentro: as luzes que valem são as mais perto dela.
            var rooms = new[]
            {
                ("oculta-1-saguao", new Vector3(-23f, 0f, -5f), new Vector3(-20.5f, 2.6f, -1f), new Vector3(-23.5f, 1.3f, -12f)),
                ("oculta-2-pilares", new Vector3(-25f, 0f, 17f), new Vector3(-32.5f, 2.2f, 11f), new Vector3(-12f, 1.4f, 23f)),
                ("oculta-3-escritorio", new Vector3(-19f, 0f, 33f), new Vector3(-10.5f, 2.9f, 29.5f), new Vector3(-26f, 0.9f, 38.5f)),
                ("oculta-4-piscina", new Vector3(3f, 0f, 27f), new Vector3(-3.5f, 3.1f, 23.5f), new Vector3(17f, 0.2f, 32f)),
            };
            foreach (var (name, stand, eye, look) in rooms)
            {
                game.Player.Teleport(stand, 0f);
                game.Camera.Snap();
                yield return new WaitForSeconds(0.8f);
                Shoot(cam, (eye, look), Path.Combine(dir, name + ".ppm"));
                Shoot(cam, null, Path.Combine(dir, name + "-jogo.ppm"));
            }
            // Trecho escuro: a criança lá dentro, só o brilho do robô e a sombra de olhos grandes.
            game.Player.Teleport(new Vector3(11f, 0f, 7f), 90f);
            game.Camera.Snap();
            yield return new WaitForSeconds(2.5f);
            Shoot(cam, null, Path.Combine(dir, "oculta-6-escuro-jogo.ppm"));
            Shoot(cam, (new Vector3(7.5f, 2.3f, 5f), new Vector3(17f, 0.6f, 7f)), Path.Combine(dir, "oculta-7-escuro-sombra.ppm"));
            // Interruptor virado: as luzes voltam.
            game.Events.Publish(new Signal { Name = "oculta-c" });
            yield return new WaitForSeconds(1.5f);
            Shoot(cam, (new Vector3(-0.5f, 2.6f, -11f), new Vector3(20f, 0.8f, -3f)), Path.Combine(dir, "oculta-8-luz-de-volta.ppm"));

            // 3. O chefão: a sombra grande na arena do fundo. Parada, no aviso (inchando) e tonta com a luz.
            var arena = game.LevelRoot.GetComponentInChildren<Arena>();
            var mid = arena.transform.position;
            game.Player.Teleport(arena.SafePoint, 180f);
            game.Camera.Snap();
            yield return new WaitForSeconds(2.5f);
            var boss = game.LevelRoot.GetComponentInChildren<ShadowKing>();
            if (boss != null)
            {
                Shoot(cam, null, Path.Combine(dir, "chefe-0-jogo.ppm"));
                Shoot(cam, BossView(boss, mid), Path.Combine(dir, "chefe-1-parada.ppm"));
                game.Player.Teleport(mid + new Vector3(0f, 0f, 1.5f), 180f);
                for (var t = 0f; t < 14f && !boss.Swelling; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.5f);
                Shoot(cam, BossView(boss, mid), Path.Combine(dir, "chefe-2-aviso.ppm"));
                game.Player.Teleport(boss.PlateAt(0), 0f);
                game.Camera.Snap();
                for (var t = 0f; t < 3f && !boss.Dazed; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.8f);
                Shoot(cam, BossView(boss, mid), Path.Combine(dir, "chefe-3-tonta.ppm"));
                Shoot(cam, null, Path.Combine(dir, "chefe-4-tonta-jogo.ppm"));
                Shoot(cam, (mid + new Vector3(0f, 3.4f, 8.5f), mid + new Vector3(0f, 0.8f, -2f)), Path.Combine(dir, "chefe-5-arena.ppm"));
            }
            Object.Destroy(app.gameObject);
            yield return null;
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
        }

        private static IEnumerator Ready(GameApp app)
        {
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return new WaitForSeconds(2f);
            var fx = app.Game.LevelRoot.GetComponent<GraficoLevel>();
            for (var t = 0f; fx != null && !fx.Baked && t < 20f; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1f);
        }

        // De frente para o chefão, um pouco para o lado do meio da arena.
        private static (Vector3 eye, Vector3 at)? BossView(ShadowKing boss, Vector3 mid)
        {
            var at = boss.transform.position + Vector3.up * 1.4f;
            var from = boss.transform.position + boss.transform.forward * 6f + boss.transform.right * 1.5f;
            from.y = mid.y + 2.2f;
            return (from, at);
        }

        // view nulo = a câmera do jogo, do jeito que está.
        private static void Shoot(Camera camera, (Vector3 eye, Vector3 at)? view, string path)
        {
            var t = camera.transform;
            var keepPos = t.position; var keepRot = t.rotation;
            if (view.HasValue) t.SetPositionAndRotation(view.Value.eye, Quaternion.LookRotation(view.Value.at - view.Value.eye));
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
