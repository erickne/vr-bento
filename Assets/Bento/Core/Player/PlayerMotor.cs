using UnityEngine;

namespace Bento.Core
{
    /// <summary>O corpo da criança no mundo: lê os comandos, usa o MotorModel e move o CharacterController.</summary>
    public sealed class PlayerMotor : MonoBehaviour, IPlayer
    {
        private const float ControllerHeight = 1.2f;   // m
        private const float ControllerRadius = 0.3f;   // m
        private const float StepOffset = 0.35f;        // m
        private const float SlopeLimit = 50f;          // graus
        private const float CenterHeight = 0.6f;       // m, meio do peito
        public const float StepSoundDistance = 1.4f;  // m andados entre dois sons de passo
        private const float MaxDeltaTime = 0.05f;      // s, evita saltos depois de um engasgo
        private const float RollHeight = 0.6f;         // m, altura do corpo ao rolar
        private const float StandClearance = 0.95f;    // fração do raio usada para ver se há espaço para levantar
        // Combinações e dancinhas (cartão 65).
        private const float WallGraceSeconds = 0.2f;   // s: a parede encostada ainda vale para o pulo de parede (folga)
        private const float WallMaxNormalY = 0.3f;     // inclinação máxima de uma superfície para contar como parede
        private const float LedgeProbeM = 3f;          // m à frente onde um degrau faz o pulo correndo ficar alto
        private static readonly float[] LedgeProbeHeights = { 0.45f, 0.95f, 1.45f, 1.95f }; // m acima dos pés
        private const float SlidePulseSeconds = 0.12f; // s entre avisos de escorregão (as caixas no caminho quebram)
        private const int DanceBeatsPerLoop = 4;       // o som da dança toca a cada laço

        private GameContext _game;
        private CharacterController _controller;
        private MotorModel _model;
        private PlayerAvatar _avatar;
        /// <summary>O boneco está na piscada de proteção depois de perder um coração.</summary>
        public bool Blinking => Time.time < _blinkUntil;
        /// <summary>O boneco da criança, para vestir os itens do guarda-roupa.</summary>
        public PlayerAvatar Avatar => _avatar;
        private bool _grounded;
        private bool _hasRespawnPoint;
        private float _stepDistance;
        private bool _wasExhausted;   // som de cansado só na hora em que a força acaba
        private bool _crouched;
        private float _askSpeed = 1f, _askJump = 1f, _askGrip = 1f, _askRise;   // pedidos de chão e vento deste quadro
        private float _askGravity = 1f, _askThrust;                             // pedidos de gravidade e de jato deste quadro
        private readonly Collider[] _overlaps = new Collider[8];
        private Vector3 _wallNormal;
        private int _wallId;
        private float _wallSeenAt = -99f;
        private float _slidePulse;
        private int _danceLoops;
        // O boneco reage ao que acontece em volta (cartão 80): susto, volta, bolha que sai, bichos na bolha atrás.
        private readonly System.Collections.Generic.List<System.IDisposable> _listening = new System.Collections.Generic.List<System.IDisposable>();
        private int _carrying;
        private float _blinkUntil;   // Time.time até quando o boneco pisca (protegido depois de um golpe)
        private const float BlinkHz = 5f;   // piscadas por segundo

        public MotorSettings Settings { get; private set; }

        public Transform Body => transform;
        public Vector3 Center => transform.position + Vector3.up * CenterHeight;
        public Vector3 Velocity => _model.Velocity;
        public bool Grounded => _grounded;
        /// <summary>A corrida está ligada.</summary>
        public bool RunOn => _model.RunOn;
        /// <summary>Fôlego da corrida, 0 a 1.</summary>
        public float Stamina => _model.Stamina;
        /// <summary>O fôlego acabou e ainda não voltou o bastante para correr.</summary>
        public bool Exhausted => _model.Exhausted;
        public PlayerAbilities Abilities { get; private set; }
        /// <summary>Está dançando uma dancinha (Bipe, bichos e HUD acompanham).</summary>
        public bool Dancing => _model.DanceIndex > 0;
        /// <summary>Qual dancinha: 0 nenhuma, 1 a 4.</summary>
        public int DanceIndex => _model.DanceIndex;
        /// <summary>Segundos desde que a dancinha atual começou (para quem dança junto bater no ritmo).</summary>
        public float DanceTime => _model.DanceTime;
        /// <summary>No mergulho (corrida + pulo).</summary>
        public bool Diving => _model.Diving;
        /// <summary>No escorregão (corrida + ação).</summary>
        public bool Sliding => _model.Sliding;
        public bool Frozen { get; set; }
        public bool Held { get; set; }
        public Vector3 RespawnPoint { get; set; }

