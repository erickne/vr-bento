using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos do cartão 119 no iPad (2048x1536): antes do golpe, depois do golpe (um coração a menos, empurrada, piscando),
    /// a barra de ferramentas sem desenhos do joystick e o painel dos pais. Só roda com BENTO_DANO_FOTOS=pasta
    /// (sem ela, passa em branco). Não afirma nada além do que a foto precisa.
    /// </summary>
    public class Dano119FotoPlayTests
    {
        private const string Story = "nave-do-bipe";
        private const string Level = "floresta-1";
        private static readonly string[] Tools = { "umbrella", "jetpack", "shield", "magnet", "lantern", "skate" };

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Dano119_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_DANO_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            Hud109Tela.SetSize(2048, 1536);
            for (var i = 0; i < 20; i++) yield return null;

            // Golpe de bicho no normal: 4 corações, um a menos depois, empurrada e piscando.
            {
                var store = new MemorySaveStore();
                Difficulty.Save(store, 0, DifficultyLevel.Normal);
                var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(Level);
                app.Story.Advance(999f);
                yield return new WaitForSeconds(2f);
                var game = app.Game;
                GiveTools(game);
                yield return new WaitForSeconds(0.6f);
                game.Player.Frozen = false;
                var motor = (PlayerMotor)game.Player;
                Shoot(app, dir, "1-antes");
                var before = motor.Body.position;
                var lives = game.Lives;
                Debug.Log("DANO119 antes: coracoes=" + lives.Left + "/" + lives.Max + " pos=" + before);
                var hit = Bento.Core.Damage.Hit(game, "foto", before - motor.Body.forward * 1.5f);
                Debug.Log("DANO119 golpe valeu=" + hit + " coracoes=" + lives.Left + "/" + lives.Max);
                var shotVisible = false;
                var shotHidden = false;
                var end = Time.time + 1.4f;
                while (Time.time < end && !(shotVisible && shotHidden))
                {
                    yield return null;
                    if (Time.time < end - 1.2f) continue;   // deixa o empurrão andar um pouco antes da foto
                    if (motor.Avatar.BlinkHidden && !shotHidden) { shotHidden = true; Shoot(app, dir, "3-golpe-sumido"); }
                    else if (!motor.Avatar.BlinkHidden && !shotVisible) { shotVisible = true; Shoot(app, dir, "2-golpe-visivel"); }
                }
                Debug.Log("DANO119 depois: coracoes=" + lives.Left + "/" + lives.Max + " pos=" + motor.Body.position + " andou=" + Vector3.Distance(before, motor.Body.position)
                    + " piscando=" + motor.Blinking + " protegida=" + lives.Protected);
                Object.Destroy(app.gameObject);
                yield return null;
                yield return null;
            }

            // Barra de ferramentas (difícil) com um controle ligado: só as ferramentas, sem desenho dos botões.
            {
                var store = new MemorySaveStore();
                Difficulty.Save(store, 0, DifficultyLevel.Hard);
                var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
                yield return null;
                var pad = InputSystem.AddDevice<Gamepad>();
                app.Play(0, ViewMode.Screen);
                app.Enter(Level);
                app.Story.Advance(999f);
                yield return new WaitForSeconds(2f);
                var game = app.Game;
                game.Player.Frozen = true;
                GiveTools(game);
                game.Items.Select("jetpack");
                game.Items.SetOff("umbrella", true);
                game.Items.SetUseful("shield", true);
                yield return new WaitForSeconds(0.6f);
                Debug.Log("DANO119 barra: fonte=" + game.Input.Device + " aberta=" + (app.GetComponentInChildren<PadCalibration>(true)?.IsOpen));
                Shoot(app, dir, "4-barra");

                // Painel dos pais com o botão de recalibrar longe da linha de apagar perfil.
                app.Title.Parents.Open();
                yield return new WaitForSeconds(0.5f);
                Shoot(app, dir, "5-pais");
                app.Title.Parents.Close();
                InputSystem.RemoveDevice(pad);
                Object.Destroy(app.gameObject);
                yield return null;
            }
        }

        private static void GiveTools(GameContext game)
        {
            foreach (var t in Tools) if (!game.Items.IsRegistered(t)) game.Items.Register(t, t);
            game.Items.AllowForLevel(Tools);
            for (var i = 0; i < 4; i++) game.Items.Give(Tools[i]);
        }

        private static void Shoot(GameApp app, string dir, string name)
        {
            Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(dir, name + ".ppm"));
            Debug.Log("DANO119 foto " + name + " " + Screen.width + "x" + Screen.height);
        }
    }
}
