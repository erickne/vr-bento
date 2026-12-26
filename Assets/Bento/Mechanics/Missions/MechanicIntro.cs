using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// O que a cena de apresentação de um desafio mostra: o perigo (onde a ação começa), o objetivo, os dois ícones
    /// dos balões, um caminho para o robozinho-fantasma (opcional) e quem mexe nas peças durante a cena.
    /// </summary>
    public sealed class MechanicIntroSpec
    {
        /// <summary>Nome da cena no save do perfil (vista uma vez por perfil).</summary>
        public string Key;
        /// <summary>Onde a ação começa (a pedra, a primeira argola, o fujão, a fogueira).</summary>
        public Vector3 Danger;
        /// <summary>Quem a câmera segue na primeira tomada; sem ele, uma marca parada em Danger.</summary>
        public Transform DangerActor;
        /// <summary>O objetivo (a saída, a última argola, onde o fujão vai, a fogueira).</summary>
        public Vector3 Goal;
        /// <summary>Balão do Bipe: o que fazer.</summary>
        public string ActionIcon;
        /// <summary>Balão no objetivo: o que se ganha.</summary>
        public string GoalIcon;
        /// <summary>Caminho do robozinho-fantasma (null ou vazio: sem fantasma).</summary>
        public IReadOnlyList<Vector3> Ghost;
        /// <summary>Duração da cena, s (não depende de fala: as vozes serão regravadas).</summary>
        public float Seconds = MechanicIntro.DefaultSeconds;
        /// <summary>Mexe nas peças do desafio a cada quadro da cena (t = s desde o começo da cena; a cena, para o fantasma).</summary>
        public Action<float, MechanicIntro> Pose;
    }

    /// <summary>
    /// Cena curta (5 a 8 s) que MOSTRA o desafio acontecendo, no lugar dele, antes de a criança jogar: o Bipe vai lá,
    /// a câmera mostra o perigo e depois o objetivo, com balões de figura. Usa a máquina de cenas (PlayCustom), então
    /// só começa com a troca de tela parada, esconde o HUD e congela a criança; no fim (ou pulando com um aperto novo
    /// ou com o botão) a câmera volta e a missão começa. Marca como vista no perfil só quando acaba ou é pulada.
    /// Nunca trava o jogo: sem diretor, sem lugar na fila ou demorando demais, desiste e a missão segue.
    /// Não é MechanicBehaviour de propósito: a pausa do mundo desliga as mecânicas e esta precisa seguir rodando.
    /// </summary>
    public sealed class MechanicIntro : MonoBehaviour
    {
        /// <summary>Duração padrão da cena, s.</summary>
        public const float DefaultSeconds = 6.5f;
        private const float MinSeconds = 5f;
        private const float MaxSeconds = 16f;
        private const float LineGapS = 0.6f;            // pausa entre falas (a mesma do diretor)
        private const float VoiceTailS = 0.3f;          // respiro depois da última fala
        private const float CloseFill = 0.55f;          // quanto da altura da tela o perigo e o objetivo ocupam
        private const float WaitMaxS = 20f;             // livre, mas o diretor não aceita a cena: depois disso desiste
        private const float BlockedMaxS = 120f;         // esperando a troca de tela, outra cena ou o filme de abertura
        private const float SettleS = 0.4f;             // o mundo livre por este tanto antes de começar (o filme pode entrar logo depois da fase)
        private const float DangerShare = 0.36f;        // sem voz: parte da cena no perigo
        private const float GoalShare = 0.28f;          // sem voz: parte da cena no objetivo (o resto é a ação)
        private const float ActionDistM = 5.5f;
        private const float ActionLiftM = 2.6f;
        private const float BeaconHeightM = 3.2f;       // a coluna de luz que marca o objetivo
        private const float RingWidthM = 2.4f;          // o anel no chão que marca o perigo
        private static readonly Color DangerColor = new Color(1f, 0.35f, 0.3f);
        private static readonly Color BeaconColor = new Color(0.45f, 1f, 0.55f);
        private const float GhostHopM = 0.15f;
        private const float GhostScale = 1.3f;
        private const float GhostPopLeadS = 0.3f;       // o robozinho aparece um pouco antes de correr
        private const float RunUpM = 9f;                // o robozinho começa a correr até aqui do perigo
        private const float GhostRunShare = 0.85f;      // da fase de ação, o tempo em que ele corre
        private static readonly Color GhostColor = new Color(1f, 0.85f, 0.3f);

        private enum Step { Waiting, Playing, Over }

        private GameContext _game;
        private CutsceneDirector _dir;
        private MechanicIntroSpec _spec;
        private Action _onDone;
        private CutsceneDef _def;
        private Transform _danger, _goal, _ghost, _marks;
        private IReadOnlyList<Vector3> _path;
        private CutsceneSkipButton _skip;
        private Step _step;
        private float _waited, _blocked, _free;
        private bool _began, _aborted;

        /// <summary>A cena ainda vai tocar ou está tocando.</summary>
        public bool Active => _step != Step.Over;
        /// <summary>Instante (s de cena) em que começa a ação: o robozinho corre, a pedra rola, o ladrão foge.</summary>
        public float ActionAtS { get; private set; }
        /// <summary>Quanto dura a ação, s.</summary>
        public float ActionS { get; private set; }
        /// <summary>A cena de fato começou (passou da troca de tela).</summary>
        public bool Began => _began;

        /// <summary>Esta apresentação já foi vista neste perfil?</summary>
        public static bool Seen(GameContext game, string key) => game?.Cutscenes != null && game.Cutscenes.Seen(key);

        /// <summary>
        /// Prepara a cena; ela começa assim que puder. Devolve null (e não chama onDone) se não há como tocar:
        /// quem chamou segue sem cena. onDone roda uma vez, quando a cena acaba, é pulada ou desiste.
        /// </summary>
        public static MechanicIntro Play(GameContext game, Transform parent, MechanicIntroSpec spec, Action onDone)
        {
            if (game?.Cutscenes == null || game.Player?.Body == null || spec == null || string.IsNullOrEmpty(spec.Key)) return null;
            var go = new GameObject("MechanicIntro " + spec.Key);
            go.transform.SetParent(parent, false);
            var intro = go.AddComponent<MechanicIntro>();
            intro._game = game;
            intro._dir = game.Cutscenes;
            intro._spec = spec;
            intro._onDone = onDone;
            intro.Prepare();
            return intro;
        }

        private void Prepare()
        {
            _danger = new GameObject("IntroDanger").transform;
            _danger.SetParent(transform, false);
            _danger.position = _spec.Danger;
            _goal = new GameObject("IntroGoal").transform;
            _goal.SetParent(transform, false);
            _goal.position = _spec.Goal;
            _marks = new GameObject("IntroMarks").transform;
            _marks.SetParent(transform, false);
            BuildRing(_marks, _spec.Danger, DangerColor);
            BuildBeacon(_marks, _spec.Goal, BeaconColor);
            _marks.gameObject.SetActive(false);
            _path = _spec.Ghost != null && _spec.Ghost.Count > 1 ? _spec.Ghost : RunToDanger();
            _ghost = BuildGhost(transform);
            _def = Build();
            _step = Step.Waiting;
        }

        // Sem caminho próprio, o robozinho corre até o perigo, vindo do lado da criança (no máximo de RunUpM de distância).
        private IReadOnlyList<Vector3> RunToDanger()
        {
            var from = _game.Player.Body.position - _spec.Danger;
            from.y = 0f;
            from = from.sqrMagnitude < 1f ? Vector3.back * RunUpM : Vector3.ClampMagnitude(from, RunUpM);
            return new[] { _spec.Danger + from, _spec.Danger };
        }

        // Anel vermelho no chão: o perigo (onde a ação começa) aparece de longe, mesmo sem ter nada grande ali.
        private static void BuildRing(Transform parent, Vector3 at, Color color)
        {
            var ring = Art.Part(PrimitiveType.Cylinder, parent, Vector3.zero, new Vector3(RingWidthM, 0.03f, RingWidthM), color);
            ring.transform.position = at + Vector3.up * 0.06f;
            var hole = Art.Part(PrimitiveType.Cylinder, parent, Vector3.zero, new Vector3(RingWidthM * 0.72f, 0.04f, RingWidthM * 0.72f), new Color(0.15f, 0.12f, 0.12f));
            hole.transform.position = at + Vector3.up * 0.065f;
        }

        // Coluna de luz verde com uma bola no alto: o objetivo (a saída, a última argola, a fogueira) se vê de longe.
        private static void BuildBeacon(Transform parent, Vector3 at, Color color)
        {
            var pole = Art.Part(PrimitiveType.Cylinder, parent, Vector3.zero, new Vector3(0.28f, BeaconHeightM * 0.5f, 0.28f), color);
            pole.transform.position = at + Vector3.up * (BeaconHeightM * 0.5f);
            var ball = Art.Part(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.9f, color);
            ball.transform.position = at + Vector3.up * (BeaconHeightM + 0.3f);
            var disc = Art.Part(PrimitiveType.Cylinder, parent, Vector3.zero, new Vector3(RingWidthM, 0.03f, RingWidthM), color);
            disc.transform.position = at + Vector3.up * 0.06f;
        }

        // Robozinho dourado, bem maior que o fantasma antigo (que parecia uma garrafa): pernas, braços, olhos e antena.
        // Mostra o que a criança vai fazer, andando pelo caminho.
        private static Transform BuildGhost(Transform parent)
        {
            var ghost = new GameObject("IntroGhost").transform;
            ghost.SetParent(parent, false);
            var body = new Color(1f, 0.85f, 0.3f);
            var dark = new Color(0.25f, 0.25f, 0.3f);
            Art.Part(PrimitiveType.Cube, ghost, new Vector3(0f, 0.85f, 0f), new Vector3(0.75f, 0.8f, 0.5f), body);
            Art.Part(PrimitiveType.Cube, ghost, new Vector3(0f, 1.55f, 0f), new Vector3(0.7f, 0.6f, 0.6f), body);
            Art.Part(PrimitiveType.Sphere, ghost, new Vector3(-0.17f, 1.6f, 0.3f), Vector3.one * 0.2f, Color.white);
            Art.Part(PrimitiveType.Sphere, ghost, new Vector3(0.17f, 1.6f, 0.3f), Vector3.one * 0.2f, Color.white);
            Art.Part(PrimitiveType.Sphere, ghost, new Vector3(-0.17f, 1.6f, 0.4f), Vector3.one * 0.09f, dark);
            Art.Part(PrimitiveType.Sphere, ghost, new Vector3(0.17f, 1.6f, 0.4f), Vector3.one * 0.09f, dark);
            Art.Part(PrimitiveType.Cylinder, ghost, new Vector3(0f, 2f, 0f), new Vector3(0.06f, 0.18f, 0.06f), dark);
            Art.Part(PrimitiveType.Sphere, ghost, new Vector3(0f, 2.22f, 0f), Vector3.one * 0.18f, new Color(1f, 0.35f, 0.35f));
            Art.Part(PrimitiveType.Cylinder, ghost, new Vector3(-0.5f, 0.9f, 0f), new Vector3(0.18f, 0.4f, 0.18f), dark);
            Art.Part(PrimitiveType.Cylinder, ghost, new Vector3(0.5f, 0.9f, 0f), new Vector3(0.18f, 0.4f, 0.18f), dark);
            Art.Part(PrimitiveType.Cylinder, ghost, new Vector3(-0.2f, 0.25f, 0f), new Vector3(0.22f, 0.25f, 0.22f), dark);
            Art.Part(PrimitiveType.Cylinder, ghost, new Vector3(0.2f, 0.25f, 0f), new Vector3(0.22f, 0.25f, 0.22f), dark);
            ghost.localScale = Vector3.one * GhostScale;
            ghost.gameObject.SetActive(false);
            return ghost;
        }

        // Três falas do Bipe (perigo, objetivo, o que fazer) e uma tomada para cada, de perto, na duração da fala.
        private CutsceneDef Build()
        {
            var kind = _spec.Key.StartsWith(MissionChallenge.IntroPrefix) ? _spec.Key.Substring(MissionChallenge.IntroPrefix.Length) : _spec.Key;
            var lines = new CutsceneLine[3];
            var lengths = new float[3];
            var voiced = true;
            var story = _dir.Story;
            for (var i = 0; i < 3; i++)
            {
                var clip = "missao-" + kind + "-" + (i + 1);
                lines[i] = new CutsceneLine { clip = clip, speaker = Narration.Bipe };
                var audio = _dir.ClipLoader?.Invoke(Narration.ClipPath(story, clip));
                if (audio == null) voiced = false; else lengths[i] = audio.length;
            }
            float dangerS, goalS, heroS, total;
            if (voiced)
            {
                dangerS = lengths[0] + LineGapS;
                goalS = lengths[1] + LineGapS;
                heroS = lengths[2] + VoiceTailS;
                total = dangerS + goalS + heroS;
            }
            else
            {
                total = Mathf.Clamp(_spec.Seconds, MinSeconds, MaxSeconds);
                dangerS = total * DangerShare;
                goalS = total * GoalShare;
                heroS = total - dangerS - goalS;
                lines = System.Array.Empty<CutsceneLine>();
            }
            ActionAtS = dangerS + goalS;
            ActionS = heroS;
            const string danger = "prop:danger";
            var shots = new List<CutsceneShot>
            {
                new CutsceneShot { type = Cutscene.ShotCloseup, target = danger, seconds = dangerS, fill = CloseFill },
                new CutsceneShot { type = Cutscene.ShotCloseup, target = "prop:goal", seconds = goalS, fill = CloseFill },
            };
            // A ação: de longe e de cima, a câmera acompanha o robozinho que mostra o caminho; sem ele, a criança.
            // Quem foge ou rola (o ladrão, a pedra) entra no quadro junto com o robozinho que o persegue.
            shots.Add(new CutsceneShot
            {
                type = Cutscene.ShotOrbit, target = "prop:ghost", seconds = heroS, dist = ActionDistM, lift = ActionLiftM,
                also = _spec.DangerActor != null ? new[] { danger } : System.Array.Empty<string>(),
            });
            var acts = new List<CutsceneAction>
            {
                new CutsceneAction { at = 0.1f, act = Cutscene.ActMove, actor = "bipe", target = "prop:danger", offset = new Vector3(0.9f, 1.5f, -1.3f), seconds = 1f },
                new CutsceneAction { at = 0.5f, act = Cutscene.ActEmote, actor = "bipe", prop = "eye", seconds = dangerS - 0.5f },
                // O Bipe acompanha a tomada: vai ao objetivo na segunda fala e à ação na terceira, para estar sempre no quadro.
                new CutsceneAction { at = dangerS, act = Cutscene.ActMove, actor = "bipe", target = "prop:goal", offset = new Vector3(0.9f, 1.5f, -1.3f), seconds = 0.8f },
                new CutsceneAction { at = dangerS + goalS, act = Cutscene.ActMove, actor = "bipe", target = "prop:ghost", offset = new Vector3(0.9f, 1.8f, -1.3f), seconds = 0.8f },
                new CutsceneAction { at = dangerS - 0.2f, act = Cutscene.ActGlow, actor = "prop:goal", seconds = goalS + 0.2f, color = "#7CFF9A" },
                new CutsceneAction { at = dangerS + 0.2f, act = Cutscene.ActEmote, actor = "prop:goal", prop = _spec.GoalIcon, seconds = goalS },
                new CutsceneAction { at = dangerS + goalS, act = Cutscene.ActEmote, actor = "bipe", prop = _spec.ActionIcon, seconds = heroS },
                new CutsceneAction { at = dangerS + goalS, act = Cutscene.ActEmote, actor = "hero", prop = _spec.ActionIcon, seconds = heroS },
            };
            return new CutsceneDef { id = _spec.Key, seconds = total, lines = lines, shots = shots.ToArray(), actions = acts.ToArray() };
        }

        private void Update()
        {
            switch (_step)
            {
                case Step.Waiting:
                    if (_dir == null || _game.Player?.Body == null) { Done(); return; }
                    // Espera a vez: troca de tela, outra cena, ou quem segura a pausa do mundo (o filme de abertura da
                    // primeira fase não é do diretor, mas segura a pausa). Tocar por cima dele marcaria como vista sem ver.
                    if ((_game.Transition != null && _game.Transition.Running) || _dir.Busy || _game.Pause.Active)
                    {
                        _blocked += Time.deltaTime;
                        _free = 0f;
                        if (_blocked > BlockedMaxS) Done();
                        return;
                    }
                    _free += Time.deltaTime;
                    if (_free < SettleS) return;
                    _waited += Time.deltaTime;
                    if (_waited > WaitMaxS) { Done(); return; }
                    var actors = new Dictionary<string, Transform> { { "danger", _spec.DangerActor != null ? _spec.DangerActor : _danger }, { "goal", _goal } };
                    if (_ghost != null) actors["ghost"] = _ghost;
                    if (_dir.PlayCustom(_def, actors, OnBegan)) _step = Step.Playing;
                    break;
                case Step.Playing:
                    if (!_dir.CustomPlaying) { Done(); return; }
                    if (!_began || !_dir.Playing) return;
                    if (!_dir.Returning)
                    {
                        var t = _dir.Elapsed;
                        MoveGhost(t);
                        try { _spec.Pose?.Invoke(t, this); }
                        catch (Exception e) { Debug.LogWarning("MechanicIntro: " + e.Message); _spec.Pose = null; }
                    }
                    if (_skip != null) _skip.Show(!_dir.Returning && _dir.Elapsed >= CutsceneDirector.SkipAfterSeconds);
                    break;
            }
        }

        // A cena abriu (a tela está coberta): o fantasma aparece no começo do caminho e o botão de pular fica pronto.
        private void OnBegan()
        {
            _began = true;
            if (_marks != null) _marks.gameObject.SetActive(true);
            if (_ghost != null) _ghost.position = _path[0];   // aparece só quando a ação começa: antes dele, o perigo e o objetivo ficam livres para a câmera
            try { _skip = new CutsceneSkipButton(transform, () => _dir?.Skip()); }
            catch (Exception e) { Debug.LogWarning("MechanicIntro: sem botão de pular: " + e.Message); }
        }

        private void MoveGhost(float t)
        {
            if (_ghost == null) return;
            if (!_ghost.gameObject.activeSelf && t >= ActionAtS - GhostPopLeadS) _ghost.gameObject.SetActive(true);
            var path = _path;
            var u = Mathf.Clamp01((t - ActionAtS) / Mathf.Max(0.5f, ActionS * GhostRunShare));
            var total = 0f;
            for (var i = 1; i < path.Count; i++) total += Vector3.Distance(path[i - 1], path[i]);
            var want = total * u;
            var at = path[0];
            var dir = path[1] - path[0];
            for (var i = 1; i < path.Count; i++)
            {
                var seg = Vector3.Distance(path[i - 1], path[i]);
                if (want <= seg || i == path.Count - 1)
                {
                    at = Vector3.Lerp(path[i - 1], path[i], seg > 0.01f ? Mathf.Clamp01(want / seg) : 1f);
                    dir = path[i] - path[i - 1];
                    break;
                }
                want -= seg;
            }
            dir.y = 0f;
            var running = u > 0f && u < 1f;
            _ghost.position = at + Vector3.up * (running ? Mathf.Abs(Mathf.Sin(t * 14f)) * GhostHopM : 0f);
            if (dir.sqrMagnitude > 0.001f) _ghost.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        /// <summary>Onde o fantasma está agora (para quem acende as argolas por onde ele passa).</summary>
        public Vector3? GhostPosition => _ghost != null && _ghost.gameObject.activeSelf && _dir != null && _dir.Elapsed >= ActionAtS ? _ghost.position : (Vector3?)null;

        private void Done()
        {
            if (_step == Step.Over) return;
            _step = Step.Over;
            // Vista no perfil só se a cena tocou e acabou (ou foi pulada); desistir antes de começar não conta.
            if (_began && !_aborted) _dir?.MarkSeen?.Invoke(_spec.Key);
            // A criança sempre fica livre no fim (o diretor devolve o "congelado" de antes, que podia ser de outra coisa).
            if (_game?.Player != null && (_dir == null || !_dir.Busy)) _game.Player.Frozen = false;
            _skip?.Destroy();
            _skip = null;
            var done = _onDone;
            _onDone = null;
            try { done?.Invoke(); }
            catch (Exception e) { Debug.LogWarning("MechanicIntro: " + e.Message); }
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            // A fase saiu do ar (ou o desafio foi desfeito) no meio da cena: nada fica congelado nem marcado.
            if (_step == Step.Playing && _dir != null && _dir.CustomPlaying && _dir.Current == _def)
            {
                _aborted = true;
                _dir.Abort();
            }
            if (_step != Step.Over)
            {
                _step = Step.Over;
                _skip?.Destroy();
                if (_game?.Player != null && (_dir == null || !_dir.Busy)) _game.Player.Frozen = false;
            }
        }
    }
}
