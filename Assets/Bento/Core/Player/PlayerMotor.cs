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
        private const float StepSoundDistance = 1.4f;  // m andados entre dois sons de passo
        private const float MaxDeltaTime = 0.05f;      // s, evita saltos depois de um engasgo

        private GameContext _game;
        private CharacterController _controller;
        private MotorModel _model;
        private PlayerAvatar _avatar;
        private bool _grounded;
        private bool _hasRespawnPoint;
        private float _stepDistance;

        public MotorSettings Settings { get; private set; }

        public Transform Body => transform;
        public Vector3 Center => transform.position + Vector3.up * CenterHeight;
        public Vector3 Velocity => _model.Velocity;
        public bool Grounded => _grounded;
        public PlayerAbilities Abilities { get; private set; }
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
            game.Player = motor;
            return motor;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _controller.enabled = true;
            _model.Velocity = Vector3.zero;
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

        public void Respawn()
        {
            Teleport(RespawnPoint, transform.eulerAngles.y);
            _game.Camera?.Snap();
            _game.Events.Publish(new PlayerRespawned { Position = RespawnPoint });
            _game.Audio.Play(Cue.Respawn, RespawnPoint);
        }

        private void Update()
        {
            var dt = Mathf.Min(Time.deltaTime, MaxDeltaTime);
            if (dt <= 0f) return;

            var camera = _game.Camera;
            var firstPerson = camera != null && camera.FirstPerson;
            _avatar.SetVisible(!firstPerson);

            var forward = camera != null ? camera.PlanarForward : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, forward);
            var command = new MotorCommand();
            if (!Frozen && _game.Input != null)
            {
                var frame = _game.Input.Frame;
                command.MoveWorld = frame.Move.y * forward + frame.Move.x * right;
                command.Run = frame.Run;
                command.JumpPressed = frame.JumpPressed;
                command.JumpHeld = frame.JumpHeld;
            }

            Abilities.Tick(dt);
            if (Held)
            {
                // Quem segura move o corpo; aqui só zera a velocidade para a queda recomeçar do zero ao soltar.
                _model.Velocity = Vector3.zero;
                _grounded = false;
                return;
            }
            var velocity = _model.Step(command, _grounded, dt);
            var before = transform.position;
            var flags = _controller.Move(velocity * dt);
            if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f)
                _model.Velocity = new Vector3(velocity.x, 0f, velocity.z);

            if (_model.JumpedThisStep || _model.DoubleJumpedThisStep) OnJumped(_model.DoubleJumpedThisStep);

            var wasGrounded = _grounded;
            _grounded = _controller.isGrounded;
            if (_grounded && !wasGrounded && !_model.JumpedThisStep) OnLanded(-velocity.y);

            Rotate(command, firstPerson, forward, dt);
            Footsteps(before);
        }

        private void OnJumped(bool isDouble)
        {
            _avatar.OnJump();
            _game.Events.Publish(new PlayerJumped { Double = isDouble, Position = transform.position });
            _game.Audio.Play(isDouble ? Cue.DoubleJump : Cue.Jump, transform.position);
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
