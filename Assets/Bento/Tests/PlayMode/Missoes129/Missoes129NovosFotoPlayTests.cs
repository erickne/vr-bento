using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Bento.App;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Andador das quatro missões novas (escolta, enigma, furtividade, transporte): entra na fase, fotografa a cena de
    /// apresentação e a ação, vence o desafio andando e anota o resultado. Só roda com BENTO_NOVOS_FOTOS=pasta.
    /// </summary>
    public class Missoes129NovosFotoPlayTests
    {
        private const string Story = "nave-do-bipe";
        private const float RunMps = 5.5f;              // a corrida da criança
        private const float WinLimitS = 90f;            // tempo de jogo máximo para vencer
        private const float StepUpM = 1.3f;             // degrau mais alto que o pé procura
        private static readonly float[] IntroShotS = { 1.5f, 3.5f, 6f, 8.5f };
        private static readonly string[] Levels =
            { "deserto-1", "caverna-3", "deserto-2", "vulcao-1", "deserto-3", "montanha-1", "gelo-1", "gelo-2", "gelo-3" };

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Missoes129_novos_andador_e_fotos()
        {
            var dir = Environment.GetEnvironmentVariable("BENTO_NOVOS_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            Hud109Tela.SetSize(1280, 960);
            for (var i = 0; i < 20; i++) yield return null;
            var only = Environment.GetEnvironmentVariable("BENTO_NOVOS_FASES");
            var log = new StringBuilder();
            foreach (var level in Levels)
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(level)) continue;
                var store = new MemorySaveStore();
                Difficulty.Save(store, 0, DifficultyLevel.Normal);
                var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(level);
                app.Story.Advance(999f);
                yield return new WaitForSeconds(0.5f);
                var game = app.Game;
                var challenge = game.LevelRoot.GetComponentsInChildren<MissionChallenge>(true).FirstOrDefault();
                if (challenge == null) { log.AppendLine(level + ": sem desafio"); UnityEngine.Object.Destroy(app.gameObject); yield return null; continue; }
                var kind = challenge.Goal.Split(':')[0];
                var motor = (PlayerMotor)game.Player;
                if (!challenge.IntroPending)
                {
                    var runner = (MissionRunner)typeof(GameApp).GetField("_missions", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app);
                    var def = LevelLoader.Load(Story, level);
                    var mission = def.missions.First(m => m.steps.Any(st => st.goal == challenge.Goal));
                    runner.Restore(mission.id, Array.FindIndex(mission.steps, st => st.goal == challenge.Goal));
                    yield return new WaitForSeconds(0.6f);
                }
                var name = level + "-" + kind;
                log.AppendLine(level + ": " + kind + " cena pendente=" + challenge.IntroPending + " em " + challenge.transform.position);

                // 1) a cena de apresentação
                var next = 0;
                var t0 = Time.time;
                while (challenge.IntroPending && Time.time < t0 + 40f)
                {
                    var d = game.Cutscenes;
                    if (challenge.Intro != null && challenge.Intro.Began && next < IntroShotS.Length && d.Elapsed >= IntroShotS[next])
                        Hud109Tela.Capture(game.Camera.Camera, Path.Combine(dir, name + "-cena" + (next++) + ".ppm"));
                    yield return null;
                }
                log.AppendLine("   cena: " + (challenge.IntroPending ? "PRESA" : "acabou") + " em " + (Time.time - t0).ToString("0.0") + " s, fotos=" + next);
                yield return new WaitForSeconds(1.5f);
                Hud109Tela.Capture(game.Camera.Camera, Path.Combine(dir, name + "-1-comeco.ppm"));

                // 2) ganha andando
                var start = Time.time;
                var hearts0 = game.Lives != null ? game.Lives.Left : -1;
                var shot = false;
                var win = Win(game, motor, challenge, () =>
                {
                    if (shot || Time.time - start < 4f) return;
                    shot = true;
                    Hud109Tela.Capture(game.Camera.Camera, Path.Combine(dir, name + "-2-meio.ppm"));
                });
                while (win.MoveNext()) yield return win.Current;
                var won = challenge.Phase == ChallengePhase.Won;
                log.AppendLine("   venceu: " + (won ? "sim" : "NAO") + " em " + (Time.time - start).ToString("0.0") + " s, falhas=" + challenge.Fails
                               + ", coracoes " + hearts0 + "->" + (game.Lives != null ? game.Lives.Left : -1) + ", fase=" + challenge.Phase);
                yield return new WaitForSeconds(0.5f);
                Hud109Tela.Capture(game.Camera.Camera, Path.Combine(dir, name + "-3-venceu.ppm"));
                File.WriteAllText(Path.Combine(dir, "resultado.txt"), log.ToString());
                UnityEngine.Object.Destroy(app.gameObject);
                yield return null;
                yield return null;
            }
            File.WriteAllText(Path.Combine(dir, "resultado.txt"), log.ToString());
        }

        private static IEnumerator Win(GameContext game, PlayerMotor motor, MissionChallenge c, Action tick)
        {
            Func<bool> done = () => { tick(); return c.Phase == ChallengePhase.Won; };
            switch (c)
            {
                case PetEscort e:
                    // Vai até o bichinho (começa a escolta) e depois acompanha-o até o cercadinho.
                    yield return Walk(motor, () => e.PetPosition, () => done() || c.Phase == ChallengePhase.Running, WinLimitS, 2.5f);
                    yield return Walk(motor, () => e.PetPosition + (e.PenAt - e.PetPosition).normalized * -1.5f, done, WinLimitS, 0.1f, 2.4f);
                    break;
                case SequencePuzzle p:
                    // Espera a ordem passar, depois pisa nas lajes na mesma ordem (errando, o jogo repete e ele tenta de novo).
                    yield return Walk(motor, () => p.transform.position, () => done() || p.WaitingForChild, 40f, 1f);
                    for (var tries = 0; tries < 6 && !done(); tries++)
                    {
                        var waitEnd = Time.time + 25f;
                        while (!done() && !p.WaitingForChild && Time.time < waitEnd) { yield return null; }
                        for (var k = 0; k < p.Length && !done() && p.WaitingForChild; k++)
                        {
                            var pad = p.PadAt(p.SeqAt(k));
                            var kk = k;
                            yield return Walk(motor, () => pad, () => done() || p.Progress > kk, 12f, 0.3f);
                        }
                        yield return null;
                    }
                    break;
                case SearchlightSneak s:
                    // Anda reto até a bandeira; se pego, o jogo volta ao começo e ele tenta de novo.
                    for (var tries = 0; tries < 6 && !done(); tries++)
                    {
                        yield return Walk(motor, () => s.GoalPoint, done, 30f, 0.4f, 2.4f);
                        yield return null;
                    }
                    break;
                case CargoCarry g:
                    for (var k = 0; k < g.Count && !done(); k++)
                    {
                        var egg = k;
                        yield return Walk(motor, () => g.EggAt(egg), () => done() || g.Carrying, 30f, 0.2f);
                        yield return Walk(motor, () => g.NestAt, () => done() || !g.Carrying, 30f, 0.3f);
                        yield return new WaitForSeconds(0.2f);
                    }
                    break;
            }
            yield return new WaitForSeconds(0.2f);
        }

        // Anda em linha reta até perto do alvo; se empaca, é posto um pouco adiante.
        private static IEnumerator Walk(PlayerMotor motor, Func<Vector3> target, Func<bool> stop, float limitS, float closeM = 0.3f, float speed = RunMps)
        {
            var end = Time.time + limitS;
            var bestM = float.MaxValue;
            var bestT = Time.time;
            while (Time.time < end && !stop())
            {
                var at = motor.Body.position;
                var to = target();
                var flat = new Vector3(to.x - at.x, 0f, to.z - at.z);
                if (flat.magnitude <= closeM) { yield return null; continue; }
                if (flat.magnitude < bestM - 0.25f) { bestM = flat.magnitude; bestT = Time.time; }
                else if (Time.time - bestT > 1.5f)
                {
                    var hop = at + flat.normalized * Mathf.Min(1.5f, flat.magnitude);
                    hop.y = GroundUnder(hop, Mathf.Max(at.y, to.y) + 2f, motor.Body);
                    motor.Teleport(hop, Quaternion.LookRotation(flat).eulerAngles.y);
                    bestM = float.MaxValue;
                    bestT = Time.time;
                    yield return null;
                    continue;
                }
                var next = at + flat.normalized * Mathf.Min(flat.magnitude, speed * Time.deltaTime);
                next.y = GroundUnder(next, at.y, motor.Body);
                motor.Teleport(next, Quaternion.LookRotation(flat).eulerAngles.y);
                yield return null;
            }
        }

        private static float GroundUnder(Vector3 at, float y, Transform self)
        {
            var hits = Physics.RaycastAll(new Vector3(at.x, y + StepUpM, at.z), Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore);
            var best = float.NegativeInfinity;
            foreach (var h in hits)
            {
                if (h.transform == self || h.transform.IsChildOf(self)) continue;
                if (h.point.y > best) best = h.point.y;
            }
            return float.IsNegativeInfinity(best) ? y : best + 0.05f;
        }
    }
}
