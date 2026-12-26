using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Onde o desafio está: dormindo (não é o passo), pronto (esperando a criança), correndo ou vencido.</summary>
    public enum ChallengePhase { Off, Armed, Running, Won }

    /// <summary>
    /// Base dos desafios de missão do cartão 123 (corrida, fuga, perseguição, defesa). O passo da missão é "tipo:id";
    /// a peça só acorda quando esse passo começa, espera a criança chegar no começo, corre o desafio e publica
    /// ChallengeWon (a missão anda) ou ChallengeFailed (recomeça do começo do desafio; nada juntado se perde).
    /// O relógio só anda com a criança livre: sem pausa, sem cena e sem tela de passagem. A dica do Bipe vem no começo
    /// e fica forte (trilha no chão) depois de 2 falhas; no Fácil, depois de 4 falhas, o desafio fica mais fácil.
    /// </summary>
    public abstract class MissionChallenge : MechanicBehaviour
    {
        private const float RearmS = 1.5f;          // s depois de falhar antes de poder começar de novo
        private const float MeterEveryS = 0.1f;     // a barra do HUD é publicada no máximo 10 vezes por segundo
        private const float TrailDotEveryM = 1.6f;  // m entre as bolinhas da trilha de dica
        private const float TrailDotM = 0.32f;      // m de largura de cada bolinha
        private const float TrailLiftM = 0.06f;
        private const float GroundSearchM = 6f;     // m acima e abaixo em que procura chão para os pontos do caminho
        private static readonly Color TrailColor = new Color(1f, 0.9f, 0.25f);

        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private ChallengeMark _mark;
        private Transform _trail;
        private float _rearm;
        private float _meterT;
        private bool _respawning;
        private bool _meterShown;
        private MechanicIntro _intro;
        private bool _introDone;

        /// <summary>Começo do nome das cenas de apresentação no save ("missao2_race" etc.): uma por tipo, por perfil. O "2" marca a cena refeita: quem viu a antiga vê esta uma vez.</summary>
        public const string IntroPrefix = "missao2_";

        /// <summary>Nome do desafio na fase (o "id" do objetivo).</summary>
        public string Id { get; private set; }
        /// <summary>O objetivo do passo que este desafio cumpre: "tipo:id".</summary>
        public string Goal => Kind + ":" + Id;
        /// <summary>Em que fase o desafio está.</summary>
        public ChallengePhase Phase { get; private set; } = ChallengePhase.Off;
        /// <summary>Quantas vezes falhou nesta fase.</summary>
        public int Fails { get; private set; }
        /// <summary>A trilha de dica está no chão.</summary>
        public bool TrailShown => _trail != null && _trail.gameObject.activeSelf;
        /// <summary>A cena de apresentação deste desafio vai tocar ou está tocando (o desafio espera ela acabar).</summary>
        public bool IntroPending => _intro != null && _intro.Active;
        /// <summary>A cena de apresentação, enquanto existe (para a captura fotografar).</summary>
        public MechanicIntro Intro => _intro;

        /// <summary>Tipo (race, escape, chase, defend).</summary>
        protected abstract string Kind { get; }
        /// <summary>Ícone da barra do HUD.</summary>
        protected abstract string Icon { get; }
        /// <summary>Ícones que o Bipe mostra em sequência no começo (e de novo na dica forte).</summary>
        protected abstract string[] HintIcons { get; }
        /// <summary>Para onde a seta do guia aponta agora.</summary>
        protected abstract Vector3 GuidePoint { get; }
        /// <summary>Pontos da trilha de dica (null = sem trilha).</summary>
        protected virtual IReadOnlyList<Vector3> TrailPoints => null;

        /// <summary>A dificuldade da partida (sem corações = Fácil, como nos testes).</summary>
        protected DifficultyLevel Level => Game?.Lives?.Level ?? DifficultyLevel.Easy;
        /// <summary>Os fatores de agora, pela dificuldade e pelas falhas.</summary>
        protected ChallengeTuning Tuning => ChallengeTuning.For(Level, Fails);
        /// <summary>O relógio do desafio pode andar: criança livre, sem pausa, sem cena, sem tela de passagem.</summary>
        protected bool ClockRuns =>
            Player != null && !Player.Frozen && !Game.Pause.Active && (Game.Transition == null || !Game.Transition.Running);

        protected sealed override void OnInit(Params args)
        {
            Id = args.GetString("id", Kind);
            Physics.SyncTransforms();
            Build(args);
            var mark = new GameObject("GuideMark");
            mark.transform.SetParent(transform, false);
            _mark = mark.AddComponent<ChallengeMark>();
            _mark.Bind(goal => (Phase == ChallengePhase.Armed || Phase == ChallengePhase.Running) && GoalKey.Matches(goal, Goal));
            _subs.Add(Game.Events.Subscribe<MissionStepStarted>(OnStep));
            _subs.Add(Game.Events.Subscribe<PlayerRespawned>(_ => { if (!_respawning && Phase == ChallengePhase.Running) Fail(false); }));
            _subs.Add(Game.Events.Subscribe<LevelCompleted>(_ => { if (Phase != ChallengePhase.Won) Sleep(); }));
            ResetChallenge();
        }

        // ---- O que cada desafio escreve ----

        /// <summary>Monta o desenho e lê os argumentos.</summary>
        protected abstract void Build(Params args);
        /// <summary>Põe tudo de volta no começo (ao acordar e depois de falhar).</summary>
        protected abstract void ResetChallenge();
        /// <summary>Pronto: a criança chegou no começo e o desafio pode correr.</summary>
        protected abstract bool ReadyToStart();
        /// <summary>O desafio começou agora.</summary>
        protected virtual void OnBegin() { }
        /// <summary>Um quadro do desafio correndo (só com o relógio andando).</summary>
        protected abstract void TickRunning(float dt);
        /// <summary>Todo quadro, em qualquer fase (desenho, giros).</summary>
        protected virtual void TickAlways(float dt) { }
        /// <summary>Venceu: comemorar, soltar o prêmio.</summary>
        protected virtual void OnWon() { }
        /// <summary>A barra do HUD: quanto cheia, bolinhas, e se está acabando.</summary>
        protected abstract void Measure(out float fill, out int pips, out int pipsDone, out bool low);
        /// <summary>
        /// A cena de apresentação (a primeira vez que o tipo aparece no perfil): perigo, objetivo, ícones e quem mexe nas
        /// peças durante ela. null = sem cena. Depois da cena o desafio volta ao começo (ResetChallenge).
        /// </summary>
        protected virtual MechanicIntroSpec IntroSpec() => null;

        // ---- Ciclo ----

        private void OnStep(MissionStepStarted e)
        {
            if (Phase == ChallengePhase.Won) return;
            if (GoalKey.Matches(e.Goal, Goal)) Arm();
            else if (Phase != ChallengePhase.Off) Sleep();
        }

        private void Arm()
        {
            Phase = ChallengePhase.Armed;
            _rearm = 0f;
            ResetChallenge();
            if (!StartIntro()) Hint();
            ShowTrail(Tuning.Trail);
        }

        // A primeira vez do tipo no perfil: a cena mostra o desafio antes; depois só a dica rápida de figuras.
        private bool StartIntro()
        {
            if (_intro != null) return true;   // já esperando a vez (o passo começou de novo, como ao voltar do save)
            if (_introDone || Fails > 0) return false;
            var key = IntroPrefix + Kind;
            if (MechanicIntro.Seen(Game, key)) { _introDone = true; return false; }
            MechanicIntroSpec spec = null;
            try { spec = IntroSpec(); }
            catch (Exception e) { Debug.LogWarning("MissionChallenge: sem cena de " + Kind + ": " + e.Message); }
            if (spec == null) { _introDone = true; return false; }
            spec.Key = key;
            _intro = MechanicIntro.Play(Game, transform, spec, () =>
            {
                _intro = null;
                _introDone = true;
                if (Phase != ChallengePhase.Armed) return;
                ResetChallenge();
                Hint();
            });
            if (_intro == null) _introDone = true;
            return _intro != null;
        }

        private void Sleep()
        {
            if (_intro != null) { Destroy(_intro.gameObject); _intro = null; }
            Phase = ChallengePhase.Off;
            ResetChallenge();
            ShowTrail(false);
            HideMeter();
        }

        private void Begin()
        {
            Phase = ChallengePhase.Running;
            OnBegin();
            _meterT = 0f;
        }

        /// <summary>A criança venceu: a missão anda.</summary>
        protected void Win()
        {
            if (Phase != ChallengePhase.Running) return;
            Phase = ChallengePhase.Won;
            HideMeter();
            ShowTrail(false);
            Game.Audio.Play(Cue.ConfettiPop, transform.position);
            OnWon();
            Game.Events.Publish(new ChallengeWon { Kind = Kind, Id = Id });
        }

        /// <summary>
        /// Falhou: volta ao começo do desafio (sem tirar o que a criança juntou). respawn = a criança também volta ao
        /// ponto seguro (a fuga, quando a pedra pega: tira um coração como cair num buraco).
        /// </summary>
        protected void Fail(bool respawn)
        {
            if (Phase != ChallengePhase.Running) return;
            Fails++;
            Phase = ChallengePhase.Armed;
            _rearm = RearmS;
            HideMeter();
            ResetChallenge();
            Game.Events.Publish(new ChallengeFailed { Kind = Kind, Id = Id, Fails = Fails });
            if (Fails >= ChallengeTuning.StrongHintAfterFails) Hint();
            ShowTrail(Tuning.Trail);
            if (!respawn || Player == null) return;
            _respawning = true;
            try { Player.Respawn(); }
            finally { _respawning = false; }
        }

        /// <summary>
        /// Volta a criança ao ponto seguro sem recomeçar o desafio (ela não perde o que já fez): conta uma falha e
        /// publica o aviso, mas a prova continua rodando.
        /// </summary>
        protected void Setback()
        {
            if (Phase != ChallengePhase.Running || Player == null) return;
            Fails++;
            Game.Events.Publish(new ChallengeFailed { Kind = Kind, Id = Id, Fails = Fails });
            _respawning = true;
            try { Player.Respawn(); }
            finally { _respawning = false; }
        }

        private void Hint()
        {
            var icons = HintIcons;
            if (icons != null && icons.Length > 0) Game.Events.Publish(new Signal { Name = ChallengeHint.Make(icons) });
        }

        protected virtual void Update()
        {
            var dt = Time.deltaTime;
            TickAlways(dt);
            switch (Phase)
            {
                case ChallengePhase.Armed:
                    if (_intro != null || !ClockRuns) break;
                    _rearm -= dt;
                    if (_rearm <= 0f && ReadyToStart()) Begin();
                    break;
                case ChallengePhase.Running:
                    if (ClockRuns) TickRunning(dt);
                    if (Phase == ChallengePhase.Running) PublishMeter(dt);
                    break;
            }
            if (_mark != null) _mark.transform.position = GuidePoint;
        }

        private void PublishMeter(float dt)
        {
            _meterT -= dt;
            if (_meterT > 0f && _meterShown) return;
            _meterT = MeterEveryS;
            Measure(out var fill, out var pips, out var done, out var low);
            _meterShown = true;
            Game.Events.Publish(new ChallengeMeter
                { Kind = Kind, Icon = Icon, Fill = Mathf.Clamp01(fill), Pips = pips, PipsDone = done, Low = low, Visible = true });
        }

        private void HideMeter()
        {
            if (!_meterShown) return;
            _meterShown = false;
            Game.Events.Publish(new ChallengeMeter { Kind = Kind, Icon = Icon, Visible = false });
        }

        private void OnDestroy()
        {
            HideMeter();
            foreach (var sub in _subs) sub.Dispose();
            _subs.Clear();
        }

        // ---- Ajudantes ----

        /// <summary>A criança está perto do ponto: radius na horizontal e o corpo entre 1 m abaixo e up acima dele.</summary>
        protected bool Near(Vector3 point, float radius, float up = 2.2f)
        {
            if (Player == null) return false;
            var c = Player.Center;
            var dy = c.y - point.y;
            if (dy < -1f || dy > up) return false;
            var dx = c.x - point.x;
            var dz = c.z - point.z;
            return dx * dx + dz * dz <= radius * radius;
        }

        /// <summary>
        /// Lê "x,z|x,y,z|..." (metros a partir desta peça; y é opcional, para caminhos que sobem ou descem rampas)
        /// e põe cada ponto no chão mais perto daquela altura.
        /// </summary>
        protected List<Vector3> ParsePath(string text)
        {
            var list = new List<Vector3>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (var part in text.Split('|'))
                if (TryPoint(part, out var offset)) list.Add(Ground(transform.position + offset));
            return list;
        }

        private static bool TryPoint(string text, out Vector3 offset)
        {
            offset = Vector3.zero;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var parts = text.Split(',');
            var n = new float[parts.Length];
            for (var i = 0; i < parts.Length; i++)
                if (!float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n[i])) return false;
            if (parts.Length == 2) { offset = new Vector3(n[0], 0f, n[1]); return true; }
            if (parts.Length == 3) { offset = new Vector3(n[0], n[1], n[2]); return true; }
            return false;
        }

        /// <summary>O ponto posto no chão mais perto da altura dele (ou como está, se não há chão).</summary>
        protected Vector3 Ground(Vector3 p)
        {
            if (VillainMotion.TryGround(p, p.y, GroundSearchM, GroundSearchM, transform, out var y)) p.y = y;
            return p;
        }

        /// <summary>Comprimento da linha que passa pelos pontos.</summary>
        protected static float Length(IReadOnlyList<Vector3> points, bool loop = false)
        {
            var total = 0f;
            for (var i = 1; i < points.Count; i++) total += Vector3.Distance(points[i - 1], points[i]);
            if (loop && points.Count > 1) total += Vector3.Distance(points[points.Count - 1], points[0]);
            return total;
        }

        // Bolinhas amarelas no chão ao longo do caminho: a dica forte depois de 2 falhas.
        private void ShowTrail(bool show)
        {
            if (show && _trail == null) BuildTrail();
            if (_trail != null) _trail.gameObject.SetActive(show && Phase != ChallengePhase.Won && Phase != ChallengePhase.Off);
        }

        private void BuildTrail()
        {
            _trail = new GameObject("HintTrail").transform;
            _trail.SetParent(transform, false);
            var points = TrailPoints;
            if (points == null) return;
            for (var i = 1; i < points.Count; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                var steps = Mathf.Max(1, Mathf.FloorToInt(Vector3.Distance(a, b) / TrailDotEveryM));
                for (var k = 0; k < steps; k++)
                {
                    var at = Ground(Vector3.Lerp(a, b, (float)k / steps) + Vector3.up * 1f);
                    var dot = Art.Part(PrimitiveType.Sphere, _trail, Vector3.zero, new Vector3(TrailDotM, 0.06f, TrailDotM), TrailColor);
                    dot.transform.position = at + Vector3.up * TrailLiftM;
                    var r = dot.GetComponent<MeshRenderer>();
                    if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }
    }
}