        /// <summary>Cria a criança como filha de parent e a registra em game.Player.</summary>
        public static PlayerMotor Create(GameContext game, Transform parent)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            var controller = go.AddComponent<CharacterController>();
            controller.height = ControllerHeight;
            controller.radius = ControllerRadius;
            controller.center = new Vector3(0f, CenterHeight, 0f);
            controller.stepOffset = StepOffset;
            controller.slopeLimit = SlopeLimit;
            controller.minMoveDistance = 0f;

            var motor = go.AddComponent<PlayerMotor>();
            motor._game = game;
            motor._controller = controller;
            motor.Settings = new MotorSettings();
            motor.Abilities = new PlayerAbilities(game.Events);
            motor._model = new MotorModel(motor.Settings, motor.Abilities);
            motor._avatar = PlayerAvatar.Create(go.transform);
            motor.Listen(game.Events);
            game.Player = motor;
            return motor;
        }

        private void Listen(EventBus events)
        {
            _listening.Add(events.Subscribe<PlayerCaught>(_ => _avatar.Hit()));
            _listening.Add(events.Subscribe<PlayerRespawned>(_ => _avatar.Appear()));
            _listening.Add(events.Subscribe<PlayerHurt>(e => _blinkUntil = Time.time + e.Seconds));
            _listening.Add(events.Subscribe<ToolUsed>(e => { if (e.Tool == "bubbler") _avatar.Aim(e.Direction); }));
            _listening.Add(events.Subscribe<CreatureBubbled>(e =>
            {
                _carrying++;
                _avatar.Carrying = true;
                if (e.Creature != null) _avatar.Glance(e.Creature.transform.position);
            }));
            _listening.Add(events.Subscribe<CreatureDelivered>(_ => Carried()));
            _listening.Add(events.Subscribe<CreatureEscaped>(_ => Carried()));
            _listening.Add(events.Subscribe<Collected>(e => _avatar.Glance(e.Position, 0.6f)));
            _listening.Add(events.Subscribe<VillainWarned>(e => _avatar.Glance(e.Position)));
        }

        private void Carried()
        {
            _carrying = Mathf.Max(0, _carrying - 1);
            _avatar.Carrying = _carrying > 0;
        }

        private void OnDestroy()
        {
            foreach (var l in _listening) l.Dispose();
            _listening.Clear();
        }

