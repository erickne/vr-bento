using System.Collections;
using System.IO;
using System.Text;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos do cartão 125 no iPad (2360x1640): corações do HUD (cheios e um perdido), a seta sobre o robô (sem chapéu, com o
    /// chapéu mais alto, no pulo) e a queda da nave na abertura. Só roda com BENTO_CORACAO_FOTOS=pasta (sem ela, passa em
    /// branco). Usa só o que já existia antes do cartão, para rodar também no código antigo e dar o "antes".
    /// </summary>
    public class Coracao125FotoPlayTests
    {
        private const string Story = "nave-do-bipe";
        private const string Level = "floresta-1";
        private const int W = 2360, H = 1640;
        private const int Fps = 20;

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Coracao125_hud_e_seta()
        {
            var dir = Dir();
            if (dir == null) yield break;
            LogAssert.ignoreFailingMessages = true;
            Hud109Tela.SetSize(W, H);
            for (var i = 0; i < 20; i++) yield return null;
            var log = new StringBuilder();
            var store = new MemorySaveStore();
            Difficulty.Save(store, 0, DifficultyLevel.Normal);
            var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(Level);
            // A primeira fase abre com o filme: espera ele começar e o encerra para chegar ao jogo.
            for (var i = 0; i < 120 && !app.Opening.Playing; i++) yield return null;
            if (app.Opening.Playing) app.Opening.Stop();
            yield return new WaitForSeconds(1f);
            app.Story.Advance(999f);
            yield return new WaitForSeconds(2f);
            var game = app.Game;
            game.Player.Frozen = false;
            yield return new WaitForSeconds(0.6f);
            Shoot(app, dir, "hud-cheios");

            Bento.Core.Damage.Hit(game, "foto", game.Player.Body.position - game.Player.Body.forward * 1.5f);
            yield return new WaitForSeconds(1.2f);
            Shoot(app, dir, "hud-um-perdido");

            // A seta grande em cima do alvo, com o robô parado embaixo dela.
            // Alvo que não some quando a criança chega (uma zona, como a saída): a seta fica em cima dela e do robô.
            game.Events.Publish(new MissionStepStarted { Goal = "zone:*" });
            yield return new WaitForSeconds(0.6f);
            var guide = app.GetComponentInChildren<GoalGuide>(true);
            for (var i = 0; i < 90 && (guide == null || guide.Target == null); i++) yield return null;
            if (guide == null || guide.Target == null) { log.AppendLine("sem alvo para a seta"); File.WriteAllText(Path.Combine(dir, "seta.txt"), log.ToString()); yield break; }
            var motor = (PlayerMotor)game.Player;
            var at = guide.Target.transform.position;
            game.Player.Teleport(at, 0f);
            game.Camera.Snap();
            yield return new WaitForSeconds(1.5f);
            Shoot(app, dir, "seta-sem-chapeu");

            var hat = TallestHat(log);
            if (hat != null && motor.Avatar.HeadAnchor != null) hat.Build?.Invoke(motor.Avatar.HeadAnchor);
            yield return new WaitForSeconds(1.0f);
            Shoot(app, dir, "seta-chapeu-alto");

            game.Player.Launch(new Vector3(0f, 8f, 0f));
            yield return new WaitForSeconds(0.45f);
            Shoot(app, dir, "seta-pulo");
            File.WriteAllText(Path.Combine(dir, "seta.txt"), log.ToString());
            Object.Destroy(app.gameObject);
            yield return null;
            yield return null;
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Coracao125_foguete()
        {
            var dir = Dir();
            if (dir == null) yield break;
            LogAssert.ignoreFailingMessages = true;
            Hud109Tela.SetSize(W, H);
            for (var i = 0; i < 20; i++) yield return null;
            var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            Time.captureFramerate = Fps;
            app.Enter(LevelLoader.Levels(Story)[0]);
            var film = app.Opening;
            for (var i = 0; i < 120 && !film.Playing; i++) yield return null;
            var log = new StringBuilder();
            // Tomada 4 (índice 3): instantes depois do começo dela; tomadas 5 e 6: o primeiro quadro; e a bolha de coração da tomada 5.
            var crash = new[] { 0.7f, 1.15f, 1.45f, 2.0f, 2.3f, 2.8f };
            var crashDone = new bool[crash.Length];
            var started = new float[film.ShotCount];
            var seen = new bool[film.ShotCount];
            var bubble = false;
            while (film.Playing)
            {
                yield return null;
                var s = film.Shot;
                if (s < 0) continue;
                if (!seen[s]) { seen[s] = true; started[s] = film.Elapsed; log.AppendLine($"tomada {s} em {film.Elapsed:0.00}"); }
                var rel = film.Elapsed - started[s];
                if (s == 3)
                    for (var k = 0; k < crash.Length; k++)
                        if (!crashDone[k] && rel >= crash[k]) { crashDone[k] = true; Shoot(app, dir, "foguete-t4-" + (k + 1)); }
                if ((s == 4 || s == 5) && rel >= 0.15f && !Done(dir, "foguete-t" + (s + 1) + "-inicio")) Shoot(app, dir, "foguete-t" + (s + 1) + "-inicio");
                if (s == 4 && rel >= 3.1f && !bubble) { bubble = true; Shoot(app, dir, "bolha-coracao"); }
            }
            File.WriteAllText(Path.Combine(dir, "foguete.txt"), log.ToString());
            Time.captureFramerate = 0;
            Object.Destroy(app.gameObject);
            yield return null;
            yield return null;
        }

        private static string Dir()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_CORACAO_FOTOS");
            if (string.IsNullOrEmpty(dir)) return null;
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static bool Done(string dir, string name) => File.Exists(Path.Combine(dir, name + ".ppm"));

        // O item de cabeça que mais sobe acima do boneco, medido nos desenhos de verdade (num boneco de teste).
        private static Cosmetic TallestHat(StringBuilder log)
        {
            Cosmetic best = null;
            var bestTop = float.MinValue;
            var all = new System.Collections.Generic.List<Cosmetic>(CosmeticCatalog.ForSlot(Story, CosmeticSlot.Head));
            all.AddRange(CosmeticCatalog.Secret);
            all.AddRange(CosmeticCatalog.ShopItems);
            var holder = new GameObject("Coracao125Teste").transform;
            foreach (var item in all)
            {
                if (item.Slot != CosmeticSlot.Head || item.Build == null) continue;
                var avatar = PlayerAvatar.Create(holder);
                item.Build(avatar.HeadAnchor);
                var top = float.MinValue;
                foreach (var r in avatar.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
                log.AppendLine($"chapeu {item.Id} topo={top:0.00}");
                if (top > bestTop) { bestTop = top; best = item; }
                Object.Destroy(avatar.gameObject);
            }
            Object.Destroy(holder.gameObject);
            log.AppendLine($"mais alto: {best?.Id} topo={bestTop:0.00}");
            return best;
        }

        private static void Shoot(GameApp app, string dir, string name) =>
            Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(dir, name + ".ppm"));
    }
}
