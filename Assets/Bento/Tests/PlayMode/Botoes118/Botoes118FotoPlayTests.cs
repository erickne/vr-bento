using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos do cartão 118 no iPad (2048x1536): ajuda da pausa nos dois layouts, calibração, botão dos pais e cartão da dificuldade.
    /// Só roda com BENTO_BOTOES_FOTOS=pasta (sem ela, passa em branco).
    /// </summary>
    public class Botoes118FotoPlayTests
    {
        private const string Story = "nave-do-bipe";
        private const string Normal = "floresta-1";

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Botoes118_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_BOTOES_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            Hud109Tela.SetSize(2048, 1536);
            for (var i = 0; i < 20; i++) yield return null;

            var store = new MemorySaveStore();
            Difficulty.Save(store, 0, DifficultyLevel.Hard);
            var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(Normal);
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return new WaitForSeconds(2f);
            app.Game.Player.Frozen = true;
            var pause = app.GetComponentInChildren<PauseMenu>(true);

            // Ajuda da pausa, A embaixo e A à direita (sem controle ligado vale a tabela "default").
            foreach (var layout in new[] { LabelLayout.AOnSouth, LabelLayout.AOnEast })
            {
                PadLayouts.Save(PadLayouts.DefaultKey, PadMap.FromLayout(layout), PadLayouts.CalibrationDone);
                pause.Open();
                pause.OpenHelp(true);
                yield return new WaitForSeconds(0.5f);
                Shoot(app, dir, "1-ajuda-" + layout);
                pause.Close();
                yield return null;
            }
            PadLayouts.Save(PadLayouts.DefaultKey, PadMap.FromLayout(LabelLayout.AOnSouth), PadLayouts.CalibrationDone);

            // Cartão da dificuldade (difícil: o botão Y e o A que fecha), nos dois layouts.
            var guide = app.GetComponentInChildren<DifficultyGuide>(true);
            foreach (var layout in new[] { LabelLayout.AOnEast })
            {
                PadLayouts.Save(PadLayouts.DefaultKey, PadMap.FromLayout(layout), PadLayouts.CalibrationDone);
                guide.Open(DifficultyLevel.Hard);
                yield return new WaitForSeconds(1.2f);
                Shoot(app, dir, "4-dificuldade-" + layout);
                guide.Close();
            }

            // Com um controle de mentira ligado: calibração e botão dos pais.
            var pad = InputSystem.AddDevice<Gamepad>();
            PadLayouts.ResetCurrent();
            yield return null;
            var cal = app.GetComponentInChildren<PadCalibration>(true);
            cal.Open();
            yield return new WaitForSeconds(0.8f);
            Shoot(app, dir, "2-calibracao");
            cal.Skip();

            PadLayouts.SaveCurrent(PadMap.FromLayout(LabelLayout.AOnEast));
            app.Title.Parents.Open();
            yield return new WaitForSeconds(0.5f);
            Shoot(app, dir, "3-pais");
            app.Title.Parents.Close();

            PadLayouts.ResetCurrent();
            PadLayouts.Save(PadLayouts.DefaultKey, PadMap.FromLayout(LabelLayout.AOnSouth), PadLayouts.CalibrationDone);
            InputSystem.RemoveDevice(pad);
            Object.Destroy(app.gameObject);
            yield return null;
        }

        private static void Shoot(GameApp app, string dir, string name)
        {
            Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(dir, name + ".ppm"));
            Debug.Log("BOTOES118 foto " + name + " " + Screen.width + "x" + Screen.height);
        }
    }
}
