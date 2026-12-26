using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using Bento.Core;
using Bento.Core.Testing;

namespace Bento.Tests
{
    public class MiniGamesShotPlayTests
    {
        // Joga os dois até o fim (toque simulado) e, com BENTO_MINI_SHOT=pasta, fotografa.
        [UnityTest]
        public IEnumerator MiniGames_AbrirTocarETerminar()
        {
            var game = TestKit.Game(out var player, out _);
            var root = new GameObject("MiniRoot");
            var camera = new GameObject("MiniCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            var dir = System.Environment.GetEnvironmentVariable("BENTO_MINI_SHOT");
            foreach (var level in new[] { "pantano-2", "pantano-1" })
            {
                var done = false;
                var mini = MiniGameBook.Open(level, DifficultyLevel.Easy, game, root.transform, 1f, () => done = true);
                Assert.IsNotNull(mini);
                yield return new WaitForSeconds(1f);
                Shot(camera, dir, level + "-explica");
                while (mini.Explaining) yield return null;
                var pieces = mini.GetComponentsInChildren<EventTrigger>();
                if (level == "pantano-2")
                {
                    for (var i = 0; i < 3; i++) Tap(pieces, "Can", i);
                    yield return new WaitForSeconds(0.3f);
                    Shot(camera, dir, level + "-meio");
                    for (var i = 3; i < 6; i++) Tap(pieces, "Can", i);
                }
                else
                {
                    var cards = System.Array.FindAll(pieces, p => p.name == "Card");
                    var used = new bool[cards.Length];
                    for (var i = 0; i < cards.Length; i++)
                    {
                        if (used[i]) continue;
                        for (var j = i + 1; j < cards.Length; j++)
                        {
                            if (used[j] || cards[j].transform.Find("Face").GetComponent<UnityEngine.UI.Image>().sprite != cards[i].transform.Find("Face").GetComponent<UnityEngine.UI.Image>().sprite) continue;
                            used[i] = used[j] = true;
                            Press(cards[i]);
                            Press(cards[j]);
                            break;
                        }
                        if (i == 0) { yield return null; Shot(camera, dir, level + "-meio"); }
                    }
                }
                yield return new WaitForSeconds(0.5f);
                Shot(camera, dir, level + "-fim");
                yield return new WaitForSeconds(2.5f);
                Assert.IsTrue(done, "o mini game termina sozinho depois de completo: " + level);
            }
            Assert.IsNull(MiniGameBook.Open("pantano-2", DifficultyLevel.Normal, game, root.transform, 1f, () => { }));
            Object.Destroy(root);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
        }

        private static void Tap(EventTrigger[] all, string name, int index) => Press(System.Array.FindAll(all, p => p.name == name)[index]);

        private static void Press(EventTrigger piece) =>
            ExecuteEvents.Execute(piece.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerDownHandler);

        // Canvas de tela não aparece em batch: passa para a câmera só para a foto.
        private static void Shot(Camera camera, string dir, string name)
        {
            if (string.IsNullOrEmpty(dir)) return;
            var target = new RenderTexture(2048, 1536, 24);
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            camera.targetTexture = target;
            foreach (var canvas in canvases)
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(2048, 1536, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 2048, 1536), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            foreach (var canvas in canvases)
                if (canvas != null && canvas.worldCamera == camera) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var pixels = image.GetPixels32();
            using (var file = File.Create(Path.Combine(dir, name + ".ppm")))
            {
                var head = System.Text.Encoding.ASCII.GetBytes("P6\n2048 1536\n255\n");
                file.Write(head, 0, head.Length);
                for (var y = 1535; y >= 0; y--)
                    for (var x = 0; x < 2048; x++)
                    {
                        var p = pixels[y * 2048 + x];
                        file.WriteByte(p.r); file.WriteByte(p.g); file.WriteByte(p.b);
                    }
            }
            Object.Destroy(image);
            Object.Destroy(target);
        }
    }
}
