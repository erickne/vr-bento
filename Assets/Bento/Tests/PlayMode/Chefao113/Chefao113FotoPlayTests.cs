using System.Collections;
using System.IO;
using System.Reflection;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos da entrada dos chefões (cartão 113): três chefões no iPad (chegada, close, espera com o convite, primeiro quadro
    /// de luta), um quadro de espera de cada uma das 15 arenas e a sequência de uma entrada inteira para o vídeo.
    /// Só roda com BENTO_CHEFAO_FOTOS=pasta (sem ela, passa em branco). BENTO_CHEFAO_MODOS=ipad,todos,video e
    /// BENTO_CHEFAO_NIVEIS=pantano-1,... refazem só uma parte.
    /// </summary>
    public class Chefao113FotoPlayTests
    {
        private const string Main = "nave-do-bipe";
        private const string Space = "espaco";
        private static readonly string[] IpadLevels = { "pantano-1", "gelo-3", "vulcao-4" };
        private static readonly string[] AllLevels =
        {
            "caverna-6", "deserto-3", "gelo-3", "gelo-4", "lago-6", "montanha-2", "nuvens-2", "nuvens-3", "oculta",
            "pantano-1", "pantano-2", "pantano-3", "vulcao-3", "vulcao-4", "marte-2"
        };
        private const float ArriveShotAtS = 3.0f;     // quadro da chegada: o chefão ainda a caminho
        private const float CloseBeforeEndS = 1.6f;   // quadro do close: um pouco antes de a cena parar
        private const float HoldShotAtS = 1.2f;       // quadro da espera, com o convite
        private const int VideoFps = 24;
        private const float SettleS = 2f;

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Chefao113_fotos_da_entrada()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_CHEFAO_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var modes = System.Environment.GetEnvironmentVariable("BENTO_CHEFAO_MODOS");
            var only = System.Environment.GetEnvironmentVariable("BENTO_CHEFAO_NIVEIS");

            if (Wanted(modes, "ipad"))
            {
                Hud109Tela.SetSize(2048, 1536);
                for (var i = 0; i < 20; i++) yield return null;
                foreach (var level in IpadLevels)
                    if (Wanted(only, level)) yield return Run(level, dir, "ipad-" + level, all: true, video: false);
            }
            if (Wanted(modes, "video"))
            {
                Hud109Tela.SetSize(960, 720);
                for (var i = 0; i < 20; i++) yield return null;
                yield return Run("pantano-1", dir, "video", all: false, video: true);
            }
            if (Wanted(modes, "todos"))
            {
                Hud109Tela.SetSize(1024, 768);
                for (var i = 0; i < 20; i++) yield return null;
                foreach (var level in AllLevels)
                    if (Wanted(only, level)) yield return Run(level, dir, "todos-" + level, all: false, video: false);
            }
        }

        private IEnumerator Run(string level, string dir, string tag, bool all, bool video)
        {
            var story = level == "marte-2" ? Space : Main;
            var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(level);
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return new WaitForSeconds(SettleS);
            var game = app.Game;
            var arena = game.LevelRoot.GetComponentInChildren<Arena>();
            if (arena == null) { Debug.Log("CHEFAO113 " + level + ": sem arena"); Object.Destroy(app.gameObject); yield break; }
            var cut = game.Cutscenes;
            var t = arena.transform;
            if (video) Time.captureFramerate = VideoFps;
            game.Player.Teleport(t.position + t.forward * (arena.Radius - 3f), Quaternion.LookRotation(-t.forward).eulerAngles.y);

            var waited = 0f;
            while (!cut.CustomPlaying && waited < 5f) { waited += Time.deltaTime; yield return null; }
            Debug.Log($"CHEFAO113 {level}: cena={cut.CustomPlaying} duracao={cut.Duration:0.0}");
            if (!cut.CustomPlaying) { Time.captureFramerate = 0; Object.Destroy(app.gameObject); yield break; }

            bool arrived = false, close = false, held = false;
            var frame = 0;
            while (cut.CustomPlaying && !(cut.Holding && cut.HoldSeconds >= HoldShotAtS))
            {
                if (video) Shoot(app, dir, $"{tag}-{frame++:0000}");
                else
                {
                    if (all && !arrived && cut.Elapsed >= ArriveShotAtS) { arrived = true; Shoot(app, dir, tag + "-1chegada"); }
                    if (all && !close && cut.Duration > 0f && cut.Elapsed >= cut.Duration - CloseBeforeEndS && !cut.Holding) { close = true; Shoot(app, dir, tag + "-2close"); }
                }
                yield return null;
            }
            held = cut.Holding;
            Debug.Log($"CHEFAO113 {level}: espera={held} segundos={cut.HoldSeconds:0.0}");
            if (held && !video) Shoot(app, dir, tag + (all ? "-3espera" : ""));
            if (video) for (var i = 0; i < VideoFps; i++) { Shoot(app, dir, $"{tag}-{frame++:0000}"); yield return null; }

            // O aperto: um botão de joystick de mentira; se o editor não deixar, chama o "vai" do jeito direto.
            var pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.QueueStateEvent(pad, new GamepadState { buttons = 1u << (int)GamepadButton.South });
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            if (cut.Holding)
            {
                Debug.Log("CHEFAO113 " + level + ": aperto de mentira não chegou; chamando o vai direto");
                var intro = arena.GetComponentInChildren<BossIntro>();
                typeof(BossIntro).GetMethod("Go", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(intro, null);
            }
            InputSystem.RemoveDevice(pad);
            waited = 0f;
            while (cut.CustomPlaying && waited < 6f)
            {
                waited += Time.deltaTime;
                if (video) Shoot(app, dir, $"{tag}-{frame++:0000}");
                yield return null;
            }
            for (var i = 0; i < (video ? VideoFps * 2 : 40); i++)
            {
                if (video) Shoot(app, dir, $"{tag}-{frame++:0000}");
                yield return null;
            }
            if (all) Shoot(app, dir, tag + "-4jogo");
            Debug.Log($"CHEFAO113 {level}: acabou cena={!cut.CustomPlaying} barra={arena.BarShown} estado={arena.State} congelado={game.Player.Frozen}");
            Time.captureFramerate = 0;
            Object.Destroy(app.gameObject);
            yield return null;
            yield return null;
        }

        private static bool Wanted(string list, string item) =>
            string.IsNullOrEmpty(list) || System.Array.IndexOf(list.Split(','), item) >= 0;

        private static void Shoot(GameApp app, string dir, string name)
        {
            Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(dir, name + ".ppm"));
        }
    }
}
