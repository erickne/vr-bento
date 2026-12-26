using System.Collections;
using System.IO;
using System.Reflection;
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
    /// Fotos do HUD e da pausa (cartão 109) em duas telas: iPad 2048x1536 e iPhone 2532x1170. Quatro cenas por tela:
    /// parado, com itens/mochila/fôlego/efeito, chefão e pausa. Só roda com BENTO_HUD_FOTOS=pasta (sem ela, passa em branco).
    /// </summary>
    public class Hud109FotoPlayTests
    {
        private static readonly (string Name, int W, int H)[] Screens = { ("ipad", 2048, 1536), ("iphone", 2532, 1170) };
        private const string Story = "nave-do-bipe";
        private const string Normal = "floresta-1";
        private const string BossLevel = "pantano-1";
        private const float SettleS = 2f;

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Hud109_fotos_do_hud_e_da_pausa()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_HUD_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            // BENTO_HUD_TELAS=ipad refaz só uma tela; BENTO_HUD_CENAS=pausa,parado refaz só essas cenas.
            var onlyScreens = System.Environment.GetEnvironmentVariable("BENTO_HUD_TELAS");
            var onlyScenes = System.Environment.GetEnvironmentVariable("BENTO_HUD_CENAS");
            foreach (var screen in Screens)
            {
                if (!string.IsNullOrEmpty(onlyScreens) && System.Array.IndexOf(onlyScreens.Split(','), screen.Name) < 0) continue;
                Hud109Tela.SetSize(screen.W, screen.H);
                for (var i = 0; i < 20; i++) yield return null;
                Debug.Log($"HUD109 tela {screen.Name}: pedi {screen.W}x{screen.H}, tenho {Screen.width}x{Screen.height}");

                if (Wanted(onlyScenes, "parado") || Wanted(onlyScenes, "ativo") || Wanted(onlyScenes, "pausa"))
                {
                    var store = new MemorySaveStore();
                    Difficulty.Save(store, 0, DifficultyLevel.Hard);
                    var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter(Normal);
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(SettleS);
                    var game = app.Game;
                    game.Player.Frozen = true;
                    yield return new WaitForSeconds(0.5f);
                    if (Wanted(onlyScenes, "parado")) Shoot(app, dir, screen.Name, "parado");

                    // Progresso: nozes, um coração perdido, jetpack com o tanque pela metade, efeitos e fôlego baixo.
                    for (var i = 0; i < 3; i++) game.Events.Publish(new Collected { Kind = "nut", Amount = 1, Position = Vector3.zero });
                    game.Events.Publish(new Collected { Kind = "gear", Amount = 1, Position = Vector3.zero });
                    game.Events.Publish(new PlayerRespawned { Position = Vector3.zero });
                    game.Items.Give("jetpack");
                    game.Events.Publish(new ToolRecharge { Tool = "jetpack", Left = 0.55f });
                    game.Player.Abilities.AddBuff(Stat.Speed, 1.5f, 20f);
                    game.Player.Abilities.AddBuff(Stat.Jump, 1.5f, 8f);
                    game.Events.Publish(new BuffStarted { Stat = Stat.Speed, Multiplier = 1.5f, Seconds = 20f });
                    game.Events.Publish(new BuffStarted { Stat = Stat.Jump, Multiplier = 1.5f, Seconds = 8f });
                    SetStamina(game.Player, 0.45f);
                    yield return new WaitForSeconds(0.4f);
                    SetStamina(game.Player, 0.45f);
                    if (Wanted(onlyScenes, "ativo")) Shoot(app, dir, screen.Name, "ativo");

                    var pause = app.GetComponentInChildren<PauseMenu>(true);
                    pause.Open();
                    yield return new WaitForSeconds(0.6f);
                    if (Wanted(onlyScenes, "pausa")) Shoot(app, dir, screen.Name, "pausa");
                    Object.Destroy(app.gameObject);
                    yield return null;
                    yield return null;
                }

                if (Wanted(onlyScenes, "chefe"))
                {
                    var store = new MemorySaveStore();
                    Difficulty.Save(store, 0, DifficultyLevel.Normal);
                    var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter(BossLevel);
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(SettleS);
                    var game = app.Game;
                    var arena = game.LevelRoot.GetComponentInChildren<Arena>();
                    if (arena != null)
                    {
                        var t = arena.transform;
                        game.Player.Teleport(t.position + t.forward * (arena.Radius - 3f), Quaternion.LookRotation(-t.forward).eulerAngles.y);
                        yield return new WaitForSeconds(2.5f);
                        game.Player.Frozen = true;
                        yield return new WaitForSeconds(0.2f);
                        Shoot(app, dir, screen.Name, "chefe");
                    }
                    else Debug.Log("HUD109: sem arena em " + BossLevel);
                    Object.Destroy(app.gameObject);
                    yield return null;
                    yield return null;
                }
            }
        }

        private static bool Wanted(string list, string scene) =>
            string.IsNullOrEmpty(list) || System.Array.IndexOf(list.Split(','), scene) >= 0;

        private static void Shoot(GameApp app, string dir, string screen, string scene)
        {
            var cam = app.Game.Camera.Camera;
            Hud109Tela.Capture(cam, Path.Combine(dir, $"{screen}-{scene}.ppm"));
            Debug.Log($"HUD109 foto {screen}-{scene} {Screen.width}x{Screen.height}");
        }

        // O fôlego só tem leitura pública: troca pela propriedade do modelo, por reflexão, só para a foto.
        private static void SetStamina(IPlayer player, float value)
        {
            var motor = player as PlayerMotor;
            if (motor == null) return;
            var field = typeof(PlayerMotor).GetField("_model", BindingFlags.NonPublic | BindingFlags.Instance);
            var model = field?.GetValue(motor);
            var prop = model?.GetType().GetProperty("Stamina", BindingFlags.Public | BindingFlags.Instance);
            prop?.GetSetMethod(true)?.Invoke(model, new object[] { value });
        }
    }
}
