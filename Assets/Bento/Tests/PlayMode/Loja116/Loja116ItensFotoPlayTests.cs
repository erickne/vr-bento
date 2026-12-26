using System.Collections;
using System.Collections.Generic;
using System.IO;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos dos itens achados na fase (cartão 116): cada peça de pegar, antes (ícone chato girando) e depois (modelo 3D girando),
    /// em dois quadros com meio segundo de diferença para mostrar o giro. Só roda com BENTO_LOJA_ITENS=pasta.
    /// </summary>
    public class Loja116ItensFotoPlayTests
    {
        private const int Width = 1800, Height = 520;
        private const float GapM = 2.6f;
        private const float FlatSizeM = 1.3f;           // o tamanho que o ícone chato tinha antes
        private const float FrameGapS = 0.55f;
        private static readonly Color Backdrop = new Color(0.55f, 0.72f, 0.86f);

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Loja116_itens()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_LOJA_ITENS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var made = new List<GameObject>();
            var sun = new GameObject("Loja116Sun");
            made.Add(sun);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            var camGo = new GameObject("Loja116Camera");
            made.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Backdrop; cam.fieldOfView = 30f; cam.enabled = false;

            var game = TestKit.Game(out var player, out _);
            var floor = TestKit.Floor(80f);
            made.Add(floor);
            ItemMechanics.Register(game.Mechanics);
            player.Body.position = new Vector3(0f, 0f, 30f);
            var ids = ItemModels.All;
            // Duas fileiras: a de trás (z = 0) vira o "antes" (ícone chato, como era), a da frente (z = -8) é o jeito novo.
            var rowFlat = new List<ItemPickup>(); var rowModel = new List<ItemPickup>();
            for (var i = 0; i < ids.Length; i++)
            {
                var x = (i - (ids.Length - 1) * 0.5f) * GapM;
                rowFlat.Add(game.Mechanics.Spawn("itempickup", TestKit.At(game, new Vector3(x, 0f, 0f), "id=" + ids[i])).GetComponent<ItemPickup>());
                rowModel.Add(game.Mechanics.Spawn("itempickup", TestKit.At(game, new Vector3(x, 0f, -8f), "id=" + ids[i])).GetComponent<ItemPickup>());
            }
            yield return null;
            foreach (var pickup in rowFlat) MakeFlat(pickup, game);
            var half = ids.Length / 2;
            for (var frame = 1; frame <= 2; frame++)
            {
                for (var part = 0; part < 2; part++)
                {
                    var from = part == 0 ? 0 : half; var to = part == 0 ? half : ids.Length;
                    var cx = ((from + to - 1) * 0.5f - (ids.Length - 1) * 0.5f) * GapM;
                    Shoot(cam, new Vector3(cx, 2.4f, -16f), new Vector3(cx, 1.5f, -8f), Path.Combine(dir, $"depois-{part}-q{frame}.ppm"));
                    Shoot(cam, new Vector3(cx, 2.4f, -8f), new Vector3(cx, 1.5f, 0f), Path.Combine(dir, $"antes-{part}-q{frame}.ppm"));
                }
                var modelCount = 0;
                foreach (var p in rowModel) if (p.GetComponentInChildren<MeshRenderer>() != null) modelCount++;
                Debug.Log($"LOJA itens quadro {frame}: modelos3D={modelCount}/{rowModel.Count}");
                yield return new WaitForSeconds(FrameGapS);
            }
            foreach (var go in made) if (go != null) Object.Destroy(go);
            if (game.LevelRoot != null) Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        // Reproduz o jeito antigo: tira o modelo e põe de volta o ícone chato (SpriteRenderer de 1,3 m), com o mesmo giro da peça.
        private static void MakeFlat(ItemPickup pickup, GameContext game)
        {
            var icon = pickup.transform.Find("Visual/Icon");
            for (var i = icon.childCount - 1; i >= 0; i--) Object.Destroy(icon.GetChild(i).gameObject);
            var sprite = icon.gameObject.AddComponent<SpriteRenderer>();
            sprite.sprite = Icons.Get(game.Items.IconOf(pickup.Item));
            var px = sprite.sprite != null ? sprite.sprite.bounds.size.x : 1f;
            icon.localScale = Vector3.one * (FlatSizeM / Mathf.Max(0.01f, px));
        }

        private static void Shoot(Camera camera, Vector3 eye, Vector3 at, string path)
        {
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.aspect = Width / (float)Height;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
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
        }
    }
}
