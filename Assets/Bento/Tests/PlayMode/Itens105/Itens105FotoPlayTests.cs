using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// Fotos do cartão 105, para olhar antes de aceitar: cada roupa nova no boneco (de frente e de costas), cada item
    /// de uso em uso e no pedestal de pegar, os ícones, a fileira do HUD cheia e o guarda-roupa com a prateleira.
    /// Só roda com BENTO_ITENS_FOTOS=pasta (precisa de placa de vídeo: sem -nographics).
    /// </summary>
    public class Itens105FotoPlayTests
    {
        private const int Width = 560, Height = 700;
        private const int WideWidth = 1600, WideHeight = 900;
        private const float SpacingM = 6f;            // m entre um boneco e outro (um não entra na foto do outro)
        private static readonly Color Backdrop = new Color(0.55f, 0.72f, 0.86f);
        private static readonly string[] Tools = { SpringBootsTool.Name, UmbrellaTool.Name, LanternTool.Name, ShieldTool.Name, SkateTool.Name };

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Itens105_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_ITENS_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var made = new List<GameObject>();
            var sun = new GameObject("Itens105Sun");
            made.Add(sun);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            var camGo = new GameObject("Itens105Camera");
            made.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            cam.fieldOfView = 28f;
            cam.enabled = false;

            // 1. Roupas novas no boneco.
            var ids = CosmeticCatalog.Ids105.Concat(CosmeticCatalog.Ids105Inicio).ToArray();
            for (var i = 0; i < ids.Length; i++)
            {
                var item = CosmeticCatalog.Find(ids[i]);
                var root = new GameObject("Itens105Avatar_" + item.Id);
                made.Add(root);
                root.transform.position = new Vector3(i * SpacingM, 100f, 0f);
                var avatar = PlayerAvatar.Create(root.transform);
                switch (item.Slot)
                {
                    case CosmeticSlot.Head: item.Build(avatar.HeadAnchor); break;
                    case CosmeticSlot.Back: item.Build(avatar.BackAnchor); break;
                    case CosmeticSlot.Body: avatar.SetBodyColors(item.Main, item.Accent); break;
                    default: item.Build(avatar.FeetAnchor); break;
                }
                yield return null;
                yield return null;
                var at = root.transform.position + Vector3.up * 0.85f;
                Shoot(cam, at + new Vector3(1.9f, 0.7f, 4.6f), at, Path.Combine(dir, $"roupa-{item.Id}-frente.ppm"), Width, Height);
                Shoot(cam, at + new Vector3(-2.3f, 0.9f, -4.3f), at, Path.Combine(dir, $"roupa-{item.Id}-costas.ppm"), Width, Height);
            }

            // 2. Itens de uso: em uso no boneco e no pedestal de pegar.
            var game = TestKit.Game(out var player, out var input);
            ((FakeCamera)game.Camera).AimDirection = Vector3.forward;
            var toolRoot = new GameObject("Itens105Tools");
            made.Add(toolRoot);
            var floor = TestKit.Floor(40f);
            made.Add(floor);
            ItemMechanics.Register(game.Mechanics);
            BubblerTool.Attach(game, toolRoot.transform);
            ToyBelt.Attach(game, toolRoot.transform);
            PlayerAvatar.Create(player.Body);
            game.Items.AllowForLevel(game.Items.Registered);
            // Os pedestais primeiro: quem já tem o item não vê a peça.
            for (var i = 0; i < Tools.Length; i++)
                game.Mechanics.Spawn("itempickup", TestKit.At(game, new Vector3(-4.4f + i * 2.2f, 0f, -12f), "id=" + Tools[i]));
            yield return new WaitForSeconds(0.3f);
            var row = new Vector3(0f, 0.8f, -12f);
            Shoot(cam, row + new Vector3(0f, 2.2f, 11f), row, Path.Combine(dir, "itens-pedestais.ppm"), WideWidth, WideHeight / 2);
            foreach (var tool in Tools)
            {
                game.Items.Give(tool);
                game.Items.Select(tool);
                player.Body.position = Vector3.zero;
                player.Grounded = true;
                player.Velocity = new Vector3(0f, 0f, 4f);
                if (tool == UmbrellaTool.Name)
                {
                    player.Body.position = new Vector3(0f, 1.5f, 0f);
                    player.Grounded = false;
                    player.Velocity = new Vector3(0f, -2f, 0f);
                    input.Held = new InputFrame { UseHeld = true };
                    yield return new WaitForSeconds(0.6f);
                }
                else
                {
                    input.Held = new InputFrame { UsePressed = true };
                    yield return null;
                    input.Held = default;
                    if (tool == SpringBootsTool.Name) player.Body.position = new Vector3(0f, 1.2f, 0f);
                    yield return new WaitForSeconds(0.25f);
                }
                var at = player.Body.position + Vector3.up * 0.95f;
                Shoot(cam, at + new Vector3(2.4f, 1.1f, 5.6f), at, Path.Combine(dir, $"item-{tool}-uso.ppm"), Width, Height);
                input.Held = default;
                // Espera o efeito acabar (bolha, prancha, luz) para não aparecer na foto do próximo.
                player.Abilities.AddBuff(ShieldTool.Buff, 1f, 0f);
                yield return new WaitForSeconds(Mathf.Max(LanternTool.LightS, SkateTool.RideS) + 0.3f);
            }
            game.Items.Select(ItemBelt.Bubbler);
            yield return null;

            // 3. Ícones, crus.
            foreach (var tool in Tools)
            {
                var icon = Readable(Icons.Get(game.Items.IconOf(tool)).texture);
                WritePpm(Path.Combine(dir, $"icone-{tool}.ppm"), icon.GetPixels32(), icon.width, icon.height);
            }

            // 4. HUD com o cinto cheio (só o skate e o guarda-chuva recarregando) e o guarda-roupa com a prateleira.
            var ui = new GameObject("Itens105Ui");
            made.Add(ui);
            foreach (var item in game.Items.Registered) game.Items.Give(item);
            game.Items.Select(ShieldTool.Name);
            var hud = Hud.Create(game, ui.transform);
            yield return null;
            yield return null;
            ShootCanvas(cam, hud.GetComponentInParent<Canvas>() ?? hud.GetComponentInChildren<Canvas>(), Path.Combine(dir, "hud-cinto-cheio.ppm"));
            hud.gameObject.SetActive(false);
            var owned = new GameContext();
            using (var w = new Wardrobe(game))
            {
                w.Unlock("floresta_helice");
                w.Unlock("gelo_abafador");
                w.Unlock("floresta_chapeu");
                var screen = WardrobeScreen.Create(ui.transform);
                // Prateleira com metade achada, para ver aceso e apagado lado a lado.
                var belt = new ItemBelt(owned.Events);
                foreach (var item in game.Items.Registered) belt.Register(item, game.Items.IconOf(item));
                foreach (var item in new[] { "jetpack", "magnet", SpringBootsTool.Name, UmbrellaTool.Name, SkateTool.Name }) belt.Give(item);
                screen.Belt = belt;
                screen.Show(w);
                screen.SelectSlot(CosmeticSlot.Head);
                yield return null;
                screen.FlipPage(1);
                yield return null;
                yield return null;
                ShootCanvas(cam, screen.GetComponentInChildren<Canvas>(true), Path.Combine(dir, "guarda-roupa-cabeca-pagina2.ppm"));
                screen.SelectSlot(CosmeticSlot.Back);
                yield return null;
                yield return null;
                ShootCanvas(cam, screen.GetComponentInChildren<Canvas>(true), Path.Combine(dir, "guarda-roupa-costas.ppm"));
                screen.Hide();
            }

            foreach (var go in made) if (go != null) Object.Destroy(go);
            if (game.LevelRoot != null) Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        private static void Shoot(Camera camera, Vector3 eye, Vector3 at, string path, int width, int height)
        {
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            Render(camera, path, width, height);
        }

        // A tela (canvas de sobrepor) passa um instante para a câmera da foto e volta.
        private static void ShootCanvas(Camera camera, Canvas canvas, string path)
        {
            if (canvas == null) return;
            var keepMode = canvas.renderMode;
            var keepMask = camera.cullingMask;
            camera.transform.SetPositionAndRotation(new Vector3(0f, -500f, 0f), Quaternion.identity);
            var target = new RenderTexture(WideWidth, WideHeight, 24);
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f;
            Canvas.ForceUpdateCanvases();
            Save(camera, target, path, WideWidth, WideHeight);
            canvas.renderMode = keepMode;
            canvas.worldCamera = null;
            camera.cullingMask = keepMask;
        }

        private static void Render(Camera camera, string path, int width, int height)
        {
            var target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            Save(camera, target, path, width, height);
        }

        private static void Save(Camera camera, RenderTexture target, string path, int width, int height)
        {
            camera.aspect = width / (float)height;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            camera.ResetAspect();
            WritePpm(path, image.GetPixels32(), width, height);
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
        }

        // PPM (o projeto não liga o módulo de PNG nos testes); o transparente vira o fundo azul do HUD.
        private static void WritePpm(string path, Color32[] pixels, int width, int height)
        {
            var back = (Color32)new Color(0.16f, 0.2f, 0.3f);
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
                        var a = c.a / 255f;
                        row[x * 3] = (byte)(c.r * a + back.r * (1f - a));
                        row[x * 3 + 1] = (byte)(c.g * a + back.g * (1f - a));
                        row[x * 3 + 2] = (byte)(c.b * a + back.b * (1f - a));
                    }
                    file.Write(row, 0, row.Length);
                }
            }
        }

        private static Texture2D Readable(Texture2D source)
        {
            if (source.isReadable) return source;
            var rt = RenderTexture.GetTemporary(source.width, source.height, 0);
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            copy.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);
            return copy;
        }
    }
}
