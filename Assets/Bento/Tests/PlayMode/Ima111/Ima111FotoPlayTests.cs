using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 111: grava os quadros do ímã em lago-1 (lição do Bipe, raio, casco voando, caranguejo de costas com a bota
    /// e o anel de tempo, casco de volta, nozes puxadas). Só roda com BENTO_IMA_FOTOS=pasta; escreve pasta/f0001.ppm...
    /// e pasta/marks.txt (nome do momento e número do quadro).
    /// </summary>
    public class Ima111FotoPlayTests
    {
        private const int Width = 800, Height = 600, Fps = 15;

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Ima111_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_IMA_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            Grafico.Locked = true; Grafico.Tier = Grafico.Level.Completo;
            var app = GameApp.Create(new MemorySaveStore(), "nave-do-bipe", LevelLoader.Levels("nave-do-bipe"));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter("lago-1");
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return new WaitForSeconds(2f);
            var game = app.Game;
            var input = new ScriptedInput();
            game.Input = input;
            var crab = game.LevelRoot.GetComponentInChildren<Crab>();
            Assert.IsNotNull(crab, "caranguejo em lago-1");
            // Só um caranguejo na foto (o outro atravessa o quadro).
            foreach (var other in game.LevelRoot.GetComponentsInChildren<Crab>()) if (other != crab) Object.Destroy(other.gameObject);
            LogAssert.ignoreFailingMessages = true;   // o Rig solta aviso de NaN no primeiro quadro com passo fixo; não é do ímã
            var marks = new System.Text.StringBuilder();
            var frame = 0;
            var cam = game.Camera.Camera;
            Time.captureFramerate = Fps;

            IEnumerator Record(float seconds, string label)
            {
                for (var f = 0; f < Mathf.RoundToInt(seconds * Fps); f++)
                {
                    yield return null;
                    frame++;
                    var rt = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
                    cam.targetTexture = rt; cam.aspect = Width / (float)Height; cam.Render();
                    RenderTexture.active = rt;
                    var img = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                    img.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    cam.targetTexture = null; cam.ResetAspect(); RenderTexture.active = null;
                    WritePpm(Path.Combine(dir, $"f{frame:0000}.ppm"), img.GetPixels32());
                    Object.Destroy(img); rt.Release(); Object.Destroy(rt);
                    marks.AppendLine($"{label} {frame} t={f / (float)Fps:0.0}");
                }
            }

            // 1) longe do bicho: pega o ímã e o Bipe ensina.
            var spot = crab.transform.position + new Vector3(0f, 0.3f, -13f);
            game.Player.Teleport(spot, 0f);
            yield return new WaitForSeconds(0.5f);
            game.Items.Give(MagnetTool.Name);
            game.Items.Select(MagnetTool.Name);
            yield return Record(5.6f, "licao");
            // 2) a 8 m, de frente: um toque no botão de usar.
            game.Player.Teleport(crab.transform.position + new Vector3(0f, 0.3f, -5.5f), 0f);
            yield return Record(0.7f, "perto");
            input.Held = new InputFrame { UsePressed = true, UseHeld = true };
            yield return Record(0.07f, "toque");
            input.Held = default;
            yield return Record(9.5f, "ima");
            // 3) nozes: longe do bicho, ímã de novo.
            Collectible nut = null; var best = float.MaxValue;
            foreach (var c in game.LevelRoot.GetComponentsInChildren<Collectible>())
            {
                var d = (c.transform.position - crab.transform.position).magnitude;
                if (d > 25f && d < best) { best = d; nut = c; }
            }
            if (nut != null)
            {
                game.Player.Teleport(nut.transform.position + new Vector3(0f, 0.3f, -6f), 0f);
                yield return new WaitForSeconds(2.6f);   // recarga
                input.Held = new InputFrame { UsePressed = true, UseHeld = true };
                yield return Record(0.07f, "toque2");
                input.Held = default;
                yield return Record(2.5f, "nozes");
            }
            File.WriteAllText(Path.Combine(dir, "marks.txt"), marks.ToString());
            Time.captureFramerate = 0;
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
            Object.Destroy(app.gameObject);
            yield return null;
        }

        // Itens: [nome, em quem age (lição/alvo), esperar após usar (s), recarga (s)]
        private static readonly (string item, float afterUse, float cool)[] Itens =
        {
            ("magnet", 0.6f, 3f), ("icegun", 0.35f, 2f), ("boomerang", 1.0f, 1f), ("paint", 0.45f, 1.5f), ("blower", 0.35f, 2f),
            ("springboots", 0.45f, 4.5f), ("umbrella", 0.6f, 1f), ("lantern", 0.4f, 10.5f), ("shield", 0.4f, 12.5f), ("skate", 0.5f, 8.5f),
        };

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Ima111_itens_licoes()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_IMA_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            dir = Path.Combine(dir, "itens");
            Directory.CreateDirectory(dir);
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            Grafico.Locked = true; Grafico.Tier = Grafico.Level.Completo;
            var app = GameApp.Create(new MemorySaveStore(), "nave-do-bipe", LevelLoader.Levels("nave-do-bipe"));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter("lago-1");
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return new WaitForSeconds(2f);
            var game = app.Game;
            var input = new ScriptedInput();
            game.Input = input;
            LogAssert.ignoreFailingMessages = true;
            var cam = game.Camera.Camera;
            Time.captureFramerate = Fps;

            IEnumerator Snap(string name)
            {
                yield return null;
                var rt = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.aspect = Width / (float)Height; cam.Render();
                RenderTexture.active = rt;
                var img = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                img.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                cam.targetTexture = null; cam.ResetAspect(); RenderTexture.active = null;
                WritePpm(Path.Combine(dir, name + ".ppm"), img.GetPixels32());
                Object.Destroy(img); rt.Release(); Object.Destroy(rt);
            }

            // Cada foto num nível recém-carregado: o bicho não persegue a criança nem sobra efeito do item anterior.
            IEnumerator Fresh(string item, System.Action<Crab> got)
            {
                app.Enter("lago-1");
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(1.5f);
                game.Input = input;
                // A fase só deixa usar o ímã; a foto libera todos os itens.
                var all = new System.Collections.Generic.List<string>(); foreach (var it in Itens) all.Add(it.item);
                game.Items.AllowForLevel(all);
                var c = game.LevelRoot.GetComponentInChildren<Crab>();
                foreach (var other in game.LevelRoot.GetComponentsInChildren<Crab>()) if (other != c) Object.Destroy(other.gameObject);
                got(c);
                game.Player.Teleport(c.transform.position + new Vector3(0f, 0.3f, -5.5f), 0f);
                yield return new WaitForSeconds(0.4f);
            }

            foreach (var (item, after, cool) in Itens)
            {
                Crab crab = null;
                var umbrella = item == UmbrellaTool.Name;
                yield return Fresh(item, c => crab = c);
                game.Items.Give(item);
                game.Items.Select(item);
                yield return new WaitForSeconds(0.9f);
                yield return Snap(item + "_1licao");
                yield return new WaitForSeconds(5f);   // deixa a lição acabar
                crab.transform.position = game.Player.Body.position + new Vector3(0f, 0f, 5.5f);
                if (umbrella) game.Player.Teleport(game.Player.Body.position + new Vector3(0f, 9f, 0f), 0f);
                yield return new WaitForSeconds(0.3f);
                input.Held = new InputFrame { UsePressed = true, UseHeld = true };
                yield return null;
                input.Held = new InputFrame { UseHeld = true };
                yield return new WaitForSeconds(after);
                yield return Snap(item + "_2alvo");
                input.Held = default;

                yield return Fresh(item, c => crab = c);
                game.Items.Give(item);
                game.Items.Select(item);
                yield return new WaitForSeconds(6f);
                crab.gameObject.SetActive(false);
                if (umbrella) game.Player.Teleport(game.Player.Body.position, 0f);
                yield return new WaitForSeconds(0.3f);
                input.Held = new InputFrame { UsePressed = true, UseHeld = true };
                yield return null;
                input.Held = new InputFrame { UseHeld = false };
                yield return new WaitForSeconds(0.1f);
                yield return Snap(item + "_3nada");
                input.Held = default;
            }
            var log = new System.Text.StringBuilder();
            File.WriteAllText(Path.Combine(dir, "log.txt"), log.ToString());
            Time.captureFramerate = 0;
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
            Object.Destroy(app.gameObject);
            yield return null;
        }

        private static void WritePpm(string path, Color32[] pixels)
        {
            using (var file = new FileStream(path, FileMode.Create))
            {
                var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{Width} {Height}\n255\n");
                file.Write(header, 0, header.Length);
                var row = new byte[Width * 3];
                for (var y = Height - 1; y >= 0; y--)
                {
                    for (var x = 0; x < Width; x++) { var c = pixels[y * Width + x]; row[x * 3] = c.r; row[x * 3 + 1] = c.g; row[x * 3 + 2] = c.b; }
                    file.Write(row, 0, row.Length);
                }
            }
        }
    }
}
