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
        private const float MaxSeconds = 8f;
        private const float WaitMaxS = 20f;             // livre, mas o diretor não aceita a cena: depois disso desiste
        private const float BlockedMaxS = 120f;         // esperando a troca de tela, outra cena ou o filme de abertura
        private const float SettleS = 0.4f;             // o mundo livre por este tanto antes de começar (o filme pode entrar logo depois da fase)
        private const float DangerShare = 0.45f;        // parte da cena no perigo
        private const float GoalShare = 0.35f;          // parte da cena no objetivo (o resto é a volta à criança)
        private const float OrbitDistM = 8f;
        private const float OrbitLiftM = 3.5f;
        private const float GhostStartS = 0.7f;
        private const float GhostShare = 0.7f;          // o fantasma corre durante esta parte da cena
        private const float GhostHopM = 0.12f;
        private static readonly Color GhostColor = new Color(0.55f, 0.9f, 1f);

        private enum Step { Waiting, Playing, Over }

        private GameContext _game;
        private CutsceneDirector _dir;
        private MechanicIntroSpec _spec;
        private Action _onDone;
        private CutsceneDef _def;
        private Transform _danger, _goal, _ghost;
        private CutsceneSkipButton _skip;
        private Step _step;
        private float _waited, _blocked, _free;
        private bool _began, _aborted;

        /// <summary>A cena ainda vai tocar ou está tocando.</summary>
        public bool Active => _step != Step.Over;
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
            if (_spec.Ghost != null && _spec.Ghost.Count > 1) _ghost = BuildGhost(transform);
            _def = Build();
            _step = Step.Waiting;
        }

        // Robozinho azul clarinho (o "fantasma" que mostra o caminho): corpo, cabeça e antena.
        private static Transform BuildGhost(Transform parent)
        {
            var ghost = new GameObject("IntroGhost").transform;
            ghost.SetParent(parent, false);
            Art.Part(PrimitiveType.Capsule, ghost, new Vector3(0f, 0.55f, 0f), new Vector3(0.55f, 0.45f, 0.45f), GhostColor);
            Art.Part(PrimitiveType.Sphere, ghost, new Vector3(0f, 1.15f, 0f), Vector3.one * 0.5f, GhostColor);
            Art.Part(PrimitiveType.Sphere, ghost, new Vector3(-0.1f, 1.2f, 0.22f), Vector3.one * 0.1f, Color.white);
            Art.Part(PrimitiveType.Sphere, ghost, new Vector3(0.1f, 1.2f, 0.22f), Vector3.one * 0.1f, Color.white);
            Art.Part(PrimitiveType.Cylinder, ghost, new Vector3(0f, 1.5f, 0f), new Vector3(0.05f, 0.15f, 0.05f), Color.white);
            ghost.gameObject.SetActive(false);
            return ghost;
        }

        private CutsceneDef Build()
        {
            var total = Mathf.Clamp(_spec.Seconds, MinSeconds, MaxSeconds);
            var dangerS = total * DangerShare;
            var goalS = total * GoalShare;
            var heroS = total - dangerS - goalS;
            var dangerTarget = _ghost != null ? "prop:ghost" : "prop:danger";
            var shots = new[]
            {
                new CutsceneShot { type = Cutscene.ShotOrbit, target = dangerTarget, seconds = dangerS, dist = OrbitDistM, lift = OrbitLiftM },
                new CutsceneShot { type = Cutscene.ShotLook, target = "prop:goal", seconds = goalS },
                new CutsceneShot { type = Cutscene.ShotHero, target = "hero", seconds = heroS },
            };
            var acts = new List<CutsceneAction>
            {
                new CutsceneAction { at = 0.1f, act = Cutscene.ActMove, actor = "bipe", target = "prop:danger", offset = new Vector3(1.6f, 1.8f, -1.2f), seconds = 1f },
                new CutsceneAction { at = 0.7f, act = Cutscene.ActEmote, actor = "bipe", prop = _spec.ActionIcon, seconds = dangerS },
                new CutsceneAction { at = dangerS - 0.2f, act = Cutscene.ActGlow, actor = "prop:goal", seconds = goalS, color = "#7CFF9A" },
                new CutsceneAction { at = dangerS + 0.2f, act = Cutscene.ActEmote, actor = "prop:goal", prop = _spec.GoalIcon, seconds = goalS },
                new CutsceneAction { at = dangerS + goalS, act = Cutscene.ActEmote, actor = "hero", prop = _spec.ActionIcon, seconds = heroS },
            };
            return new CutsceneDef { id = _spec.Key, seconds = total, shots = shots, actions = acts.ToArray() };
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
            if (_ghost != null) { _ghost.gameObject.SetActive(true); _ghost.position = _spec.Ghost[0]; }
            try { _skip = new CutsceneSkipButton(transform, () => _dir?.Skip()); }
            catch (Exception e) { Debug.LogWarning("MechanicIntro: sem botão de pular: " + e.Message); }
        }

        private void MoveGhost(float t)
        {
            if (_ghost == null) return;
            var path = _spec.Ghost;
            var span = Mathf.Max(0.5f, _def.seconds * GhostShare - GhostStartS);
            var u = Mathf.Clamp01((t - GhostStartS) / span);
            var total = 0f;
            for (var i = 1; i < path.Count; i++) total += Vector3.Distance(path[i - 1], path[i]);
            var want = total * u;
            var at = path[0];
            var dir = path.Count > 1 ? path[1] - path[0] : Vector3.forward;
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
            _ghost.position = at + Vector3.up * (Mathf.Abs(Mathf.Sin(t * 14f)) * GhostHopM);
            if (dir.sqrMagnitude > 0.001f) _ghost.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        /// <summary>Onde o fantasma está agora (para quem acende as argolas por onde ele passa).</summary>
        public Vector3? GhostPosition => _ghost != null && _ghost.gameObject.activeSelf ? _ghost.position : (Vector3?)null;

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
