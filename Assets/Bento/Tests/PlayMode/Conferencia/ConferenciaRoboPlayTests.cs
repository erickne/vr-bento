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
using UnityEngine.UI;

namespace Bento.Tests
{
    /// <summary>
    /// O robô da conferência: percorre as fases pedidas, fotografa pontos fixos (nome "ponto@fase" em cada tela) e mede o que dá:
    /// seta sobre o robô nas 8 direções, robô afundado no chão, texto cortado, HUD em cena, quedas de quadros, erros e sons tocados.
    /// Só roda com BENTO_CONF_DIR=pasta; BENTO_CONF_FASES=a,b escolhe as fases; BENTO_CONF_TELAS=ipad,iphone escolhe as telas.
    /// Nunca usa o save real: perfil novo na memória.
    /// </summary>
    public class ConferenciaRoboPlayTests
    {
        private const string Story = "nave-do-bipe";
        private const float ArrowOverlapMax = 0.2f;      // fração da seta que pode ficar sobre o robô quando ela está atrás dele
        private const float FeetSinkMaxM = 0.06f;        // quanto a sola pode ficar abaixo do chão, m
        private const float SlowFrameS = 0.1f;           // quadro mais lento que isto conta como queda de quadros
        private const float ArrowDistanceM = 8f;
        private static readonly Dictionary<string, Vector2Int> Screens = new Dictionary<string, Vector2Int>
        {
            { "ipad", new Vector2Int(1024, 768) },        // 4:3
            { "iphone", new Vector2Int(1624, 750) },      // tela larga
        };

        private string _dir, _screen;
        private readonly List<string> _metrics = new List<string>();
        private readonly List<string> _errors = new List<string>();
        private readonly List<string> _sounds = new List<string>();
        private readonly List<string> _voices = new List<string>();
        private int _slowFrames;
        private float _worstFrame;

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Robo_fotos_e_medidas()
        {
            _dir = Environment.GetEnvironmentVariable("BENTO_CONF_DIR");
            if (string.IsNullOrEmpty(_dir)) yield break;
            Directory.CreateDirectory(_dir);
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
            var levels = (Environment.GetEnvironmentVariable("BENTO_CONF_FASES") ?? "floresta-1").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            var screens = (Environment.GetEnvironmentVariable("BENTO_CONF_TELAS") ?? "ipad,iphone").Split(',');
            try
            {
                foreach (var screen in screens)
                {
                    if (!Screens.TryGetValue(screen, out var size)) continue;
                    _screen = screen;
                    Directory.CreateDirectory(Path.Combine(_dir, screen));
                    Hud109Tela.SetSize(size.x, size.y);
                    for (var i = 0; i < 20; i++) yield return null;
                    yield return Menus();
                    foreach (var level in levels) yield return Level(level);
                }
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
                File.WriteAllLines(Path.Combine(_dir, "medidas.jsonl"), _metrics);
                var log = new StringBuilder();
                log.AppendLine("erros: " + _errors.Count);
                foreach (var e in _errors.Take(8)) log.AppendLine("  " + e);
                log.AppendLine("quadros lentos (> " + SlowFrameS + " s): " + _slowFrames + ", pior " + _worstFrame.ToString("0.00") + " s");
                log.AppendLine("sons tocados: " + string.Join(",", _sounds.GroupBy(s => s).Select(g => g.Key + "x" + g.Count())));
                log.AppendLine("falas carregadas: " + string.Join(",", _voices.Distinct()));
                File.WriteAllText(Path.Combine(_dir, "robo-registro.txt"), log.ToString());
            }
        }

        private void OnLog(string text, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors.Add(type + ": " + text.Split('\n')[0]);
        }

        private void Metric(string kind, string level, string what, bool ok, string detail)
            => _metrics.Add("{\"tela\":\"" + _screen + "\",\"tipo\":\"" + kind + "\",\"fase\":\"" + level + "\",\"o_que\":\"" + what + "\",\"ok\":" + (ok ? "true" : "false")
                            + ",\"detalhe\":\"" + detail.Replace("\"", "'") + "\"}");

        private void Shot(Camera camera, string point, string level)
        {
            if (camera == null) return;
            Hud109Tela.Capture(camera, Path.Combine(_dir, _screen, point + "@" + level + ".ppm"));
        }

        private void Track()
        {
            var dt = Time.unscaledDeltaTime;
            if (dt > SlowFrameS) _slowFrames++;
            _worstFrame = Mathf.Max(_worstFrame, dt);
        }

