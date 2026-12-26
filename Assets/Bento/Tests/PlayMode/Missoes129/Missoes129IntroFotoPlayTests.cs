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
    /// Captura das cenas que apresentam as missões: entra em cada fase com perfil novo e fotografa a cena de apresentação
    /// em vários instantes. Só roda com BENTO_INTRO_FOTOS=pasta (sem ela, passa em branco); BENTO_INTRO_FASES=a,b limita as fases.
    /// </summary>
    public class Missoes129IntroFotoPlayTests
    {
        private const string Story = "nave-do-bipe";
        private static readonly float[] ShotAtS = { 0.6f, 2f, 3.4f, 5f, 6.6f, 8f, 9.4f };
        private static readonly string[] Levels =
            { "floresta-1", "lago-1", "caverna-1", "floresta-2", "pantano-1", "lago-2", "caverna-2", "pantano-2", "floresta-3", "lago-3" };

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Missoes129_fotos_das_cenas()
        {
            var dir = Environment.GetEnvironmentVariable("BENTO_INTRO_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            Hud109Tela.SetSize(1280, 960);
            for (var i = 0; i < 20; i++) yield return null;
            var only = Environment.GetEnvironmentVariable("BENTO_INTRO_FASES");
            var log = new StringBuilder();
            var seen = new System.Collections.Generic.HashSet<string>();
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
                var kind = challenge != null ? challenge.Goal.Split(':')[0] : "nenhum";
                if (challenge != null && !challenge.IntroPending)
                {
                    // O desafio não é o primeiro passo da fase: leva a missão até ele, como o save faria.
                    var runner = (MissionRunner)typeof(GameApp).GetField("_missions", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app);
                    var def = LevelLoader.Load(Story, level);
                    var mission = def.missions.First(m => m.steps.Any(st => st.goal == challenge.Goal));
                    runner.Restore(mission.id, Array.FindIndex(mission.steps, st => st.goal == challenge.Goal));
                    yield return new WaitForSeconds(0.6f);
                }
                if (challenge == null || !challenge.IntroPending || !seen.Add(kind))
                {
                    log.AppendLine(level + ": " + kind + " sem cena nova");
                    UnityEngine.Object.Destroy(app.gameObject);
                    yield return null;
                    continue;
                }
                var loaded = new System.Collections.Generic.List<string>();
                var loader = game.Cutscenes.ClipLoader;
                game.Cutscenes.ClipLoader = path => { loaded.Add(Path.GetFileName(path)); return loader(path); };
                var talk = 0f;
                var next = 0;
                var t0 = Time.time;
                var tBegan = -1f;
                while (challenge.IntroPending && Time.time < t0 + 60f)
                {
                    var d = game.Cutscenes;
                    if (tBegan < 0f && challenge.Intro != null && challenge.Intro.Began) tBegan = Time.time;
                    if (challenge.Intro != null && challenge.Intro.Began && next < ShotAtS.Length && d.Elapsed >= ShotAtS[next])
                    {
                        Hud109Tela.Capture(game.Camera.Camera, Path.Combine(dir, kind + "-" + next + ".ppm"));
                        next++;
                    }
                    if (game.Cutscenes.Talking) talk += Time.deltaTime;
                    yield return null;
                }
                log.AppendLine("   clipes pedidos: " + string.Join(",", loaded) + "; falando " + talk.ToString("0.0") + " s");
                log.AppendLine(level + ": " + kind + " fotos=" + next + " espera=" + (tBegan - t0).ToString("0.0") + " s cena=" + (Time.time - tBegan).ToString("0.0") + " s total=" + (Time.time - t0).ToString("0.0") + " s");
                File.WriteAllText(Path.Combine(dir, "resultado.txt"), log.ToString());
                UnityEngine.Object.Destroy(app.gameObject);
                yield return null;
            }
            File.WriteAllText(Path.Combine(dir, "resultado.txt"), log.ToString());
        }
    }
}
