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
        private const string DefaultStory = "nave-do-bipe";
        private string Story = DefaultStory;   // historinha da fase em andamento ("historia/fase" nas fases pedidas)
        private const float ArrowOverlapMax = 0.2f;      // fração da seta que pode ficar sobre o robô quando ela está atrás dele
        private const float FeetSinkMaxM = 0.06f;        // quanto a sola pode ficar abaixo do chão, m
        private const float SlowFrameS = 0.1f;           // quadro mais lento que isto conta como queda de quadros
        private const float ArrowDistanceM = 8f;
        private const float SolidReachM = 40f;         // só vale objeto a esta distância da criança
        private static readonly string[] _solidOk = (Environment.GetEnvironmentVariable("BENTO_CONF_SOLIDOS_OK") ?? "").ToLower().Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        private const float OpeningSampleS = 6f;       // quanto do filme de abertura o robô observa para medir os pés
        private bool _sceneShot;                      // as cenas da história já foram fotografadas nesta tela
        private static readonly string[] BetweenScenes = { "cena-reencontro" };   // cena com vários atores (cutscenes.json); a turma-toda tocada fora do gatilho sai sem a turma no quadro e não serve de prova
        private bool _hudShot;                        // as fotos do HUD (99999 e joystick) já saíram nesta tela
        private bool _openActors;                     // a foto com os atores da abertura já saiu
        private const int OpeningSeekSteps = 40;       // quantos saltos o robô dá no filme procurando os atores
        private const float OpeningSeekStepS = 1.5f;   // tamanho de cada salto, s
        private bool _openShot;                        // a foto de 3 s do filme já saiu nesta fase
        private const int FeetFrames = 90;               // quadros olhando os pés parados
        private const float FeetShakeMaxM = 0.03f;       // quanto a sola pode oscilar parada, m (a respiração do robô parado chega a 0,024 no lago-2; tremido de verdade passa de 0,5)
        private const float SolidMinHeightM = 0.8f, SolidMaxHeightM = 30f, SolidMinWidthM = 0.6f;   // o que parece sólido
        // Coisas que não são sólidas de propósito: céu, nuvem, brilho, água, fumaça, sinais de jogo.
        private static readonly string[] SoftWords = { "sky", "cloud", "glow", "water", "shadow", "blob", "beam", "mist", "fog", "smoke", "ray", "halo", "aura", "arrow", "beacon", "compass", "ring", "balloon", "mark", "hint", "grass", "flower", "leaf", "firefl", "light", "star", "bubble", "spark", "ghost", "intro", "probe", "nebula", "moon", "sun" };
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
        private int _levelVoiceMark;   // onde a lista de falas estava quando a fase começou: a cena de apresentação carrega as falas ao ser montada, antes de tocar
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
                    _hudShot = false; _sceneShot = false;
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
                log.AppendLine("quem falava nas cenas: " + string.Join(",", _talkers));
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

        // Medida nova ainda sem calibrar: entra como aviso (aparece na conferência, não reprova).
        private void Warn(string kind, string level, string what, bool ok, string detail)
            => _metrics.Add("{\"tela\":\"" + _screen + "\",\"tipo\":\"" + kind + "\",\"fase\":\"" + level + "\",\"o_que\":\"" + what + "\",\"ok\":" + (ok ? "true" : "false")
                            + ",\"aviso\":true,\"detalhe\":\"" + detail.Replace("\"", "'") + "\"}");

        /// <summary>Pés de um robô numa cena: quanto a sola oscila entre quadros com o robô parado e quão fundo afunda.</summary>
        private sealed class FeetStat { public Vector3 LastRoot; public float LastSole = float.NaN, Jitter, MinGap = float.MaxValue; public int Frames; }

        private static void SampleFeet(Dictionary<PlayerAvatar, FeetStat> stats)
        {
            foreach (var a in UnityEngine.Object.FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None))
            {
                if (!a.isActiveAndEnabled || !a.ShownInWorld) continue;
                if (!stats.TryGetValue(a, out var st)) stats[a] = st = new FeetStat { LastRoot = a.transform.position };
                var parts = BodyRenderers(a.transform);
                if (parts.Length == 0) continue;
                var sole = parts.Min(r => r.bounds.min.y);
                var still = (a.transform.position - st.LastRoot).sqrMagnitude < 0.005f * 0.005f;
                if (still && !float.IsNaN(st.LastSole)) st.Jitter = Mathf.Max(st.Jitter, Mathf.Abs(sole - st.LastSole));
                var gap = SoleGap(a.transform);
                if (!float.IsNaN(gap)) st.MinGap = Mathf.Min(st.MinGap, gap);
                st.LastRoot = a.transform.position; st.LastSole = sole; st.Frames++;
            }
        }

        private void ReportFeet(Dictionary<PlayerAvatar, FeetStat> stats, string level, string scene)
        {
            foreach (var kv in stats)
            {
                if (kv.Value.Frames < 20) continue;
                Warn("pes-cena", level, "pes-parados-" + scene, kv.Value.Jitter <= FeetShakeMaxM, "oscila " + kv.Value.Jitter.ToString("0.000") + " m com o robô parado, em " + kv.Value.Frames + " quadros");
                if (kv.Value.MinGap < float.MaxValue) Warn("pes-cena", level, "pes-sem-afundar-" + scene, kv.Value.MinGap >= -FeetSinkMaxM, "sola " + kv.Value.MinGap.ToString("0.000") + " m do chão");
            }
        }

        // Quem fala (o Bipe) está inteiro no quadro e sem nada sólido entre ele e a câmera.
        private static bool SpeakerFrame(GameContext game, out string detail)
        {
            var cam = game.Camera?.Camera; var bipe = game.Cutscenes?.Bipe?.Invoke();
            if (cam == null || bipe == null) { detail = "sem Bipe"; return false; }
            var parts = BodyRenderers(bipe);
            var rect = ScreenRect(parts, cam);
            var inside = rect.width > 0f && rect.xMin >= 0f && rect.xMax <= cam.pixelWidth && rect.yMin >= 0f && rect.yMax <= cam.pixelHeight;
            var center = parts.Length > 0 ? parts.Aggregate(Vector3.zero, (a, r) => a + r.bounds.center) / parts.Length : bipe.position;
            var covered = Physics.Linecast(cam.transform.position, center, out var hit, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(bipe);
            detail = (inside ? "Bipe inteiro no quadro" : "Bipe fora do quadro") + (covered ? "; coberto por " + hit.collider.name : "; livre") + "; falante=" + game.Cutscenes.Speaker;
            return inside && !covered;
        }

        // O robô da criança inteiro no quadro (cabeça e pés), com altura de pelo menos 15% da tela.
        private bool ActorFrame(GameContext game, out string why)
        {
            why = "";
            var avatar = game.Player?.Body != null ? game.Player.Body.GetComponentInChildren<PlayerAvatar>() : null;
            var cam = game.Camera?.Camera;
            if (avatar == null || cam == null || !avatar.ShownInWorld) { why = "sem robô"; return false; }
            var rect = ScreenRect(BodyRenderers(avatar.transform), cam);
            var inside = rect.width > 0f && rect.xMin >= 0f && rect.xMax <= cam.pixelWidth && rect.yMin >= 0f && rect.yMax <= cam.pixelHeight;
            var big = rect.height >= cam.pixelHeight * 0.15f;
            why = inside ? (big ? "" : "pequeno") : "fora do quadro";
            return inside && big;
        }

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

        // As telas fora da fase, abertas pelos botões de verdade: inicial, configurações, loja, dificuldade, escolha da história, mapa e guarda-roupa.
        private IEnumerator Menus()
        {
            // Perfil com progresso e porcas (para a loja e o mapa terem o que mostrar); dificuldade já escolhida.
            var levels = LevelLoader.Levels(Story);
            var store = new MemorySaveStore();
            var done = new string[Mathf.Min(4, levels.Length)]; Array.Copy(levels, done, done.Length);
            store.Save(0, new SaveData { story = Story, level = levels[Mathf.Min(3, levels.Length - 1)], completedLevels = done,
                inventory = new[] { new SaveData.Counter { kind = "nut", total = 99999 }, new SaveData.Counter { kind = "gear", total = 99999 } } });
            for (var slot = 0; slot < 3; slot++) { Difficulty.Save(store, slot, DifficultyLevel.Normal); Difficulty.SaveCounter(store, slot, Difficulty.GuideKind, 1); }
            var app = GameApp.Create(store);
            yield return null;
            var cam = app.Game.Camera.Camera;
            yield return new WaitForSeconds(3.5f); Track();
            Shot(cam, "tela-inicial", "-"); CutOff("tela-inicial", "-");
            Try(() => app.Title.Parents.Open()); yield return new WaitForSeconds(1f);
            Shot(cam, "configuracoes", "-"); CutOff("configuracoes", "-");
            Try(() => app.Title.Parents.Close()); yield return new WaitForSeconds(0.5f);
            Try(() => app.Title.ShopButton.onClick.Invoke()); yield return new WaitForSeconds(2.5f);
            Shot(cam, "loja", "-"); CutOff("loja", "-");
            UnityEngine.Object.Destroy(app.gameObject); yield return null;

            // Perfil novo: ao jogar vem a dificuldade, depois a escolha da história, depois o mapa.
            app = GameApp.Create(new MemorySaveStore());
            yield return null;
            cam = app.Game.Camera.Camera;
            yield return new WaitForSeconds(3.5f);
            Try(() => app.Title.PlayButton.onClick.Invoke()); yield return new WaitForSeconds(2f);
            Shot(cam, "dificuldade", "-"); CutOff("dificuldade", "-");
            Try(() => { app.DifficultyScreen.Cards[1].onClick.Invoke(); app.DifficultyScreen.OkButton.onClick.Invoke(); }); yield return new WaitForSeconds(2f);
            if (app.StoryScreen.Visible)
            {
                Shot(cam, "escolha", "-"); CutOff("escolha", "-");
                Try(() => app.StoryScreen.OkButton.onClick.Invoke()); yield return new WaitForSeconds(2f);
            }
            for (var i = 0; i < 40 && !app.Map.Visible; i++) yield return new WaitForSeconds(0.25f);
            Shot(app.Game.Camera.Camera, "mapa", "-"); CutOff("mapa", "-");
            Try(() => app.Map.WardrobeButton.onClick.Invoke()); yield return new WaitForSeconds(2.5f);
            Shot(app.Game.Camera.Camera, "guarda-roupa", "-"); CutOff("guarda-roupa", "-");
            UnityEngine.Object.Destroy(app.gameObject); yield return null;
        }

        private IEnumerator Frames(int n) { for (var i = 0; i < n; i++) { yield return null; Track(); } }

        private void Try(Action a)
        {
            try { a(); } catch (Exception e) { _errors.Add("robô: " + e.GetType().Name + " " + e.Message.Split('\n')[0]); }
        }

        private IEnumerator Level(string spec)
        {
            var slash = spec.IndexOf('/');
            Story = slash > 0 ? spec.Substring(0, slash) : DefaultStory;
            var level = slash > 0 ? spec.Substring(slash + 1) : spec;
            var store = new MemorySaveStore();
            Difficulty.Save(store, 0, DifficultyLevel.Normal);
            var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
            yield return null;
            // Uma historinha que não abre pelo mapa (ex.: playground) não pode derrubar a rodada inteira: registra e segue para a próxima fase.
            var opened = true;
            try { app.Play(0, ViewMode.Screen); }
            catch (Exception e) { opened = false; _errors.Add("robô: " + spec + " não abriu pelo mapa: " + e.GetType().Name + " " + e.Message.Split('\n')[0]); }
            if (!opened) { UnityEngine.Object.Destroy(app.gameObject); yield return null; yield break; }
            var game = app.Game;
            var inner = game.Audio;
            game.Audio = new Recorder(inner, _sounds);
            Try(() => WrapNarration(app));
            _levelVoiceMark = _voices.Count;
            app.Enter(level);
            app.Story.Advance(999f);
            yield return Frames(30);
            // O filme de abertura toca na primeira fase: uma foto dele (pés dos robôs, palco) e segue para o jogo.
            if (app.Opening != null && app.Opening.Playing)
            {
                _openShot = false; _openActors = false; var o0 = Time.time; var openFeet = new Dictionary<PlayerAvatar, FeetStat>();
                while (app.Opening.Playing && Time.time < o0 + OpeningSampleS) { yield return null; Track(); SampleFeet(openFeet); if (Time.time > o0 + 3f && !_openShot) { _openShot = true; Shot(game.Camera.Camera, "cena-entre-fases-abertura", level); } }
                ReportFeet(openFeet, level, "abertura");
                // Os atores e os pés têm de aparecer em alguma foto da abertura: avança o filme aos poucos até o robô entrar inteiro no quadro.
                for (var k = 0; k < OpeningSeekSteps && app.Opening.Playing; k++)
                {
                    if (ActorFrame(game, out var why))
                    {
                        // Duas fotos, com 4 s de filme entre elas: a nave em primeiro plano pode tapar o robô numa delas.
                        Shot(game.Camera.Camera, _openActors ? "abertura-atores-2" : "abertura-atores", level);
                        Warn("cena", level, "abertura-atores-no-quadro", true, "robô inteiro no quadro aos " + app.Opening.Elapsed.ToString("0.0") + " s");
                        if (_openActors) break;
                        _openActors = true; app.Opening.Advance(4f); yield return Frames(4); continue;
                    }
                    app.Opening.Advance(OpeningSeekStepS);
                    yield return Frames(4);
                }
                if (!_openActors) Warn("cena", level, "abertura-atores-no-quadro", false, "em " + (OpeningSeekSteps * OpeningSeekStepS).ToString("0") + " s de filme o robô nunca apareceu inteiro (pés visíveis) no quadro");
                if (app.Opening.Playing) app.Opening.Stop();
                yield return Frames(30);
            }
            yield return Explain(game, level, "inicio");
            // Algumas fases começam com a nave pousando ou outra cena: só mede e fotografa com a criança no chão e o mundo andando.
            for (var w = 0; w < 15 * 60 && game.Player != null && (!game.Player.Grounded || game.Pause.Active || game.Cutscenes.Playing); w++) { yield return null; Track(); }
            yield return Frames(30);
            var cam = game.Camera.Camera;
            Shot(cam, "inicio", level);
            CutOff("inicio", level);
            Feet(game, level);
            yield return FeetStill(level);
            Solids(game, level);
            HudInScene(app, level);
            if (!_hudShot)
            {
                // HUD com os contadores no máximo (99999) e com o joystick em uso (controles de toque somem, a pausa fica).
                _hudShot = true;
                game.Inventory.Set("nut", 99999); game.Inventory.Set("gear", 99999); game.Inventory.Set("villain", 12);
                yield return new WaitForSeconds(0.6f); Track();
                Shot(cam, "hud-99999", level); CutOff("hud-99999", level);
                var touch = app.GetComponentInChildren<TouchInput>(true);
                if (touch != null) { touch.SetVisible(false); yield return null; Shot(cam, "hud-controle", level); CutOff("hud-controle", level); touch.SetVisible(true); }
            }
            yield return Arrows(app, game, level);
            yield return Missions(app, game, level);
            if (!_sceneShot)
            {
                // Uma cena da história com vários atores (as "cenas entre fases"): foto com o falante enquadrado e os atores no chão.
                _sceneShot = true;
                foreach (var id in BetweenScenes) yield return StoryScene(game, level, id);
            }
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

        // Toca uma cena da história e fotografa quando o falante está no quadro (até 5 s depois de começar a falar); depois pula para o fim.
        private IEnumerator StoryScene(GameContext game, string level, string id)
        {
            if (game.Cutscenes == null || !game.Cutscenes.Play(id)) yield break;
            var t0 = Time.time; var talkSince = -1f; var shot = false; var feet = new Dictionary<PlayerAvatar, FeetStat>();
            while (Time.time < t0 + 40f && (game.Cutscenes.Playing || Time.time < t0 + 3f))
            {
                yield return null; Track();
                if (game.Cutscenes.Playing) SampleFeet(feet);
                if (!shot && game.Cutscenes.Talking && !string.IsNullOrEmpty(game.Cutscenes.Speaker))
                {
                    if (talkSince < 0f) talkSince = Time.time;
                    var onScreen = SpeakerFrame(game, out var detail);
                    if ((onScreen && Time.time > talkSince + 1f) || Time.time > talkSince + 5f)
                    {
                        shot = true; Shot(game.Camera.Camera, "cena-entre-fases-" + id.Replace("cena-", ""), level);
                        Warn("cena", level, "falante-no-quadro-" + id, onScreen, detail);
                        break;
                    }
                }
            }
            ReportFeet(feet, level, id);
            if (game.Cutscenes.Playing) game.Cutscenes.Skip();
            yield return Frames(30);
        }

        // A cena que explica o desafio: uma foto 2 s depois de começar, e espera acabar. Registra se a fala tocou antes de a criança jogar.
        private IEnumerator Explain(GameContext game, string level, string tag)
        {
            var intro = game.LevelRoot.GetComponentsInChildren<MissionChallenge>(true).FirstOrDefault(c => c.IntroPending);
            if (intro == null) yield break;
            var kind = intro.Goal.Split(':')[0];
            var sceneFeet = new Dictionary<PlayerAvatar, FeetStat>(); var talkShot = false; var talkSince = -1f;
            var t0 = Time.time; var began = -1f; var voicesBefore = _voices.Count(v => v.StartsWith("missao-"));
            while (intro != null && intro.IntroPending && Time.time < t0 + 40f)
            {
                if (began < 0 && intro.Intro != null && intro.Intro.Began) began = Time.time;
                if (began >= 0 && Time.time > began + 2f && !_explained.Contains(level + tag)) { _explained.Add(level + tag); Shot(game.Camera.Camera, "missao-explicacao-" + kind, level); }
                yield return null; Track();
                if (began >= 0) SampleFeet(sceneFeet);
                if (!talkShot && game.Cutscenes.Talking && !string.IsNullOrEmpty(game.Cutscenes.Speaker))
                {
                    if (talkSince < 0f) talkSince = Time.time;
                    // Espera a câmera chegar no falante (até 5 s) e só então fotografa: quem fala tem de estar no quadro e sem parede na frente.
                    var onScreen = SpeakerFrame(game, out var speakerDetail);
                    if ((onScreen && Time.time > talkSince + 1f) || Time.time > talkSince + 5f)
                    {
                        talkShot = true; Shot(game.Camera.Camera, "cena-com-fala-" + kind, level); _talkers.Add(kind + ":" + game.Cutscenes.Speaker);
                        Warn("cena", level, "falante-no-quadro-" + kind, onScreen, speakerDetail);
                    }
                }
            }
            ReportFeet(sceneFeet, level, "cena-" + kind);
            var spoke = _voices.Count(v => v.StartsWith("missao-")) > voicesBefore || _voices.Skip(_levelVoiceMark).Any(v => v.StartsWith("missao-" + kind + "-"));
            Metric("voz", level, "voz-da-missao-" + kind, spoke, spoke ? "fala tocou antes do jogo" : "NENHUMA fala missao-* tocou durante a cena (cena " + (began >= 0 ? "durou " + (Time.time - began).ToString("0.0") + " s" : "não começou") + ")");
        }

        private readonly List<string> _talkers = new List<string>();   // quem falava em cada cena fotografada, para o registro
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
            // O guia congela enquanto o mundo está em pausa (cena de história): espera a pausa acabar antes de medir.
            for (var w = 0; w < 30 * 60 && game.Pause.Active; w++) { yield return null; Track(); }
            var guide = app.GetComponentInChildren<GoalGuide>(true);
            if (guide == null || game.Player == null) { Metric("seta", level, "guia", false, "sem GoalGuide na fase"); yield break; }
            // Um alvo de mentira que responde a qualquer objetivo, com a maior prioridade: o guia aponta para ele e mais nada.
            var probe = new GameObject("ProbeTarget").AddComponent<ProbeTarget>();
            probe.transform.SetParent(game.LevelRoot, false);
            probe.transform.position = game.Player.Center + Vector3.forward * ArrowDistanceM;
            var target = probe.transform;
            for (var i = 0; i < 40 && guide.Target != probe; i++) yield return null;
            if (guide.Target != probe) { var goalField = typeof(GoalGuide).GetField("_goal", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Metric("seta", level, "guia", false, "o guia não apontou para o alvo de teste; objetivo='" + goalField?.GetValue(guide) + "' alvo=" + (guide.Target == null ? "nenhum" : guide.Target.GetType().Name + "/" + guide.Target.name) + " pausa=" + game.Pause.Active + " guia ativo=" + guide.isActiveAndEnabled); UnityEngine.Object.Destroy(probe.gameObject); yield break; }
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
            && r.gameObject.name != "MoveTrail"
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

        // Pés parados: com o robô sem andar, a sola não mexe de um quadro para o outro e não afunda. Vale para todo robô à vista (criança, amigo, atores).
        private IEnumerator FeetStill(string level)
        {
            var avatars = UnityEngine.Object.FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None).Where(a => a.isActiveAndEnabled && a.ShownInWorld).ToList();
            if (avatars.Count == 0) yield break;
            yield return Frames(40);   // deixa o robô pousar no começo da fase antes de medir (pousar não é tremer)
            var low = new Dictionary<PlayerAvatar, (float min, float max)>();
            for (var f = 0; f < FeetFrames; f++)
            {
                yield return null; Track();
                foreach (var a in avatars)
                {
                    if (a == null) continue;
                    var gap = SoleGap(a.transform);
                    if (float.IsNaN(gap)) continue;
                    low[a] = low.TryGetValue(a, out var v) ? (Mathf.Min(v.min, gap), Mathf.Max(v.max, gap)) : (gap, gap);
                }
            }
            foreach (var kv in low)
            {
                var shake = kv.Value.max - kv.Value.min;
                Metric("pes", level, "pes-parados-" + kv.Key.name, shake <= FeetShakeMaxM, "oscila " + shake.ToString("0.000") + " m em " + FeetFrames + " quadros");
                Metric("pes", level, "pes-sem-afundar-" + kv.Key.name, kv.Value.min >= -FeetSinkMaxM, "sola " + kv.Value.min.ToString("0.000") + " m do chão");
            }
        }

        // Distância da sola ao chão embaixo do robô (negativa = afundado); NaN sem chão.
        private static float SoleGap(Transform root)
        {
            var parts = BodyRenderers(root);
            if (parts.Length == 0) return float.NaN;
            var sole = parts.Min(r => r.bounds.min.y);
            var hits = Physics.RaycastAll(new Ray(root.position + Vector3.up * 1f, Vector3.down), 4f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.transform.IsChildOf(root)).OrderBy(h => h.distance).ToArray();
            return hits.Length == 0 ? float.NaN : sole - hits[0].point.y;
        }

        // Objeto que parece sólido (grande e de malha) tem de barrar quem anda até ele: um raio horizontal na direção do centro dele,
        // vindo do lado da criança, tem de bater em colisão do próprio objeto. Se o raio passa direto, a criança atravessa.
        private void Solids(GameContext game, string level)
        {
            var root = game.LevelRoot; if (root == null || game.Player == null) return;
            Physics.SyncTransforms();
            var from = game.Player.Center;
            var bad = new Dictionary<string, int>(); var seen = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                var b = r.bounds;
                if (b.size.y < SolidMinHeightM || Mathf.Max(b.size.x, b.size.z) < SolidMinWidthM || b.size.y > SolidMaxHeightM) continue;
                var lower = r.name.ToLower();
                if (SoftWords.Any(w => lower.Contains(w))) continue;
                var owner = r.transform; while (owner.parent != null && owner.parent != root) owner = owner.parent;
                var ownerName = owner.name.ToLower();
                if (SoftWords.Any(w => ownerName.Contains(w)) || _solidOk.Any(w => ownerName.StartsWith(w))) continue;
                var side = new Vector3(from.x - b.center.x, 0f, from.z - b.center.z);
                if (side.magnitude > SolidReachM) continue;   // longe demais para a criança chegar de verdade
                side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.forward;
                var y = b.min.y + Mathf.Min(0.6f, b.size.y * 0.5f);
                var reach = b.extents.magnitude + 3f;
                var origin = new Vector3(b.center.x, y, b.center.z) + side * reach;
                var ray = new Ray(origin, -side);
                if (!b.IntersectRay(ray, out var entry)) continue;
                seen++;
                var barred = false; var blocked = false;
                foreach (var hit in Physics.RaycastAll(ray, reach + b.extents.magnitude, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                {
                    if (hit.transform.IsChildOf(game.Player.Body) || hit.transform.IsChildOf(owner)) { barred = hit.transform.IsChildOf(owner); if (barred) break; else continue; }
                    if (hit.distance < entry - 0.1f) { blocked = true; break; }   // outra coisa barra antes: não dá para chegar por este lado
                }
                if (barred || blocked) continue;
                bad[owner.name] = (bad.TryGetValue(owner.name, out var n) ? n : 0) + 1;
            }
            Metric("solido", level, "objeto-solido-tem-colisao", bad.Count == 0, seen + " peças grandes ao alcance; atravessáveis: " + string.Join(", ", bad.OrderByDescending(k => k.Value).Take(10).Select(k => k.Key + "x" + k.Value)));
        }

        // Elementos de tela (imagem ou texto) que ficam só em parte dentro da tela.
        private void CutOff(string point, string level)
        {
            var bad = new List<string>();
            foreach (var g in UnityEngine.Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
            {
                if (Ignored(g.name) || (g.transform.parent != null && Ignored(g.transform.parent.name))) continue;   // enfeite de cenário (anel do planeta) sai de propósito do quadro
                if (!g.isActiveAndEnabled || g.canvas == null || g.color.a < 0.05f || g.GetComponentInParent<ScrollRect>() != null || g.GetComponentInParent<Mask>() != null || g.GetComponentInParent<RectMask2D>() != null) continue;
                var corners = new Vector3[4]; g.rectTransform.GetWorldCorners(corners);
                var r = Rect.MinMaxRect(corners.Min(c => c.x), corners.Min(c => c.y), corners.Max(c => c.x), corners.Max(c => c.y));
                if (r.width < 8 || r.height < 8 || r.width > Screen.width * 1.5f) continue;   // fundos e telas inteiras não contam
                var out_ = Mathf.Max(0, -r.xMin) + Mathf.Max(0, r.xMax - Screen.width) + Mathf.Max(0, -r.yMin) + Mathf.Max(0, r.yMax - Screen.height);
                var inside = r.xMax > 0 && r.xMin < Screen.width && r.yMax > 0 && r.yMin < Screen.height;
                if (inside && out_ > 4f && out_ < r.width + r.height) bad.Add(g.name + "(em " + (g.transform.parent != null ? g.transform.parent.name : "-") + " x" + r.xMin.ToString("0") + ".." + r.xMax.ToString("0") + " y" + r.yMin.ToString("0") + ".." + r.yMax.ToString("0") + ")");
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