        // As telas fora da fase: inicial, dificuldade, escolha da história, configurações e loja.
        private IEnumerator Menus()
        {
            var app = GameApp.Create(new MemorySaveStore(), null, null);
            yield return null;
            for (var i = 0; i < 30; i++) { yield return null; Track(); }
            var cam = Camera.main != null ? Camera.main : UnityEngine.Object.FindFirstObjectByType<Camera>();
            Shot(cam, "tela-inicial", "-"); CutOff("tela-inicial", "-");
            Try(() => app.DifficultyScreen.Show(0)); yield return Frames(10); Shot(cam, "dificuldade", "-"); CutOff("dificuldade", "-");
            Try(() => app.DifficultyScreen.Hide());
            Try(() => app.StoryScreen.Show(app.Title.Stories, app.Title.Story)); yield return Frames(10); Shot(cam, "escolha", "-"); CutOff("escolha", "-");
            Try(() => app.StoryScreen.Hide());
            Try(() => app.Title.Parents.Open()); yield return Frames(10); Shot(cam, "configuracoes", "-"); CutOff("configuracoes", "-");
            Try(() => app.Title.Parents.Close());
            Try(() => app.Shop.Show(0, Story)); yield return Frames(10); Shot(cam, "loja", "-"); CutOff("loja", "-");
            UnityEngine.Object.Destroy(app.gameObject);
            yield return null;
        }

        private IEnumerator Frames(int n) { for (var i = 0; i < n; i++) { yield return null; Track(); } }

        private void Try(Action a)
        {
            try { a(); } catch (Exception e) { _errors.Add("robô: " + e.GetType().Name + " " + e.Message.Split('\n')[0]); }
        }

        private IEnumerator Level(string level)
        {
            var store = new MemorySaveStore();
            Difficulty.Save(store, 0, DifficultyLevel.Normal);
            var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            var game = app.Game;
            var inner = game.Audio;
            game.Audio = new Recorder(inner, _sounds);
            Try(() => WrapNarration(app));
            app.Enter(level);
            app.Story.Advance(999f);
            yield return Frames(30);
            // O filme de abertura toca na primeira fase: uma foto dele (pés dos robôs, palco) e segue para o jogo.
            if (app.Opening != null && app.Opening.Playing)
            {
                var o0 = Time.time;
                while (app.Opening.Playing && Time.time < o0 + 3f) { yield return null; Track(); }
                if (app.Opening.Playing) { Shot(game.Camera.Camera, "cena-entre-fases-abertura", level); app.Opening.Stop(); }
                yield return Frames(30);
            }
            yield return Explain(game, level, "inicio");
            yield return Frames(15);
            var cam = game.Camera.Camera;
            Shot(cam, "inicio", level);
            CutOff("inicio", level);
            Feet(game, level);
            HudInScene(app, level);
            yield return Arrows(app, game, level);
            yield return Missions(app, game, level);
            UnityEngine.Object.Destroy(app.gameObject);
            yield return null;
        }

