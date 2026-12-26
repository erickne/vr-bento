using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Dono único das trocas de tela (cartão 122): fecha a tela velha, roda o trabalho pesado com ela coberta, espera o
    /// primeiro quadro da nova e abre. Só tempo real (nunca Time.timeScale). Toque durante a troca é jogado fora, não
    /// entra em fila. O relógio da tela nova (IntroClock) só anda depois de abrir. Se o trabalho trava, um vigia abre.
    /// </summary>
    public sealed class ScreenTransition : MonoBehaviour
    {
        /// <summary>Em que ponto a troca está.</summary>
        public enum PhaseKind { Idle, Closing, Covered, Opening }

        /// <summary>Quanto a tela fica coberta, no máximo, depois que o trabalho acabou (vigia).</summary>
        public const float WatchdogSeconds = 3f;
        /// <summary>Quadros que a tela nova desenha coberta antes de abrir (o primeiro é o mais lento: shaders, malhas).</summary>
        public const int CoveredFrames = 2;
        /// <summary>Volume das duas notinhas da troca (bem baixo; antes era um "uuush" de ruído, que a criança ouvia como chiado).</summary>
        public const float ChimeVolume = 0.2f;

        private GameContext _game;
        private TransitionView _view;
        private TransitionQuad _quad;
        private Action _onCovered, _onDone;
        private Func<bool> _ready;
        private Func<Vector2> _focusAfter;
        private Vector2 _focus = new Vector2(0.5f, 0.5f);
        private TransitionPlan _plan;
        private bool _goggles, _clockHeld, _worldHeld, _dying;
        private float _phaseTime, _coveredTime;
        private int _coveredFrames;
        private readonly System.Collections.Generic.List<Action> _afterOpen = new System.Collections.Generic.List<Action>();

        /// <summary>Ligada, as trocas animam; desligada (testes sem foto), o trabalho roda na hora e nada aparece.</summary>
        public bool Enabled { get; set; }
        /// <summary>Quem chama passa o tempo à mão (Step): o Update não anda sozinho. Para fotos e testes.</summary>
        public bool Manual { get; set; }
        /// <summary>Usa a placa do óculos mesmo fora do modo óculos (fotos e testes do véu estéreo).</summary>
        public bool ForceGoggles { get; set; }
        /// <summary>Em que ponto a troca está.</summary>
        public PhaseKind Phase { get; private set; }
        /// <summary>O jeito da troca em andamento.</summary>
        public TransitionKind Kind { get; private set; }
        /// <summary>Há troca em andamento: toque e comando de jogo são jogados fora.</summary>
        public bool Running => Phase != PhaseKind.Idle;
        /// <summary>O mesmo que Running (lido pela criança em jogo: ela não anda durante a troca).</summary>
        public bool Blocking => Phase != PhaseKind.Idle;
        /// <summary>O trabalho da tela nova já rodou e ela ainda não terminou de abrir: relógios dela esperam.</summary>
        public bool HoldingClocks => _clockHeld;
        /// <summary>Quanto a tela está coberta agora, 0 a 1.</summary>
        public float Cover { get; private set; }
        /// <summary>Progresso da fase atual, 0 a 1.</summary>
        public float Progress { get; private set; }
        /// <summary>Quantas vezes o trabalho "coberto" rodou (para testes).</summary>
        public int CoveredRuns { get; private set; }
        /// <summary>Quantas trocas já acabaram (para testes).</summary>
        public int Finished { get; private set; }
        /// <summary>A troca usa a placa do óculos (só fade).</summary>
        public bool UsesQuad => _goggles;
        /// <summary>A tela-por-cima aparece agora.</summary>
        public bool ViewVisible => _view != null && _view.Visible;
        /// <summary>Centro do círculo agora (0..1 da tela).</summary>
        public Vector2 Focus => _focus;

        /// <summary>Cria o dono das trocas, desligado, debaixo de parent.</summary>
        public static ScreenTransition Create(GameContext game, Transform parent)
        {
            var go = new GameObject("ScreenTransition");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<ScreenTransition>();
            t._game = game;
            t._view = new TransitionView(parent);
            t._quad = new TransitionQuad();
            if (game != null) game.Transition = t;
            return t;
        }

        /// <summary>
        /// Pede uma troca. onCovered roda uma vez só, com a tela coberta (aqui vai o trabalho pesado); onDone, depois de abrir.
        /// focus é o centro do círculo (0..1 da tela) e focusAfter o centro na hora de abrir. Devolve falso, sem fazer nada,
        /// se outra troca está andando (o pedido é jogado fora). Desligada, roda tudo na hora e devolve verdadeiro.
        /// </summary>
        public bool Run(TransitionKind kind, Action onCovered, Action onDone = null, Vector2? focus = null,
            Func<Vector2> focusAfter = null, Func<bool> ready = null)
        {
            if (!Enabled)
            {
                onCovered?.Invoke();
                onDone?.Invoke();
                return true;
            }
            if (Phase != PhaseKind.Idle) return false;
            Kind = kind;
            _plan = TransitionPlan.For(kind);
            _onCovered = onCovered; _onDone = onDone; _ready = ready; _focusAfter = focusAfter;
            _focus = focus ?? new Vector2(0.5f, 0.5f);
            _goggles = ForceGoggles || (_game?.Camera != null && _game.Camera.Goggles);
            if (_goggles) _quad.Begin(_game?.Camera?.Camera != null ? _game.Camera.Camera.transform : null);
            else _view.Begin();
            Phase = PhaseKind.Closing;
            _phaseTime = 0f; Progress = 0f; Cover = 0f;
            _coveredFrames = 0; _coveredTime = 0f;
            _game?.Audio?.Play(Cue.TransitionClose, null, ChimeVolume);
            Redraw();
            return true;
        }

        /// <summary>Roda a ação quando nenhuma troca está andando (ou logo depois que a atual abrir).</summary>
        public void WhenIdle(Action action)
        {
            if (action == null) return;
            if (Phase == PhaseKind.Idle) action(); else _afterOpen.Add(action);
        }

        /// <summary>Acaba a troca agora, sem animar: o trabalho coberto roda (se ainda não rodou) e a tela volta limpa.</summary>
        public void Settle()
        {
            if (Phase == PhaseKind.Idle) return;
            if (Phase == PhaseKind.Closing) RunCovered();
            Finish();
        }

        /// <summary>Um quadro. dt é o tempo real do quadro: a animação nunca anda mais que TransitionPlan.MaxStepSeconds, o vigia anda inteiro.</summary>
        public void Step(float dt)
        {
            if (Phase == PhaseKind.Idle) return;
            var anim = Mathf.Min(Mathf.Max(0f, dt), TransitionPlan.MaxStepSeconds);
            switch (Phase)
            {
                case PhaseKind.Closing:
                    _phaseTime += anim;
                    Progress = _plan.Out > 0f ? Mathf.Clamp01(_phaseTime / _plan.Out) : 1f;
                    Cover = TransitionPlan.Ease(Progress);
                    if (Progress >= 1f)
                    {
                        Cover = 1f;
                        RunCovered();
                    }
                    break;
                case PhaseKind.Covered:
                    _coveredFrames++;
                    _coveredTime += Mathf.Max(0f, dt);
                    var ready = _coveredFrames >= CoveredFrames && (_ready == null || SafeReady());
                    // Vigia: o trabalho já acabou e a tela segue coberta além do limite: abre assim mesmo.
                    if (ready || _coveredTime >= WatchdogSeconds) StartOpening();
                    break;
                case PhaseKind.Opening:
                    _phaseTime += anim;
                    Progress = _plan.In > 0f ? Mathf.Clamp01(_phaseTime / _plan.In) : 1f;
                    Cover = 1f - TransitionPlan.Ease(Progress);
                    if (Progress >= 1f)
                    {
                        Cover = 0f;
                        Finish();
                        return;
                    }
                    break;
            }
            Redraw();
        }

        private void Update()
        {
            if (!Manual) Step(Time.unscaledDeltaTime);
        }

        private bool SafeReady()
        {
            try { return _ready(); }
            catch (Exception e) { Debug.LogException(e); return true; }
        }

        // O fechar acabou: a tela está coberta, o trabalho da tela nova roda aqui, uma vez só.
        private void RunCovered()
        {
            Phase = PhaseKind.Covered;
            Progress = 1f; Cover = 1f;
            _coveredFrames = 0; _coveredTime = 0f;
            // Os relógios da tela nova (entrada do título, cena, fala, missão) só andam depois de abrir.
            if (!_clockHeld) { IntroClock.Hold(true); _clockHeld = true; }
            var work = _onCovered;
            _onCovered = null;
            CoveredRuns++;
            try { work?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }   // trabalho que falha nunca deixa a tela coberta
            if (_plan.FreezeWorld && !_worldHeld && _game != null)
            {
                _game.Pause.Hold(this);
                _worldHeld = true;
            }
            Redraw();
        }

        private void StartOpening()
        {
            if (_focusAfter != null)
            {
                try { _focus = _focusAfter(); }
                catch (Exception e) { Debug.LogException(e); }
                _focusAfter = null;
            }
            Phase = PhaseKind.Opening;
            _phaseTime = 0f; Progress = 0f; Cover = 1f;
            if (Enabled) _game?.Audio?.Play(Cue.TransitionOpen, null, ChimeVolume);
        }

        private void Finish()
        {
            var done = _onDone;
            _onDone = null; _onCovered = null; _ready = null; _focusAfter = null;
            ReleaseHolds();
            Phase = PhaseKind.Idle;
            Progress = 0f; Cover = 0f;
            _view?.Hide();
            _quad?.End();
            Finished++;
            try { done?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
            var later = _afterOpen.ToArray();
            _afterOpen.Clear();
            foreach (var action in later)
            {
                try { action(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        private void ReleaseHolds()
        {
            if (_clockHeld) { IntroClock.Hold(false); _clockHeld = false; }
            if (_worldHeld) { _game?.Pause.Release(this); _worldHeld = false; }
        }

        private void Redraw()
        {
            if (_goggles)
            {
                if (!_quad.Alive && _game?.Camera?.Camera != null) _quad.Begin(_game.Camera.Camera.transform);
                _quad.Draw(_plan.Color, Cover);
            }
            else _view.Draw(Kind, Cover, Phase == PhaseKind.Opening, _focus);
        }

        private void OnDestroy()
        {
            _dying = true;
            // Saída do jogo no meio da troca: nenhum trabalho novo; só solta o que segurou.
            ReleaseHolds();
            _quad?.End();
            _view?.Destroy();
            if (_game != null && _game.Transition == this) _game.Transition = null;
        }

        /// <summary>Verdadeiro durante a destruição (para quem guarda callbacks).</summary>
        public bool Dying => _dying;
    }
}
