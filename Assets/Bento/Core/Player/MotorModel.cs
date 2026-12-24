using UnityEngine;

namespace Bento.Core
{
    /// <summary>O que a criança pediu ao corpo neste passo.</summary>
    public struct MotorCommand
    {
        /// <summary>Direção desejada no plano do mundo, tamanho 0..1.</summary>
        public Vector3 MoveWorld;
        /// <summary>Pedido de ligar ou desligar a corrida neste passo (o botão funciona como interruptor).</summary>
        public bool RunToggle;
        public bool JumpPressed;
        public bool JumpHeld;
        /// <summary>Botão de ação apertado neste passo: barrigada no ar, arrancada andando, rolar parado.</summary>
        public bool ActionPressed;
        /// <summary>Para onde o corpo olha; é a direção de rolar quando a criança está parada.</summary>
        public Vector3 Facing;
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

        // Movimentos do botão de ação.
        private bool _pounding;
        private float _poundHold;
        private float _poundPower = 1f;
        private float _bounceLeft;
        private float _dashLeft;
        private float _dashCooldown;
        private Vector3 _dashDir;
        private float _rollLeft;
        private Vector3 _rollDir;
        private bool _longJump;
        private Vector3 _longJumpVelocity;
        private bool _rollJustEnded;   // o rolar acabou: a velocidade dele não escorrega para o passo seguinte
        private float _staminaRest;    // s que faltam para o fôlego começar a voltar
        private const float RunMinInput = 0.1f; // tamanho do comando abaixo do qual a corrida não gasta fôlego

        public MotorModel(MotorSettings settings, PlayerAbilities abilities)
        {
            _s = settings;
            _abilities = abilities;
        }

        public Vector3 Velocity { get; set; }
        /// <summary>Chão especial neste passo: multiplicador da velocidade andando (areia, lama). 1 = normal.</summary>
        public float SpeedScale { get; set; } = 1f;
        /// <summary>Chão especial neste passo: multiplicador da altura do pulo. 1 = normal.</summary>
        public float JumpScale { get; set; } = 1f;
        /// <summary>Chão especial neste passo: aderência. Multiplica a aceleração no chão; abaixo de 1 escorrega (gelo).</summary>
        public float Grip { get; set; } = 1f;
        /// <summary>Vento para cima neste passo: velocidade de subida que a corrente busca, em m/s (0 = sem vento).</summary>
        public float Rise { get; set; }
        /// <summary>Gravidade da zona neste passo: multiplica a gravidade que puxa no ar (1 = normal, 0.3 = Lua).</summary>
        public float GravityScale { get; set; } = 1f;
        /// <summary>Jato neste passo: aceleração para cima em m/s² enquanto o pulo está segurado no ar (0 = sem jato).</summary>
        public float Thrust { get; set; }
        /// <summary>A corrida está ligada (o interruptor foi apertado e ainda há fôlego).</summary>
        public bool RunOn { get; private set; }
        /// <summary>Fôlego da corrida, de 0 (vazio) a 1 (cheio).</summary>
        public float Stamina { get; private set; } = 1f;
        /// <summary>O fôlego acabou: a corrida só volta a ligar depois de encher um pouco.</summary>
        public bool Exhausted { get; private set; }
        /// <summary>Verdadeiro só no passo em que um pulo começou.</summary>
        public bool JumpedThisStep { get; private set; }
        public bool DoubleJumpedThisStep { get; private set; }
        /// <summary>Em barrigada (parado no ar ou descendo).</summary>
        public bool Pounding => _pounding;
        /// <summary>A arrancada está valendo neste passo.</summary>
        public bool Dashing { get; private set; }
        /// <summary>O rolar está valendo neste passo.</summary>
        public bool Rolling { get; private set; }
        /// <summary>Verdadeiro só no passo em que a barrigada tocou o chão.</summary>
        public bool PoundLandedThisStep { get; private set; }
        /// <summary>Força da última barrigada que pousou: 1, ou 2 se veio depois de um pulo duplo.</summary>
        public float PoundPower { get; private set; } = 1f;
        /// <summary>Verdadeiro só no passo em que uma arrancada começou.</summary>
        public bool DashStartedThisStep { get; private set; }
        /// <summary>Verdadeiro só no passo em que um rolar começou.</summary>
        public bool RollStartedThisStep { get; private set; }

        /// <summary>Desliga a corrida e enche o fôlego (ex.: começo de fase).</summary>
        public void ResetRun()
        {
            RunOn = false;
            Exhausted = false;
            Stamina = 1f;
            _staminaRest = 0f;
        }

