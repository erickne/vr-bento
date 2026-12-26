using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos da identidade única (cartão 109): título, mapa, guarda-roupa, álbum e HUD do óculos em iPad e iPhone.
    /// Só roda com BENTO_HUD_FOTOS=pasta; BENTO_HUD_TELAS=ipad refaz uma tela só.
    /// </summary>
    public class Hud109IdentidadeFotoPlayTests
    {
        private static readonly (string Name, int W, int H)[] Screens = { ("ipad", 2048, 1536), ("iphone", 2532, 1170) };
        private const string Story = "nave-do-bipe";

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Hud109_fotos_da_identidade()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_HUD_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var onlyScreens = System.Environment.GetEnvironmentVariable("BENTO_HUD_TELAS");
            foreach (var screen in Screens)
            {
                if (!string.IsNullOrEmpty(onlyScreens) && System.Array.IndexOf(onlyScreens.Split(','), screen.Name) < 0) continue;
                Hud109Tela.SetSize(screen.W, screen.H);
                for (var i = 0; i < 20; i++) yield return null;

                var levels = LevelLoader.Levels(Story);
                var store = new MemorySaveStore();
                var done = new string[Mathf.Min(5, levels.Length)];
                System.Array.Copy(levels, done, done.Length);
                store.Save(0, new SaveData { story = Story, level = levels[Mathf.Min(5, levels.Length - 1)], completedLevels = done });
                store.Save(1, new SaveData { story = Story, level = levels[0], completedLevels = new[] { levels[0] } });
                var app = GameApp.Create(store);
                yield return null;
                var cam = app.Game.Camera.Camera;
                yield return new WaitForSeconds(3.5f);
                Shot(cam, dir, screen.Name, "titulo");

                app.Title.Parents.Open();
                yield return null; yield return null;
                Shot(cam, dir, screen.Name, "pais");
                app.Title.Parents.Close();
                yield return null;

                app.Play(app.Title.Slot, ViewMode.Screen); // cartão 127: o jogar do título agora pergunta dificuldade e historinha antes
                yield return new WaitForSeconds(1.2f);
                Shot(cam, dir, screen.Name, "mapa");

                app.Game.Inventory.Add("album:fox", 2);
                app.Game.Inventory.Add("album:duck", 1);
                app.Map.AlbumButton.onClick.Invoke();
                yield return null; yield return null;
                yield return new WaitForSeconds(1.5f);
                Shot(cam, dir, screen.Name, "album");
                app.Album.Hide();

                var all = CosmeticCatalog.All;
                for (var i = 0; i < all.Count; i += 5) app.Wardrobe.Unlock(all[i].Id);
                app.Wardrobe.Wear(all[0].Id);
                app.Map.WardrobeButton.onClick.Invoke();
                yield return null; yield return null;
                yield return new WaitForSeconds(0.5f);
                Shot(cam, dir, screen.Name, "guarda");
                app.WardrobeScreen.BackButton.onClick.Invoke();
                yield return null;
                Object.Destroy(app.gameObject);
                yield return null; yield return null;

                // HUD do óculos: entra na fase, troca para o óculos e fotografa o painel de frente com uma câmera de apoio.
                var play = new MemorySaveStore();
                Difficulty.Save(play, 0, DifficultyLevel.Normal);
                var game = GameApp.Create(play, Story, levels);
                yield return null;
                game.Play(0, ViewMode.Screen);
                game.Enter("floresta-1");
                game.Story.Advance(999f); game.Opening.Advance(999f);
                yield return new WaitForSeconds(2f);
                game.Game.Events.Publish(new Collected { Kind = "nut", Amount = 3, Position = Vector3.zero });
                game.Game.Player.Frozen = true;
                game.GetComponentInChildren<CameraDirector>().Switch(ViewMode.Goggles);
                yield return new WaitForSeconds(1.2f);
                var hud = game.GetComponentInChildren<Hud>();
                if (hud != null && hud.Goggles != null)
                {
                    var panel = hud.Goggles.transform;
                    var go = new GameObject("FotoOculos");
                    var tmp = go.AddComponent<Camera>();
                    tmp.CopyFrom(game.Game.Camera.Camera);
                    tmp.fieldOfView = 40f;
                    go.transform.SetPositionAndRotation(panel.position - panel.forward * 0.5f, Quaternion.LookRotation(panel.forward, Vector3.up));
                    yield return null;
                    Shot(tmp, dir, screen.Name, "oculos");
                    Object.Destroy(go);
                }
                else Debug.Log("HUD109: sem painel do óculos");
                Object.Destroy(game.gameObject);
                yield return null; yield return null;
            }
        }

        private static void Shot(Camera camera, string dir, string screen, string scene)
        {
            Hud109Tela.Capture(camera, Path.Combine(dir, $"{screen}-{scene}.ppm"));
            Debug.Log($"HUD109 foto {screen}-{scene} {Screen.width}x{Screen.height}");
        }
    }
}