        private void WrapNarration(GameApp app)
        {
            var field = typeof(GameApp).GetField("_narration", BindingFlags.NonPublic | BindingFlags.Instance);
            var player = field?.GetValue(app) as NarrationPlayer;
            if (player == null) return;
            var load = player.ClipLoader;
            player.ClipLoader = path => { _voices.Add(Path.GetFileName(path)); return load(path); };
            // As cenas de apresentação das missões carregam as falas pelo diretor de cenas (não pelo narrador): conta as duas vias.
            var director = typeof(GameApp).GetField("_cutscene", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(app) as CutsceneDirector;
            if (director == null) return;
            var loadScene = director.ClipLoader;
            director.ClipLoader = path => { _voices.Add(Path.GetFileName(path)); return loadScene(path); };
        }

        // Cada missão: explicação (cena de apresentação), meio e vitória.
        private IEnumerator Missions(GameApp app, GameContext game, string level)
        {
            var def = LevelLoader.Load(Story, level);
            var runner = (MissionRunner)typeof(GameApp).GetField("_missions", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(app);
            if (runner == null || def.missions == null) yield break;
            foreach (var mission in def.missions)
            {
                runner.Restore(mission.id, 0);
                yield return Frames(20);
                yield return Explain(game, level, mission.id);
                yield return Frames(60);
                Shot(game.Camera.Camera, "missao-meio-" + mission.id, level);
                CutOff("missao-meio-" + mission.id, level);
                foreach (var step in mission.steps) Publish(game, step.goal, step.count);
                yield return Frames(20);
                Shot(game.Camera.Camera, "missao-vitoria-" + mission.id, level);
            }
        }

        // A cena que explica o desafio: uma foto 2 s depois de começar, e espera acabar. Registra se a fala tocou antes de a criança jogar.
        private IEnumerator Explain(GameContext game, string level, string tag)
        {
            var intro = game.LevelRoot.GetComponentsInChildren<MissionChallenge>(true).FirstOrDefault(c => c.IntroPending);
            if (intro == null) yield break;
            var kind = intro.Goal.Split(':')[0];
            var t0 = Time.time; var began = -1f; var voicesBefore = _voices.Count(v => v.StartsWith("missao-"));
            while (intro != null && intro.IntroPending && Time.time < t0 + 40f)
            {
                if (began < 0 && intro.Intro != null && intro.Intro.Began) began = Time.time;
                if (began >= 0 && Time.time > began + 2f && !_explained.Contains(level + tag)) { _explained.Add(level + tag); Shot(game.Camera.Camera, "missao-explicacao-" + kind, level); }
                yield return null; Track();
            }
            var spoke = _voices.Count(v => v.StartsWith("missao-")) > voicesBefore;
            Metric("voz", level, "voz-da-missao-" + kind, spoke, spoke ? "fala tocou antes do jogo" : "NENHUMA fala missao-* tocou durante a cena (cena " + (began >= 0 ? "durou " + (Time.time - began).ToString("0.0") + " s" : "não começou") + ")");
        }

        private readonly HashSet<string> _explained = new HashSet<string>();

        private static void Publish(GameContext game, string goal, int count)
        {
            var parts = goal.Split(':'); var what = parts.Length > 1 && parts[1] != "*" ? parts[1] : "x";
            switch (parts[0])
            {
                case "collect": game.Events.Publish(new Collected { Kind = what, Amount = Mathf.Max(1, count) }); break;
                case "deliver": for (var i = 0; i < Mathf.Max(1, count); i++) game.Events.Publish(new CreatureDelivered { Species = what }); break;
                case "bubble": for (var i = 0; i < Mathf.Max(1, count); i++) game.Events.Publish(new CreatureBubbled { Species = what }); break;
                case "zone": game.Events.Publish(new ZoneEntered { Zone = what }); break;
                case "signal": game.Events.Publish(new Signal { Name = what }); break;
                case "checkpoint": for (var i = 0; i < Mathf.Max(1, count); i++) game.Events.Publish(new CheckpointReached { Id = what + i }); break;
                default: game.Events.Publish(new ChallengeWon { Kind = parts[0], Id = what }); break;
            }
        }

        // Seta de direção (a "Compass" do guia): nas 8 direções em volta da câmera, a parte dela que fica atrás do robô não pode cobri-lo.
        private IEnumerator Arrows(GameApp app, GameContext game, string level)
        {
            var guide = app.GetComponentInChildren<GoalGuide>(true);
            if (guide == null || game.Player == null) { Metric("seta", level, "guia", false, "sem GoalGuide na fase"); yield break; }
            // Um alvo de mentira que responde a qualquer objetivo, com a maior prioridade: o guia aponta para ele e mais nada.
            var probe = new GameObject("ProbeTarget").AddComponent<ProbeTarget>();
            probe.transform.SetParent(game.LevelRoot, false);
            probe.transform.position = game.Player.Center + Vector3.forward * ArrowDistanceM;
            var target = probe.transform;
            for (var i = 0; i < 40 && guide.Target != probe; i++) yield return null;
            if (guide.Target != probe) { Metric("seta", level, "guia", false, "o guia não apontou para o alvo de teste"); UnityEngine.Object.Destroy(probe.gameObject); yield break; }
            var cam = game.Camera.Camera;
            var forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            var body = game.Player.Body;
            var names = new[] { "frente", "frente-dir", "dir", "tras-dir", "tras", "tras-esq", "esq", "frente-esq" };
            for (var k = 0; k < 8; k++)
            {
                var dir = Quaternion.AngleAxis(45f * k, Vector3.up) * forward;
                target.position = game.Player.Center + dir * ArrowDistanceM;
                yield return Frames(6);
                var compass = guide.transform.Find("Compass");
                if (compass == null || !compass.gameObject.activeSelf) { Metric("seta", level, "seta-" + names[k], true, "seta escondida"); continue; }
                var arrow = ScreenRect(compass.GetComponentsInChildren<Renderer>(), cam);
                var robot = ScreenRect(BodyRenderers(body), cam);
                var over = Overlap(arrow, robot);
                var behind = Vector3.Distance(cam.transform.position, compass.position) > Vector3.Distance(cam.transform.position, body.position);
                var ok = !(behind && over > ArrowOverlapMax);
                Metric("seta", level, "seta-" + names[k], ok, "atrás do robô=" + behind + " sobreposição=" + over.ToString("0.00"));
                Shot(cam, "seta-" + names[k], level);   // as 8 direções, para o revisor ver cada uma
            }
            UnityEngine.Object.Destroy(probe.gameObject);
        }

        // Só o corpo do robô: sombra, brilho, partículas e a própria seta não contam.
        private static Renderer[] BodyRenderers(Transform body) => body.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy
            && !(r is ParticleSystemRenderer) && r.GetComponentInParent<GoalGuide>() == null
            && !r.name.ToLower().Contains("shadow") && !r.name.ToLower().Contains("blob") && !r.name.ToLower().Contains("glow")).ToArray();

        private static Rect ScreenRect(Renderer[] renderers, Camera cam)
        {
            var min = new Vector2(float.MaxValue, float.MaxValue); var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var r in renderers)
            {
                if (r == null || !r.enabled) continue;
                var b = r.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = cam.WorldToScreenPoint(c);
                    min = Vector2.Min(min, p); max = Vector2.Max(max, p);
                }
            }
            return max.x < min.x ? Rect.zero : Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static float Overlap(Rect a, Rect b)
        {
            if (a.width <= 0 || a.height <= 0) return 0f;
            var w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            var h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w <= 0 || h <= 0 ? 0f : w * h / (a.width * a.height);
        }

