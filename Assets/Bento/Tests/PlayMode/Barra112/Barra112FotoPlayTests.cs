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
    /// Fotos da barra de ferramentas e da explicação das dificuldades (cartão 112) em iPad 2048x1536 e iPhone 2532x1170.
    /// Só roda com BENTO_BARRA_FOTOS=pasta (sem ela, passa em branco). Não afirma nada: serve para olhar.
    /// </summary>
    public class Barra112FotoPlayTests
    {
        private static readonly (string Name, int W, int H)[] Screens = { ("ipad", 2048, 1536), ("iphone", 2532, 1170) };
        private static readonly string[] Tools = { "umbrella", "jetpack", "shield", "magnet", "lantern", "skate" };
        private const string Story = "nave-do-bipe";
        private const string Level = "floresta-1";

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Barra112_fotos_da_barra_e_do_guia()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_BARRA_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            foreach (var screen in Screens)
            {
                Hud109Tela.SetSize(screen.W, screen.H);
                for (var i = 0; i < 20; i++) yield return null;

                foreach (var scene in new[] { "facil", "normal", "dificil", "pausa" })
                {
                    var level = scene == "facil" ? DifficultyLevel.Easy : scene == "dificil" ? DifficultyLevel.Hard : DifficultyLevel.Normal;
                    var store = new MemorySaveStore();
                    Difficulty.Save(store, 0, level);
                    var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter(Level);
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(2f);
                    var game = app.Game;
                    game.Player.Frozen = true;
                    foreach (var t in Tools) if (!game.Items.IsRegistered(t)) game.Items.Register(t, t);
                    game.Items.AllowForLevel(Tools);
                    for (var i = 0; i < (scene == "pausa" ? 6 : 4); i++) game.Items.Give(Tools[i]);
                    yield return new WaitForSeconds(0.3f);
                    game.Items.Select("jetpack");
                    if (scene == "dificil") game.Items.SetOff("umbrella", true);
                    if (scene == "normal" || scene == "dificil") game.Items.SetUseful("shield", true);
                    yield return null;
                    if (scene == "pausa")
                    {
                        game.Items.StoreAway("magnet");
                        app.GetComponentInChildren<PauseMenu>(true).Open();
                        yield return new WaitForSeconds(0.6f);
                    }
                    Shoot(app, dir, screen.Name, scene);
                    Object.Destroy(app.gameObject);
                    yield return null;
                    yield return null;
                }

                // Barras pela metade: 2 porcas de 5 (missão e tarefa da pausa a 40%) e 2 de 60 no contador (só o toco da barra).
                {
                    var store = new MemorySaveStore();
                    Difficulty.Save(store, 0, DifficultyLevel.Normal);
                    var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter(Level);
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(2f);
                    var game = app.Game;
                    game.Player.Frozen = true;
                    for (var i = 0; i < 2; i++) game.Events.Publish(new Collected { Kind = "nut", Amount = 1, Position = Vector3.zero });
                    yield return new WaitForSeconds(1f);
                    Shoot(app, dir, screen.Name, "parcial");
                    app.GetComponentInChildren<PauseMenu>(true).Open();
                    yield return new WaitForSeconds(0.8f);
                    Shoot(app, dir, screen.Name, "parcial-pausa");
                    Object.Destroy(app.gameObject);
                    yield return null;
                }

                // Chefão: a barra de vida do chefe (Estilo.ProgressBar grande) com o HUD do normal.
                {
                    var store = new MemorySaveStore();
                    Difficulty.Save(store, 0, DifficultyLevel.Normal);
                    var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter("pantano-1");
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(2f);
                    var game = app.Game;
                    var arena = game.LevelRoot.GetComponentInChildren<Bento.Mechanics.Arena>();
                    if (arena != null)
                    {
                        var t = arena.transform;
                        game.Player.Teleport(t.position + t.forward * (arena.Radius - 3f), Quaternion.LookRotation(-t.forward).eulerAngles.y);
                        yield return new WaitForSeconds(2.5f);
                        game.Player.Frozen = true;
                        yield return new WaitForSeconds(0.2f);
                        Shoot(app, dir, screen.Name, "chefe");
                    }
                    Object.Destroy(app.gameObject);
                    yield return null;
                }

                // Explicação: um cartão destacado por nível (a animação está em instantes diferentes em cada foto).
                {
                    var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
                    yield return new WaitForSeconds(1.5f);
                    // Cartão 127: o título não tem mais o seletor; a explicação é montada aqui para a foto.
                    var guide = DifficultyGuide.Create(app.transform);
                    for (var i = 0; i < 3; i++)
                    {
                        guide.Open((DifficultyLevel)i);
                        yield return new WaitForSeconds(0.6f + 0.5f * i);
                        Shoot(app, dir, screen.Name, "guia" + i);
                    }
                    guide.Close();
                    yield return new WaitForSeconds(0.3f);
                    Shoot(app, dir, screen.Name, "titulo");
                    Object.Destroy(app.gameObject);
                    yield return null;
                }
            }
        }

        private static void Shoot(GameApp app, string dir, string screen, string scene)
        {
            Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(dir, $"{screen}-{scene}.ppm"));
            Debug.Log($"BARRA112 foto {screen}-{scene} {Screen.width}x{Screen.height}");
        }
    }
}
