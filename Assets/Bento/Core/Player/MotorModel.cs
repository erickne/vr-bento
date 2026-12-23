using UnityEngine;

namespace Bento.Core
{
    /// <summary>O que a criança pediu ao corpo neste passo.</summary>
    public struct MotorCommand
    {
        /// <summary>Direção desejada no plano do mundo, tamanho 0..1.</summary>
        public Vector3 MoveWorld;
        public bool Run;
        public bool JumpPressed;
        public bool JumpHeld;
    }

    /// <summary>
    /// A conta do movimento (pulo, coiote, planar...) sem física do Unity.
    /// Separada do PlayerMotor para ser testada em EditMode.
    /// </summary>
    public sealed class MotorModel
    {
        /// <summary>Velocidade vertical que cola o corpo no chão em descidas, em m/s.</summary>
        private const float GroundStick = -2f;

        private readonly MotorSettings _s;
        private readonly PlayerAbilities _abilities;
        private float _coyoteLeft;
        private float _bufferLeft;
        private bool _usedDouble;
        private bool _jumping;
        private bool _cutApplied;

        public MotorModel(MotorSettings settings, PlayerAbilities abilities)
        {
            _s = settings;
            _abilities = abilities;
        }

        public Vector3 Velocity { get; set; }
        /// <summary>Verdadeiro só no passo em que um pulo começou.</summary>
        public bool JumpedThisStep { get; private set; }
        public bool DoubleJumpedThisStep { get; private set; }

        /// <summary>Avança um passo. grounded é o que a física disse no fim do passo anterior.</summary>
        public Vector3 Step(MotorCommand command, bool grounded, float deltaTime)
        {
            JumpedThisStep = false;
            DoubleJumpedThisStep = false;
            var velocity = Velocity;

            // Tempos de perdão: coiote (pular logo depois de sair do chão) e pulo guardado.
            if (grounded)
            {
                _coyoteLeft = _s.CoyoteTime;
                _usedDouble = false;
            }
            else _coyoteLeft = Mathf.Max(0f, _coyoteLeft - deltaTime);
            _bufferLeft = command.JumpPressed ? _s.JumpBuffer : Mathf.Max(0f, _bufferLeft - deltaTime);

            // Horizontal: vai até a velocidade alvo; no ar com menos controle.
            var move = Vector3.ClampMagnitude(new Vector3(command.MoveWorld.x, 0f, command.MoveWorld.z), 1f);
            var speed = command.Run ? _s.RunSpeed : _s.WalkSpeed;
            var target = move * (speed * _abilities.Multiplier(Stat.Speed));
            var horizontal = new Vector3(velocity.x, 0f, velocity.z);
            var accel = _s.Acceleration * (grounded ? 1f : _s.AirControl);
            horizontal = Vector3.MoveTowards(horizontal, target, accel * deltaTime);
            var vertical = velocity.y;

            var jumpMultiplier = _abilities.Multiplier(Stat.Jump);
            if (_bufferLeft > 0f && _coyoteLeft > 0f)
            {
                vertical = Mathf.Sqrt(2f * _s.Gravity * _s.JumpHeight * jumpMultiplier);
                BeginJump();
                JumpedThisStep = true;
            }
            else if (command.JumpPressed && !grounded && _coyoteLeft <= 0f && !_usedDouble
                     && _abilities.Has(Ability.DoubleJump))
            {
                // Zera a vertical antes: o segundo pulo sobe sempre a mesma altura.
                vertical = Mathf.Sqrt(2f * _s.Gravity * _s.DoubleJumpHeight * jumpMultiplier);
                _usedDouble = true;
                BeginJump();
                DoubleJumpedThisStep = true;
            }

            if (_jumping && vertical <= 0f) _jumping = false;

            // Altura variável: soltar o botão cedo corta a subida, uma vez por pulo.
            if (_jumping && !_cutApplied && vertical > 0f && !command.JumpHeld)
            {
                vertical *= _s.JumpCutMultiplier;
                _cutApplied = true;
            }

            if (grounded && vertical <= 0f && !JumpedThisStep)
            {
                vertical = GroundStick;
            }
            else
            {
                var gravity = vertical < 0f ? _s.Gravity * _s.FallGravityMultiplier : _s.Gravity;
                vertical -= gravity * deltaTime;
                if (vertical < 0f && command.JumpHeld && _abilities.Has(Ability.Glide))
                    vertical = Mathf.Max(vertical, -_s.GlideFallSpeed);
                vertical = Mathf.Max(vertical, -_s.MaxFallSpeed);
            }

            Velocity = new Vector3(horizontal.x, vertical, horizontal.z);
            return Velocity;
        }

        /// <summary>Troca a velocidade e cancela coiote e pulo guardado.</summary>
        public void Launch(Vector3 velocity)
        {
            Velocity = velocity;
            _coyoteLeft = 0f;
            _bufferLeft = 0f;
            _jumping = false;
        }

        private void BeginJump()
        {
            _coyoteLeft = 0f;
            _bufferLeft = 0f;
            _jumping = true;
            _cutApplied = false;
        }
    }
}