        // A sola do robô não pode estar abaixo do chão.
        private void Feet(GameContext game, string level)
        {
            var body = game.Player?.Body; if (body == null) return;
            // Só o corpo do robô: sombra, brilho e efeitos não são a sola.
            var parts = BodyRenderers(body).ToList();
            if (parts.Count == 0) return;
            var lowest = parts.OrderBy(r => r.bounds.min.y).First();
            var low = lowest.bounds.min.y;
            var ray = new Ray(body.position + Vector3.up * 1f, Vector3.down);
            var hit = Physics.RaycastAll(ray, 4f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.transform.IsChildOf(body)).OrderBy(h => h.distance).ToArray();
            if (hit.Length > 0)
                Metric("pes", level, "robo-no-chao", low >= hit[0].point.y - FeetSinkMaxM, "sola=" + low.ToString("0.00") + " chão=" + hit[0].point.y.ToString("0.00") + " peça=" + lowest.name);
        }

        private static bool Ignored(string name)
        {
            var list = Environment.GetEnvironmentVariable("BENTO_CONF_IGNORAR");
            return !string.IsNullOrEmpty(list) && list.Split(',').Any(i => i.Length > 0 && name.StartsWith(i));
        }

        // Elementos de tela (imagem ou texto) que ficam só em parte dentro da tela.
        private void CutOff(string point, string level)
        {
            var bad = new List<string>();
            foreach (var g in UnityEngine.Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
            {
                if (Ignored(g.name)) continue;
                if (!g.isActiveAndEnabled || g.canvas == null || g.color.a < 0.05f || g.GetComponentInParent<ScrollRect>() != null || g.GetComponentInParent<Mask>() != null || g.GetComponentInParent<RectMask2D>() != null) continue;
                var corners = new Vector3[4]; g.rectTransform.GetWorldCorners(corners);
                var r = Rect.MinMaxRect(corners.Min(c => c.x), corners.Min(c => c.y), corners.Max(c => c.x), corners.Max(c => c.y));
                if (r.width < 8 || r.height < 8 || r.width > Screen.width * 1.5f) continue;   // fundos e telas inteiras não contam
                var out_ = Mathf.Max(0, -r.xMin) + Mathf.Max(0, r.xMax - Screen.width) + Mathf.Max(0, -r.yMin) + Mathf.Max(0, r.yMax - Screen.height);
                var inside = r.xMax > 0 && r.xMin < Screen.width && r.yMax > 0 && r.yMin < Screen.height;
                if (inside && out_ > 4f && out_ < r.width + r.height) bad.Add(g.name);
            }
            Metric("cortado", level, point, bad.Count == 0, string.Join(",", bad.Distinct().Take(6)));
        }

        // Em cena (filme ou cena de apresentação) o HUD não aparece.
        private void HudInScene(GameApp app, string level)
        {
            var hud = app.GetComponentInChildren<Hud>(true);
            var canvas = hud != null ? hud.GetComponentInChildren<Canvas>(true) : null;
            if (hud == null || canvas == null) { Metric("hud", level, "hud-no-jogo", false, "HUD não encontrado"); return; }
            var shown = hud.gameObject.activeInHierarchy && canvas.enabled && canvas.gameObject.activeInHierarchy;
            var scene = app.Game.Cutscenes.Playing || app.Game.Pause.Active;
            Metric("hud", level, scene ? "hud-escondido-em-cena" : "hud-visivel-no-jogo", scene ? !shown : shown, "em cena=" + scene + " hud visível=" + shown);
        }

        /// <summary>Alvo de mentira do guia, só para a medida da seta.</summary>
        private sealed class ProbeTarget : MechanicBehaviour
        {
            protected override void OnInit(Params args) { }
            public override bool Answers(string goal) => true;
            public override int GoalPriority => int.MaxValue;
        }

        private sealed class Recorder : IAudio
        {
            private readonly IAudio _inner; private readonly List<string> _log;
            public Recorder(IAudio inner, List<string> log) { _inner = inner; _log = log; }
            public void Play(string cue, Vector3? at = null, float volume = 1f) { _log.Add(cue); _inner?.Play(cue, at, volume); }
        }
    }
}
