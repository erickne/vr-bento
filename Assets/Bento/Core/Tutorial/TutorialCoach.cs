using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>
    /// Ensina os comandos mostrando, sem texto: uma mão desliza ou um anel pulsa sobre o botão do passo.
    /// Cada passo termina quando a criança faz a coisa. Nunca trava o jogo: a dica some e volta sozinha.
    /// </summary>
    public sealed class TutorialCoach : MonoBehaviour
    {
        // --- Ajustes (metros, graus, segundos, pixels) ---
        private const float WalkMeters = 3f;              // andar até passar do passo 1
        private const float LookDegrees = 40f;            // girar a câmera até passar do passo 3
        private const float TeleportMeters = 2f;          // salto maior que isso num quadro é respawn, não andar
        private const float HandSlideSeconds = 1.4f;      // um vai-e-vem da mão
        private const float RingPulseSeconds = 0.9f;      // um pulso do anel
        private const float RingPulseGrow = 0.25f;        // quanto o anel cresce no pulso
        private const float RingOfButton = 1.35f;         // anel = botão * isto
        private const float HandOfHeight = 0.16f;         // diâmetro da mão, fração da altura
        private const float IconOfHeight = 0.18f;         // diâmetro do ícone sem toque, fração da altura
        private const float IconBottomOfHeight = 0.08f;   // folga do ícone até a borda de baixo
        private const int CanvasOrder = 200;              // por cima do HUD (e dos controles, que usam 100)

        // Os mesmos números de TouchInput.Layout (ele não expõe os retângulos dos botões).
        private const float ButtonMinCm = 2f;
        private const float ButtonOfHeight = 0.14f;
        private const float MarginOfHeight = 0.04f;
        private const float DefaultDpi = 160f;

        private static readonly Color Light = new Color(1f, 1f, 1f, 0.55f);
        private static readonly Color Finger = new Color(0.25f, 0.2f, 0.35f, 0.85f);
        private static readonly Color Gold = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color Glass = new Color(0.06f, 0.05f, 0.12f, 0.62f);

        /// <summary>Começo do nome do sinal publicado a cada passo ("tutorial_walk", "tutorial_jump"...).</summary>
        public const string SignalPrefix = "tutorial_";
        private static readonly string[] StepSignals = { "walk", "jump", "look", "run", "bubble" };

        /// <summary>Segundos sem a criança acertar até a dica sumir.</summary>
        public float HideAfterSeconds { get; set; } = 12f;
        /// <summary>Segundos com a dica escondida até ela voltar.</summary>
        public float ReturnAfterSeconds { get; set; } = 6f;

        /// <summary>Verdadeiro entre Begin e o fim (ou Skip).</summary>
        public bool Running { get; private set; }
        /// <summary>Índice do passo atual (0 a 4). Vale 5 quando terminou.</summary>
        public int StepIndex { get; private set; }
        public bool Finished { get; private set; }
        /// <summary>Verdadeiro enquanto a dica do passo está na tela.</summary>
        public bool HintVisible { get; private set; }
        /// <summary>Verdadeiro quando a dica é mão/anel (toque); falso quando é só o ícone.</summary>
        public bool TouchHints { get; private set; }
        /// <summary>Verdadeiro enquanto o canvas das dicas desenha (falso no óculos).</summary>
        public bool CanvasShown => _canvas != null && _canvas.enabled && _canvas.gameObject.activeInHierarchy;
        /// <summary>Publicado uma única vez, quando o último passo termina ou Skip é chamado.</summary>
        public event Action Completed;

        private GameContext _game;
        private Canvas _canvas;
        private RectTransform _hand, _ring, _iconPanel;
        private Image _iconImage;
        private readonly List<IDisposable> _subs = new List<IDisposable>();

        private bool _jumped, _acted;
        private bool _prevJump, _prevUse;
        private float _walked;
        private float _turned;
        private bool _hasPos, _hasYaw;
        private Vector3 _lastPos;
        private float _lastYaw;
        private float _hintClock;
        private float _animClock;

        /// <summary>Cria o tutorial num canvas próprio, filho de parent. Fica parado até Begin().</summary>
        public static TutorialCoach Create(GameContext game, Transform parent)
        {
            var go = new GameObject("TutorialCoach");
            if (parent != null) go.transform.SetParent(parent, false);
            var coach = go.AddComponent<TutorialCoach>();
            coach._game = game;
            coach.Build();
            return coach;
        }

        /// <summary>Começa pelo passo 0. Chamar de novo não reinicia.</summary>
        public void Begin()
        {
            if (Running || Finished) return;
            Running = true;
            StepIndex = 0;
            EnterStep();
            _canvas.gameObject.SetActive(true);
        }

        /// <summary>Termina o tutorial na hora (a criança já sabe, ou o app quer pular).</summary>
        public void Skip() => Finish();

        private void OnDestroy()
        {
            foreach (var s in _subs) s.Dispose();
            _subs.Clear();
        }

        // ---------------------------------------------------------------- passos

        private void Update()
        {
            if (!Running) return;
            // No óculos a dica de tela (overlay) não aparece direito e ficaria presa no meio da visão: esconde.
            // Em primeira pessoa na tela ela aparece, como na terceira.
            _canvas.enabled = _game.Camera == null || !_game.Camera.Goggles;
            var frame = _game.Input != null ? _game.Input.Frame : default;
            var jumpEdge = frame.JumpPressed && !_prevJump;
            var useEdge = (frame.UsePressed || frame.InteractPressed) && !_prevUse;
            _prevJump = frame.JumpPressed;
            _prevUse = frame.UsePressed || frame.InteractPressed;

            Track(frame, jumpEdge, useEdge);
            if (!Running) return;
            TickHint();
            Render();
        }

        private void Track(InputFrame frame, bool jumpEdge, bool useEdge)
        {
            switch ((TutorialStep)StepIndex)
            {
                case TutorialStep.Walk:
                    TrackWalk();
                    if (_walked >= WalkMeters) Advance();
                    break;
                case TutorialStep.Jump:
                    if (_jumped || jumpEdge) Advance();
                    break;
                case TutorialStep.Look:
                    TrackLook(frame);
                    if (_turned >= LookDegrees) Advance();
                    break;
                case TutorialStep.Action:
                    if (_acted) Advance();
                    break;
                case TutorialStep.Bubble:
                    if (useEdge) Advance();
                    break;
            }
        }

        private void TrackWalk()
        {
            var body = _game.Player?.Body;
            if (body == null) return;
            var pos = body.position;
            if (_hasPos)
            {
                var step = new Vector3(pos.x - _lastPos.x, 0f, pos.z - _lastPos.z).magnitude;
                if (step < TeleportMeters) _walked += step;
            }
            _lastPos = pos;
            _hasPos = true;
        }

        private void TrackLook(InputFrame frame)
        {
            var cam = _game.Camera?.Camera;
            if (cam == null) { _turned += Mathf.Abs(frame.Look.x) * Time.deltaTime; return; }
            var yaw = cam.transform.eulerAngles.y;
            if (_hasYaw) _turned += Mathf.Abs(Mathf.DeltaAngle(_lastYaw, yaw));
            _lastYaw = yaw;
            _hasYaw = true;
        }

        private void Advance()
        {
            StepIndex++;
            if (StepIndex >= TutorialStepInfo.Count) { Finish(); return; }
            EnterStep();
        }

        private void EnterStep()
        {
            _jumped = _acted = false;
            _walked = _turned = 0f;
            _hasPos = _hasYaw = false;
            _hintClock = 0f;
            HintVisible = true;
            // O Bipe diz o controle do passo por voz (quem ouve é a voz dele, no App): um sinal por passo, na ordem.
            _game.Events?.Publish(new Signal { Name = SignalPrefix + StepSignals[Mathf.Clamp(StepIndex, 0, StepSignals.Length - 1)] });
        }

        private void Finish()
        {
            if (Finished) return;
            Finished = true;
            Running = false;
            HintVisible = false;
            StepIndex = TutorialStepInfo.Count;
            if (_canvas != null) _canvas.gameObject.SetActive(false);
            Completed?.Invoke();
        }

        // ---------------------------------------------------------------- dica

        // A dica some depois de HideAfterSeconds e volta ReturnAfterSeconds depois, para sempre.
        private void TickHint()
        {
            _hintClock += Time.deltaTime;
            _animClock += Time.deltaTime;
            if (HintVisible && _hintClock >= HideAfterSeconds) { HintVisible = false; _hintClock = 0f; }
            else if (!HintVisible && _hintClock >= ReturnAfterSeconds) { HintVisible = true; _hintClock = 0f; }
        }

        private void Render()
        {
            var step = (TutorialStep)StepIndex;
            TouchHints = _game.Input != null && _game.Input.Device == InputDeviceKind.Touch;
            bool slide = step == TutorialStep.Walk || step == TutorialStep.Look;
            _hand.gameObject.SetActive(HintVisible && TouchHints && slide);
            _ring.gameObject.SetActive(HintVisible && TouchHints && !slide);
            _iconPanel.gameObject.SetActive(HintVisible && !TouchHints);
            if (!HintVisible) return;

            float w = Screen.width, h = Screen.height;
            if (!TouchHints)
            {
                _iconImage.sprite = Icons.Get(TutorialStepInfo.Icon(step));
                float s = h * IconOfHeight;
                _iconPanel.sizeDelta = Vector2.one * s;
                _iconPanel.anchoredPosition = new Vector2(w * 0.5f, h * IconBottomOfHeight + s * 0.5f);
                return;
            }
            if (slide) PlaceHand(step == TutorialStep.Walk, w, h);
            else PlaceRing(step, w, h);
        }

        private void PlaceHand(bool leftSide, float w, float h)
        {
            // Esquerda: onde nasce o direcional. Direita: onde se arrasta para olhar (longe dos botões).
            float t = Mathf.Repeat(_animClock, HandSlideSeconds) / HandSlideSeconds;
            float ease = Mathf.SmoothStep(0f, 1f, t);
            float x0 = leftSide ? w * 0.12f : w * 0.55f;
            float x1 = leftSide ? w * 0.30f : w * 0.75f;
            float y = leftSide ? h * 0.35f : h * 0.6f;
            _hand.sizeDelta = Vector2.one * h * HandOfHeight;
            _hand.anchoredPosition = new Vector2(Mathf.Lerp(x0, x1, ease), y);
            var alpha = Mathf.Sin(t * Mathf.PI);
            foreach (var g in _hand.GetComponentsInChildren<Image>(true))
            {
                var c = g.color; c.a = (g.transform == _hand ? Light.a : Finger.a) * alpha; g.color = c;
            }
        }

        private void PlaceRing(TutorialStep step, float w, float h)
        {
            float d = Mathf.Max(ButtonMinCm / 2.54f * (Screen.dpi > 0f ? Screen.dpi : DefaultDpi), ButtonOfHeight * h);
            float margin = h * MarginOfHeight;
            var jump = new Vector2(w - margin - d * 0.5f, margin + d * 0.5f);
            Vector2 center;
            switch (step)
            {
                case TutorialStep.Jump: center = jump; break;
                case TutorialStep.Action: center = jump + new Vector2(-d * 1.2f, d * 1.5f); break;
                default: center = jump + new Vector2(-d * 1.2f, d * 0.45f); break; // Usar
            }
            float pulse = 1f + RingPulseGrow * Mathf.Abs(Mathf.Sin(_animClock * Mathf.PI / RingPulseSeconds));
            _ring.anchoredPosition = center;
            _ring.sizeDelta = Vector2.one * d * RingOfButton * pulse;
        }

        // ---------------------------------------------------------------- montagem

        private void Build()
        {
            var canvasGo = new GameObject("TutorialCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = CanvasOrder;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; // 1 pixel de tela = 1 unidade, como os controles
            scaler.scaleFactor = 1f;
            var root = canvasGo.transform;

            var hand = UiKit.Picture("Hand", root, TouchSprites.Circle, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 100f);
            hand.color = Light;
            _hand = hand.rectTransform;
            var tip = UiKit.Picture("Finger", _hand, TouchSprites.Circle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            tip.color = Finger;
            tip.rectTransform.anchorMin = new Vector2(0.3f, 0.3f);
            tip.rectTransform.anchorMax = new Vector2(0.7f, 0.7f);
            tip.rectTransform.offsetMin = tip.rectTransform.offsetMax = Vector2.zero;

            var ring = UiKit.Picture("Ring", root, Icons.Get("ring"), Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 100f);
            ring.color = Gold;
            _ring = ring.rectTransform;

            var panel = UiKit.Picture("Icon", root, TouchSprites.Circle, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 100f);
            panel.color = Glass;
            _iconPanel = panel.rectTransform;
            _iconImage = UiKit.Picture("Glyph", _iconPanel, Icons.Get("circle"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _iconImage.rectTransform.anchorMin = new Vector2(0.15f, 0.15f);
            _iconImage.rectTransform.anchorMax = new Vector2(0.85f, 0.85f);
            _iconImage.rectTransform.offsetMin = _iconImage.rectTransform.offsetMax = Vector2.zero;

            _hand.gameObject.SetActive(false);
            _ring.gameObject.SetActive(false);
            _iconPanel.gameObject.SetActive(false);
            canvasGo.SetActive(false);

            _subs.Add(_game.Events.Subscribe<PlayerJumped>(_ => { if (Running && StepIndex == (int)TutorialStep.Jump) _jumped = true; }));
            _subs.Add(_game.Events.Subscribe<ActionMove>(_ => { if (Running && StepIndex == (int)TutorialStep.Action) _acted = true; }));
        }
    }
}