        public void Teleport(Vector3 position, float yaw)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _controller.enabled = true;
            _model.Velocity = Vector3.zero;
            _model.CancelMoves();
            SetCrouched(false);
            _grounded = true; // a física corrige no quadro seguinte se não for verdade
            _stepDistance = 0f;
            if (!_hasRespawnPoint)
            {
                RespawnPoint = position;
                _hasRespawnPoint = true;
            }
        }

        public void Launch(Vector3 velocity)
        {
            _model.Launch(velocity);
            _grounded = false;
            _game.Events.Publish(new PlayerLaunched { Position = transform.position });
        }

        public void RequestTerrain(float speed, float jump, float grip)
        {
            _askSpeed = Mathf.Min(_askSpeed, speed);
            _askJump = Mathf.Min(_askJump, jump);
            _askGrip = Mathf.Min(_askGrip, grip);
        }

        public void RequestRise(float upSpeed) => _askRise = Mathf.Max(_askRise, upSpeed);

        public void RequestGravity(float scale) => _askGravity = Mathf.Min(_askGravity, Mathf.Max(0f, scale));

        public void RequestThrust(float upAcceleration) => _askThrust = Mathf.Max(_askThrust, upAcceleration);

        /// <summary>Desliga a corrida e enche o fôlego (fotos e testes que encadeiam movimentos).</summary>
        public void ResetRun() => _model.ResetRun();

        // Cartão 122: a volta ao ponto de salvar fecha e abre um círculo na criança; a segunda queda enquanto fecha não conta.
        private bool _respawnClosing;

        public void Respawn()
        {
            var transition = _game.Transition;
            if (transition != null && transition.Enabled)
            {
                if (_respawnClosing) return;
                if (transition.Run(TransitionKind.Respawn, RespawnNow, null, TransitionFocus.OfPlayer(_game), () => TransitionFocus.OfPlayer(_game)))
                {
                    _respawnClosing = true;
                    return;
                }
            }
            RespawnNow();
        }

        private void RespawnNow()
        {
            _respawnClosing = false;
            Teleport(RespawnPoint, transform.eulerAngles.y);
            _game.Camera?.Snap();
            _game.Events.Publish(new PlayerRespawned { Position = RespawnPoint });
            _game.Audio.Play(Cue.Respawn, RespawnPoint);
        }

        // Piscando, o desenho some e volta várias vezes por segundo; fora disso fica sempre à vista.
        private void UpdateBlink()
        {
            var hide = Time.time < _blinkUntil && Mathf.Repeat(Time.time * BlinkHz, 1f) < 0.5f;
            if (hide != _avatar.BlinkHidden) _avatar.SetBlinkHidden(hide);
        }

        private void Update()
        {
            var dt = Mathf.Min(Time.deltaTime, MaxDeltaTime);
            if (dt <= 0f) return;

            UpdateBlink();
            var camera = _game.Camera;
            var firstPerson = camera != null && camera.FirstPerson;
            _avatar.SetVisible(!firstPerson);

            var forward = camera != null ? camera.PlanarForward : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, forward);
            var command = new MotorCommand();
            if (!Frozen && _game.Input != null && !(_game.Transition != null && _game.Transition.Blocking))
            {
                var frame = _game.Input.Frame;
                // Direcional de joystick com analógico não anda: ele dança (frame.Dance).
                if (!frame.MoveIsDpad) command.MoveWorld = frame.Move.y * forward + frame.Move.x * right;
                command.RunToggle = frame.Run; // Run no InputFrame é o pedido de ligar/desligar
                command.JumpPressed = frame.JumpPressed;
                command.JumpHeld = frame.JumpHeld;
                command.ActionPressed = frame.ActionPressed;
                command.Dance = frame.Dance;
                command.OtherPressed = frame.UsePressed || frame.InteractPressed || frame.SwitchToolPressed || frame.PausePressed;
            }
            else if (Frozen) _model.StopDance();
            command.Facing = transform.forward;
            if (Time.time - _wallSeenAt <= WallGraceSeconds)
            {
                command.WallNormal = _wallNormal;
                command.WallId = _wallId;
            }
            if (command.MoveWorld.sqrMagnitude > 0.01f) command.LedgeAhead = LedgeAhead(command.MoveWorld);

            Abilities.Tick(dt);
            if (Held)
            {
                // Quem segura move o corpo; aqui só zera a velocidade para a queda recomeçar do zero ao soltar.
                _model.Velocity = Vector3.zero;
                _model.StopDance();
                _avatar.SetDance(0, 0f);
                _grounded = false;
                return;
            }
            _model.SpeedScale = _askSpeed; _model.JumpScale = _askJump; _model.Grip = _askGrip; _model.Rise = _askRise;
            _model.GravityScale = _askGravity; _model.Thrust = _askThrust;
            _askSpeed = 1f; _askJump = 1f; _askGrip = 1f; _askRise = 0f; _askGravity = 1f; _askThrust = 0f;
            var velocity = _model.Step(command, _grounded, dt);
            var before = transform.position;
            var flags = _controller.Move(velocity * dt);
            if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f)
                _model.Velocity = new Vector3(velocity.x, 0f, velocity.z);

            if (_model.JumpedThisStep || _model.DoubleJumpedThisStep) OnJumped(_model.DoubleJumpedThisStep);
            if (_model.DashStartedThisStep) { OnAction("dash", 1f); _game.Audio.Play(Cue.Dash, transform.position); }
            if (_model.RollStartedThisStep) { OnAction("roll", 1f); _game.Audio.Play(Cue.Roll, transform.position); }
            if (_model.Exhausted && !_wasExhausted) _game.Audio.Play(Cue.StaminaEmpty, transform.position, 0.7f);
            _wasExhausted = _model.Exhausted;
            Combos(dt);
            UpdateCrouch();

            var wasGrounded = _grounded;
            _grounded = _controller.isGrounded;
            if (_grounded && !wasGrounded && !_model.JumpedThisStep) OnLanded(-velocity.y);
            if (_model.PoundLandedThisStep) OnAction("pound", _model.PoundPower);

            Rotate(command, firstPerson, forward, dt);
            Footsteps(before);
        }

        // Avisos, sons e poses das combinações e das dancinhas.
        private void Combos(float dt)
        {
            var at = transform.position;
            if (_model.DiveStartedThisStep) { OnAction("dive", 1f); _game.Audio.Play(Cue.Dive, at); }
            if (_model.SpinStartedThisStep) { _avatar.Spin(); OnAction("spin", 1f); _game.Audio.Play(Cue.Spin, at); }
            if (_model.WallJumpedThisStep) { _avatar.Twist(); OnAction("walljump", 1f); _game.Audio.Play(Cue.WallJump, at); }
            if (_model.SlideStartedThisStep) { _slidePulse = 0f; _game.Audio.Play(Cue.Slide, at); }
            if (_model.Sliding)
            {
                // Avisa ao longo do caminho, não só no começo: a caixa que está na frente também quebra.
                _slidePulse -= dt;
                if (_slidePulse <= 0f) { _slidePulse = SlidePulseSeconds; OnAction("slide", 1f); }
            }

            var move = _model.Pounding ? "pound" : _model.Sliding ? "slide" : _model.Rolling ? "roll"
                     : _model.Dashing ? "dash" : _model.Diving ? "dive" : "";
            _avatar.SetMove(move);

            if (_model.DanceStartedThisStep) _danceLoops = -1;
            _avatar.SetDance(_model.DanceIndex, _model.DanceTime);
            if (_model.DanceIndex > 0)
            {
                var loop = Mathf.FloorToInt(_model.DanceTime / (PlayerAvatar.DanceBeatSeconds * DanceBeatsPerLoop));
                if (loop != _danceLoops)
                {
                    _danceLoops = loop;
                    _game.Audio.Play(Cue.DanceOf(_model.DanceIndex), at);
                }
            }
        }

        /// <summary>Há degrau, parede ou plataforma logo à frente, na altura de um pulo?</summary>
        private bool LedgeAhead(Vector3 moveWorld)
        {
            var dir = new Vector3(moveWorld.x, 0f, moveWorld.z).normalized;
            foreach (var h in LedgeProbeHeights)
            {
                var origin = transform.position + Vector3.up * h;
                if (Physics.Raycast(origin, dir, out var hit, LedgeProbeM, ~0, QueryTriggerInteraction.Ignore)
                    && hit.collider != _controller && !hit.transform.IsChildOf(transform)) return true;
            }
            return false;
        }

        // A parede encostada (lado do corpo) fica guardada um instante para o pulo de parede.
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (Mathf.Abs(hit.normal.y) > WallMaxNormalY) return;
            var normal = new Vector3(hit.normal.x, 0f, hit.normal.z);
            if (normal.sqrMagnitude < 0.01f) return;
            _wallNormal = normal.normalized;
            _wallId = hit.collider.GetInstanceID();
            _wallSeenAt = Time.time;
        }

        private void OnJumped(bool isDouble)
        {
            _avatar.OnJump();
            _game.Events.Publish(new PlayerJumped { Double = isDouble, Position = transform.position });
            _game.Audio.Play(isDouble ? Cue.DoubleJump : Cue.Jump, transform.position);
        }

        private void OnAction(string kind, float power)
        {
            _game.Events.Publish(new ActionMove { Kind = kind, Position = transform.position, Power = power });
            if (kind == "pound") _game.Audio.Play(power > 1f ? Cue.Slam : Cue.Land, transform.position);
        }

        /// <summary>Baixa o corpo ao rolar; só volta ao normal se não houver nada em cima.</summary>
        private void UpdateCrouch()
        {
            if (_model.Rolling || _model.Sliding) SetCrouched(true);
            else if (_crouched && HasRoomToStand()) SetCrouched(false);
        }

        private void SetCrouched(bool crouched)
        {
            _crouched = crouched;
            var height = crouched ? RollHeight : ControllerHeight;
            _controller.height = height;
            _controller.center = new Vector3(0f, height * 0.5f, 0f);
        }

        private bool HasRoomToStand()
        {
            var radius = ControllerRadius * StandClearance;
            var bottom = transform.position + Vector3.up * (RollHeight);
            var top = transform.position + Vector3.up * (ControllerHeight - ControllerRadius);
            if (top.y < bottom.y) return true;
            var count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
                if (_overlaps[i] != _controller) return false;
            return true;
        }

        private void OnLanded(float fallSpeed)
        {
            _avatar.OnLand();
            _game.Events.Publish(new PlayerLanded { FallSpeed = Mathf.Max(0f, fallSpeed), Position = transform.position });
            _game.Audio.Play(Cue.Land, transform.position);
        }

        private void Rotate(MotorCommand command, bool firstPerson, Vector3 forward, float dt)
        {
            Vector3 facing;
            if (firstPerson) facing = forward;
            else if (_model.DanceIndex > 0) facing = -forward; // dançando, vira de frente para a câmera
            else
            {
                facing = command.MoveWorld;
                facing.y = 0f;
            }
            if (facing.sqrMagnitude < 0.0001f) return;
            var target = Quaternion.LookRotation(facing, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, Settings.TurnSpeed * dt);
        }

        private void Footsteps(Vector3 before)
        {
            if (!_grounded) { _stepDistance = 0f; return; }
            var moved = transform.position - before;
            moved.y = 0f;
            _stepDistance += moved.magnitude;
            if (_stepDistance < StepSoundDistance) return;
            _stepDistance -= StepSoundDistance;
            _game.Audio.Play(Cue.Step, transform.position, 0.6f);
        }
    }
}
