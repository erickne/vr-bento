using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Bento.Core
{
    /// <summary>
    /// Controles de toque: direcional flutuante à esquerda, botões grandes à direita, olhar arrastando.
    /// Sem texto; tudo é círculo e ícone desenhado por código.
    /// </summary>
    public sealed class TouchInput : MonoBehaviour, IInputSource
    {
        // --- Ajustes (pixels, segundos, graus) ---
        private const float StickRadiusOfHeight = 0.12f;   // raio do direcional, fração da altura
        private const float ButtonMinCm = 2f;              // diâmetro mínimo dos botões
        private const float ButtonOfHeight = 0.14f;        // diâmetro dos botões, fração da altura
        private const float MarginOfHeight = 0.04f;        // margem das bordas, fração da altura
        private const float PauseScale = 0.5f;             // botão de pausa é metade dos outros
        private const float LookDegPerPixel = 0.2f;
        private const float TapMaxSeconds = 0.25f;
        private const float TapMaxPixels = 20f;
        private const float EdgeRejectOfWidth = 0.015f;    // palma apoiada nas bordas
        private const float AimMaxMeters = 60f;
        private const float DefaultDpi = 160f;
        private const int CanvasOrder = 100;
        private const float RechargeDim = 0.35f;           // transparência do ícone de disparo enquanto recarrega
        // Cores do Estilo: o desenho do botão é um disco branco brilhante, e Image.color o tinge.
        private const float ButtonAlpha = 0.9f;
        private const float RingScale = 1.18f;              // o anel de recarga fica um pouco maior que o botão
        private static readonly Color RechargeColor = Estilo.WithAlpha(Estilo.Accent, 0.95f);
        private static readonly Color RunOnColor = Estilo.WithAlpha(Estilo.Good, ButtonAlpha);
        private static readonly Color RunTiredColor = Estilo.WithAlpha(Estilo.Bad, 0.6f);

        // Dancinha no toque: segurar o dedo parado em cima do robô (cada vez, a próxima dança). Cartão 65.
        private const float DanceHoldSeconds = 0.45f;
        private const float RobotTouchRadiusM = 0.7f;      // raio em volta do peito do robô que conta como "no robô"
        private const float RobotTouchMinPixels = 40f;
        // Dica sem texto: correndo pela primeira vez, Pular e Correr piscam juntos (corrida + pulo = mergulho).
        private const float ComboHintSeconds = 10f;        // tempo total de dica, somado
        private const float ComboHintHz = 1.5f;
        private const float ComboHintMinSpeed = 2f;        // m/s: só mostra correndo de verdade
        private static readonly Color ComboHintColor = new Color(1f, 0.85f, 0.2f, 0.75f);
        // Cartão 106: item novo no cinto pisca o botão de usar até o primeiro uso (dica sem texto).
        private const float NewItemHintSeconds = 12f;
        private const float NewItemHintHz = 2f;
        // A mochila a jato gasta combustível em vez de recarregar: o anel vira marcador do tanque, sempre à vista
        // com ela na mão, e o ícone só apaga com o tanque vazio. (Nome do item, como o SynthAudio já faz.)
        private const string FuelTool = "jetpack";
        private const float FuelEmpty = 0.03f;
        private const float FuelLow = 0.3f;
        private static readonly Color FuelFullColor = Estilo.WithAlpha(Estilo.Good, 0.95f);
        private static readonly Color FuelLowColor = Estilo.WithAlpha(Estilo.Bad, 0.95f);

        private enum Role { Ignored, Stick, Look, Jump, Use, Interact, Action, Pause, Run, Robot }

        private sealed class Finger
        {
            public Role Role;
            public Vector2 Start;
            public Vector2 Last;
            public float StartTime;
            public float Travel;
            public bool Danced;
        }

        private GameContext _game;
        private Canvas _canvas;
        private bool _interactVisible;
        private bool _wantVisible = true;
        private readonly Dictionary<int, Finger> _fingers = new Dictionary<int, Finger>();
        private readonly List<int> _seen = new List<int>();

        private RectTransform _stickBase, _stickPin;
        private Button_ _jump, _use, _interact, _action, _pause, _run;
        private Image _rechargeRing;
        private float _rechargeLeft;
        private System.IDisposable _rechargeSub;
        private Vector2Int _layoutSize;
        private int _lastDance;
        private float _hintLeft = ComboHintSeconds;
        private System.IDisposable _hintSub;

        /// <summary>Pular e Correr estão piscando juntos como dica do mergulho.</summary>
        public bool ComboHintShowing { get; private set; }
        private float _buttonDiameter;

        public InputDeviceKind Device => InputDeviceKind.Touch;
        /// <summary>O canvas próprio dos controles (útil para testes).</summary>
        public Canvas Canvas => _canvas;
        /// <summary>O objeto do botão Interagir (útil para testes).</summary>
        public GameObject InteractButton => _interact.Root.gameObject;

        /// <summary>Mostra o botão Interagir (só quando há algo perto para interagir).</summary>
        public bool ShowInteract
        {
            get => _interactVisible;
            set { _interactVisible = value; ApplyVisible(); }
        }

        /// <summary>Cria os controles de toque num canvas próprio, filho de parent.</summary>
        public static TouchInput Create(GameContext game, Transform parent)
        {
            var go = new GameObject("TouchInput");
            if (parent != null) go.transform.SetParent(parent, false);
            var touch = go.AddComponent<TouchInput>();
            touch._game = game;
            touch.Build();
            touch._rechargeSub = game.Events.Subscribe<ToolRecharge>(e =>
            {
                if (e.Tool == FuelTool) touch._fuelLeft = Mathf.Clamp01(e.Left);
                else touch._rechargeLeft = Mathf.Clamp01(e.Left);
            });
            // Sinal de uma mecânica (ímã com bicho de casco ao alcance): o botão de usar pulsa.
            touch._pulseSub = game.Events.Subscribe<Signal>(e => { if (e.Name == "usepulse:1") touch._usePulse = true; else if (e.Name == "usepulse:0") touch._usePulse = false; });
            touch._grantSub = game.Events.Subscribe<ItemGranted>(e => { touch._newItem = e.Item; touch._newItemHintLeft = NewItemHintSeconds; });
            // O botão de disparo mostra o item na mão (a bolha fica com o anel de sempre).
            touch._beltSub = game.Events.Subscribe<BeltChanged>(e =>
            {
                var bubble = e.Active == ItemBelt.Bubbler;
                touch._use.Icon.sprite = bubble ? TouchSprites.Ring : Icons.Get(game.Items.IconOf(e.Active));
                // O anel da bolha é branco e escurece sobre o amarelo; o ícone colorido do item fica como é.
                var tint = bubble ? Estilo.Ink : Color.white;
                tint.a = touch._use.Icon.color.a;
                touch._use.Icon.color = tint;
            });
            // Depois do primeiro mergulho a dica não precisa mais aparecer.
            touch._hintSub = game.Events.Subscribe<ActionMove>(e => { if (e.Kind == "dive") touch._hintLeft = 0f; });
            return touch;
        }

        /// <summary>Cena de entrada de chefão (cartão 113): somem todos os botões e o direcional, menos a pausa.</summary>
        public bool Cinema
        {
            get => _cinema;
            set
            {
                if (_cinema == value) return;
                _cinema = value;
                ApplyVisible();
            }
        }
        private bool _cinema;

        /// <summary>Mostra ou esconde os controles de jogo (com joystick na mão). A pausa continua à vista; os toques continuam sendo lidos.</summary>
        public void SetVisible(bool visible)
        {
            _wantVisible = visible;
            ApplyVisible();
        }

        // Tempo em que um toque no pulo conta como botão segurado.
        private const float JumpTapHoldS = 0.45f;
        private float _jumpHoldUntil;

        /// <summary>
        /// Verdadeiro no óculos: sem dedos na tela, nenhum botão aparece e qualquer toque é o gatilho do visor, que pula.
        /// A primeira pessoa na tela não conta: lá os dedos estão na tela, como na terceira pessoa.
        /// </summary>
        public bool GogglesMode => _game?.Camera != null && _game.Camera.Goggles;

        /// <summary>Centro do botão de pular, em pixels da tela (útil para testes).</summary>
        public Vector2 JumpCenter { get { EnsureLayout(); return _jump.Center; } }
        /// <summary>Os botões de toque estão na tela agora.</summary>
        public bool ControlsShown => _canvas != null && _canvas.gameObject.activeSelf && _wantVisible;
        /// <summary>Borda esquerda dos botões (o de correr é o mais à esquerda), em pixels de tela.</summary>
        /// <summary>Borda de cima (pixels de tela, y para cima) dos botões de toque da direita: a barra de ferramentas sobe acima dela se não couber ao lado.</summary>
        public float ControlsTopPx { get { EnsureLayout(); return Mathf.Max(_jump.Center.y, Mathf.Max(_use.Center.y, _run.Center.y)) + _buttonDiameter * 0.55f; } }
        /// <summary>Borda da esquerda dos botões de toque (pixels de tela).</summary>
        public float ControlsLeftEdgePx { get { EnsureLayout(); return _run.Center.x - _buttonDiameter * 0.55f; } }
        /// <summary>Centro do botão de usar (disparo), em pixels de tela.</summary>
        public Vector2 UseCenter { get { EnsureLayout(); return _use.Center; } }
        /// <summary>Centro do botão de correr (interruptor), em pixels de tela.</summary>
        public Vector2 RunCenter { get { EnsureLayout(); return _run.Center; } }
        /// <summary>Quanto o anel de recarga do disparo está cheio, 0 a 1 (útil para testes). 1 = pronto.</summary>
        public float RechargeFill => _rechargeRing != null && _rechargeRing.gameObject.activeSelf ? _rechargeRing.fillAmount : 1f;
        /// <summary>Transparência do ícone de disparo: mais apagado enquanto recarrega.</summary>
        public float UseIconAlpha => _use != null ? _use.Icon.color.a : 1f;
        /// <summary>Cor do fundo do botão de correr: mostra ligado, desligado ou sem fôlego.</summary>
        public Color RunButtonColor => _run != null ? _run.Back.color : Color.clear;

        /// <summary>
        /// Falso enquanto um menu está na frente (abertura, mapa, guarda-roupa): os controles somem e os toques
        /// não viram comando, senão o pulo escondido atrás do menu dispara junto com o botão do menu.
        /// </summary>
        public bool Playing { get; set; } = true;

        private void ApplyVisible()
        {
            if (_canvas == null) return;
            var show = Playing && !GogglesMode;
            if (_canvas.gameObject.activeSelf != show) _canvas.gameObject.SetActive(show);
            // A pausa fica sempre: com o joystick não há outro jeito de a criança ver onde ela está.
            var controls = _wantVisible && !_cinema;
            _jump.Root.gameObject.SetActive(controls);
            _use.Root.gameObject.SetActive(controls);
            _action.Root.gameObject.SetActive(controls);
            _run.Root.gameObject.SetActive(controls);
            _interact.Root.gameObject.SetActive(controls && _interactVisible);
        }

        private void OnEnable() => EnhancedTouchSupport.Enable();
        private System.IDisposable _beltSub;
        private System.IDisposable _grantSub;
        private System.IDisposable _pulseSub;
        private bool _usePulse;
        /// <summary>O botão de usar está pulsando porque tem um alvo bom ao alcance (ímã).</summary>
        public bool UsePulseShowing => _usePulse;
        private float _fuelLeft;            // parte vazia do tanque da mochila (0 = cheio)
        private string _newItem;
        private float _newItemHintLeft;
        private void OnDestroy() { _rechargeSub?.Dispose(); _beltSub?.Dispose(); _hintSub?.Dispose(); _grantSub?.Dispose(); _pulseSub?.Dispose(); }

        /// <summary>O botão de usar está piscando: item novo na mão que a criança ainda não usou.</summary>
        public bool NewItemHintShowing { get; private set; }
        /// <summary>O anel do botão de usar está mostrando o tanque da mochila a jato.</summary>
        public bool FuelGaugeShown { get; private set; }
        private void OnDisable() => EnhancedTouchSupport.Disable();

        // ---------------------------------------------------------------- leitura

        /// <summary>Lê os dedos do quadro. Chamado uma vez por quadro pelo roteador.</summary>
        public InputFrame Read()
        {
            var frame = new InputFrame();
            ApplyVisible();
            if (!EnhancedTouchSupport.enabled) return frame;
            EnsureLayout();

            float w = Screen.width, h = Screen.height;
            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
            float radius = h * StickRadiusOfHeight;
            _seen.Clear();

            foreach (var t in ETouch.activeTouches)
            {
                int id = t.finger.index;
                _seen.Add(id);
                Vector2 pos = t.screenPosition;
                bool ended = t.phase == UnityEngine.InputSystem.TouchPhase.Ended
                          || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled;

                if (!_fingers.TryGetValue(id, out var f))
                {
                    f = new Finger { Start = pos, Last = pos, StartTime = Time.unscaledTime, Role = Classify(pos, w, h) };
                    _fingers[id] = f;
                    switch (f.Role)
                    {
                        case Role.Jump: frame.JumpPressed = true; _jumpHoldUntil = Time.unscaledTime + JumpTapHoldS; break;
                        case Role.Use: frame.UsePressed = true; break;
                        case Role.Interact: frame.InteractPressed = true; break;
                        case Role.Action: frame.ActionPressed = true; break;
                        case Role.Pause: frame.PausePressed = true; break;
                        case Role.Run: frame.Run = true; break; // interruptor: cada toque liga ou desliga
                    }
                }

                f.Travel += (pos - f.Last).magnitude;
                var delta = pos - f.Last;
                f.Last = pos;

                if (f.Role == Role.Robot)
                {
                    // Arrastou: era para andar ou olhar. Parado em cima do robô um instante: dancinha.
                    if (f.Travel >= TapMaxPixels) f.Role = f.Start.x < w * 0.5f ? Role.Stick : Role.Look;
                    else if (!f.Danced && !ended && Time.unscaledTime - f.StartTime >= DanceHoldSeconds)
                    {
                        f.Danced = true;
                        _lastDance = _lastDance % 4 + 1;
                        frame.Dance = _lastDance;
                    }
                }

                switch (f.Role)
                {
                    case Role.Stick:
                        if (!ended) frame.Move = TouchStickMath.Move(f.Start, pos, radius);
                        break;
                    case Role.Look:
                        if (!ended) frame.Look += delta * LookDegPerPixel / dt;
                        else if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended) TryTap(f, pos, ref frame);
                        break;
                    case Role.Robot: // toque rápido no robô, do lado de olhar, ainda vale como mirar ali
                        if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended && !f.Danced && f.Start.x >= w * 0.5f) TryTap(f, pos, ref frame);
                        break;
                    case Role.Jump: if (!ended) frame.JumpHeld = true; break;
                    case Role.Use: if (!ended) frame.UseHeld = true; break;
                    case Role.Action: if (!ended) frame.ActionHeld = true; break;
                }
            }

            // Dedos que sumiram (ou terminaram) deixam de existir.
            var gone = new List<int>();
            foreach (var kv in _fingers) if (!_seen.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var t in ETouch.activeTouches)
                if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                    gone.Add(t.finger.index);
            foreach (var id in gone) _fingers.Remove(id);

            // Toque rápido de criança ainda dá o pulo inteiro: o motor corta o pulo de quem solta cedo.
            if (Time.unscaledTime < _jumpHoldUntil) frame.JumpHeld = true;
            UpdateVisuals(frame);
            return frame;
        }

        private Role Classify(Vector2 pos, float w, float h)
        {
            // Gatilho do visor: toca a tela em qualquer lugar. Segurar 2 s (CameraDirector) volta para a tela.
            if (!Playing) return Role.Ignored;
            if (GogglesMode) return Role.Jump;
            if (pos.x < w * EdgeRejectOfWidth || pos.x > w * (1f - EdgeRejectOfWidth)) return Role.Ignored;
            if (_pause.Hit(pos)) return Role.Pause;
            // Toque num ícone do cinto de itens troca o item e não vira comando.
            if (_game?.Items != null && _game.Items.TryScreenTap(pos)) return Role.Ignored;
            if (_jump.Hit(pos)) return Role.Jump;
            if (_use.Hit(pos)) return Role.Use;
            if (_action.Hit(pos)) return Role.Action;
            if (_run.Hit(pos)) return Role.Run;
            if (_interactVisible && _interact.Hit(pos)) return Role.Interact;
            if (OnRobot(pos)) return Role.Robot;
            return pos.x < w * 0.5f ? Role.Stick : Role.Look;
        }

        /// <summary>O dedo encostou no robô na tela (só na terceira pessoa, onde ele aparece).</summary>
        private bool OnRobot(Vector2 pos)
        {
            var cam = _game?.Camera?.Camera;
            var player = _game?.Player;
            if (cam == null || player == null || _game.Camera.FirstPerson) return false;
            var center = cam.WorldToScreenPoint(player.Center);
            if (center.z <= 0f) return false;
            var edge = cam.WorldToScreenPoint(player.Center + cam.transform.up * RobotTouchRadiusM);
            var radius = Mathf.Max(RobotTouchMinPixels, ((Vector2)edge - (Vector2)center).magnitude);
            return (pos - (Vector2)center).magnitude <= radius;
        }

        private void TryTap(Finger f, Vector2 pos, ref InputFrame frame)
        {
            if (Time.unscaledTime - f.StartTime >= TapMaxSeconds || f.Travel >= TapMaxPixels) return;
            var cam = _game?.Camera?.Camera;
            if (cam == null) return;
            var ray = cam.ScreenPointToRay(pos);
            if (!Physics.Raycast(ray, out var hit, AimMaxMeters)) return;
            frame.HasAimPoint = true;
            frame.AimPoint = hit.point;
            frame.UsePressed = true;
        }

        // ---------------------------------------------------------------- visual

        private void UpdateVisuals(InputFrame frame)
        {
            Finger stick = null;
            foreach (var f in _fingers.Values) if (f.Role == Role.Stick) { stick = f; break; }
            bool show = stick != null && !_cinema;
            if (_stickBase.gameObject.activeSelf != show)
            {
                _stickBase.gameObject.SetActive(show);
                _stickPin.gameObject.SetActive(show);
            }
            if (show)
            {
                float radius = Screen.height * StickRadiusOfHeight;
                _stickBase.anchoredPosition = stick.Start;
                _stickPin.anchoredPosition = stick.Start + Vector2.ClampMagnitude(stick.Last - stick.Start, radius);
            }
            _jump.SetPressed(frame.JumpHeld);
            _use.SetPressed(frame.UseHeld);
            _action.SetPressed(frame.ActionHeld);
            UpdateRunButton();
            UpdateComboHint();
            UpdateRecharge();
            UpdateNewItemHint(frame);
        }

        // Item recém-achado na mão: o botão de usar pisca em amarelo até o primeiro aperto (ou até o tempo acabar).
        private void UpdateNewItemHint(InputFrame frame)
        {
            var active = _game?.Items != null && _newItem != null && _game.Items.IsActive(_newItem);
            if (active && (frame.UseHeld || frame.UsePressed)) _newItemHintLeft = 0f;
            NewItemHintShowing = active && _newItemHintLeft > 0f;
            // Alvo bom ao alcance: o botão cresce e pisca no ritmo da batida.
            var beat = _usePulse ? 1f + 0.12f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f)) : 1f;
            if (_use.Root.localScale.x != beat) _use.Root.localScale = Vector3.one * beat;
            if (_usePulse && !NewItemHintShowing)
                _use.Back.color = Color.Lerp(_use.Back.color, ComboHintColor, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
            if (!NewItemHintShowing) return;
            _newItemHintLeft -= Time.unscaledDeltaTime;
            var k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * NewItemHintHz * Mathf.PI * 2f);
            _use.Back.color = Color.Lerp(_use.Back.color, ComboHintColor, k);
        }

        // Correndo e sem ter mergulhado ainda: Pular e Correr piscam juntos, de leve, até somar o tempo da dica.
        private void UpdateComboHint()
        {
            var motor = _game?.Player as PlayerMotor;
            var speed = motor != null ? new Vector2(motor.Velocity.x, motor.Velocity.z).magnitude : 0f;
            ComboHintShowing = _hintLeft > 0f && motor != null && motor.RunOn && motor.Grounded && speed >= ComboHintMinSpeed;
            if (!ComboHintShowing) return;
            _hintLeft -= Time.unscaledDeltaTime;
            var k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * ComboHintHz * Mathf.PI * 2f);
            _jump.Back.color = Color.Lerp(_jump.Back.color, ComboHintColor, k);
            _run.Back.color = Color.Lerp(_run.Back.color, ComboHintColor, k);
        }

        // Botão de correr: verde ligado, escuro desligado, vermelho apagado sem fôlego.
        private void UpdateRunButton()
        {
            var motor = _game?.Player as PlayerMotor;
            var on = motor != null && motor.RunOn;
            var tired = motor != null && motor.Exhausted;
            _run.Back.color = tired ? RunTiredColor : on ? RunOnColor : _run.Idle;
            var icon = _run.Icon.color;
            icon.a = tired ? RechargeDim : 0.95f;
            _run.Icon.color = icon;
        }

        // Anel em volta do disparo: enche durante a recarga; o ícone fica apagado até poder disparar.
        private void UpdateRecharge()
        {
            FuelGaugeShown = _game?.Items != null && _game.Items.IsActive(FuelTool);
            if (FuelGaugeShown)
            {
                // Tanque: anel cheio = tanque cheio; verde, vermelho quando está no fim.
                var fuel = 1f - _fuelLeft;
                if (!_rechargeRing.gameObject.activeSelf) _rechargeRing.gameObject.SetActive(true);
                _rechargeRing.fillAmount = fuel;
                _rechargeRing.color = fuel < FuelLow ? FuelLowColor : FuelFullColor;
                var c = _use.Icon.color;
                c.a = fuel <= FuelEmpty ? RechargeDim : 0.95f;
                _use.Icon.color = c;
                return;
            }
            _rechargeRing.color = RechargeColor;
            var recharging = _rechargeLeft > 0f;
            if (_rechargeRing.gameObject.activeSelf != recharging) _rechargeRing.gameObject.SetActive(recharging);
            _rechargeRing.fillAmount = 1f - _rechargeLeft;
            var icon = _use.Icon.color;
            icon.a = recharging ? RechargeDim : 0.95f;
            _use.Icon.color = icon;
        }

        private void EnsureLayout()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size == _layoutSize) return;
            Layout();
        }

        private void Layout()
        {
            _layoutSize = new Vector2Int(Screen.width, Screen.height);
            float w = _layoutSize.x, h = _layoutSize.y;
            float dpi = Screen.dpi > 0f ? Screen.dpi : DefaultDpi;
            _buttonDiameter = Mathf.Max(ButtonMinCm / 2.54f * dpi, ButtonOfHeight * h);
            float d = _buttonDiameter, margin = h * MarginOfHeight;

            var jumpCenter = new Vector2(w - margin - d * 0.5f, margin + d * 0.5f);
            _jump.Place(jumpCenter, d);
            _use.Place(jumpCenter + new Vector2(-d * 1.2f, d * 0.45f), d);   // à esquerda e um pouco acima
            _interact.Place(jumpCenter + new Vector2(0f, d * 1.2f), d);      // acima do Pular
            _action.Place(jumpCenter + new Vector2(-d * 1.2f, d * 1.5f), d); // acima e à esquerda do Pular
            // Correr é interruptor, então fica junto dos outros botões, embaixo e mais para dentro:
            // do lado esquerdo ele caía em cima da lista de missões e do lugar onde o polegar anda.
            _run.Place(jumpCenter + new Vector2(-d * 2.4f, 0f), d);
            float pd = d * PauseScale;
            _pause.Place(new Vector2(w - margin - pd * 0.5f, h - margin - pd * 0.5f), pd);

            float radius = h * StickRadiusOfHeight;
            _stickBase.sizeDelta = Vector2.one * radius * 2f;
            _stickPin.sizeDelta = Vector2.one * radius * 0.8f;
        }

        private void Build()
        {
            var canvasGo = new GameObject("TouchCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = CanvasOrder;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; // 1 pixel de tela = 1 unidade
            scaler.scaleFactor = 1f;

            var root = canvasGo.GetComponent<RectTransform>();
            _stickBase = MakeImage("StickBase", root, Estilo.SpriteDisc(Color.white), Estilo.WithAlpha(Estilo.Surface, 0.34f));
            _stickPin = MakeImage("StickPin", root, Estilo.SpriteDisc(Color.white), Estilo.WithAlpha(Estilo.Cream, 0.85f));
            _stickBase.gameObject.SetActive(false);
            _stickPin.gameObject.SetActive(false);

            _jump = MakeButton("Jump", root, TouchSprites.TriangleUp, Estilo.Primary, Color.white);
            _use = MakeButton("Use", root, TouchSprites.Ring, Estilo.Accent, Estilo.Ink);
            _interact = MakeButton("Interact", root, TouchSprites.Hand, Estilo.Good, Color.white);
            _action = MakeButton("Action", root, TouchSprites.Bolt, Estilo.Warn, Color.white);
            _pause = MakeButton("Pause", root, TouchSprites.Bars, Estilo.Surface, Estilo.Cream);
            _run = MakeButton("Run", root, TouchSprites.Speed, Estilo.Surface, Estilo.Cream);
            _rechargeRing = MakeImage("Recharge", _use.Root, Estilo.SpriteRing(Estilo.StrokeRing), RechargeColor).GetComponent<Image>();
            var ringRt = (RectTransform)_rechargeRing.transform;
            ringRt.anchorMin = Vector2.zero; ringRt.anchorMax = Vector2.one;
            ringRt.offsetMin = ringRt.offsetMax = Vector2.zero;
            ringRt.localScale = Vector3.one * RingScale;
            _rechargeRing.type = Image.Type.Filled;
            _rechargeRing.fillMethod = Image.FillMethod.Radial360;
            _rechargeRing.fillOrigin = (int)Image.Origin360.Top;
            _rechargeRing.fillClockwise = true;
            _rechargeRing.gameObject.SetActive(false);
            ApplyVisible();
            Layout();
        }

        private static RectTransform MakeImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero; // ancorado no canto inferior esquerdo
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static Button_ MakeButton(string name, Transform parent, Sprite icon, Color color, Color iconColor)
        {
            var idle = Estilo.WithAlpha(color, ButtonAlpha);
            var back = MakeImage(name, parent, Estilo.SpriteDisc(Color.white), idle);
            var ic = MakeImage("Icon", back, icon, Estilo.WithAlpha(iconColor, 0.95f));
            ic.anchorMin = Vector2.zero; ic.anchorMax = Vector2.one;
            ic.offsetMin = ic.offsetMax = Vector2.zero;
            ic.localScale = Vector3.one * 0.7f;
            return new Button_ { Root = back, Back = back.GetComponent<Image>(), Icon = ic.GetComponent<Image>(), Idle = idle, Pressed = Estilo.Darker(idle, 0.3f) };
        }

        /// <summary>Um botão redondo: posição, teste de toque e cor de apertado.</summary>
        private sealed class Button_
        {
            public Color Idle;
            public Color Pressed;
            public RectTransform Root;
            public Image Back;
            public Image Icon;
            private Vector2 _center;
            private float _diameter;

            public void Place(Vector2 center, float diameter)
            {
                _center = center; _diameter = diameter;
                Root.anchoredPosition = center;
                Root.sizeDelta = Vector2.one * diameter;
            }

            public Vector2 Center => _center;
            public bool Hit(Vector2 p) => (p - _center).magnitude <= _diameter * 0.5f * 1.1f; // folga de 10%
            public void SetPressed(bool pressed) => Back.color = pressed ? Pressed : Idle;
        }
    }
}
