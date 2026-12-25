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
            app.Story.Advance(999f);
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
