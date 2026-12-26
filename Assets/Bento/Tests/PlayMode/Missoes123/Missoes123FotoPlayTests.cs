using System;
using System.Collections;
using System.Collections.Generic;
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
    /// Captura do cartão 123: em cada fase de 1 a 8, uma criança de mentira (andando no passo de corrida) faz o desafio
    /// novo de verdade, no jogo inteiro. No primeiro de cada tipo ela também falha de propósito e recomeça. Escreve
    /// resultado.txt e fotos 2048x1536. Só roda com BENTO_MISSOES_FOTOS=pasta (sem ela, passa em branco).
    /// </summary>
    public class Missoes123FotoPlayTests
    {
        private const string Story = "nave-do-bipe";
        private const float RunMps = 5.5f;              // a corrida da criança (PlayerMotor.RunSpeed)
        private const float WinLimitS = 45f;            // tempo de jogo máximo para vencer um desafio
        private const float FailLimitS = 80f;
        private const float UnfreezeLimitS = 40f;       // cena ou abertura da fase segurando a criança
        private static readonly string[] Levels =
            { "floresta-1", "lago-1", "caverna-1", "floresta-2", "pantano-1", "lago-2", "caverna-2", "pantano-2", "floresta-3", "lago-3" };

        private readonly StringBuilder _log = new StringBuilder();
        private readonly HashSet<string> _shotKinds = new HashSet<string>();
        private readonly HashSet<string> _introShot = new HashSet<string>();
        private string _dir;
        private static LevelDef _def;   // a fase de agora, para o caminho por células (só dentro deste teste)
        private static int _rescues;    // quantas vezes o andador empacou e foi posto adiante (por fase)
        private const float StuckS = 1.5f;              // sem chegar mais perto por este tempo: empacou
        private const float StuckGainM = 0.25f;         // o mínimo que precisa ganhar nesse tempo
        private const float StuckHopM = 1.5f;           // empacou: é posto este tanto adiante, no chão
        private const float StateEveryS = 10f;          // falha de propósito: anota o estado a cada tanto

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Missoes123_fotos()
        {
            _dir = Environment.GetEnvironmentVariable("BENTO_MISSOES_FOTOS");
            if (string.IsNullOrEmpty(_dir)) yield break;
            Directory.CreateDirectory(_dir);
            LogAssert.ignoreFailingMessages = true;
            Hud109Tela.SetSize(2048, 1536);
            for (var i = 0; i < 20; i++) yield return null;
            _log.AppendLine("cartao 123: desafios de missao, dificuldade Normal, crianca de mentira a " + RunMps + " m/s");

            // BENTO_MISSOES_FASES=lago-2,caverna-1 roda só essas (para refazer uma foto sem as dez fases).
            var only = Environment.GetEnvironmentVariable("BENTO_MISSOES_FASES");
            foreach (var level in Levels)
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(level)) continue;
                var routine = PlayLevel(level);
                while (true)
                {
                    bool more;
                    try { more = routine.MoveNext(); }
                    catch (Exception e) { Line(level + ": ERRO " + e.GetType().Name + " " + e.Message); break; }
                    if (!more) break;
                    yield return routine.Current;
                }
                File.WriteAllText(Path.Combine(_dir, "resultado.txt"), _log.ToString());
            }
        }

        private IEnumerator PlayLevel(string level)
        {
            var store = new MemorySaveStore();
            Difficulty.Save(store, 0, DifficultyLevel.Normal);
            var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
            yield return null;
            try
            {
                app.Play(0, ViewMode.Screen);
                app.Enter(level);
                app.Story.Advance(999f);
            }
            catch (Exception e) { Line(level + ": ERRO ao entrar " + e.Message); UnityEngine.Object.Destroy(app.gameObject); yield break; }
            yield return new WaitForSeconds(0.5f);
            var game = app.Game;
            _rescues = 0;
            var challenge = game.LevelRoot.GetComponentsInChildren<MissionChallenge>(true).FirstOrDefault();
            if (challenge != null)
                Line(level + ":   na entrada: fase=" + challenge.Phase + " cena=" + challenge.IntroPending + " vista=" + MechanicIntro.Seen(game, MissionChallenge.IntroPrefix + challenge.Goal.Split(':')[0])
                     + " congelada=" + game.Player.Frozen + " cenas=" + game.Cutscenes?.Busy + " passagem=" + (game.Transition != null && game.Transition.Running));
            // O desafio é o primeiro passo da fase: a cena de apresentação já espera a troca de tela acabar.
            if (challenge != null && challenge.IntroPending) yield return WatchIntro(app, level, challenge, challenge.Goal.Split(':')[0]);
            yield return new WaitForSeconds(1.5f);
            yield return Unfreeze(game);

            var runner = (MissionRunner)typeof(GameApp).GetField("_missions", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app);
            if (challenge == null || runner == null) { Line(level + ": SEM DESAFIO"); UnityEngine.Object.Destroy(app.gameObject); yield break; }
            var def = LevelLoader.Load(Story, level);
            _def = def;
            var mission = def.missions.First(m => m.steps.Any(s => s.goal == challenge.Goal));
            var stepIndex = Array.FindIndex(mission.steps, s => s.goal == challenge.Goal);

            // A floresta-2 entra pelo save do menino (andar, passo 3), que o mapa leva para o começo de andar.
            if (level == "floresta-2")
            {
                runner.RestoreSaved("andar", 3);
                Line(level + ": save antigo andar/3 -> " + runner.CurrentMission + "/" + runner.CurrentStep);
            }
            else runner.Restore(mission.id, stepIndex);
            yield return new WaitForSeconds(0.5f);
            var kind = challenge.Goal.Split(':')[0];
            var first = _shotKinds.Add(kind);
            var motor = (PlayerMotor)game.Player;
            Line(level + ": " + challenge.Goal + " em " + mission.id + "/" + stepIndex + " fase=" + challenge.Phase + " cena=" + challenge.IntroPending);

            if (challenge.IntroPending) yield return WatchIntro(app, level, challenge, kind);
            yield return Unfreeze(game);
            if (first) { yield return new WaitForSeconds(0.6f); Shoot(app, kind + "-1-dica"); }

            if (first)
            {
                var t0 = Time.time;
                var fails = challenge.Fails;
                yield return Lose(game, motor, challenge, s => Line(level + ":   " + s));
                var failed = challenge.Fails > fails;
                if (!failed) Line(level + ":   falha NAO veio: " + State(game, motor, challenge));
                Line(level + ":   falha de proposito: " + (failed ? "sim" : "nao") + " em " + (Time.time - t0).ToString("0.0") + " s, coracoes "
                     + game.Lives?.Left + "/" + game.Lives?.Max + ", trilha=" + challenge.TrailShown + ", mesmo passo=" + (runner.CurrentMission == mission.id && runner.CurrentStep == stepIndex));
                // A pedra recomeça sozinha com a criança no começo: sem pausa, ela corre já.
                if (!(challenge is BoulderEscape)) yield return new WaitForSeconds(2f);
            }

            var start = Time.time;
            var midShot = !first;
            var win = Win(game, motor, challenge, () =>
            {
                if (midShot || !MidAction(challenge)) return;
                midShot = true;
                Shoot(app, kind + "-2-meio");
            });
            while (win.MoveNext()) yield return win.Current;
            var won = challenge.Phase == ChallengePhase.Won;
            if (!won) Line(level + ":   estado: " + State(game, motor, challenge));
            Line(level + ":   andador empacou e foi posto adiante " + _rescues + " vez(es)");
            var advanced = runner.CurrentMission != mission.id || runner.CurrentStep != stepIndex;
            Line(level + ":   completou: " + (won ? "sim" : "nao") + " em " + (Time.time - start).ToString("0.0") + " s, missao andou=" + advanced
                 + " (agora " + runner.CurrentMission + "/" + runner.CurrentStep + "), falhas=" + challenge.Fails);
            if (first) { yield return new WaitForSeconds(0.5f); Shoot(app, kind + "-3-venceu"); }
            UnityEngine.Object.Destroy(app.gameObject);
            yield return null;
            yield return null;
        }

        // Cena de apresentação do tipo (perfil novo em cada fase: toca em todas). No fujão do lago-1, pula com o botão.
        private IEnumerator WatchIntro(GameApp app, string level, MissionChallenge challenge, string kind)
        {
            var game = app.Game;
            var first = !_introShot.Contains(kind);

            var t0 = Time.time;
            var shot = !first;
            var skip = level == "lago-1";
            if (skip) first = false;   // pulada antes da foto: a foto da cena do fujão sai no lago-2
            var skipped = false;
            while (challenge.IntroPending && Time.time < t0 + 60f)
            {
                var dir = game.Cutscenes;
                if (!shot && challenge.Intro != null && challenge.Intro.Began && dir.Elapsed >= 3.2f) { shot = true; _introShot.Add(kind); Shoot(app, kind + "-0-cena"); }
                if (skip && !skipped && challenge.Intro != null && challenge.Intro.Began && dir.Elapsed >= 2.5f) skipped = dir.Skip();
                yield return null;
            }
            Line(level + ":   cena de apresentacao: " + (challenge.IntroPending ? "PRESA" : "acabou") + " em " + (Time.time - t0).ToString("0.0") + " s"
                 + (skip ? " (pulada=" + skipped + ")" : "") + ", vista no perfil=" + MechanicIntro.Seen(game, MissionChallenge.IntroPrefix + kind)
                 + ", crianca livre=" + !game.Player.Frozen + ", pausa=" + game.Pause.Active);
            yield return new WaitForSeconds(0.3f);
                }

        private static string State(GameContext game, PlayerMotor motor, MissionChallenge c) =>
            "fase=" + c.Phase + " falhas=" + c.Fails + " congelada=" + game.Player.Frozen + " pausa=" + game.Pause.Active
            + " passagem=" + (game.Transition != null && game.Transition.Running) + " cenas=" + game.Cutscenes?.Busy
            + " cena-desafio=" + c.IntroPending + " crianca=" + motor.Body.position + " desafio=" + c.transform.position
            + (c is ThiefChase th ? " fujao=" + th.ThiefPosition + " fugindo=" + th.Fleeing + " tempo=" + th.TimeLeft.ToString("0.0") : "")
            + (c is BoulderEscape be ? " pedra=" + be.BoulderPosition + " rolando=" + be.Rolling + " comeco=" + be.StartPoint : "");

        private static IEnumerator Unfreeze(GameContext game)
        {
            var end = Time.time + UnfreezeLimitS;
            while (game.Player.Frozen && Time.time < end) yield return null;
            game.Player.Frozen = false;
        }

        private static bool MidAction(MissionChallenge c)
        {
            if (c.Phase != ChallengePhase.Running) return false;
            switch (c)
            {
                case RingRace r: return r.Passes >= 2;
                case BoulderEscape e: return e.Rolling && Vector3.Distance(e.BoulderPosition, e.StartPoint) > 4f;
                case ThiefChase t: return t.Fleeing;
                case CampDefense d: return d.PestsAlive >= 2;
                case BubbleTargets b: return b.Popped >= 2;
                case CageRescue g: return g.Opened >= 2;
            }
            return false;
        }

        // Anda em linha reta no passo de corrida até perto do alvo (ou até stop dizer que chega), um quadro por vez.
        private static IEnumerator Walk(PlayerMotor motor, Func<Vector3> target, Func<bool> stop, float limitS, float closeM = 0.3f)
        {
            var end = Time.time + limitS;
            var bestM = float.MaxValue;
            var bestT = Time.time;
            while (Time.time < end && !stop())
            {
                var at = motor.Body.position;
                var to = target();
                var flat = new Vector3(to.x - at.x, 0f, to.z - at.z);
                if (flat.magnitude <= closeM) { bestM = flat.magnitude; bestT = Time.time; yield return null; continue; }
                if (flat.magnitude < bestM - StuckGainM) { bestM = flat.magnitude; bestT = Time.time; }
                else if (Time.time - bestT > StuckS)
                {
                    // Empacou (parede, degrau, afundou): é posto um pouco adiante, no chão por cima, como quem pula.
                    var hop = at + flat.normalized * Mathf.Min(StuckHopM, flat.magnitude);
                    hop.y = GroundUnder(hop, Mathf.Max(at.y, to.y) + 2f, motor.Body);
                    motor.Teleport(hop, Quaternion.LookRotation(flat).eulerAngles.y);
                    _rescues++;
                    bestM = new Vector3(to.x - hop.x, 0f, to.z - hop.z).magnitude;
                    bestT = Time.time;
                    yield return null;
                    continue;
                }
                var stepM = Mathf.Min(flat.magnitude, RunMps * Time.deltaTime);
                var next = at + flat.normalized * stepM;
                // Pisa no chão de verdade (degraus da rampa): o raio desce de um pouco acima, como um pé que procura o degrau.
                next.y = GroundUnder(next, at.y, motor.Body);
                motor.Teleport(next, Quaternion.LookRotation(flat).eulerAngles.y);
                yield return null;
            }
        }

        private const float StepUpM = 1.3f;            // degrau mais alto que o pé procura (o pulo vence 2,2 m)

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

        // Vai até perto do alvo andando pelas células do mapa (degrau de no máximo 1, sem buraco nem água), como a
        // criança faria contornando paredes; o último trecho é reto.
        private static IEnumerator Travel(PlayerMotor motor, Vector3 target, Func<bool> stop)
        {
            var route = Route(motor.Body.position, target);
            foreach (var p in route)
            {
                if (stop()) yield break;
                var q = p;
                // Chegou na célula: segue para a próxima (Walk sozinho fica parado perto do alvo até o tempo acabar,
                // o que fazia cada célula custar 30 s e a falha de propósito do lago-1 levar 285 s).
                Func<bool> there = () => stop() || new Vector3(q.x - motor.Body.position.x, 0f, q.z - motor.Body.position.z).magnitude <= 0.5f;
                yield return Walk(motor, () => q, there, 30f, 0.5f);
            }
        }

        private static List<Vector3> Route(Vector3 from, Vector3 to)
        {
            var list = new List<Vector3>();
            var def = _def;
            if (def == null || def.Rows == 0) return list;
            (int r, int c) Cell(Vector3 p) => (Mathf.RoundToInt((def.Rows - 1) * 0.5f - p.z / def.cell), Mathf.RoundToInt(p.x / def.cell + (def.Columns - 1) * 0.5f));
            bool Ok(int r, int c) => def.HeightAt(r, c) >= 0 && !def.IsWater(r, c);
            var a = Cell(from);
            var b = Cell(to);
            if (!Ok(a.r, a.c) || !Ok(b.r, b.c)) return list;
            var prev = new Dictionary<(int, int), (int, int)>();
            var queue = new Queue<(int r, int c)>();
            queue.Enqueue(a);
            prev[a] = a;
            var steps = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                if (cur == b) break;
                foreach (var (dr, dc) in steps)
                {
                    var n = (cur.r + dr, cur.c + dc);
                    if (prev.ContainsKey(n) || !Ok(n.Item1, n.Item2)) continue;
                    if (Mathf.Abs(def.HeightAt(n.Item1, n.Item2) - def.HeightAt(cur.r, cur.c)) > 1) continue;
                    prev[n] = cur;
                    queue.Enqueue(n);
                }
            }
            if (!prev.ContainsKey(b)) return list;
            for (var at = b; at != a; at = prev[at]) list.Add(def.CellCenter(at.Item1, at.Item2));
            list.Reverse();
            return list;
        }

        private static IEnumerator Win(GameContext game, PlayerMotor motor, MissionChallenge c, Action tick)
        {
            Func<bool> done = () => { tick(); return c.Phase == ChallengePhase.Won; };
            switch (c)
            {
                case RingRace r:
                    if (c.Phase != ChallengePhase.Running) yield return Travel(motor, r.RingAt(0), () => done() || c.Phase == ChallengePhase.Running);
                    for (var i = 0; i < r.Rings && c.Phase != ChallengePhase.Won; i++)
                    {
                        var k = i;
                        yield return Walk(motor, () => r.RingAt(k), () => done() || r.Passes > k, WinLimitS);
                    }
                    break;
                case BoulderEscape e:
                    // Até 3 tentativas: se a pedra pega (ou chega antes), volta ao começo e corre de novo.
                    for (var tryN = 0; tryN < 3 && c.Phase != ChallengePhase.Won; tryN++)
                    {
                        var fails = c.Fails;
                        Func<bool> lost = () => c.Fails > fails;
                        if (c.Phase != ChallengePhase.Running) yield return Travel(motor, e.StartPoint, () => done() || c.Phase == ChallengePhase.Running);
                        yield return Walk(motor, () => e.StartPoint, () => done() || c.Phase == ChallengePhase.Running, WinLimitS);
                        for (var i = 2; i < e.Path.Count && c.Phase != ChallengePhase.Won && !lost(); i++)
                        {
                            var k = i;
                            yield return Walk(motor, () => e.Path[k], () => done() || lost() || (k < e.Path.Count - 1 && Flat(e.Path[k], motor.Body.position) <= 0.8f), WinLimitS, 0.6f);
                        }
                        if (lost()) yield return new WaitForSeconds(0.2f);
                    }
                    break;
                case ThiefChase t:
                    if (c.Phase != ChallengePhase.Running) yield return Travel(motor, t.ThiefPosition, () => done() || c.Phase == ChallengePhase.Running);
                    yield return Walk(motor, () => t.ThiefPosition, done, WinLimitS, 0.05f);
                    break;
                case CampDefense d:
                    if (c.Phase != ChallengePhase.Running) yield return Travel(motor, d.transform.position, () => done() || c.Phase == ChallengePhase.Running);
                    yield return Walk(motor, () => Nearest(d), done, WinLimitS, 0.05f);
                    break;
                case BubbleTargets b:
                    if (c.Phase != ChallengePhase.Running) yield return Travel(motor, b.TargetAt(0), () => done() || c.Phase == ChallengePhase.Running);
                    // Sem a bolha garantida num perfil novo: chega embaixo de cada alvo e acerta como uma bolha faria.
                    for (var i = 0; i < b.Count && c.Phase != ChallengePhase.Won; i++)
                    {
                        var k = i;
                        Func<Vector3> under = () => { var p = b.TargetAt(k); p.y = motor.Body.position.y; return p; };
                        // Chega embaixo (até 2,5 m) e para: Walk sozinho ficaria parado ali até o tempo dele acabar.
                        yield return Walk(motor, under, () => done() || b.IsPopped(k) || Flat(under(), motor.Body.position) <= 2.5f, WinLimitS, 2.5f);
                        if (!b.IsPopped(k) && c.Phase == ChallengePhase.Running) b.HitWithBubble(k);
                        yield return null;
                    }
                    break;
                case CageRescue g:
                    if (c.Phase != ChallengePhase.Running) yield return Travel(motor, g.CageAt(0), () => done() || c.Phase == ChallengePhase.Running);
                    for (var i = 0; i < g.Count && c.Phase != ChallengePhase.Won; i++)
                    {
                        var k = i;
                        yield return Walk(motor, () => g.CageAt(k), () => done() || g.IsOpen(k), WinLimitS, 0.3f);
                    }
                    break;
            }
            var end = Time.time + 2f;
            while (!done() && Time.time < end) yield return null;
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, 0f, a.z - b.z).magnitude;

        private static Vector3 Nearest(CampDefense d)
        {
            var best = d.transform.position;
            var bestM = float.MaxValue;
            foreach (var p in d.PestPositions)
            {
                var m = Vector3.Distance(p, d.transform.position);
                if (m < bestM) { bestM = m; best = p; }
            }
            return best;
        }

        // Falha de propósito: começa o desafio e então fica parada longe (ou parada no caminho da pedra).
        private static IEnumerator Lose(GameContext game, PlayerMotor motor, MissionChallenge c, Action<string> log)
        {
            var watch = Watch(game, motor, c, log);
            var fails = c.Fails;
            var home = motor.Body.position;   // onde ela nasceu: chão seguro, longe da ação
            Func<bool> failed = () => c.Fails > fails;
            Func<bool> running = () => c.Phase == ChallengePhase.Running;
            Func<bool> runningW = () => { watch.MoveNext(); return c.Phase == ChallengePhase.Running; };
            var start = c is RingRace r0 ? r0.RingAt(0) : c is BoulderEscape e0 ? e0.StartPoint : c is ThiefChase t0 ? t0.ThiefPosition
                : c is BubbleTargets b0 ? b0.TargetAt(0) : c is CageRescue g0 ? g0.CageAt(0) : c.transform.position;
            yield return Travel(motor, start, runningW);
            switch (c)
            {
                case RingRace r:
                    yield return Walk(motor, () => r.RingAt(0), runningW, WinLimitS);
                    break;
                case BoulderEscape e:
                    yield return Walk(motor, () => e.StartPoint, runningW, WinLimitS);
                    // Fica bem no caminho da pedra, no começo da rampa: ela vem e pega.
                    yield return Walk(motor, () => e.StartPoint, () => { watch.MoveNext(); return failed(); }, FailLimitS, 0.1f);
                    break;
                case ThiefChase t:
                    yield return Walk(motor, () => t.ThiefPosition, runningW, WinLimitS, 5f);
                    break;
                case CampDefense d:
                    yield return Walk(motor, () => d.transform.position, runningW, WinLimitS, 5f);
                    break;
                case BubbleTargets b:
                    yield return Walk(motor, () => b.TargetAt(0), runningW, WinLimitS, 4f);
                    break;
                case CageRescue g:
                    yield return Walk(motor, () => g.CageAt(0), runningW, WinLimitS, 4f);
                    break;
            }
            // Parada: na corrida e na pedra, onde está; no fujão e na defesa, longe da ação.
            // (andando de volta para onde nasceu, sem pular em buraco nem em água)
            if (c is ThiefChase || c is CampDefense) yield return Travel(motor, home, () => { watch.MoveNext(); return failed() || c.Phase == ChallengePhase.Won; });
            var end = Time.time + FailLimitS;
            while (!failed() && c.Phase != ChallengePhase.Won && Time.time < end) { watch.MoveNext(); yield return null; }
        }

        // Anota o estado a cada StateEveryS enquanto a falha de propósito não vem (para saber por que demora).
        private static IEnumerator<bool> Watch(GameContext game, PlayerMotor motor, MissionChallenge c, Action<string> log)
        {
            var t0 = Time.time;
            var next = t0 + StateEveryS;
            while (true)
            {
                if (Time.time >= next) { next += StateEveryS; log("  t=" + (Time.time - t0).ToString("0") + " s " + State(game, motor, c)); }
                yield return true;
            }
        }

        private void Line(string text)
        {
            _log.AppendLine(text);
            Debug.Log("MISSOES123 " + text);
        }

        private void Shoot(GameApp app, string name)
        {
            Hud109Tela.Capture(app.Game.Camera.Camera, Path.Combine(_dir, name + ".ppm"));
            Line("  foto " + name + " " + Screen.width + "x" + Screen.height);
        }
    }
}
