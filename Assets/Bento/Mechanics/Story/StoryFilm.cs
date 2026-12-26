using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Passa um filme de história em 3D dentro da fase aberta (os capítulos e o final), no jeito da abertura: barras de
    /// cinema, câmera própria, balões de figura presos a quem fala, as falas em fila tomada a tomada (cada uma pelo
    /// tamanho do próprio áudio). Pula só com um aperto novo do A ou o botão do canto, depois de 2 s. No fim devolve
    /// a fase como estava (nave, céu, neblina, luzes, Bipe e o herói no lugar combinado) e solta a criança sempre.
    /// </summary>
    [DefaultExecutionOrder(1001)]
    public sealed class StoryFilm : MonoBehaviour
    {
        /// <summary>Segundos antes de poder pular.</summary>
        public const float SkipAfterSeconds = 2f;
        private const float VoiceTailS = 0.6f;     // respiro depois da última fala antes do corte
        private const float ReturnS = 1.2f;        // mistura de volta para a câmera do jogo
        private const float OverrunS = 5f;          // passou disto do tempo planejado: o filme se encerra sozinho
        private const float StuckS = 15f;           // tela nunca ficou pronta: desiste depois disto além do planejado
        private const float HoldMaxS = 3f;          // segurando o último quadro: quem pediu tem este tempo para cobrir
        private const float BarsInS = 0.5f;
        private const float FovDeg = 48f;
        private const float CamPadM = 0.5f;        // a câmera fica este tanto antes de uma parede
        private const float CamRadiusM = 0.6f;     // folga da lente contra o cenário
        private const float EmoteLiftM = 1.35f;    // o balão da cena fica isto acima da âncora (a âncora desconta)
        private const float ShakeM = 0.18f;
        private const float BobAmount = 0.05f;     // quem fala sem esqueleto pulsa este tanto
        private const float BobHz = 3f;
        private static readonly int FogRangeId = Shader.PropertyToID("_VrFogRange");

        private GameContext _game;
        private Bipe _bipe;
        private AudioSource _voice;
        private FilmVoice _talk;
        private readonly IntroClock _clock = new IntroClock();
        private FilmScript _script;
        private Action _done;
        private bool _holdEnd, _holding;
        private float _wall, _holdT;
        private float[] _starts = Array.Empty<float>();
        private float _duration;
        private int _shot = -1;
        private bool _returning;
        private float _returnT;
        private bool _wasDown;
        private float _savedFov;
        private Pose _pose, _last;
        private Vector3 _subject;
        private float _shakeLeft;
        private bool _heroHidden;
        private Transform _root;
        private CutsceneFrame _frame;
        private CutsceneLights _lights;
        private CutsceneSkipButton _skip;
        private readonly List<CutsceneEmote> _emotes = new List<CutsceneEmote>();
        private readonly List<Tie> _ties = new List<Tie>();
        private readonly List<Later> _later = new List<Later>();
        private readonly Dictionary<string, Actor> _cast = new Dictionary<string, Actor>();
        private readonly HashSet<string> _fired = new HashSet<string>();
        private Rocket _rocket;
        private Vector3 _rocketPos, _shipLocalPos;
        private Quaternion _rocketRot, _shipLocalRot;
        private SkyDome _dome;
        private Vector4 _keptFog;
        private bool _fogKept;
        private CameraClearFlags _savedClear;
        private Color _savedBack;
        private bool _clearKept;
        private Vector3 _returnAt;
        private float _returnYaw;

        private struct Tie { public Transform Anchor, Who; public float Up, Side; }
        private struct Later { public float At; public Transform Who; public float Up, Side; public string Icon; public float Seconds; }
        private sealed class Actor { public Transform Who; public Rig Rig; public float Up, Side; public Vector3 Scale; }

        /// <summary>O filme está passando (inclui a volta para a câmera do jogo).</summary>
        public bool Playing { get; private set; }
        /// <summary>Id do filme que passa (cap2..cap8, final), ou vazio.</summary>
        public string Id { get; private set; } = "";
        /// <summary>A câmera já está voltando para o jogo.</summary>
        public bool Returning => Playing && _returning;
        /// <summary>Acabou e segura o último quadro, esperando a troca de tela cobrir (Play com holdEnd).</summary>
        public bool Holding => Playing && _holding;
        /// <summary>Algum personagem fala agora: a música abaixa.</summary>
        public bool Talking => Playing && _talk != null && _talk.Talking;
        /// <summary>É o Bipe quem fala agora (a antena dele pisca).</summary>
        public bool BipeTalking => Playing && _talk != null && _talk.BipeTalking;
        /// <summary>Quem fala agora (Narration.Bipe, Narration.Hero...), ou null.</summary>
        public string Speaker => Playing ? _talk?.Speaker : null;
        /// <summary>O áudio da fala de agora (nome do clip), ou null (para quem monta o vídeo do filme).</summary>
        public string SpeakingClip => Playing ? _talk?.Current?.Line?.clip : null;
        /// <summary>Segundos de filme já vistos.</summary>
        public float Elapsed => _clock.Time;
        /// <summary>Tamanho do filme em segundos (sem a volta).</summary>
        public float Duration => _duration;
        /// <summary>Tomada atual, -1 parado.</summary>
        public int Shot => _shot;
        /// <summary>Quantas tomadas o filme que passa tem.</summary>
        public int ShotCount => _script?.Shots ?? 0;
        /// <summary>Começo de cada tomada (s); o último é o fim.</summary>
        public IReadOnlyList<float> Starts => _starts;
        /// <summary>O filme foi pulado.</summary>
        public bool Skipped { get; private set; }
        /// <summary>O botão de pular está na tela.</summary>
        public bool SkipShown => _skip != null && _skip.Shown;
        /// <summary>Carrega o áudio de uma fala (o App passa o mesmo carregador das cenas).</summary>
        public Func<string, AudioClip> ClipLoader { get; set; }
        /// <summary>Volume da voz.</summary>
        public float Volume { get => _voice.volume; set => _voice.volume = Mathf.Clamp01(value); }

        // ---------- o que o roteiro usa ----------
        /// <summary>Os serviços da partida.</summary>
        public GameContext Game => _game;
        /// <summary>O Bipe (pode faltar).</summary>
        public Bipe Bipe => _bipe;
        /// <summary>Raiz do cenário do filme (apagada no fim).</summary>
        public Transform Root => _root;
        /// <summary>As falas do filme, tomada a tomada.</summary>
        public FilmVoice Voice => _talk;
        /// <summary>A nave da fase (null se não há).</summary>
        public Rocket Rocket => _rocket;
        /// <summary>Onde a criança estava quando o filme começou.</summary>
        public Vector3 Spawn { get; private set; }
        /// <summary>Para onde a criança olhava (graus).</summary>
        public float SpawnYaw { get; private set; }
        /// <summary>Tempo de filme (s) desde o começo.</summary>
        public float Time => _clock.Time;

        /// <summary>Cria o diretor dos filmes (parado).</summary>
        public static StoryFilm Create(GameContext game, Transform parent, Bipe bipe)
        {
            var go = new GameObject("StoryFilm");
            go.transform.SetParent(parent, false);
            var film = go.AddComponent<StoryFilm>();
            film._game = game;
            film._bipe = bipe;
            film._voice = go.AddComponent<AudioSource>();
            film._voice.playOnAwake = false;
            film._voice.spatialBlend = 0f;
            film._talk = new FilmVoice(film._voice);
            return film;
        }

        /// <summary>Começa o filme na fase já aberta; done roda quando a câmera voltou (também se for pulado).</summary>
        public bool Play(string story, NarrationFilm film, FilmScript script, Action done) => Play(story, film, script, done, false);

        /// <summary>
        /// Como Play; com holdEnd o fim (ou o pulo) não volta para o jogo: segura o último quadro (sem HUD, criança parada)
        /// e chama done, para quem chamou cobrir com a troca de tela e parar o filme (Stop) por baixo dela.
        /// </summary>
        public bool Play(string story, NarrationFilm film, FilmScript script, Action done, bool holdEnd)
        {
            if (Playing || script == null || film == null || _game?.Player?.Body == null || _game.LevelRoot == null) return false;
            _rocket = _game.LevelRoot.GetComponentInChildren<Rocket>();
            if (script.NeedsRocket && (_rocket == null || _rocket.Ship == null)) return false;
            _script = script;
            script.Film = this;
            Id = film.id ?? "";
            _done = done;
            _holdEnd = holdEnd;
            _holding = false;
            _wall = 0f;
            ClearBackdrop = true;   // fundo livre é a regra; roteiro que quiser a câmera exata põe false
            _backYaw = _backTarget = 0f;
            _backNextAt = 0f;
            _fg = null;
            _burstOne = _burstTwo = false;
            _talk.Load(story, film.lines, script.Shots, ClipLoader);
            _starts = new float[script.Shots + 1];
            for (var i = 0; i < script.Shots; i++)
            {
                var voice = _talk.ShotSeconds(i);
                var need = voice > 0f ? script.VoiceLead(i) + voice + VoiceTailS : 0f;
                _starts[i + 1] = _starts[i] + Mathf.Max(script.MinSeconds(i), need + script.After(i));
            }
            _duration = _starts[script.Shots];
            Playing = true;
            Skipped = false;
            _returning = false;
            _shot = -1;
            _wasDown = true;   // quem apertou para entrar não pula
            _fired.Clear();
            _clock.Restart();
            try { Setup(); }
            catch (Exception e)
            {
                // Roteiro quebrado não segura a criança: o filme some e a fase segue.
                Broke("montar", e);
                _done = null;
                Teardown();
                Finish();
                return false;
            }
            return true;
        }

        /// <summary>Pula o resto (só depois de SkipAfterSeconds); volta para o jogo.</summary>
        public void Skip()
        {
            if (!Playing || _returning || _holding || _clock.Time < SkipAfterSeconds) return;
            Skipped = true;
            End();
        }

        /// <summary>Para tudo na hora, sem chamar done (o App saiu da fase).</summary>
        public void Stop()
        {
            if (!Playing) return;
            _done = null;
            Teardown();
            Finish();
        }

        /// <summary>Anda o filme seconds de uma vez (testes); passando do fim, devolve o jogo na hora.</summary>
        public void Advance(float seconds)
        {
            var left = seconds;
            while (left > 0f && Playing && !_returning)
            {
                var step = Mathf.Min(0.05f, left);
                _clock.Tick(step);
                Tick(step);
                left -= step;
            }
            if (Playing && _returning && left >= ReturnS) Finish();
        }

        // ---------- montagem ----------

        private void Setup()
        {
            var player = _game.Player;
            player.Frozen = true;
            _game.Pause.Hold(this);
            Spawn = player.Body.position;
            SpawnYaw = player.Body.eulerAngles.y;
            _returnAt = Spawn;
            _returnYaw = SpawnYaw;
            _root = new GameObject("StoryFilmSet").transform;
            _root.SetParent(_game.LevelRoot, false);
            if (_rocket != null)
            {
                var rt = _rocket.transform;
                _rocketPos = rt.position; _rocketRot = rt.rotation;
                if (_rocket.Ship != null) { _shipLocalPos = _rocket.Ship.localPosition; _shipLocalRot = _rocket.Ship.localRotation; }
            }
            _dome = _game.LevelRoot.GetComponentInChildren<SkyDome>(true);
            _keptFog = Shader.GetGlobalVector(FogRangeId);
            _fogKept = true;
            var cam = _game.Camera?.Camera;
            if (cam != null)
            {
                _savedFov = cam.fieldOfView;
                _savedClear = cam.clearFlags; _savedBack = cam.backgroundColor; _clearKept = true;
                _pose = _last = new Pose(cam.transform.position, cam.transform.rotation);
            }
            _frame = new CutsceneFrame(transform);
            _frame.Show(0f);
            _lights = CutsceneLights.Create(_root, Grafico.Effective(_game));
            _skip = new CutsceneSkipButton(transform, Skip);
            if (_bipe != null) _bipe.BalloonHeld = true;
            _cast.Clear();
            if (_bipe != null) Cast(Narration.Bipe, _bipe.transform, 0.55f, 0.55f);
            Cast(Narration.Hero, player.Body, 1.15f, 0.5f);
            _script.Setup();
        }

        // ---------- quadro a quadro ----------

        private void Update()
        {
            if (!Playing) return;
            if (_holding)
            {
                // Ninguém cobriu a tempo: para sozinho (a criança nunca fica presa num quadro parado).
                _holdT += UnityEngine.Time.unscaledDeltaTime;
                if (_holdT >= HoldMaxS) Stop();
                return;
            }
            var frame = _game.Input != null ? _game.Input.Frame : default;
            var pressed = frame.JumpPressed && !_wasDown;
            _wasDown = frame.JumpPressed;
            if (_returning)
            {
                _returnT += UnityEngine.Time.unscaledDeltaTime;
                _frame?.Show(1f - Mathf.Clamp01(_returnT / ReturnS));
                if (_returnT >= ReturnS) Finish();
                return;
            }
            _wall += UnityEngine.Time.unscaledDeltaTime;
            if (_wall > _duration + StuckS) { Broke("tela nunca ficou pronta", null); End(); return; }
            var step = _clock.Tick(UnityEngine.Time.deltaTime, IntroClock.ScreenReady && _game.Camera?.Camera != null && _game.Camera.Camera.isActiveAndEnabled);
            if (!_clock.Started)
            {
                // A primeira tomada já se arruma na cobertura da troca de tela: nenhum quadro de jogo antes do filme.
                if (_shot < 0) { try { Cut(0); _script.Tick(0, 0f, 0f); } catch (Exception e) { Broke("primeiro quadro", e); End(); } }
                return;
            }
            BurstShots();
            if (pressed) Skip();
            if (_returning || _holding) return;
            if (_clock.Time > _duration + OverrunS) { Broke("passou do tempo", null); End(); return; }
            try { Tick(step); }
            catch (Exception e) { Broke("tomada", e); End(); }
        }

        private void Tick(float dt)
        {
            var t = _clock.Time;
            if (t >= _duration) { End(); return; }
            var shot = Mathf.Clamp(Array.FindLastIndex(_starts, s => s <= t), 0, _script.Shots - 1);
            if (shot != _shot) Cut(shot);
            var u = t - _starts[shot];
            _talk.Step(shot, u - _script.VoiceLead(shot));
            if (_talk.Started) Speak(_talk.Current);
            _frame?.Show(Mathf.Clamp01(t / BarsInS));
            if (t >= SkipAfterSeconds) _skip?.Show(true);
            _shakeLeft = Mathf.Max(0f, _shakeLeft - dt);
            _script.Tick(shot, u, dt);
            for (var i = _later.Count - 1; i >= 0; i--)
            {
                if (t < _later[i].At) continue;
                var l = _later[i];
                _later.RemoveAt(i);
                Emote(l.Who, l.Up, l.Side, l.Icon, l.Seconds);
            }
            for (var i = _emotes.Count - 1; i >= 0; i--)
            {
                var e = _emotes[i];
                e.Step(dt, _game.Camera?.Camera);
                if (e.Finished) { e.Destroy(); _emotes.RemoveAt(i); }
            }
            _lights?.Follow(_subject, _pose, dt);
        }

        // A fala começou: os balões dela aparecem ao lado de quem fala, em partes iguais da fala. Quem fala não está na
        // cena: só a voz.
        private void Speak(FilmVoice.Cue cue)
        {
            if (cue == null || !_cast.TryGetValue(cue.Speaker, out var who) || who.Who == null || !who.Who.gameObject.activeInHierarchy) return;
            var icons = cue.Line.icons ?? Array.Empty<string>();
            if (icons.Length == 0) return;
            var each = (cue.End - cue.Start) / icons.Length;
            Emote(who.Who, who.Up, who.Side, icons[0], each + 0.25f);
            for (var i = 1; i < icons.Length; i++)
                _later.Add(new Later { At = _clock.Time + each * i, Who = who.Who, Up = who.Up, Side = who.Side, Icon = icons[i], Seconds = each + (i == icons.Length - 1 ? 0.4f : 0.25f) });
            who.Rig?.Play(RigShot.Hop);
        }

        private void LateUpdate()
        {
            if (!Playing) return;
            if (_heroHidden) HeroShown(false);
            var cam = _game.Camera?.Camera;
            if (cam == null) return;
            if (_returning)
            {
                var rig = new Pose(cam.transform.position, cam.transform.rotation);
                var k = Mathf.Clamp01(_returnT / ReturnS);
                var p = CutsceneCamera.Blend(_last, rig, k);
                cam.transform.SetPositionAndRotation(p.position, p.rotation);
                cam.fieldOfView = Mathf.Lerp(FovDeg, _savedFov, Mathf.SmoothStep(0f, 1f, k));
                return;
            }
            if (_shot < 0) return;
            if (_holding) { cam.fieldOfView = FovDeg; cam.transform.SetPositionAndRotation(_last.position, _last.rotation); return; }
            var shaken = CutsceneCamera.Widen(_pose, _subject, cam.aspect);
            if (_shakeLeft > 0f)
            {
                var n = UnityEngine.Time.time * 23f;
                var amount = ShakeM * Mathf.Clamp01(_shakeLeft / 0.4f);
                shaken.position += shaken.rotation * new Vector3(Mathf.PerlinNoise(n, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, n) - 0.5f, 0f) * (2f * amount);
            }
            _last = shaken;
            cam.fieldOfView = FovDeg;
            cam.transform.SetPositionAndRotation(shaken.position, shaken.rotation);
            try { Act(); _script.Late(cam); }
            catch (Exception e) { Broke("câmera", e); End(); return; }
            Ties(cam);
        }

        // Quem fala mexe: o herói balança a cabeça, boneco com esqueleto também, peça sem esqueleto pulsa.
        private void Act()
        {
            foreach (var pair in _cast)
            {
                var a = pair.Value;
                if (a.Who == null) continue;
                var speaking = _talk.Speaker == pair.Key;
                if (speaking) Boca.Fala(pair.Key == Narration.Hero ? Avatar()?.transform : a.Who, _talk.Current.Clip, _talk.LineTime);
                if (pair.Key == Narration.Bipe) continue;
                if (pair.Key == Narration.Hero) { if (speaking) FilmKit.Nod(Avatar(), _clock.Time); continue; }
                if (a.Rig != null) { if (speaking) FilmKit.Nod(a.Rig, _clock.Time); continue; }
                a.Who.localScale = speaking ? a.Scale * (1f + BobAmount * Mathf.Abs(Mathf.Sin(_clock.Time * BobHz * Mathf.PI))) : a.Scale;
            }
        }

        private void Cut(int shot)
        {
            _shot = shot;
            _talk.Stop();
            if (shot > 0) Sfx(Cue.Whoosh, 0.3f);
            _script.Enter(shot);
        }

        // ---------- fim ----------

        // O fim de sempre (acabou, pulou, quebrou, passou do tempo): segura o quadro para a troca de tela, ou volta ao jogo.
        private void End()
        {
            if (_returning || _holding) return;
            if (!_holdEnd) { BeginReturn(); return; }
            _holding = true;
            _holdT = 0f;
            _talk.Stop();
            foreach (var e in _emotes) e.Destroy();
            _emotes.Clear();
            _skip?.Show(false);
            var done = _done;
            _done = null;
            try { done?.Invoke(); }
            catch (Exception e) { Broke("depois do filme", e); Stop(); }
        }

        // Registra o problema (nunca relança): o filme se encerra pelo caminho do pulo.
        private void Broke(string where, Exception e)
        {
            var line = $"filme {Id} quebrou ({where}): {e?.GetType().Name} {e?.Message}";
            DebugCapture.Info(line);
            if (e != null) Debug.LogWarning(line + "\n" + e.StackTrace);
            else Debug.LogWarning(line);
        }

        private void BeginReturn()
        {
            if (_returning) return;
            _returning = true;
            _returnT = 0f;
            _talk.Stop();
            Sfx(Cue.SceneClose, 0.35f);
            Teardown();
            _game.Camera?.Follow(_game.Player);
            _game.Camera?.Snap();
        }

        // Devolve a fase como estava: nave, céu, neblina, o herói no lugar combinado, o Bipe solto.
        private void Teardown()
        {
            try { _script?.Teardown(); }
            catch (Exception e) { Debug.LogException(e); }
            if (_rocket != null)
            {
                var rt = _rocket.transform;
                rt.gameObject.SetActive(true);
                rt.SetPositionAndRotation(_rocketPos, _rocketRot);
                rt.localScale = Vector3.one;
                if (_rocket.Ship != null) { _rocket.Ship.localPosition = _shipLocalPos; _rocket.Ship.localRotation = _shipLocalRot; }
            }
            foreach (var e in _emotes) e.Destroy();
            _emotes.Clear();
            _ties.Clear();
            _later.Clear();
            foreach (var pair in _cast)
                if (pair.Key != Narration.Hero && pair.Key != Narration.Bipe && pair.Value.Who != null) pair.Value.Who.localScale = pair.Value.Scale;
            _cast.Clear();
            _lights?.Destroy();
            _lights = null;
            if (_fogKept) { Shader.SetGlobalVector(FogRangeId, _keptFog); _fogKept = false; }
            if (_dome != null) _dome.gameObject.SetActive(true);
            var cam = _game.Camera?.Camera;
            if (cam != null && _clearKept) { cam.clearFlags = _savedClear; cam.backgroundColor = _savedBack; }
            _clearKept = false;
            if (_root != null) Destroy(_root.gameObject);
            _root = null;
            _heroHidden = false;
            if (_game.Player?.Body != null)
            {
                HeroShown(true);
                _game.Player.Teleport(_returnAt, _returnYaw);
            }
            if (_bipe != null)
            {
                _bipe.gameObject.SetActive(true);
                _bipe.BalloonHeld = false;
                _bipe.Stage(null, null);
            }
            _skip?.Show(false);
        }

        private void Finish()
        {
            Playing = false;
            _returning = false;
            _holding = false;
            _shot = -1;
            _frame?.Destroy();
            _frame = null;
            _skip?.Destroy();
            _skip = null;
            var cam = _game.Camera?.Camera;
            if (cam != null && _savedFov > 0f) cam.fieldOfView = _savedFov;
            // A criança anda logo que a câmera volta, sempre (quem precisar segurar de novo, segura).
            if (_game.Player != null) _game.Player.Frozen = false;
            _game.Pause.Release(this);
            if (_script != null) _script.Film = null;
            _script = null;
            Id = "";
            var done = _done;
            _done = null;
            done?.Invoke();
        }

        private const float BurstAtS = 3f, BurstLaterAtS = 9f;   // s de filme: duas rajadas de 10 quadros seguidos (só com o diagnóstico do aparelho ligado)
        private const int BurstFrames = 10;
        private bool _burstOne, _burstTwo;

        private void BurstShots()
        {
            if (!DebugCapture.On) return;
            if (!_burstOne && _clock.Time >= BurstAtS) { _burstOne = true; DebugCapture.Burst(Id + " " + BurstAtS.ToString("0") + " s", BurstFrames); }
            if (!_burstTwo && _clock.Time >= BurstLaterAtS) { _burstTwo = true; DebugCapture.Burst(Id + " " + BurstLaterAtS.ToString("0") + " s", BurstFrames); }
        }

        private void OnDestroy()
        {
            if (_fogKept) Shader.SetGlobalVector(FogRangeId, _keptFog);
        }

        // ---------- ajudas para o roteiro ----------

        /// <summary>Põe a câmera: a lente vai para want (sem entrar em parede), olhando look; subject é o assunto do quadro.</summary>
        public void Aim(Vector3 subject, Vector3 want, Vector3 look, bool solid = true)
        {
            _subject = subject;
            if (ClearBackdrop) want = TurnFromWall(subject, want, solid);
            want = PushFromForeground(subject, want);
            _pose = CutsceneCamera.Aim(Clear(subject, want, solid), look);
        }

        /// <summary>Regra geral de enquadramento (ligada por padrão): a lente gira em volta do assunto até o fundo atrás dele ser longe (sem paredão) e nenhuma peça da fase fica colada nela.</summary>
        public bool ClearBackdrop = true;
        private const float BackdropOkM = 16f, BackdropMaxYawDeg = 45f, BackdropStepDeg = 9f, BackdropLookM = 40f, BackdropYawCostM = 0.15f;
        private const float BackdropKeepCostM = 0.08f, BackdropEveryS = 0.25f, BackdropTurnDegPerS = 90f;   // histerese, quanto se espera para medir de novo, giro máximo
        private const float ForegroundMinM = 3.2f, ForegroundSubjectM = 2.5f, ForegroundPushM = 6f;       // peça mais perto que isto da lente é empurrada para longe, salvo se é do assunto
        private float _backYaw, _backTarget, _backNextAt;
        private List<Transform> _fg;

        // Gira want em volta do assunto (pouco, para o rosto de frente continuar à vista). Mede a cada BackdropEveryS e gira devagar: sem corte nem tremor.
        private Vector3 TurnFromWall(Vector3 subject, Vector3 want, bool solid)
        {
            var offset = want - subject;
            var now = UnityEngine.Time.unscaledTime;
            if (now >= _backNextAt)
            {
                _backNextAt = now + BackdropEveryS;
                _backTarget = BestBackdropYaw(subject, offset, solid);
            }
            _backYaw = Mathf.MoveTowards(_backYaw, _backTarget, BackdropTurnDegPerS * UnityEngine.Time.unscaledDeltaTime);
            return subject + Quaternion.Euler(0f, _backYaw, 0f) * offset;
        }

        private float BestBackdropYaw(Vector3 subject, Vector3 offset, bool solid)
        {
            var from = subject + Vector3.up * 1.2f;
            var best = _backYaw;
            var bestScore = float.MinValue;
            for (var step = 0; step <= Mathf.RoundToInt(BackdropMaxYawDeg / BackdropStepDeg); step++)
            {
                foreach (var sign in step == 0 ? new[] { 1f } : new[] { 1f, -1f })
                {
                    var yaw = step * BackdropStepDeg * sign;
                    var cand = subject + Quaternion.Euler(0f, yaw, 0f) * offset;
                    // A lente que o desvio de parede puxaria para perto demais não serve (o quadro mudaria de tamanho).
                    if ((Clear(subject, cand, solid) - subject).magnitude < offset.magnitude * 0.8f) continue;
                    var view = FilmKit.Flat(subject - cand, Vector3.forward);
                    var back = Reach(from, view, BackdropLookM);
                    var score = Mathf.Min(back, BackdropOkM) - Mathf.Abs(yaw) * BackdropYawCostM - Mathf.Abs(yaw - _backYaw) * BackdropKeepCostM;
                    if (score > bestScore) { bestScore = score; best = yaw; }
                }
            }
            return best;
        }

        private static Vector3 PushFrom(Transform f, Vector3 subject, Vector3 want)
        {
            if (f == null || !f.gameObject.activeInHierarchy) return want;
            var c = f.position + Vector3.up * 0.8f;
            if (FilmKit.Flat(c - subject, Vector3.zero).magnitude < ForegroundSubjectM) return want;
            var away = FilmKit.Flat(want - c, Vector3.zero);
            var d = away.magnitude;
            if (d >= ForegroundMinM) return want;
            away = d > 0.01f ? away / d : FilmKit.Flat(want - subject, Vector3.forward).normalized;
            return want + away * Mathf.Min(ForegroundPushM, ForegroundMinM - d);
        }

        // Peças da fase (bichos, vilões) coladas na lente tampam o quadro: empurra a lente para longe delas, menos das do próprio assunto.
        private Vector3 PushFromForeground(Vector3 subject, Vector3 want)
        {
            if (_fg == null)
            {
                _fg = new List<Transform>();
                if (_game.LevelRoot != null)
                    foreach (var m in _game.LevelRoot.GetComponentsInChildren<MechanicBehaviour>()) if (m != null && !Ours(m.transform)) _fg.Add(m.transform);
            }
            for (var pass = 0; pass < 2; pass++)
            {
                foreach (var f in _fg) want = PushFrom(f, subject, want);
                // O elenco e os adereços do próprio filme (um alien na frente da lente) contam do mesmo jeito.
                if (_root != null)
                    for (var i = 0; i < _root.childCount; i++)
                    {
                        var child = _root.GetChild(i);
                        if (_rocket != null && child.IsChildOf(_rocket.transform)) continue;
                        want = PushFrom(child, subject, want);
                    }
            }
            return want;
        }

        /// <summary>Põe a câmera exatamente (sem desviar de parede).</summary>
        public void Place(Vector3 subject, Vector3 at, Vector3 look)
        {
            _subject = subject;
            _pose = CutsceneCamera.Aim(at, look);
        }

        /// <summary>Treme a câmera por seconds.</summary>
        public void Shake(float seconds) => _shakeLeft = Mathf.Max(_shakeLeft, seconds);

        /// <summary>Diz quem é o ator de um personagem que fala: o balão e o mexer da fala vão nele.</summary>
        public void Cast(string speaker, Transform who, float up, float side, Rig rig = null)
        {
            if (string.IsNullOrEmpty(speaker) || who == null) return;
            _cast[speaker] = new Actor { Who = who, Rig = rig ?? who.GetComponentInChildren<Rig>(), Up = up, Side = side, Scale = who.localScale };
        }

        /// <summary>O ator do personagem (null se não está na cena).</summary>
        public Transform ActorOf(string speaker) => _cast.TryGetValue(speaker ?? "", out var a) ? a.Who : null;

        /// <summary>Balão de figura ao lado de who (side positivo = direita da câmera), por seconds.</summary>
        public CutsceneEmote Emote(Transform who, float up, float side, string icon, float seconds)
        {
            if (who == null || _root == null) return null;
            var anchor = FilmKit.Child("BubbleTie", _root, who.position, true);
            _ties.Add(new Tie { Anchor = anchor, Who = who, Up = up, Side = side });
            var e = CutsceneEmote.Create(_root, anchor, icon, seconds);
            if (e != null) _emotes.Add(e);
            return e;
        }

        /// <summary>Uma peça de história (StoryProps) no cenário do filme, no chão de at, virada para yaw.</summary>
        public Transform Prop(string kind, Vector3 at, float yaw, float scale = 1f)
        {
            var go = StoryProps.Build(kind, _root);
            if (go == null) return null;
            var t = go.transform;
            t.position = at + Vector3.up * FilmKit.PropLiftM;   // um tico acima do chão: a sola nunca no mesmo plano
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
            t.localScale *= scale;
            return t;
        }

        /// <summary>Luz de ponto no mundo, dentro do cenário do filme.</summary>
        public Light Lamp(string name, Vector3 at, Color color, float range, float intensity)
        {
            var lamp = new GameObject(name).AddComponent<Light>();
            lamp.transform.SetParent(_root, false);
            lamp.transform.position = at;
            lamp.type = LightType.Point; lamp.color = color; lamp.range = range; lamp.intensity = intensity;
            return lamp;
        }

        /// <summary>Verdadeiro só na primeira vez com essa chave (no filme todo).</summary>
        public bool Once(string key) => _fired.Add(key);

        /// <summary>Toca um som da cena.</summary>
        public void Sfx(string cue, float volume) => _game.Audio?.Play(cue, null, volume);

        /// <summary>Segundos da tomada.</summary>
        public float ShotLength(int shot) => shot >= 0 && shot + 1 < _starts.Length ? _starts[shot + 1] - _starts[shot] : 0f;

        /// <summary>Segundo da tomada em que a fala index dela começa (contando o atraso da voz); sem a fala, -1.</summary>
        public float LineAt(int shot, int index)
        {
            var cues = _talk.Cues(shot);
            return index >= 0 && index < cues.Count ? _script.VoiceLead(shot) + cues[index].Start : -1f;
        }

        /// <summary>Segundo da tomada em que a fala index dela termina; sem a fala, -1.</summary>
        public float LineEnd(int shot, int index)
        {
            var cues = _talk.Cues(shot);
            return index >= 0 && index < cues.Count ? _script.VoiceLead(shot) + cues[index].End : -1f;
        }

        /// <summary>O desenho do herói.</summary>
        public PlayerAvatar Avatar() => _game.Player?.Body != null ? _game.Player.Body.GetComponentInChildren<PlayerAvatar>(true) : null;

        /// <summary>Esconde o herói enquanto quiser (o motor o mostra a cada quadro; aqui ele some de novo).</summary>
        public void HideHero(bool hidden)
        {
            _heroHidden = hidden;
            HeroShown(!hidden);
        }

        /// <summary>Põe o herói num lugar (o chão embaixo dele), olhando para look.</summary>
        public void PlaceHero(Vector3 at, Vector3 look)
        {
            var dir = FilmKit.Flat(look - at, _game.Player.Body.forward);
            StandHero(at, Quaternion.LookRotation(dir).eulerAngles.y);
        }

        /// <summary>
        /// Põe o herói em pé no ponto do chão, na mesma altura em que o jogo o deixa: o corpo fica a pele do
        /// CharacterController acima do chão. Colado no chão, as botas afundariam essa pele e tremeriam (z-fighting).
        /// </summary>
        public void StandHero(Vector3 ground, float yaw) => _game.Player.Teleport(ground + Vector3.up * FilmKit.FootLift(_game.Player.Body), yaw);

        /// <summary>Onde o herói fica quando o filme acaba (padrão: onde ele estava).</summary>
        public void ReturnTo(Vector3 at, float yaw)
        {
            _returnAt = at;
            _returnYaw = yaw;
        }

        /// <summary>Põe o Bipe voando parado em at, olhando para look.</summary>
        public void StageBipe(Vector3 at, Vector3 look)
        {
            if (_bipe == null) return;
            _bipe.gameObject.SetActive(true);
            _bipe.transform.position = at;
            _bipe.Stage(at, look);
        }

        /// <summary>Neblina do filme (alcance de começo e fim em m); a da fase volta no fim.</summary>
        public void Fog(float startM, float endM) => Shader.SetGlobalVector(FogRangeId, new Vector4(startM, endM, 0f, 0f));

        /// <summary>A neblina da fase de volta.</summary>
        public void LevelFog() => Shader.SetGlobalVector(FogRangeId, _keptFog);

        /// <summary>Liga ou desliga o céu da fase; desligado, a câmera limpa com a cor dada.</summary>
        public void Sky(bool levelSky, Color clear = default)
        {
            if (_dome != null) _dome.gameObject.SetActive(levelSky);
            var cam = _game.Camera?.Camera;
            if (cam == null || !_clearKept) return;
            if (levelSky) { cam.clearFlags = _savedClear; cam.backgroundColor = _savedBack; }
            else { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = clear; }
        }

        /// <summary>Chão embaixo do ponto (fora a criança, o Bipe, a nave e o cenário do filme); sem chão, o próprio ponto.</summary>
        public Vector3 Ground(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 20f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            var y = p.y;
            foreach (var h in hits)
            {
                if (Ignored(h.collider)) continue;
                if (h.distance < best) { best = h.distance; y = h.point.y; }
            }
            return new Vector3(p.x, y, p.z);
        }

        /// <summary>A câmera não entra em árvore nem parede: para antes do primeiro obstáculo entre o assunto e ela.</summary>
        public Vector3 Clear(Vector3 subject, Vector3 want, bool solid = true)
        {
            var dir = want - subject;
            var dist = dir.magnitude;
            if (dist < 0.01f) return want;
            var hits = Physics.SphereCastAll(subject, CamRadiusM, dir / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            var near = dist;
            foreach (var h in hits)
            {
                if (h.distance <= 0.001f || Ignored(h.collider, solid)) continue;
                near = Mathf.Min(near, h.distance - CamPadM);
            }
            return subject + dir / dist * Mathf.Max(Mathf.Min(1.2f, dist), near);
        }

        /// <summary>Distância livre de from na direção dir (até max).</summary>
        public float Reach(Vector3 from, Vector3 dir, float max, bool solid = false)
        {
            var near = max;
            foreach (var h in Physics.RaycastAll(from, dir, max, ~0, QueryTriggerInteraction.Ignore))
                if (!Ignored(h.collider, solid)) near = Mathf.Min(near, h.distance);
            return near;
        }

        /// <summary>
        /// De que lado de center a câmera fica (direção de center para ela): espaço livre na frente da lente e, atrás do
        /// assunto, o fundo mais longe (céu, árvores), não o paredão. across: eixo dos atores (olhar de lado); facing:
        /// para onde os atores olham (a câmera vê o rosto deles).
        /// </summary>
        public Vector3 SkyDir(Vector3 center, Vector3 across, float needM, Vector3 facing = default, bool solid = false, float facingWeight = 80f)
        {
            const int Samples = 24;
            const float BackMaxM = 90f;
            var from = center + Vector3.up * 1.2f;
            var best = facing.sqrMagnitude > 0f ? FilmKit.Flat(facing, Vector3.forward) : Vector3.forward;
            var bestScore = float.MinValue;
            for (var i = 0; i < Samples; i++)
            {
                var d = Quaternion.Euler(0f, i * 360f / Samples, 0f) * Vector3.forward;
                var room = Reach(from, d, needM + 1f, solid);
                var behind = (-d + Vector3.up * 0.14f).normalized;
                var back = Reach(from, behind, BackMaxM);
                var score = back + (room >= needM ? 60f : room * 4f);
                if (across.sqrMagnitude > 0f) score -= Mathf.Abs(Vector3.Dot(d, across.normalized)) * 25f;
                if (facing.sqrMagnitude > 0f) score += Mathf.Min(0.5f, Vector3.Dot(d, facing.normalized)) * facingWeight;
                if (score > bestScore) { bestScore = score; best = d; }
            }
            return best;
        }

        /// <summary>O centro da nave da fase (onde ela estava no começo), ou onde a criança estava.</summary>
        public Vector3 ShipCenter => _rocket != null && _rocket.Ship != null ? _rocket.Ship.TransformPoint(new Vector3(0f, 2.25f, 0f)) : Spawn + Vector3.up;

        /// <summary>A engrenagem da fase mais perto de from (ou um ponto à frente).</summary>
        public Vector3 NearestGear(Vector3 from, Vector3 fallback)
        {
            var best = fallback;
            var bestD = float.MaxValue;
            foreach (var g in _game.LevelRoot.GetComponentsInChildren<Gear>())
            {
                var d = (g.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = g.transform.position; }
            }
            return best;
        }

        // Do filme: a criança, o Bipe e o elenco (não contam como obstáculo nem como peça em primeiro plano).
        private bool Ours(Transform t)
        {
            var body = _game.Player?.Body;
            if (body != null && t.IsChildOf(body)) return true;
            if (_bipe != null && t.IsChildOf(_bipe.transform)) return true;
            return _root != null && t.IsChildOf(_root);
        }

        private bool Ignored(Collider c, bool solidRocket = false)
        {
            var t = c.transform;
            if (Ours(t)) return true;
            return !solidRocket && _rocket != null && t.IsChildOf(_rocket.transform);
        }

        private void HeroShown(bool visible)
        {
            var avatar = Avatar();
            if (avatar != null) avatar.SetVisible(visible);
        }

        private void Ties(Camera cam)
        {
            var right = cam.transform.right;
            for (var i = _ties.Count - 1; i >= 0; i--)
            {
                var tie = _ties[i];
                if (tie.Anchor == null || tie.Who == null) { _ties.RemoveAt(i); continue; }
                tie.Anchor.position = tie.Who.position + Vector3.up * (tie.Up - EmoteLiftM) + right * tie.Side;
            }
        }
    }
}
