using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Fotos do HUD, da pausa, da lojinha e do fade em iPad e iPhone. Só roda com BENTO_HUD_DIR.</summary>
    public sealed class HudCartaoFotoPlayTests
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator Fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_HUD_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("sem BENTO_HUD_DIR");
            Directory.CreateDirectory(dir);
            foreach (var (screen, w, h) in new[] { ("ipad", 1024, 768), ("iphone", 1624, 750) })
            {
                Hud109Tela.SetSize(w, h);
                for (var i = 0; i < 20; i++) yield return null;
                var story = "nave-do-bipe";
                var store = new MemorySaveStore();
                store.Save(0, new SaveData { story = story, inventory = new[] {
                    new SaveData.Counter { kind = "nut", total = 99999 }, new SaveData.Counter { kind = "gear", total = 99999 } } });
                Difficulty.Save(store, 0, DifficultyLevel.Normal);
                var app = GameApp.Create(store);
                yield return new WaitForSeconds(3.5f);
                var game = app.Game;
                var cam = game.Camera.Camera;
                app.Title.ShopButton.onClick.Invoke();
                yield return new WaitForSeconds(3f);
                Hud109Tela.Capture(game.Camera.Camera, Path.Combine(dir, screen + "-loja.ppm"));
                Object.Destroy(app.gameObject);
                yield return null;

                app = GameApp.Create(store);
                yield return null;
                app.Play(0, ViewMode.Screen);
                game = app.Game;
                app.Enter(LevelLoader.Levels(story)[0]);
                app.Story.Advance(999f);
                for (var i = 0; i < 30; i++) yield return null;
                if (app.Opening != null && app.Opening.Playing) app.Opening.Stop();
                for (var t = 0f; t < 25f && (game.Cutscenes.Playing || t < 4f); t += Time.deltaTime) yield return null;
                cam = game.Camera.Camera;
                foreach (var (name, nuts, gears, pack) in new[] { ("hud-1180", 1180, 100, 0), ("hud-99999", 99999, 99999, 12) })
                {
                    game.Inventory.Set("nut", nuts);
                    game.Inventory.Set("gear", gears);
                    game.Inventory.Set("villain", pack);
                    yield return new WaitForSeconds(0.6f);
                    Hud109Tela.Capture(cam, Path.Combine(dir, screen + "-" + name + ".ppm"));
                }
                // Como fica com o joystick na mão: o app esconde os controles de toque.
                var touch = app.GetComponentInChildren<TouchInput>(true);
                touch.SetVisible(false);
                yield return null;
                Hud109Tela.Capture(cam, Path.Combine(dir, screen + "-controle.ppm"));
                var transition = game.Transition;
                transition.Enabled = true;
                transition.Manual = true;
                transition.Run(TransitionKind.Iris, () => { });
                for (var i = 0; i < 5; i++) transition.Step(0.05f);
                yield return null;
                // A ordem 1000 deixaria o fade atrás da lente na foto (Hud109Tela só vai até 200).
                foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    if (canvas.name == "ScreenTransition") canvas.sortingOrder = 199;
                Hud109Tela.Capture(cam, Path.Combine(dir, screen + "-fade.ppm"));
                transition.Settle();
                Object.Destroy(app.gameObject);
                yield return null;
            }
        }
    }
}
