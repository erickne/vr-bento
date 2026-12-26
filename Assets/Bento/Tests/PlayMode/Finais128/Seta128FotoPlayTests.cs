using System.Collections;
using System.IO;
using System.Text;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Folha da setinha do alvo em terceira pessoa: 8 direções, parado e correndo, com um chapéu alto de mentira, em 4:3 e em tela larga.
    /// Só roda com BENTO_SETA_DIR=pasta (sem ela, passa em branco). Escreve seta-AxB-direcao-estado.ppm.
    /// </summary>
    public class Seta128FotoPlayTests
    {
        private const float TargetM = 9f;         // distância do alvo à criança
        private const float RunMps = 5.5f;        // a corrida da criança
        private static readonly int[][] Sizes = { new[] { 1024, 768 }, new[] { 1920, 886 } };

        private const string Story = "nave-do-bipe";

        // O item de cabeça que mais sobe acima do boneco, medido nos desenhos de verdade (num boneco de teste).
        private static Cosmetic TallestHat(StringBuilder log)
        {
            Cosmetic best = null;
            var bestTop = float.MinValue;
            var all = new System.Collections.Generic.List<Cosmetic>(CosmeticCatalog.ForSlot(Story, CosmeticSlot.Head));
            all.AddRange(CosmeticCatalog.Secret);
            all.AddRange(CosmeticCatalog.ShopItems);
            var holder = new GameObject("Seta128Teste").transform;
            foreach (var item in all)
            {
                if (item.Slot != CosmeticSlot.Head || item.Build == null) continue;
                var avatar = PlayerAvatar.Create(holder);
                item.Build(avatar.HeadAnchor);
                var top = float.MinValue;
                foreach (var r in avatar.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
                if (top > bestTop) { bestTop = top; best = item; }
                Object.Destroy(avatar.gameObject);
            }
            Object.Destroy(holder.gameObject);
            log.AppendLine("chapeu mais alto: " + best?.Id + " topo=" + bestTop.ToString("0.00"));
            return best;
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Seta128_folha()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_SETA_DIR");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var log = new StringBuilder();
            foreach (var size in Sizes)
            {
                Hud109Tela.SetSize(size[0], size[1]);
                for (var i = 0; i < 20; i++) yield return null;
                var app = GameApp.Create(new MemorySaveStore(), "nave-do-bipe", LevelLoader.Levels("nave-do-bipe"));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter("floresta-1");
                // A primeira fase abre com o filme: espera ele começar e o encerra para chegar ao jogo.
                for (var i = 0; i < 120 && !app.Opening.Playing; i++) yield return null;
                if (app.Opening.Playing) app.Opening.Stop();
                yield return new WaitForSeconds(1f);
                app.Story.Advance(999f);
                yield return new WaitForSeconds(2f);
                app.Game.Player.Frozen = false;
                // Alvo que não some quando a criança chega: a saída (zona).
                app.Game.Events.Publish(new MissionStepStarted { Goal = "zone:*" });
                var guide = app.GetComponentInChildren<GoalGuide>(true);
                for (var i = 0; i < 120 && (guide == null || guide.Target == null); i++) yield return null;
                var player = app.Game.Player;
                if (guide == null || guide.Target == null) { log.AppendLine(size[0] + "x" + size[1] + ": sem guia ou sem alvo (guia=" + (guide != null) + " pausa=" + app.Game.Pause.Active + " filme=" + app.Films.Playing + ")"); continue; }
                player.Frozen = true;
                var avatar = player.Body.GetComponentInChildren<PlayerAvatar>();
                var tall = TallestHat(log);
                var motor = (PlayerMotor)player;
                if (tall != null && motor.Avatar.HeadAnchor != null) tall.Build?.Invoke(motor.Avatar.HeadAnchor);
                log.AppendLine("chapeu usado: " + tall?.Id);
                var target = guide.Target.transform;
                for (var d = 0; d < 8; d++)
                {
                    foreach (var running in new[] { false, true })
                    {
                        var cam = app.Game.Camera.Camera.transform;
                        var fwd = app.Game.Camera.PlanarForward;
                        var way = Quaternion.Euler(0f, d * 45f, 0f) * fwd;
                        for (var f = 0; f < 36; f++)
                        {
                            // O guia escolhe a peça mais perto: sempre se move a que ele está usando agora.
                            if (guide.Target != null) target = guide.Target.transform;
                            target.position = player.Body.position + way * TargetM;
                            if (running) player.Body.position += app.Game.Camera.PlanarForward * RunMps * Time.deltaTime;
                            yield return null;
                        }
                        Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(dir, $"seta-{size[0]}x{size[1]}-d{d}-{(running ? "correndo" : "parado")}.ppm"));
                    }
                }
                log.AppendLine(size[0] + "x" + size[1] + ": ok");
                Object.Destroy(app.gameObject);
                yield return null;
            }
            File.WriteAllText(Path.Combine(dir, "resultado.txt"), log.ToString());
        }

        /// <summary>O começo da primeira fase com perfil novo: uma foto a cada 2 s de jogo, para ver que não há corrida nem relógio.</summary>
        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Seta128_inicio_da_primeira_fase()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_SETA_DIR");
            if (string.IsNullOrEmpty(dir)) yield break;
            dir = Path.Combine(dir, "floresta-1");
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            Hud109Tela.SetSize(1024, 768);
            for (var i = 0; i < 20; i++) yield return null;
            var app = GameApp.Create(new MemorySaveStore(), "nave-do-bipe", LevelLoader.Levels("nave-do-bipe"));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter("floresta-1");
            var log = new StringBuilder();
            for (var k = 0; k < 16; k++)
            {
                yield return new WaitForSeconds(2f);
                log.AppendLine("t=" + (k * 2 + 2) + " s filme=" + app.Opening.Playing + " pausa=" + app.Game.Pause.Active + " desafios=" + app.Game.LevelRoot.GetComponentsInChildren<Bento.Core.MechanicBehaviour>(true).Length);
                Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(dir, "floresta1-" + (k + 1).ToString("00") + ".ppm"));
            }
            File.WriteAllText(Path.Combine(dir, "resultado.txt"), log.ToString());
        }
    }
}