        // Interruptor da corrida e fôlego. Sem fôlego a criança só anda: nada de castigo.
        private void UpdateRun(bool toggle, bool moving, float deltaTime)
        {
            if (toggle)
            {
                if (RunOn) RunOn = false;
                else if (!Exhausted) RunOn = true;
            }
            if (RunOn && moving)
            {
                Stamina = Mathf.Max(0f, Stamina - deltaTime / Mathf.Max(0.01f, _s.RunStaminaSeconds));
                _staminaRest = _s.RunRefillDelay;
                if (Stamina <= 0f)
                {
                    RunOn = false;
                    Exhausted = true;
                }
                return;
            }
            if (_staminaRest > 0f) { _staminaRest -= deltaTime; return; }
            Stamina = Mathf.Min(1f, Stamina + deltaTime / Mathf.Max(0.01f, _s.RunRefillSeconds));
            if (Exhausted && Stamina >= _s.RunRestartFraction) Exhausted = false;
        }

        /// <summary>Avança um passo. grounded é o que a física disse no fim do passo anterior.</summary>
        public Vector3 Step(MotorCommand command, bool grounded, float deltaTime)
        {
            JumpedThisStep = false;
            DoubleJumpedThisStep = false;
            PoundLandedThisStep = false;
            DashStartedThisStep = false;
            RollStartedThisStep = false;
            var velocity = Velocity;
            if (_rollJustEnded)
            {
                _rollJustEnded = false;
                velocity = new Vector3(0f, velocity.y, 0f);
            }

            // Tempos de perdão: coiote (pular logo depois de sair do chão) e pulo guardado.
            if (grounded)
            {
                _coyoteLeft = _s.CoyoteTime;
                _usedDouble = false;
                _longJump = false;
            }
            else _coyoteLeft = Mathf.Max(0f, _coyoteLeft - deltaTime);
            _bufferLeft = command.JumpPressed ? _s.JumpBuffer : Mathf.Max(0f, _bufferLeft - deltaTime);
            _bounceLeft = Mathf.Max(0f, _bounceLeft - deltaTime);
            _dashCooldown = Mathf.Max(0f, _dashCooldown - deltaTime);

            // A barrigada terminou: tocou o chão. Abre a janela do quique.
            if (_pounding && grounded)
            {
                _pounding = false;
                PoundLandedThisStep = true;
                PoundPower = _poundPower;
                _bounceLeft = _s.PoundBounceWindow;
            }

            var move = Vector3.ClampMagnitude(new Vector3(command.MoveWorld.x, 0f, command.MoveWorld.z), 1f);
            if (command.ActionPressed) StartAction(command, move, grounded);

            // Horizontal: vai até a velocidade alvo; no ar com menos controle.
            // Os movimentos da ação mandam na velocidade horizontal enquanto duram.
            UpdateRun(command.RunToggle, move.magnitude > RunMinInput, deltaTime);
            var speed = RunOn ? _s.RunSpeed : _s.WalkSpeed;
            var target = move * (speed * _abilities.Multiplier(Stat.Speed) * SpeedScale);
            var horizontal = new Vector3(velocity.x, 0f, velocity.z);
            var accel = _s.Acceleration * (grounded ? Grip : _s.AirControl);
            horizontal = Vector3.MoveTowards(horizontal, target, accel * deltaTime);
            var vertical = velocity.y;

            var jumpMultiplier = _abilities.Multiplier(Stat.Jump) * JumpScale;
            if (_bufferLeft > 0f && _coyoteLeft > 0f && !_pounding)
            {
                var height = _s.JumpHeight;
                if (_bounceLeft > 0f)
                {
                    height = _s.PoundBounceHeight;
                    _bounceLeft = 0f;
                }
                else if (_dashLeft > 0f)
                {
                    // Pulo longo: leva a velocidade da arrancada para o ar.
                    height = _s.LongJumpHeight;
                    _longJump = true;
                    _longJumpVelocity = _dashDir * _s.DashSpeed;
                    EndDash();
                }
                _rollLeft = 0f;
                vertical = Mathf.Sqrt(2f * _s.Gravity * height * jumpMultiplier);
                BeginJump();
                JumpedThisStep = true;
            }
            else if (command.JumpPressed && !grounded && _coyoteLeft <= 0f && !_usedDouble && !_pounding
                     && _abilities.Has(Ability.DoubleJump))
            {
                // Zera a vertical antes: o segundo pulo sobe sempre a mesma altura.
                vertical = Mathf.Sqrt(2f * _s.Gravity * _s.DoubleJumpHeight * jumpMultiplier);
                _usedDouble = true;
                _longJump = false;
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

            if (_pounding)
            {
                // Para no ar um instante e depois despenca, sem gravidade nem limite de queda.
                if (_poundHold > 0f)
                {
                    _poundHold -= deltaTime;
                    vertical = 0f;
                }
                else vertical = -_s.PoundSpeed;
            }
            else if (grounded && vertical <= 0f && !JumpedThisStep)
            {
                vertical = GroundStick;
            }
            else
            {
                var gravity = vertical < 0f ? _s.Gravity * _s.FallGravityMultiplier : _s.Gravity;
                vertical -= gravity * GravityScale * deltaTime;
                // Jato: botão de pulo segurado no ar empurra para cima, até um teto de subida.
                if (Thrust > 0f && command.JumpHeld && vertical < _s.ThrustMaxRiseSpeed)
                    vertical = Mathf.Min(vertical + Thrust * deltaTime, _s.ThrustMaxRiseSpeed);
                if (vertical < 0f && command.JumpHeld && _abilities.Has(Ability.Glide))
                    vertical = Mathf.Max(vertical, -_s.GlideFallSpeed);
                vertical = Mathf.Max(vertical, -_s.MaxFallSpeed);
            }

            // Corrente de ar: puxa a subida até a velocidade da coluna, sem cortar o pulo nem a planagem.
            if (Rise > 0f && vertical < Rise) vertical = Mathf.MoveTowards(vertical, Rise, _s.RiseAcceleration * deltaTime);

            horizontal = ActionHorizontal(horizontal, deltaTime);
            Velocity = new Vector3(horizontal.x, vertical, horizontal.z);
            return Velocity;
        }

        /// <summary>Troca a velocidade e cancela coiote, pulo guardado e movimentos da ação.</summary>
        public void Launch(Vector3 velocity)
        {
            CancelMoves();
            Velocity = velocity;
            _coyoteLeft = 0f;
            _bufferLeft = 0f;
            _jumping = false;
        }

        /// <summary>Interrompe barrigada, arrancada, rolar e pulo longo (ao ser lançada ou voltar ao ponto seguro).</summary>
        public void CancelMoves()
        {
            _pounding = false;
            _bounceLeft = 0f;
            _dashLeft = 0f;
            _rollLeft = 0f;
            _longJump = false;
            Dashing = false;
            Rolling = false;
        }

        /// <summary>Decide o que o botão de ação faz agora: barrigada no ar, arrancada andando, rolar parado.</summary>
        private void StartAction(MotorCommand command, Vector3 move, bool grounded)
        {
            if (_pounding) return;
            if (!grounded)
            {
                _pounding = true;
                _poundHold = _s.PoundHoldSeconds;
                _poundPower = _usedDouble ? 2f : 1f;
                _coyoteLeft = 0f;
                _jumping = false;
                _longJump = false;
                _dashLeft = 0f;
                _rollLeft = 0f;
                return;
            }
            if (_dashLeft > 0f || _rollLeft > 0f) return;
            if (move.magnitude >= _s.DashMinInput)
            {
                if (_dashCooldown > 0f) return;
                _dashDir = move.normalized;
                _dashLeft = _s.DashSeconds;
                DashStartedThisStep = true;
            }
            else
            {
                var facing = new Vector3(command.Facing.x, 0f, command.Facing.z);
                _rollDir = facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector3.forward;
                _rollLeft = _s.RollSeconds;
                RollStartedThisStep = true;
            }
        }

        /// <summary>Aplica a velocidade horizontal fixa de cada movimento da ação e gasta o tempo dele.</summary>
        private Vector3 ActionHorizontal(Vector3 horizontal, float deltaTime)
        {
            Dashing = false;
            Rolling = false;
            if (_pounding) return Vector3.zero;
            if (_dashLeft > 0f)
            {
                Dashing = true;
                _dashLeft -= deltaTime;
                if (_dashLeft <= 0f) EndDash();
                return _dashDir * (_s.DashSpeed * SpeedScale);
            }
            if (_rollLeft > 0f)
            {
                Rolling = true;
                _rollLeft -= deltaTime;
                if (_rollLeft <= 0f) { _rollLeft = 0f; _rollJustEnded = true; }
                return _rollDir * (_s.RollDistance / _s.RollSeconds * SpeedScale);
            }
            return _longJump ? _longJumpVelocity : horizontal;
        }

        private void EndDash()
        {
            _dashLeft = 0f;
            _dashCooldown = _s.DashCooldown;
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
